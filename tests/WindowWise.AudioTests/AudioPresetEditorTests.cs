using System.ComponentModel;
using WindowWise.Models;
using WindowWise.Services;
using WindowWise.ViewModels;

namespace WindowWise.AudioTests;

public sealed class AudioPresetEditorTests : IDisposable
{
    private readonly TempDatabase _database = new();
    private readonly FakeDevices _devices = new(
        new FakeDevice("speaker", "Speakers", 40),
        new FakeDevice("headset", "Headset", 70))
    { DefaultDeviceId = "speaker" };

    [Fact]
    public void GetPresetReturnsSavedDetailAndNullForUnknownId()
    {
        var presets = OpenPresets();
        presets.SaveNewPreset("Gaming");
        int id = Assert.Single(presets.ListPresets()).Id;

        var detail = presets.GetPreset(id);

        Assert.NotNull(detail);
        Assert.Equal(id, detail.Id);
        Assert.Equal("Gaming", detail.Name);
        Assert.Equal("speaker", detail.DefaultDeviceId);
        Assert.Equal(2, detail.Devices.Count);
        Assert.Contains(detail.Devices, d => d.DeviceId == "speaker" && d.DeviceName == "Speakers" && d.Volume == 40);
        Assert.Contains(detail.Devices, d => d.DeviceId == "headset" && d.DeviceName == "Headset" && d.Volume == 70);
        Assert.Null(presets.GetPreset(99999));
    }

    [Fact]
    public void UpdatePresetPersistsChangesAndRaisesPresetsChanged()
    {
        var presets = OpenPresets();
        presets.SaveNewPreset("Initial");
        int id = Assert.Single(presets.ListPresets()).Id;

        int raised = 0;
        presets.PresetsChanged += () => raised++;

        var updated = new AudioPresetDetail(
            id,
            "  Updated Mix  ",
            "bt-earbuds",
            [
                new PresetDeviceEntry("bt-earbuds", "BT Earbuds", 55),
                new PresetDeviceEntry("monitor", "Monitor", 25)
            ]);

        bool result = presets.UpdatePreset(updated);

        Assert.True(result);
        Assert.Equal(1, raised);

        var reloaded = OpenPresets().GetPreset(id);
        Assert.NotNull(reloaded);
        Assert.Equal("Updated Mix", reloaded.Name);
        Assert.Equal("bt-earbuds", reloaded.DefaultDeviceId);
        Assert.Equal(2, reloaded.Devices.Count);
        Assert.Contains(reloaded.Devices, d => d.DeviceId == "bt-earbuds" && d.DeviceName == "BT Earbuds" && d.Volume == 55);
        Assert.Contains(reloaded.Devices, d => d.DeviceId == "monitor" && d.DeviceName == "Monitor" && d.Volume == 25);
        Assert.DoesNotContain(reloaded.Devices, d => d.DeviceId == "speaker");
    }

    [Fact]
    public void UpdatePresetRejectsUnknownIdAndBlankNameWithoutRaisingEvent()
    {
        var presets = OpenPresets();
        presets.SaveNewPreset("Valid");
        int id = Assert.Single(presets.ListPresets()).Id;

        int raised = 0;
        presets.PresetsChanged += () => raised++;

        Assert.False(presets.UpdatePreset(new AudioPresetDetail(99999, "Missing", "speaker", [])));
        Assert.False(presets.UpdatePreset(new AudioPresetDetail(id, "   ", "speaker", [])));
        Assert.Equal(0, raised);
        Assert.Equal("Valid", presets.GetPreset(id)?.Name);
    }

    [Fact]
    public void EditorSeparatesDefaultPresetAndUnassignedConnectedDevices()
    {
        var detail = new AudioPresetDetail(
            1,
            "Work",
            "speaker",
            [
                new PresetDeviceEntry("speaker", "Saved Speaker", 35),
                new PresetDeviceEntry("earbuds", "Saved Earbuds", 60)
            ]);

        _devices.Add(new FakeDevice("dock", "USB Dock", 85));

        var editor = new AudioPresetEditorViewModel(detail, _devices.PresetDevices);

        Assert.NotNull(editor.DefaultDevice);
        Assert.True(editor.HasDefaultDevice);
        Assert.Equal("speaker", editor.DefaultDevice.DeviceId);
        Assert.Equal("Speakers", editor.DefaultDevice.Name);
        Assert.True(editor.DefaultDevice.IsConnected);
        Assert.False(editor.DefaultDevice.IsDisconnected);
        Assert.Equal(35, editor.DefaultDevice.Volume);

        var otherPresetDevice = Assert.Single(editor.PresetDevices);
        Assert.True(editor.HasOtherPresetDevices);
        Assert.Equal("earbuds", otherPresetDevice.DeviceId);
        Assert.Equal("Saved Earbuds", otherPresetDevice.Name);
        Assert.False(otherPresetDevice.IsConnected);
        Assert.True(otherPresetDevice.IsDisconnected);
        Assert.Equal(60, otherPresetDevice.Volume);

        otherPresetDevice.Volume = 75;
        editor.DefaultDevice.Volume = 15;
        Assert.Equal(75, otherPresetDevice.Volume);
        Assert.Equal(40, _devices["speaker"].Volume);

        Assert.True(editor.HasUnassignedConnectedDevices);
        Assert.Equal(["headset", "dock"], editor.UnassignedConnectedDevices.Select(d => d.DeviceId));
    }

