using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using WindowWise.Services;

namespace WindowWise.Models
{
    public sealed record PresetDeviceEntry(string DeviceId, string DeviceName, float Volume);

    public sealed record AudioPresetDetail(int Id, string Name, string DefaultDeviceId, IReadOnlyList<PresetDeviceEntry> Devices);

    public class PresetInfo
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public int? HotKeySlot { get; set; }
        public string? HotKeyLabel =>
            HotKeySlot is >= 1 and <= PresetHotKeyBinder.MaxPresetHotKeys
                ? $"Ctrl+Alt+{HotKeySlot}"
                : null;
        public bool HasHotKey => HotKeyLabel is not null;

        public PresetInfo(int id, string? name, int? hotKeySlot = null)
        {
            Id = id;
            Name = name;
            HotKeySlot = hotKeySlot;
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
            ReloadPresets();
        }

        public void Revoke()
        {
            ReloadPresets();
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Presets)));
        }

        private void ReloadPresets()
        {
            Presets.Clear();
            int slot = 1;
            foreach (var preset in _audioPreset.ListPresets())
            {
                preset.HotKeySlot = slot <= PresetHotKeyBinder.MaxPresetHotKeys ? slot : null;
                Presets.Add(preset);
                slot++;
            }
        }
    }
}
