using System.Windows.Input;
using WindowWise.Models;
using WindowWise.Services;

namespace WindowWise.AudioTests;

public sealed class PresetHotKeyBinderTests
{
    private sealed record RegisteredHotKey(int Slot, ModifierKeys Modifiers, Key Key, Action Action);

    private sealed class FakeHotKeyService : IPresetHotKeyService
    {
        public Dictionary<int, RegisteredHotKey> Registered { get; } = new();
        public int UnregisterAllCalls { get; private set; }

        public bool RegisterPresetHotKey(int registrationId, ModifierKeys modifiers, Key key, Action action)
        {
            if (Registered.ContainsKey(registrationId))
                return false;

            Registered.Add(registrationId, new RegisteredHotKey(registrationId, modifiers, key, action));
            return true;
        }

        public void UnregisterAllPresetHotKeys()
        {
            UnregisterAllCalls++;
            Registered.Clear();
        }
    }

    [Fact]
    public void RefreshRegistersUpToNinePresetsWithControlAltNumberKeys()
    {
        var hotKeys = new FakeHotKeyService();
        var presets = Enumerable.Range(1, 11)
            .Select(i => new PresetInfo(100 + i, $"Preset {i}"))
            .ToList();
        var applied = new List<int>();

        PresetHotKeyBinder.Refresh(hotKeys, presets, id => applied.Add(id));

        Assert.Equal(1, hotKeys.UnregisterAllCalls);
        Assert.Equal(9, hotKeys.Registered.Count);

        for (int slot = 1; slot <= 9; slot++)
        {
            var entry = hotKeys.Registered[slot];
            Assert.Equal(ModifierKeys.Control | ModifierKeys.Alt, entry.Modifiers);
            Assert.Equal(Key.D1 + (slot - 1), entry.Key);
        }

        hotKeys.Registered[1].Action();
        hotKeys.Registered[9].Action();
        Assert.Equal([101, 109], applied);
    }

    [Fact]
    public void RefreshReplacesExistingRegistrationsWhenPresetsAreDeleted()
    {
        var hotKeys = new FakeHotKeyService();
        var applied = new List<int>();

        var initial = new[]
        {
            new PresetInfo(10, "First"),
            new PresetInfo(20, "Second")
        };

        PresetHotKeyBinder.Refresh(hotKeys, initial, id => applied.Add(id));
        Assert.Equal(2, hotKeys.Registered.Count);

        var afterDeleteFirst = new[]
        {
            new PresetInfo(20, "Second")
        };

        PresetHotKeyBinder.Refresh(hotKeys, afterDeleteFirst, id => applied.Add(id));

        Assert.Equal(2, hotKeys.UnregisterAllCalls);
        var slot1 = Assert.Single(hotKeys.Registered).Value;
        Assert.Equal(1, slot1.Slot);
        Assert.Equal(Key.D1, slot1.Key);
        Assert.False(hotKeys.Registered.ContainsKey(2));

        slot1.Action();
        Assert.Equal([20], applied);

        PresetHotKeyBinder.Refresh(hotKeys, [], id => applied.Add(id));

        Assert.Equal(3, hotKeys.UnregisterAllCalls);
        Assert.Empty(hotKeys.Registered);
    }
}