    [Fact]
    public void EditorHandlesDefaultSwitchAddRemoveAndCanSave()
    {
        var detail = new AudioPresetDetail(
            1,
            "Desk",
            "speaker",
            [
                new PresetDeviceEntry("speaker", "Speakers", 40),
                new PresetDeviceEntry("earbuds", "Earbuds", 65)
            ]);

        var editor = new AudioPresetEditorViewModel(detail, _devices.PresetDevices);

        var headset = Assert.Single(editor.UnassignedConnectedDevices);
        editor.AddDeviceToPreset(headset);
        Assert.False(editor.HasUnassignedConnectedDevices);
        Assert.Contains(headset, editor.PresetDevices);

        var oldDefault = editor.DefaultDevice!;
        editor.SetAsDefault(headset);
        Assert.Same(headset, editor.DefaultDevice);
        Assert.Contains(oldDefault, editor.PresetDevices);
        Assert.DoesNotContain(headset, editor.PresetDevices);

        var earbuds = editor.PresetDevices.Single(d => d.DeviceId == "earbuds");
        editor.RemoveDeviceFromPreset(earbuds);
        Assert.DoesNotContain(earbuds, editor.PresetDevices);
        Assert.DoesNotContain(earbuds, editor.UnassignedConnectedDevices);

        editor.RemoveDeviceFromPreset(headset);
        Assert.Null(editor.DefaultDevice);
        Assert.False(editor.HasDefaultDevice);
        Assert.Contains(headset, editor.UnassignedConnectedDevices);

        editor.PresetName = "   ";
        Assert.False(editor.CanSave);
        editor.PresetName = "Desk v2";
        Assert.True(editor.CanSave);
    }

    [Fact]
    public void ViewModelOverlayLifecycleSupportsCancelAndSave()
    {
        var presets = OpenPresets();
        presets.SaveNewPreset("Original");
        int id = Assert.Single(presets.ListPresets()).Id;

        var viewModel = new AudioManagerViewModel(_devices, presets);
        var changed = new List<string?>();
        ((INotifyPropertyChanged)viewModel).PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        Assert.False(viewModel.BeginEditPreset(99999));
        Assert.False(viewModel.IsEditingPreset);
        Assert.Null(viewModel.EditingPreset);

        Assert.True(viewModel.BeginEditPreset(id));
        Assert.True(viewModel.IsEditingPreset);
        Assert.NotNull(viewModel.EditingPreset);
        Assert.Contains(nameof(AudioManagerViewModel.EditingPreset), changed);
        Assert.Contains(nameof(AudioManagerViewModel.IsEditingPreset), changed);

        viewModel.EditingPreset.PresetName = "Discarded";
        viewModel.EditingPreset.DefaultDevice!.Volume = 10;
        viewModel.CancelEditingPreset();

        Assert.False(viewModel.IsEditingPreset);
        Assert.Null(viewModel.EditingPreset);
        Assert.Equal("Original", presets.GetPreset(id)?.Name);
        Assert.Equal(40, _devices["speaker"].Volume);

        _devices.Remove("headset");
        _devices.Add(new FakeDevice("dock", "USB Dock", 55));

        Assert.True(viewModel.BeginEditPreset(id));
        var editor = viewModel.EditingPreset!;
        var savedHeadset = editor.PresetDevices.Single(d => d.DeviceId == "headset");
        Assert.True(savedHeadset.IsDisconnected);
        savedHeadset.Volume = 88;

        var dock = Assert.Single(editor.UnassignedConnectedDevices);
        dock.Volume = 30;
        editor.SetAsDefault(dock);
        editor.PresetName = "Docked";

        Assert.True(viewModel.SaveEditingPreset());
        Assert.False(viewModel.IsEditingPreset);
        Assert.Null(viewModel.EditingPreset);
        Assert.Equal("Docked", Assert.Single(viewModel.PresetInfo.Presets).Name);

        _devices["speaker"].Volume = 99;
        _devices["dock"].Volume = 99;
        _devices.DefaultDeviceId = "speaker";

        presets.LoadPreset(id);
        Assert.Equal("dock", _devices.DefaultDeviceId);
        Assert.Equal(30, _devices["dock"].Volume);
        Assert.Equal(40, _devices["speaker"].Volume);

        var savedDetail = presets.GetPreset(id);
        Assert.NotNull(savedDetail);
        Assert.Contains(savedDetail.Devices, d => d.DeviceId == "headset" && d.Volume == 88);
    }

    private AudioPreset OpenPresets() => new(_devices, _database.Path, pooling: false);

    public void Dispose() => _database.Dispose();
}
