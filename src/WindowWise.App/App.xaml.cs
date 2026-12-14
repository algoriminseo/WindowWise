using System;
using System.Security.Cryptography.X509Certificates;
using System.Windows;
using WindowWise.Models;
using WindowWise.Services;
using WindowWise.ViewModels;
using WindowWise.Views;
namespace WindowWise;

public partial class App : Application
{
    public AudioManagerViewModel? AudioViewModel { get; set; }

    public ClipboardHistoryService ClipboardHistoryService { get; private set; } = null!;
    public ClipboardMonitorService ClipboardMonitorService { get; private set; } = null!;



    private MainWindow _mainWindow = null!;
    private TrayIconService? _trayIconService;
    private GlobalHotKeyService? _hotKeyService;
    private NotificationOverlayService? _notificationService;
    private bool _exiting;
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Localization.AppText.Current.UsePreferences(System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WindowWise", "language.json"));

        AudioViewModel = new AudioManagerViewModel();

        _notificationService = new NotificationOverlayService(AudioViewModel.AudioInfo);
        var clipboardHistoryRepository = new ClipboardHistoryRepository();
        var clipboardSourceContextService = new ClipboardSourceContextService();
        ClipboardHistoryService = new ClipboardHistoryService(clipboardHistoryRepository);
        ClipboardMonitorService = new ClipboardMonitorService(
            ClipboardHistoryService,
            clipboardSourceContextService);

        _mainWindow = new MainWindow(AudioViewModel, ClipboardHistoryService, ClipboardMonitorService);
        _trayIconService = new TrayIconService(ShowMainWindow, ExitApplication);
        _mainWindow.Show();
        _hotKeyService = new GlobalHotKeyService();
        HotKeyRefresh();
        AudioViewModel.AudioPreset.PresetsChanged += HotKeyRefresh;
    }

    private void ShowMainWindow()
    {
        _mainWindow.Show();
        if (_mainWindow.WindowState == WindowState.Minimized)
        {
            _mainWindow.WindowState = WindowState.Normal;
        }
        _mainWindow.Activate();
    }

    private async void ExitApplication()
    {
        if (_exiting) return;
        _exiting = true;
        try
        {
            await _mainWindow.StopFileSharingAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"File sharing shutdown: {ex}");
        }
        finally
        {
            _mainWindow.RequestExit();
            Shutdown();
        }
    }
    private void HotKeyRefresh()
    {
        if (AudioViewModel is null || _hotKeyService is null)
            return;

        PresetHotKeyBinder.Refresh(
            _hotKeyService,
            AudioViewModel.PresetInfo.Presets,
            AudioViewModel.AudioPreset.LoadPreset);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (AudioViewModel is not null)
        {
            AudioViewModel.AudioPreset.PresetsChanged -= HotKeyRefresh;
        }

        _notificationService?.Dispose();
        _hotKeyService?.Dispose();
        ClipboardMonitorService?.Dispose();
        _trayIconService?.Dispose();
        ((IDisposable?)AudioViewModel?.AudioInfo)?.Dispose();
        base.OnExit(e);
    }

}
