using WindowWise.Localization;
using System;
using System.IO;
using System.Windows;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;
namespace WindowWise.Services
{
    public sealed class TrayIconService : IDisposable
    {
        private readonly Forms.NotifyIcon _notifyIcon;
        private readonly Forms.ContextMenuStrip _contextMenu;
        private readonly Drawing.Icon _icon;
        private bool _disposed;
        public TrayIconService(Action showWindow, Action exitApplication) {
            _contextMenu = new Forms.ContextMenuStrip();
            var openItem = new Forms.ToolStripMenuItem(UiText.Text("Open"));
            openItem.Click += (_, _) => showWindow();
            var exitItem = new Forms.ToolStripMenuItem(UiText.Text("Exit"));
            exitItem.Click += (_, _) => exitApplication();
            _contextMenu.Items.Add(openItem);
            _contextMenu.Items.Add(exitItem);
            AppText.Current.Track(this, static tray => tray.RefreshLanguage());
            _icon = LoadTrayIcon();
            _notifyIcon = new Forms.NotifyIcon()
            {
                Icon = _icon,
                Text = "WindowWise",
                ContextMenuStrip = _contextMenu,
                Visible = true
            };
            _notifyIcon.DoubleClick += (_, _) => showWindow();
        }
        private static Drawing.Icon LoadTrayIcon()
        {
            if (Application.Current is not null)
            {
                try
                {
                    var resource = Application.GetResourceStream(
                        new Uri("pack://application:,,,/WindowWise;component/Assets/WindowWiseIcon.ico", UriKind.Absolute));
                    if (resource is not null)
                    {
                        using Stream stream = resource.Stream;
                        return new Drawing.Icon(stream);
                    }
                }
                catch (Exception ex) when (ex is IOException or UriFormatException)
                {
                }
            }

            if (!string.IsNullOrEmpty(Environment.ProcessPath))
            {
                Drawing.Icon? extracted = Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath);
                if (extracted is not null)
                {
                    return extracted;
                }
            }

            throw new InvalidOperationException("Application icon can not be loaded");
        }
        private void RefreshLanguage()
        {
            if (_disposed) return;
            _contextMenu.Items[0].Text = UiText.Text("Open");
            _contextMenu.Items[1].Text = UiText.Text("Exit");
        }
        public void Dispose()
        {
            _disposed = true;
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _contextMenu.Dispose();
            _icon.Dispose();
        }
    }

}
