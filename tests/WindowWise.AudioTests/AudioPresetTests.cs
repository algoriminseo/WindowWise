using WindowWise.Services;

namespace WindowWise.AudioTests;

// AudioPreset against fake devices and a database in a temporary folder, so no sound card is needed.
public sealed class AudioPresetTests : IDisposable
{
    private readonly TempDatabase _database = new();
    private readonly FakeDevices _devices = new(
        new FakeDevice("speaker", "Speakers", 40),
        new FakeDevice("headset", "Headset", 70))
    { DefaultDeviceId = "speaker" };

    [Fact]
    public void SaveNewPreset_AppearsInList()
    {
        var presets = OpenPresets();

        presets.SaveNewPreset("Music");

        Assert.Equal("Music", Assert.Single(presets.ListPresets()).Name);
        Assert.Equal("Music", Assert.Single(OpenPresets().ListPresets()).Name);
    }

    [Fact]
    public void LoadPreset_RestoresSavedVolumes()
    {
        var presets = OpenPresets();
        presets.SaveNewPreset("Music");
        _devices["speaker"].Volume = 5;
        _devices["headset"].Volume = 95;

        presets.LoadPreset(Assert.Single(presets.ListPresets()).Id);

        Assert.Equal(40, _devices["speaker"].Volume);
        Assert.Equal(70, _devices["headset"].Volume);
    }

    [Fact]
    public void LoadPreset_SetsSavedDefaultDevice()
    {
        var presets = OpenPresets();
        presets.SaveNewPreset("Speakers first");
        _devices.DefaultDeviceId = "headset";

        presets.LoadPreset(Assert.Single(presets.ListPresets()).Id);

        Assert.Equal("speaker", _devices.DefaultDeviceId);
    }

    [Fact]
    public void SavePreset_OverwritesVolumesAndDefaultDevice()
    {
        var presets = OpenPresets();
        presets.SaveNewPreset("Work");
        int id = Assert.Single(presets.ListPresets()).Id;
        _devices["speaker"].Volume = 10;
        _devices.DefaultDeviceId = "headset";
        presets.SavePreset(id);
        _devices["speaker"].Volume = 99;
        _devices.DefaultDeviceId = "speaker";

        presets.LoadPreset(id);

        Assert.Equal(10, _devices["speaker"].Volume);
        Assert.Equal("headset", _devices.DefaultDeviceId);
    }

    [Fact]
    public void LoadPreset_SkipsDevicesThatAreGone()
    {
        var presets = OpenPresets();
        presets.SaveNewPreset("Old setup");
        var onlyHeadset = new FakeDevices(new FakeDevice("headset", "Headset", 0)) { DefaultDeviceId = "headset" };

        OpenPresets(onlyHeadset).LoadPreset(Assert.Single(presets.ListPresets()).Id);

        Assert.Equal(70, onlyHeadset["headset"].Volume);
        // The saved default (speaker) is not connected, so the default stays as it was.
        Assert.Equal("headset", onlyHeadset.DefaultDeviceId);
    }

    [Fact]
    public void DeletePreset_RemovesItFromList()
    {
        var presets = OpenPresets();
        presets.SaveNewPreset("Keep");
        presets.SaveNewPreset("Remove");
        int removeId = presets.ListPresets().Single(p => p.Name == "Remove").Id;

        presets.DeletePreset(removeId);

        Assert.Equal("Keep", Assert.Single(OpenPresets().ListPresets()).Name);
    }

    [Fact]
    public void Changes_RaisePresetsChanged()
    {
        var presets = OpenPresets();
        int raised = 0;
        presets.PresetsChanged += () => raised++;

        presets.SaveNewPreset("A");
        int id = Assert.Single(presets.ListPresets()).Id;
        presets.SavePreset(id);
        presets.DeletePreset(id);

        Assert.Equal(3, raised);
    }

    [Fact]
    public void SaveNewPreset_WorksWithoutDefaultDevice()
    {
        _devices.DefaultDeviceId = null;
        var presets = OpenPresets();

        presets.SaveNewPreset("No default");
        _devices.DefaultDeviceId = "headset";
        presets.LoadPreset(Assert.Single(presets.ListPresets()).Id);

        // Loading still restores volumes and leaves the current default alone.
        Assert.Equal(40, _devices["speaker"].Volume);
        Assert.Equal("headset", _devices.DefaultDeviceId);
    }

    private AudioPreset OpenPresets(FakeDevices? devices = null) =>
        new(devices ?? _devices, _database.Path, pooling: false);

    public void Dispose() => _database.Dispose();
}
