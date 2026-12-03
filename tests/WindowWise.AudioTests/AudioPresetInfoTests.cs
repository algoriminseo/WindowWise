using System.ComponentModel;
using WindowWise.Models;
using WindowWise.Services;

namespace WindowWise.AudioTests;

// AudioPresetInfo is the preset list the UI binds to; it must follow every change to the presets.
public sealed class AudioPresetInfoTests : IDisposable
{
    private readonly TempDatabase _database = new();
    private readonly FakeDevices _devices = new(new FakeDevice("speaker", "Speakers", 40)) { DefaultDeviceId = "speaker" };

    [Fact]
    public void StartsWithSavedPresets()
    {
        var presets = OpenPresets();
        presets.SaveNewPreset("One");
        presets.SaveNewPreset("Two");

        var info = new AudioPresetInfo(OpenPresets());

        Assert.Equal(["One", "Two"], info.Presets.Select(p => p.Name));
    }

    [Fact]
    public void FollowsSaveAndDelete()
    {
        var presets = OpenPresets();
        var info = new AudioPresetInfo(presets);

        presets.SaveNewPreset("New");
        Assert.Equal("New", Assert.Single(info.Presets).Name);

        presets.DeletePreset(info.Presets[0].Id);
        Assert.Empty(info.Presets);
    }

    [Fact]
    public void RaisesPropertyChangedForPresets()
    {
        var presets = OpenPresets();
        var info = new AudioPresetInfo(presets);
        var changed = new List<string?>();
        ((INotifyPropertyChanged)info).PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        presets.SaveNewPreset("New");

        Assert.Contains(nameof(AudioPresetInfo.Presets), changed);
    }

    [Fact]
    public void KeepsSameCollectionInstance()
    {
        // The UI binds to this collection once, so it must be refilled, not replaced.
        var presets = OpenPresets();
        var info = new AudioPresetInfo(presets);
        var collection = info.Presets;

        presets.SaveNewPreset("New");

        Assert.Same(collection, info.Presets);
    }

    private AudioPreset OpenPresets() => new(_devices, _database.Path, pooling: false);

    public void Dispose() => _database.Dispose();
}
