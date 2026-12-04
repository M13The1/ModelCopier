using System;
using System.Drawing;
using System.IO;
using System.Windows;
using WinForms = System.Windows.Forms;

namespace ModelCopier.Services
{
    /// <summary>
    /// Manages the Windows system tray icon, quick action menu, and background notifications.
    /// </summary>
    public sealed class TrayIconService : IDisposable
    {
        private readonly WinForms.NotifyIcon _notifyIcon;
        private readonly Icon? _loadedIcon;
        private bool _disposed;

        public event Action? ShowRequested;
        public event Action? SyncIncrementalRequested;
        public event Action? ExitRequested;

        public TrayIconService()
        {
            _loadedIcon = LoadAppIcon();

            var menu = new WinForms.ContextMenuStrip();
            var showItem = new WinForms.ToolStripMenuItem("Open BuildSmith");
            showItem.Font = new Font(showItem.Font, System.Drawing.FontStyle.Bold);
            showItem.Click += (_, _) => ShowRequested?.Invoke();

            var syncItem = new WinForms.ToolStripMenuItem("Run Incremental Sync Now");
            syncItem.Click += (_, _) => SyncIncrementalRequested?.Invoke();

            var exitItem = new WinForms.ToolStripMenuItem("Exit BuildSmith");
            exitItem.Click += (_, _) => ExitRequested?.Invoke();

            menu.Items.Add(showItem);
            menu.Items.Add(syncItem);
            menu.Items.Add(new WinForms.ToolStripSeparator());
            menu.Items.Add(exitItem);

            _notifyIcon = new WinForms.NotifyIcon
            {
                Text = "BuildSmith Precision Suite — Model Copier",
                Icon = _loadedIcon ?? SystemIcons.Application,
                ContextMenuStrip = menu,
                Visible = true
            };

            _notifyIcon.DoubleClick += (_, _) => ShowRequested?.Invoke();
        }

        public void UpdateTooltip(string statusText)
        {
            if (_disposed) return;
            string safe = string.IsNullOrWhiteSpace(statusText)
                ? "BuildSmith Precision Suite"
                : $"BuildSmith — {statusText}";
            _notifyIcon.Text = safe.Length > 63 ? safe[..63] : safe;
        }

        public void ShowBalloon(string title, string message, bool isError = false)
        {
            if (_disposed || !_notifyIcon.Visible) return;
            try
            {
                _notifyIcon.ShowBalloonTip(
                    3000,
                    title,
                    string.IsNullOrWhiteSpace(message) ? "Ready" : message,
                    isError ? WinForms.ToolTipIcon.Warning : WinForms.ToolTipIcon.Info);
            }
            catch { }
        }

        private static Icon? LoadAppIcon()
        {
            try
            {
                var uri = new Uri("pack://application:,,,/Resources/app.ico", UriKind.Absolute);
                var streamInfo = Application.GetResourceStream(uri);
                if (streamInfo != null)
                {
                    using Stream s = streamInfo.Stream;
                    return new Icon(s);
                }
            }
            catch { }
            return null;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _loadedIcon?.Dispose();
        }
    }
}
