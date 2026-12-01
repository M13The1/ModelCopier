using System;
using System.Windows;
using System.Windows.Controls;
using ModelCopier.ViewModels;
using ModelCopier.Views;
using ModelCopier.Services;

namespace ModelCopier
{
    public partial class MainWindow : Window
    {
        private bool _hadTextWhileEditing = false;
        private bool _suppressWarning = false;

        public MainWindow()
        {
            InitializeComponent();
            ApplyOptimalStartupSize();
        }

        private void ApplyOptimalStartupSize()
        {
            Rect workArea = SystemParameters.WorkArea;
            Width = Math.Min(1440, Math.Max(MinWidth, workArea.Width * 0.94));
            Height = Math.Min(880, Math.Max(MinHeight, workArea.Height * 0.94));
            Left = workArea.Left + (workArea.Width - Width) / 2.0;
            Top = workArea.Top + (workArea.Height - Height) / 2.0;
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
