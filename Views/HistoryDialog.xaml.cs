using System;
using System.Windows;
using ModelCopier.Services;
using ModelCopier.ViewModels;

namespace ModelCopier.Views
{
    public partial class HistoryDialog : Window
    {
        public HistoryDialog(HistoryViewModel viewModel)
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
