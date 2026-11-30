using System;
using System.Linq;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using ModelCopier.Services;

namespace ModelCopier.Views
{
    /// <summary>
    /// Dark neumorphic WPF message box matching the BuildSmith Precision Suite theme.
    /// Provides a modern drop-in replacement for Windows WinForm/Win32 MessageBox.Show.
    /// </summary>
    public partial class CustomMessageBox : Window
    {
        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public MessageBoxResult Result { get; private set; } = MessageBoxResult.None;

        public CustomMessageBox()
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
            catch
            {
                // Supported in Windows 10 build 18985+ / Windows 11; ignore on older versions
            }
        }

        public static MessageBoxResult Show(
            string message,
            string title = "Notification",
            MessageBoxButton buttons = MessageBoxButton.OK,
            MessageBoxImage icon = MessageBoxImage.None,
            Window? owner = null)
        {
            owner ??= Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)
                      ?? Application.Current?.MainWindow;

            var dialog = new CustomMessageBox
            {
                Title = title,
                Owner = owner
            };

            dialog.Configure(message, title, buttons, icon);

            // Play appropriate system sound
            PlayChime(icon, title);

            dialog.ShowDialog();
            return dialog.Result;
        }

        public static MessageBoxResult Show(
            Window owner,
            string message,
            string title = "Notification",
            MessageBoxButton buttons = MessageBoxButton.OK,
            MessageBoxImage icon = MessageBoxImage.None)
        {
            return Show(message, title, buttons, icon, owner);
        }

        private void Configure(string message, string title, MessageBoxButton buttons, MessageBoxImage icon)
        {
            MessageText.Text = message;
            TitleText.Text = title;

            bool isSuccessTitle = title.IndexOf("Succeeded", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                  title.IndexOf("Success", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                  title.IndexOf("Complete", StringComparison.OrdinalIgnoreCase) >= 0;

            // Configure Icon & Accent Colors
            if (icon == MessageBoxImage.Error || icon == MessageBoxImage.Hand || icon == MessageBoxImage.Stop)
            {
                IconText.Text = "✕";
                var dangerBrush = (Brush)Application.Current.FindResource("DangerBrush");
                IconText.Foreground = dangerBrush;
                IconBadgeBorder.BorderBrush = dangerBrush;
                TitleText.Foreground = dangerBrush;
                CategoryText.Text = "REPLICATION ALERT • ERROR";
            }
            else if (icon == MessageBoxImage.Warning || icon == MessageBoxImage.Exclamation)
            {
                IconText.Text = "⚠";
                var warningBrush = new SolidColorBrush(Color.FromRgb(251, 191, 36));
                IconText.Foreground = warningBrush;
                IconBadgeBorder.BorderBrush = warningBrush;
                TitleText.Foreground = warningBrush;
                CategoryText.Text = "SYSTEM NOTICE • ATTENTION";
            }
            else if (icon == MessageBoxImage.Question)
            {
                IconText.Text = "?";
                var questionBrush = (Brush)Application.Current.FindResource("PrimaryLightBrush");
                IconText.Foreground = questionBrush;
                IconBadgeBorder.BorderBrush = questionBrush;
                TitleText.Foreground = questionBrush;
                CategoryText.Text = "USER CONFIRMATION • ACTION REQUIRED";
            }
            else // Information or None
            {
                if (isSuccessTitle)
                {
                    IconText.Text = "✓";
                    var successBrush = (Brush)Application.Current.FindResource("SuccessBrush");
                    IconText.Foreground = successBrush;
                    IconBadgeBorder.BorderBrush = successBrush;
                    TitleText.Foreground = successBrush;
                    CategoryText.Text = "REPLICATION ENGINE • SUCCESS";
                }
                else
                {
                    IconText.Text = "ℹ";
                    var cyanBrush = (Brush)Application.Current.FindResource("AccentCyanBrush");
                    IconText.Foreground = cyanBrush;
                    IconBadgeBorder.BorderBrush = cyanBrush;
                    TitleText.Foreground = cyanBrush;
                    CategoryText.Text = "TEKLA MODEL REPLICATION ENGINE";
                }
            }

            // Configure Buttons
            switch (buttons)
            {
                case MessageBoxButton.OK:
                    OkButton.Visibility = Visibility.Visible;
                    OkButton.IsCancel = true;
                    OkButton.IsDefault = true;
                    NoButton.Visibility = Visibility.Collapsed;
                    YesButton.Visibility = Visibility.Collapsed;
                    CancelButton.Visibility = Visibility.Collapsed;
                    Result = MessageBoxResult.OK;
                    break;

                case MessageBoxButton.OKCancel:
                    OkButton.Visibility = Visibility.Visible;
                    OkButton.IsCancel = false;
                    OkButton.IsDefault = true;
                    CancelButton.Visibility = Visibility.Visible;
                    CancelButton.IsCancel = true;
                    NoButton.Visibility = Visibility.Collapsed;
                    YesButton.Visibility = Visibility.Collapsed;
                    Result = MessageBoxResult.Cancel;
                    break;

                case MessageBoxButton.YesNo:
                    OkButton.Visibility = Visibility.Collapsed;
                    CancelButton.Visibility = Visibility.Collapsed;
                    YesButton.Visibility = Visibility.Visible;
                    YesButton.IsDefault = true;
                    NoButton.Visibility = Visibility.Visible;
                    NoButton.IsCancel = true;
                    Result = MessageBoxResult.No;
                    break;

                case MessageBoxButton.YesNoCancel:
                    OkButton.Visibility = Visibility.Collapsed;
                    YesButton.Visibility = Visibility.Visible;
                    YesButton.IsDefault = true;
                    NoButton.Visibility = Visibility.Visible;
                    NoButton.IsCancel = false;
                    CancelButton.Visibility = Visibility.Visible;
                    CancelButton.IsCancel = true;
                    Result = MessageBoxResult.Cancel;
                    break;
            }
        }

        private static void PlayChime(MessageBoxImage icon, string title)
        {
            try
            {
                if (icon == MessageBoxImage.Error || icon == MessageBoxImage.Hand || icon == MessageBoxImage.Stop)
                {
                    SystemSounds.Hand.Play();
                }
                else if (icon == MessageBoxImage.Warning || icon == MessageBoxImage.Exclamation)
                {
                    SystemSounds.Exclamation.Play();
                }
                else if (icon == MessageBoxImage.Question)
                {
                    SystemSounds.Question.Play();
                }
                else
                {
                    SystemSounds.Asterisk.Play();
                }
            }
            catch
            {
                // Audio device might not be available or muted
            }
        }

        private void OnOkClick(object sender, RoutedEventArgs e)
        {
            Result = MessageBoxResult.OK;
            DialogResult = true;
            Close();
        }

        private void OnYesClick(object sender, RoutedEventArgs e)
        {
            Result = MessageBoxResult.Yes;
            DialogResult = true;
            Close();
        }

        private void OnNoClick(object sender, RoutedEventArgs e)
        {
            Result = MessageBoxResult.No;
            DialogResult = false;
            Close();
        }

        private void OnCancelClick(object sender, RoutedEventArgs e)
        {
            Result = MessageBoxResult.Cancel;
            DialogResult = false;
            Close();
        }
    }
}
