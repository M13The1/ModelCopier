using System;
using System.Windows;
using ModelCopier.ViewModels;
using ModelCopier.Services;

namespace ModelCopier.Views
{
    public partial class AddEditDialog : Window
    {
        private readonly AddEditViewModel _vm;

        public AddEditDialog(AddEditViewModel viewModel)
        {
            InitializeComponent();
            _vm = viewModel;
            DataContext = viewModel;
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            ThemeService.ApplyWindowTitlebarTheme(this);
        }

        private void OnOk(object sender, RoutedEventArgs e)
        {
            if (_vm.Validate())
            {
                DialogResult = true;
                Close();
            }
        }

        private void OnCancel(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void OnDialogDragOver(object sender, DragEventArgs e)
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

        private void OnDialogDrop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                if (e.Data.GetData(DataFormats.FileDrop) is string[] paths && paths.Length > 0)
                {
                    _vm.HandleDroppedPath(paths[0]);
                    e.Handled = true;
                }
            }
        }
    }
}
