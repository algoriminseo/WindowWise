using System.Collections.Generic;

namespace WindowWise.Services
{
    // A device as presets see it: only its id, name and volume.
    public interface IPresetDevice
    {
        string Id { get; }
        string Name { get; }
        float Volume { get; set; }
    }

    // What AudioPreset reads and changes. The app uses the real devices (AudioDeviceInfo); tests use fake ones.
    public interface IAudioPresetDevices
    {
        IEnumerable<IPresetDevice> PresetDevices { get; }
        string? DefaultDeviceId { get; }
        bool TrySetDefaultOutputDevice(string deviceId);
    }
}
