using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using WindowWise.Models;
using WindowWise.Services;

namespace WindowWise.ViewModels;

public sealed class EditablePresetDevice : INotifyPropertyChanged
{
    private float _volume;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string DeviceId { get; }
    public string Name { get; }
    public bool IsConnected { get; }
    public bool IsDisconnected => !IsConnected;

    public float Volume
    {
        get => _volume;
        set
        {
            float clamped = Math.Clamp(value, 0f, 100f);
            if (Math.Abs(_volume - clamped) < 0.0001f)
                return;

            _volume = clamped;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Volume)));
        }
    }

    public EditablePresetDevice(string deviceId, string name, float volume, bool isConnected)
    {
        ArgumentNullException.ThrowIfNull(deviceId);
        ArgumentNullException.ThrowIfNull(name);

        DeviceId = deviceId;
        Name = name;
        IsConnected = isConnected;
        _volume = Math.Clamp(volume, 0f, 100f);
    }
}

public sealed class AudioPresetEditorViewModel : INotifyPropertyChanged
{
    private string _presetName;

    public event PropertyChangedEventHandler? PropertyChanged;

    public int PresetId { get; }

    public string PresetName
    {
        get => _presetName;
        set
        {
            string updated = value ?? string.Empty;
            if (string.Equals(_presetName, updated, StringComparison.Ordinal))
                return;

            _presetName = updated;
            OnPropertyChanged(nameof(PresetName));
            OnPropertyChanged(nameof(CanSave));
        }
    }

    public bool CanSave => !string.IsNullOrWhiteSpace(PresetName);

    public EditablePresetDevice? DefaultDevice { get; private set; }
    public bool HasDefaultDevice => DefaultDevice is not null;

    public ObservableCollection<EditablePresetDevice> PresetDevices { get; } = new();
    public bool HasOtherPresetDevices => PresetDevices.Count > 0;

    public ObservableCollection<EditablePresetDevice> UnassignedConnectedDevices { get; } = new();
    public bool HasUnassignedConnectedDevices => UnassignedConnectedDevices.Count > 0;

    public AudioPresetEditorViewModel(AudioPresetDetail detail, IEnumerable<IPresetDevice> connectedDevices)
    {
        ArgumentNullException.ThrowIfNull(detail);
        ArgumentNullException.ThrowIfNull(connectedDevices);

        PresetId = detail.Id;
        _presetName = detail.Name;

        var connectedById = new Dictionary<string, IPresetDevice>(StringComparer.Ordinal);
        foreach (var device in connectedDevices)
        {
            connectedById.TryAdd(device.Id, device);
        }

        var includedIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var saved in detail.Devices)
        {
            if (!includedIds.Add(saved.DeviceId))
                continue;

            bool isConnected = connectedById.TryGetValue(saved.DeviceId, out var liveDevice);
            string displayName = isConnected && !string.IsNullOrWhiteSpace(liveDevice!.Name)
                ? liveDevice.Name
                : saved.DeviceName;

            var item = new EditablePresetDevice(saved.DeviceId, displayName, saved.Volume, isConnected);
            if (DefaultDevice is null && string.Equals(saved.DeviceId, detail.DefaultDeviceId, StringComparison.Ordinal))
                DefaultDevice = item;
            else
                PresetDevices.Add(item);
        }

        foreach (var connected in connectedDevices)
        {
            if (!includedIds.Add(connected.Id))
                continue;

            UnassignedConnectedDevices.Add(
                new EditablePresetDevice(connected.Id, connected.Name, connected.Volume, isConnected: true));
        }
    }

    public void SetAsDefault(EditablePresetDevice device)
    {
        if (device is null || ReferenceEquals(device, DefaultDevice))
            return;

        if (!PresetDevices.Remove(device) && !UnassignedConnectedDevices.Remove(device))
            return;

        if (DefaultDevice is not null)
            PresetDevices.Insert(0, DefaultDevice);

        DefaultDevice = device;
        NotifyDeviceGroupsChanged();
    }

    public void AddDeviceToPreset(EditablePresetDevice device)
    {
        if (device is null || !UnassignedConnectedDevices.Remove(device))
            return;

        PresetDevices.Add(device);
        OnPropertyChanged(nameof(HasOtherPresetDevices));
        OnPropertyChanged(nameof(HasUnassignedConnectedDevices));
    }

    public void RemoveDeviceFromPreset(EditablePresetDevice device)
    {
        if (device is null)
            return;

        if (ReferenceEquals(device, DefaultDevice))
            DefaultDevice = null;
        else if (!PresetDevices.Remove(device))
            return;

        if (device.IsConnected)
            UnassignedConnectedDevices.Add(device);

        NotifyDeviceGroupsChanged();
    }

    public AudioPresetDetail BuildPresetDetail()
    {
        var entries = new List<PresetDeviceEntry>(PresetDevices.Count + (DefaultDevice is not null ? 1 : 0));
        if (DefaultDevice is not null)
            entries.Add(new PresetDeviceEntry(DefaultDevice.DeviceId, DefaultDevice.Name, DefaultDevice.Volume));

        foreach (var device in PresetDevices)
            entries.Add(new PresetDeviceEntry(device.DeviceId, device.Name, device.Volume));

        return new AudioPresetDetail(PresetId, PresetName.Trim(), DefaultDevice?.DeviceId ?? string.Empty, entries);
    }

    private void NotifyDeviceGroupsChanged()
    {
        OnPropertyChanged(nameof(DefaultDevice));
        OnPropertyChanged(nameof(HasDefaultDevice));
        OnPropertyChanged(nameof(HasOtherPresetDevices));
        OnPropertyChanged(nameof(HasUnassignedConnectedDevices));
    }

    private void OnPropertyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
