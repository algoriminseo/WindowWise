using WindowWise.Services;

namespace WindowWise.AudioTests;

// Stand-ins for real audio devices, so tests run on machines without a sound card.
internal sealed class FakeDevice(string id, string name, float volume) : IPresetDevice
{
    public string Id { get; } = id;
    public string Name { get; } = name;
    public float Volume { get; set; } = volume;
}

internal sealed class FakeDevices(params FakeDevice[] devices) : IAudioPresetDevices
{
    private readonly List<FakeDevice> _devices = [.. devices];

    public IEnumerable<IPresetDevice> PresetDevices => _devices;
    public string? DefaultDeviceId { get; set; }
    public FakeDevice this[string id] => _devices.Single(d => d.Id == id);

    public void Add(FakeDevice device) => _devices.Add(device);
    public void Remove(string id) => _devices.RemoveAll(d => d.Id == id);

    public bool TrySetDefaultOutputDevice(string deviceId)
    {
        if (!_devices.Any(d => d.Id == deviceId)) return false;
        DefaultDeviceId = deviceId;
        return true;
    }
}

// A database file in a fresh temporary folder, deleted when the test ends.
internal sealed class TempDatabase : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("WindowWise.AudioTests-");
    public string Path => System.IO.Path.Combine(_directory.FullName, "windowwise.db");
    public void Dispose() => _directory.Delete(recursive: true);
}
