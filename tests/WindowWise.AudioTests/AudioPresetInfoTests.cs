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

    [Fact]
    public void AssignsHotKeyLabelsUpToNinePresetsAndShiftsOnDelete()
    {
        var presets = OpenPresets();
        for (int i = 1; i <= 10; i++)
            presets.SaveNewPreset($"Preset {i}");

        var info = new AudioPresetInfo(presets);

        Assert.Equal(10, info.Presets.Count);
        for (int i = 0; i < 9; i++)
        {
            Assert.True(info.Presets[i].HasHotKey);
            Assert.Equal(i + 1, info.Presets[i].HotKeySlot);
            Assert.Equal($"Ctrl+Alt+{i + 1}", info.Presets[i].HotKeyLabel);
        }

        Assert.False(info.Presets[9].HasHotKey);
        Assert.Null(info.Presets[9].HotKeySlot);
        Assert.Null(info.Presets[9].HotKeyLabel);

        presets.DeletePreset(info.Presets[0].Id);

        Assert.Equal(9, info.Presets.Count);
        Assert.Equal("Preset 2", info.Presets[0].Name);
        Assert.Equal("Ctrl+Alt+1", info.Presets[0].HotKeyLabel);
        Assert.Equal("Preset 10", info.Presets[8].Name);
        Assert.True(info.Presets[8].HasHotKey);
        Assert.Equal("Ctrl+Alt+9", info.Presets[8].HotKeyLabel);
    }

    private AudioPreset OpenPresets() => new(_devices, _database.Path, pooling: false);

    public void Dispose() => _database.Dispose();
}
