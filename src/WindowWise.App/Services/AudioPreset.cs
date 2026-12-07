using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using WindowWise.Models;

namespace WindowWise.Services
{
    public class AudioPreset
    {
        public event Action? PresetsChanged;
        private readonly string _connectionString;
        private readonly IAudioPresetDevices _audioDeviceInfo;

        public AudioPreset(AudioDeviceInfo adi)
            : this(adi, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WindowWise", "windowwise.db"))
        {
        }

        // Tests pass fake devices and a database in a temporary folder.
        public AudioPreset(IAudioPresetDevices devices, string databasePath, bool pooling = true)
        {
            _audioDeviceInfo = devices;
            string fullPath = Path.GetFullPath(databasePath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            _connectionString = new SqliteConnectionStringBuilder { DataSource = fullPath, Pooling = pooling }.ToString();

            using var connection = new SqliteConnection(_connectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText =
            """
            CREATE TABLE IF NOT EXISTS AudioPresets
            (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                DefaultDevice TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS AudioPresetDevices
            (
                PresetId INTEGER NOT NULL,
                DeviceId TEXT NOT NULL,
                DeviceName TEXT NOT NULL,
                Volume REAL NOT NULL,
                PRIMARY KEY (PresetId, DeviceId)
            );
            """;

            command.ExecuteNonQuery();
            command.Parameters.Clear();
        }

        public IReadOnlyList<PresetInfo> ListPresets()
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT Id, Name FROM AudioPresets;";
            using var reader = command.ExecuteReader();
            var presets = new List<PresetInfo>();
            while (reader.Read())
                presets.Add(new PresetInfo(reader.GetInt32(0), reader.GetString(1)));
            return presets;
        }

        public AudioPresetDetail? GetPreset(int id)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            using var presetCommand = connection.CreateCommand();
            presetCommand.CommandText = "SELECT Id, Name, DefaultDevice FROM AudioPresets WHERE Id = $id;";
            presetCommand.Parameters.AddWithValue("$id", id);

            int presetId;
            string name;
            string defaultDevice;
            using (var reader = presetCommand.ExecuteReader())
            {
                if (!reader.Read())
                    return null;

                presetId = reader.GetInt32(0);
                name = reader.GetString(1);
                defaultDevice = reader.GetString(2);
            }

            using var devicesCommand = connection.CreateCommand();
            devicesCommand.CommandText =
            """
            SELECT DeviceId, DeviceName, Volume
            FROM AudioPresetDevices
            WHERE PresetId = $id
            ORDER BY rowid;
            """;
            devicesCommand.Parameters.AddWithValue("$id", id);

            var devices = new List<PresetDeviceEntry>();
            using var devicesReader = devicesCommand.ExecuteReader();
            while (devicesReader.Read())
            {
                devices.Add(new PresetDeviceEntry(
                    devicesReader.GetString(0),
                    devicesReader.GetString(1),
                    (float)devicesReader.GetDouble(2)));
            }

            return new AudioPresetDetail(presetId, name, defaultDevice, devices);
        }

        public bool UpdatePreset(AudioPresetDetail preset)
        {
            ArgumentNullException.ThrowIfNull(preset);
            if (string.IsNullOrWhiteSpace(preset.Name))
                return false;

            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            using var transaction = connection.BeginTransaction();

            using (var updateCommand = connection.CreateCommand())
            {
                updateCommand.Transaction = transaction;
                updateCommand.CommandText = "UPDATE AudioPresets SET Name = $name, DefaultDevice = $defaultDevice WHERE Id = $id;";
                updateCommand.Parameters.AddWithValue("$name", preset.Name.Trim());
                updateCommand.Parameters.AddWithValue("$defaultDevice", preset.DefaultDeviceId ?? "");
                updateCommand.Parameters.AddWithValue("$id", preset.Id);
                if (updateCommand.ExecuteNonQuery() == 0)
                    return false;
            }

            using (var deleteCommand = connection.CreateCommand())
            {
                deleteCommand.Transaction = transaction;
                deleteCommand.CommandText = "DELETE FROM AudioPresetDevices WHERE PresetId = $presetId;";
                deleteCommand.Parameters.AddWithValue("$presetId", preset.Id);
                deleteCommand.ExecuteNonQuery();
            }

            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            using (var insertCommand = connection.CreateCommand())
            {
                insertCommand.Transaction = transaction;
                insertCommand.CommandText =
                """
                INSERT INTO AudioPresetDevices (PresetId, DeviceId, DeviceName, Volume)
                VALUES ($presetId, $deviceId, $deviceName, $volume);
                """;
                var presetIdParam = insertCommand.Parameters.Add("$presetId", SqliteType.Integer);
                var deviceIdParam = insertCommand.Parameters.Add("$deviceId", SqliteType.Text);
                var deviceNameParam = insertCommand.Parameters.Add("$deviceName", SqliteType.Text);
                var volumeParam = insertCommand.Parameters.Add("$volume", SqliteType.Real);
                presetIdParam.Value = preset.Id;

                foreach (var device in preset.Devices)
                {
                    if (!seenIds.Add(device.DeviceId))
                        continue;

                    deviceIdParam.Value = device.DeviceId;
                    deviceNameParam.Value = device.DeviceName;
                    volumeParam.Value = Math.Clamp(device.Volume, 0f, 100f);
                    insertCommand.ExecuteNonQuery();
                }
            }

            transaction.Commit();
            PresetsChanged?.Invoke();
            return true;
        }

        public void LoadPreset(int id)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            using var command = connection.CreateCommand();
            // Load the devices and their volumes.
            command.CommandText =
            """
            SELECT DeviceId, DeviceName, Volume FROM AudioPresetDevices WHERE PresetId = $id;
            """;
            command.Parameters.AddWithValue("$id", id);
            using var reader = command.ExecuteReader();
            command.Parameters.Clear();
            while (reader.Read())
            {
                string deviceId = reader.GetString(0);       // 현재 행의 ID
                float volume = (float)reader.GetDouble(2);   // 현재 행의 볼륨

                var device = _audioDeviceInfo.PresetDevices.FirstOrDefault(d => d.Id == deviceId);
                if (device is not null)
                {
                    device.Volume = volume;
                }
            }
            reader.Close();
            command.CommandText =
            """
            SELECT DefaultDevice FROM AudioPresets WHERE Id = $id;
            """;
            command.Parameters.AddWithValue("$id", id);
            object? reader2 = command.ExecuteScalar();
            command.Parameters.Clear();
            if (reader2 is string defaultDeviceId && defaultDeviceId.Length > 0)
            {
                if (!_audioDeviceInfo.TrySetDefaultOutputDevice(defaultDeviceId))
                {
                    return;
                }
            }
        }

