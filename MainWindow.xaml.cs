using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ModelCopier.ViewModels;
using ModelCopier.Views;
using ModelCopier.Services;

namespace ModelCopier
{
    public partial class MainWindow : Window
    {
        private bool _hadTextWhileEditing = false;
        private bool _suppressWarning = false;
        private bool _isExplicitExit = false;
        private TrayIconService? _trayService;

        public MainWindow()
        {
            InitializeComponent();
            Rect workArea = SystemParameters.WorkArea;
            Width = Math.Min(1380, Math.Max(MinWidth, workArea.Width * 0.92));
            Height = Math.Min(840, Math.Max(MinHeight, workArea.Height * 0.92));
            WindowState = WindowState.Maximized;
            Loaded += OnMainWindowLoaded;
            Closed += OnMainWindowClosed;
        }

        private void OnMainWindowLoaded(object sender, RoutedEventArgs e)
        {
            if (_trayService != null) return;

            _trayService = new TrayIconService();
            _trayService.ShowRequested += RestoreFromTray;
            _trayService.SyncIncrementalRequested += () =>
            {
                if (DataContext is MainViewModel vm && !vm.IsBusy && !vm.IsIncrementalBusy)
                    _ = vm.ExecuteIncrementalBackupForSelectedModelsAsync(isAutomated: false);
            };
            _trayService.ExitRequested += () =>
            {
                _isExplicitExit = true;
                Close();
            };

            if (DataContext is MainViewModel modelVm)
            {
                modelVm.BackgroundNotificationRequested += OnBackgroundNotificationRequested;
                modelVm.PropertyChanged += OnViewModelPropertyChanged;
            }

            ApplyFixedDataGridColumnWidths();
        }

        private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MainViewModel.SelectedTheme))
                Dispatcher.BeginInvoke(ApplyFixedDataGridColumnWidths, DispatcherPriority.Loaded);
        }

        private void ApplyFixedDataGridColumnWidths()
        {
            if (ModelsDataGrid == null) return;

            var fontFamily = TryFindResource("AppFontFamily") as FontFamily ?? ModelsDataGrid.FontFamily;
            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;

            double MeasureWidth(string sampleText, FontWeight weight, double fontSize)
            {
                var ft = new FormattedText(
                    sampleText,
                    CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight,
                    new Typeface(fontFamily, FontStyles.Normal, weight, FontStretches.Normal),
                    fontSize,
                    Brushes.Black,
                    dpi);
                return Math.Ceiling(ft.WidthIncludingTrailingWhitespace);
            }

            // Header-fit checkbox columns (CompactCenteredHeaderStyle: Padding 4+4 = 8, Border 1 + safety 1 = 2)
            const double headerHorizontalChrome = 10;
            ColBatch.Width = new DataGridLength(MeasureWidth("Batch", FontWeights.Bold, 10) + headerHorizontalChrome);
            ColAuto.Width  = new DataGridLength(MeasureWidth("Auto", FontWeights.Bold, 10) + headerHorizontalChrome);
            ColIncr.Width  = new DataGridLength(MeasureWidth("Incr", FontWeights.Bold, 10) + headerHorizontalChrome);

            // Content-fit columns (Cell Padding 6+6 = 12, Border/margin = 2)
            const double cellHorizontalChrome = 14;
            ColTekla.Width = new DataGridLength(MeasureWidth("2024.0", FontWeights.Bold, 12) + cellHorizontalChrome);

            double timestampWidth = MeasureWidth("2026-12-05 00:44", FontWeights.Normal, 10.5) + cellHorizontalChrome;
            ColLastReserve.Width     = new DataGridLength(timestampWidth);
            ColLastChecker.Width     = new DataGridLength(timestampWidth);
            ColLastIncremental.Width = new DataGridLength(timestampWidth);
        }

        private void OnBackgroundNotificationRequested(string title, string message, bool isError)
        {
            _trayService?.ShowBalloon(title, message, isError);
        }

        private void RestoreFromTray()
        {
            Show();
            if (WindowState == WindowState.Minimized)
                WindowState = WindowState.Normal;
            Activate();
            Focus();
        }

        protected override void OnStateChanged(EventArgs e)
        {
            base.OnStateChanged(e);
            if (WindowState == WindowState.Minimized &&
                !_isExplicitExit &&
                DataContext is MainViewModel vm &&
                vm.MinimizeToTray &&
                _trayService != null)
            {
                Hide();
                _trayService.ShowBalloon("BuildSmith Minimized to Tray", "Background watchers and schedules remain active.");
            }
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (!_isExplicitExit &&
                DataContext is MainViewModel vm &&
                vm.MinimizeToTray &&
                _trayService != null)
            {
                e.Cancel = true;
                Hide();
                _trayService.ShowBalloon("BuildSmith Running in Tray", "Use the tray icon to restore or exit BuildSmith.");
                return;
            }

            base.OnClosing(e);
        }

        private void OnMainWindowClosed(object? sender, EventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                vm.BackgroundNotificationRequested -= OnBackgroundNotificationRequested;
                vm.PropertyChanged -= OnViewModelPropertyChanged;
                vm.DisposeRuntimeServices();
            }

            _trayService?.Dispose();
            _trayService = null;
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            ThemeService.ApplyWindowTitlebarTheme(this);
        }

        private void OnWindowDragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effects = DragDropEffects.Copy;
                e.Handled = true;
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
        }

        private void OnWindowDrop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                if (e.Data.GetData(DataFormats.FileDrop) is string[] paths && paths.Length > 0 && DataContext is MainViewModel vm)
                {
                    vm.HandleDroppedPaths(paths);
                    e.Handled = true;
                }
            }
        }

        private void OnSuffixGotFocus(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                _hadTextWhileEditing = !string.IsNullOrWhiteSpace(vm.TargetFolderSuffix);
            }
        }

        private void OnSuffixTextChanged(object sender, TextChangedEventArgs e)
        {
            if (sender is TextBox tb && !string.IsNullOrWhiteSpace(tb.Text))
            {
                _hadTextWhileEditing = true;
            }
        }

        private void OnSuffixLostFocus(object sender, RoutedEventArgs e)
        {
            if (_suppressWarning) return;

            if (DataContext is MainViewModel vm && sender is TextBox tb)
            {
                if (!string.IsNullOrWhiteSpace(tb.Text))
                {
                    string text = tb.Text.Trim();
                    if (!text.StartsWith("_"))
                    {
                        tb.Text = "_" + text;
                        vm.TargetFolderSuffix = tb.Text;
                    }
                }
                else if (_hadTextWhileEditing)
                {
                    // If the user deleted the suffix from the text box
                    _suppressWarning = true;
                    try
                    {
                        CustomMessageBox.Show(
                            "Having a suffix is helpful in avoiding clash with live Tekla Structures model when both are opened.\n\n" +
                            "It is strongly recommended to specify a suffix (e.g., _bak, _QC, _RevA) so the backup model can be identified and opened safely alongside the active model.",
                            "Suffix Recommended",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                    }
                    finally
                    {
                        _suppressWarning = false;
                    }
                }

                _hadTextWhileEditing = !string.IsNullOrWhiteSpace(tb.Text);
            }
        }
    }
}
