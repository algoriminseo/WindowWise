using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Text;
using WindowWise.Services;
namespace WindowWise.Models
{
    public sealed record PresetDeviceEntry(string DeviceId, string DeviceName, float Volume);

    public sealed record AudioPresetDetail(int Id, string Name, string DefaultDeviceId, IReadOnlyList<PresetDeviceEntry> Devices);

    public class PresetInfo
    {
        public int Id { get; set; }
        public string? Name { get; set; }

        public PresetInfo(int id, string? name)
        {
            Id = id;
            Name = name;
        }
    }
    public class AudioPresetInfo : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        public ObservableCollection<PresetInfo> Presets { get; } = new();
        private readonly AudioPreset _audioPreset;

        public AudioPresetInfo(AudioPreset audioPreset)
        {
            _audioPreset = audioPreset;
            audioPreset.PresetsChanged += Revoke;
            foreach (var preset in audioPreset.ListPresets())
                Presets.Add(preset);
        }

        public void Revoke()
        {
            Presets.Clear();
            foreach (var preset in _audioPreset.ListPresets())
                Presets.Add(preset);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Presets)));
        }
    }
}