        public void SavePreset(int id) { //가정: id는 이미 존재하는 프리셋 아이디
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            foreach (var device in _audioDeviceInfo.PresetDevices)
            {
                command.CommandText =
                """
                INSERT OR REPLACE INTO AudioPresetDevices (PresetId, DeviceId, DeviceName, Volume)
                VALUES ($presetId, $deviceId, $deviceName, $volume);
                """;
                if (device.Id == _audioDeviceInfo.DefaultDeviceId) {
                    command.CommandText += "UPDATE AudioPresets SET DefaultDevice = $deviceId WHERE Id = $presetId;";
                }
                command.Parameters.AddWithValue("$presetId", id);
                command.Parameters.AddWithValue("$deviceId", device.Id);
                command.Parameters.AddWithValue("$deviceName", device.Name);
                command.Parameters.AddWithValue("$volume", device.Volume);
                command.ExecuteNonQuery();
                command.Parameters.Clear();
            }
            PresetsChanged?.Invoke();
        }

        public void SaveNewPreset(string name)
        { 
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText =
            """
            INSERT INTO AudioPresets (Name, DefaultDevice)
            VALUES ($name, $defaultDevice)
            """;
            command.Parameters.AddWithValue("name",name);
            // The column is NOT NULL; "" means there was no default device when the preset was saved.
            command.Parameters.AddWithValue("defaultDevice", _audioDeviceInfo.DefaultDeviceId ?? "");
            command.ExecuteNonQuery();

            command.CommandText = "SELECT last_insert_rowid();";
            command.Parameters.Clear();

            int presetId = Convert.ToInt32(command.ExecuteScalar());
            foreach (var device in _audioDeviceInfo.PresetDevices)
            {
                command.CommandText =
                """
                INSERT OR REPLACE INTO AudioPresetDevices (PresetId, DeviceId, DeviceName, Volume)
                VALUES ($presetId, $deviceId, $deviceName, $volume);
                """;
                command.Parameters.AddWithValue("$presetId", presetId);
                command.Parameters.AddWithValue("$deviceId", device.Id);
                command.Parameters.AddWithValue("$deviceName", device.Name);
                command.Parameters.AddWithValue("$volume", device.Volume);
                command.ExecuteNonQuery();
                command.Parameters.Clear();
            }
            PresetsChanged?.Invoke();
        }
        public void DeletePreset(int id)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText =
            """
            DELETE FROM AudioPresetDevices WHERE PresetId = $id;
            DELETE FROM AudioPresets WHERE Id = $id;
            """;
            command.Parameters.AddWithValue("$id", id);
            command.ExecuteNonQuery();
            command.Parameters.Clear();
            PresetsChanged?.Invoke();
            //삭제 확인 기능 추후 추가
        }
        
    }
}
