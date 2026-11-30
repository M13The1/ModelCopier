using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using ModelCopier.ViewModels;
using ModelCopier.Views;
using ModelCopier.Services;

namespace ModelCopier
{
    public partial class MainWindow : Window
    {
        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private bool _hadTextWhileEditing = false;
        private bool _suppressWarning = false;

        public MainWindow()
        {
            InitializeComponent();
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            try
            {
                var handle = new WindowInteropHelper(this).Handle;
                if (handle != IntPtr.Zero)
                {
                    int darkMode = ThemeService.CurrentTheme != "Day Precision" ? 1 : 0;
                    if (DwmSetWindowAttribute(handle, 20, ref darkMode, sizeof(int)) != 0)
                    {
                        DwmSetWindowAttribute(handle, 19, ref darkMode, sizeof(int));
                    }
                }
            }
            catch { }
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
