using Microsoft.Data.Sqlite;
using WindowWise.Services;

namespace WindowWise.AudioTests;

// Less common situations: missing ids, devices that come and go, unusual names and values.
public sealed class AudioPresetEdgeCaseTests : IDisposable
{
    private readonly TempDatabase _database = new();
    private readonly FakeDevices _devices = new(
        new FakeDevice("speaker", "Speakers", 40),
        new FakeDevice("headset", "Headset", 70))
    { DefaultDeviceId = "speaker" };

    [Fact]
    public void LoadPreset_UnknownId_ChangesNothing()
    {
        var presets = OpenPresets();

        presets.LoadPreset(12345);

        Assert.Equal(40, _devices["speaker"].Volume);
        Assert.Equal(70, _devices["headset"].Volume);
        Assert.Equal("speaker", _devices.DefaultDeviceId);
    }

    [Fact]
    public void DeletePreset_UnknownId_KeepsOtherPresets()
    {
        var presets = OpenPresets();
        presets.SaveNewPreset("Keep");

        presets.DeletePreset(12345);

        Assert.Equal("Keep", Assert.Single(presets.ListPresets()).Name);
    }

    [Fact]
    public void ListPresets_EmptyDatabase_ReturnsNothing()
    {
        Assert.Empty(OpenPresets().ListPresets());
    }

    [Fact]
    public void Presets_KeepTheirOwnVolumes()
    {
        var presets = OpenPresets();
        presets.SaveNewPreset("Quiet");
        _devices["speaker"].Volume = 90;
        presets.SaveNewPreset("Loud");
        var list = presets.ListPresets();

        presets.LoadPreset(list.Single(p => p.Name == "Quiet").Id);
        Assert.Equal(40, _devices["speaker"].Volume);

        presets.LoadPreset(list.Single(p => p.Name == "Loud").Id);
        Assert.Equal(90, _devices["speaker"].Volume);
    }

    [Fact]
    public void DeletePreset_LeavesOtherPresetDevices()
    {
        var presets = OpenPresets();
        presets.SaveNewPreset("Remove");
        _devices["speaker"].Volume = 15;
        presets.SaveNewPreset("Keep");
        var list = presets.ListPresets();
        presets.DeletePreset(list.Single(p => p.Name == "Remove").Id);
        _devices["speaker"].Volume = 100;

        presets.LoadPreset(list.Single(p => p.Name == "Keep").Id);

        Assert.Equal(15, _devices["speaker"].Volume);
    }

    [Fact]
    public void DeletePreset_RemovesItsDeviceRows()
    {
        var presets = OpenPresets();
        presets.SaveNewPreset("Remove");

        presets.DeletePreset(Assert.Single(presets.ListPresets()).Id);

        Assert.Equal(0, Count("SELECT COUNT(*) FROM AudioPresetDevices;"));
    }

    [Fact]
    public void SavePreset_AddsDeviceConnectedLater()
    {
        var presets = OpenPresets();
        presets.SaveNewPreset("Desk");
        int id = Assert.Single(presets.ListPresets()).Id;
        _devices.Add(new FakeDevice("monitor", "Monitor", 25));
        presets.SavePreset(id);
        _devices["monitor"].Volume = 80;

        presets.LoadPreset(id);

        Assert.Equal(25, _devices["monitor"].Volume);
    }

    [Fact]
    public void LoadPreset_RestoresDeviceThatWasReconnected()
    {
        var presets = OpenPresets();
        presets.SaveNewPreset("Headset");
        int id = Assert.Single(presets.ListPresets()).Id;
        _devices.Remove("headset");
        presets.SavePreset(id);
        _devices.Add(new FakeDevice("headset", "Headset", 0));

        presets.LoadPreset(id);

        // Saving while the headset was unplugged keeps its earlier volume in the preset.
        Assert.Equal(70, _devices["headset"].Volume);
    }

    [Fact]
    public void SaveNewPreset_WithNoDevices_StillSaves()
    {
        var empty = new FakeDevices();
        var presets = OpenPresets(empty);

        presets.SaveNewPreset("Nothing plugged in");

        Assert.Equal("Nothing plugged in", Assert.Single(presets.ListPresets()).Name);
    }

    [Theory]
    [InlineData("게임용")]
    [InlineData("Robert'); DROP TABLE AudioPresets;--")]
    [InlineData("  spaces  ")]
    [InlineData("😀 emoji")]
    public void SaveNewPreset_KeepsNameExactly(string name)
    {
        var presets = OpenPresets();

        presets.SaveNewPreset(name);

        Assert.Equal(name, Assert.Single(OpenPresets().ListPresets()).Name);
    }

    [Fact]
    public void SaveNewPreset_AllowsDuplicateNames()
    {
        var presets = OpenPresets();

        presets.SaveNewPreset("Same");
        presets.SaveNewPreset("Same");

        var list = presets.ListPresets();
        Assert.Equal(2, list.Count);
        Assert.NotEqual(list[0].Id, list[1].Id);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(100f)]
    [InlineData(33.3f)]
    public void LoadPreset_RestoresExactVolume(float volume)
    {
        _devices["speaker"].Volume = volume;
        var presets = OpenPresets();
        presets.SaveNewPreset("Exact");
        _devices["speaker"].Volume = 50;

        presets.LoadPreset(Assert.Single(presets.ListPresets()).Id);

        Assert.Equal(volume, _devices["speaker"].Volume);
    }

    [Fact]
    public void LoadPreset_DoesNotRaisePresetsChanged()
    {
        var presets = OpenPresets();
        presets.SaveNewPreset("A");
        int raised = 0;
        presets.PresetsChanged += () => raised++;

        presets.LoadPreset(Assert.Single(presets.ListPresets()).Id);

        Assert.Equal(0, raised);
    }

    [Fact]
    public void Constructor_KeepsExistingPresets()
    {
        OpenPresets().SaveNewPreset("Before restart");

        // Opening the same database again (as on the next app start) must not reset the tables.
        var reopened = OpenPresets();

        Assert.Equal("Before restart", Assert.Single(reopened.ListPresets()).Name);
    }

    [Fact]
    public void SharesDatabaseWithClipboardHistory()
    {
        var clipboard = new ClipboardHistoryRepository(_database.Path, pooling: false);
        var presets = OpenPresets();

        presets.SaveNewPreset("Shared file");

        Assert.Equal("Shared file", Assert.Single(presets.ListPresets()).Name);
        Assert.Empty(clipboard.LoadRecentItems());
    }

    private AudioPreset OpenPresets(FakeDevices? devices = null) =>
        new(devices ?? _devices, _database.Path, pooling: false);

    private long Count(string sql)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = _database.Path, Pooling = false }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return (long)command.ExecuteScalar()!;
    }

    public void Dispose() => _database.Dispose();
}
