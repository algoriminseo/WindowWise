using System;
using System.ComponentModel;
using WindowWise.Models;
using WindowWise.Services;

namespace WindowWise.ViewModels
{
    public sealed class AudioManagerViewModel : INotifyPropertyChanged
    {
        private readonly IAudioPresetDevices _presetDevices;
        private AudioPresetEditorViewModel? _editingPreset;

        public event PropertyChangedEventHandler? PropertyChanged;

        public AudioDeviceInfo AudioInfo { get; }
        public AudioPreset AudioPreset { get; }
        public AudioPresetInfo PresetInfo { get; }

        public AudioPresetEditorViewModel? EditingPreset
        {
            get => _editingPreset;
            private set
            {
                if (ReferenceEquals(_editingPreset, value))
                    return;

                _editingPreset = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EditingPreset)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsEditingPreset)));
            }
        }

        public bool IsEditingPreset => EditingPreset is not null;

        public AudioManagerViewModel()
        {
            AudioInfo = new AudioDeviceInfo();
            _presetDevices = AudioInfo;
            AudioPreset = new AudioPreset(AudioInfo);
            PresetInfo = new AudioPresetInfo(AudioPreset);
        }

        public AudioManagerViewModel(IAudioPresetDevices presetDevices, AudioPreset audioPreset)
        {
            ArgumentNullException.ThrowIfNull(presetDevices);
            ArgumentNullException.ThrowIfNull(audioPreset);

            AudioInfo = null!;
            _presetDevices = presetDevices;
            AudioPreset = audioPreset;
            PresetInfo = new AudioPresetInfo(audioPreset);
        }

        public bool BeginEditPreset(int presetId)
        {
            var detail = AudioPreset.GetPreset(presetId);
            if (detail is null)
                return false;

            EditingPreset = new AudioPresetEditorViewModel(detail, _presetDevices.PresetDevices);
            return true;
        }

        public bool SaveEditingPreset()
        {
            if (EditingPreset is null || !EditingPreset.CanSave)
                return false;

            bool updated = AudioPreset.UpdatePreset(EditingPreset.BuildPresetDetail());
            if (updated)
                EditingPreset = null;

            return updated;
        }

        public void CancelEditingPreset()
        {
            EditingPreset = null;
        }
    }
}
