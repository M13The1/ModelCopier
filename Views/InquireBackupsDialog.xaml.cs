using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using ModelCopier.ViewModels;
using ModelCopier.Services;

namespace ModelCopier.Views
{
    public partial class InquireBackupsDialog : Window
    {
        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public InquireBackupsDialog(InquireBackupsViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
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

        private void OnClose(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
