using System;
using System.Windows;
using ModelCopier.ViewModels;
using ModelCopier.Services;

namespace ModelCopier.Views
{
    public partial class InquireBackupsDialog : Window
    {
        public InquireBackupsDialog(InquireBackupsViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            ThemeService.ApplyWindowTitlebarTheme(this);
        }

        private void OnClose(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
