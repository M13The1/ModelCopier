using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace ModelCopier.Services
{
    /// <summary>
    /// Manages visual themes across the application (Day Mode, Dark Precision, Cyberpunk, Nordic, Emerald).
    /// Dynamically updates brush resources in Application.Current.Resources and handles DWM window titlebar styling.
    /// </summary>
    public static class ThemeService
    {
        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public static readonly IReadOnlyList<string> AvailableThemes = new List<string>
        {
            "Dark Precision",
            "Day Precision",
            "Cyberpunk Neon",
            "Nordic Steel",
            "Emerald Matrix"
        };

        public static string CurrentTheme { get; private set; } = "Dark Precision";

        public static void ApplyTheme(string? themeName)
        {
            if (string.IsNullOrWhiteSpace(themeName))
                themeName = "Dark Precision";

            CurrentTheme = themeName;

            switch (themeName)
            {
                case "Day Precision":
                    ApplyDayPrecision();
                    break;

                case "Cyberpunk Neon":
                    ApplyCyberpunkNeon();
                    break;

                case "Nordic Steel":
                    ApplyNordicSteel();
                    break;

                case "Emerald Matrix":
                    ApplyEmeraldMatrix();
                    break;

                case "Dark Precision":
                default:
                    ApplyDarkPrecision();
                    break;
            }

            UpdateWindowTitlebars(themeName != "Day Precision");
        }

        public static void UpdateWindowTitlebars(bool isDark)
        {
            try
            {
                if (Application.Current == null) return;

                foreach (Window window in Application.Current.Windows)
                {
                    var handle = new WindowInteropHelper(window).Handle;
                    if (handle != IntPtr.Zero)
                    {
                        int darkMode = isDark ? 1 : 0;
                        if (DwmSetWindowAttribute(handle, 20, ref darkMode, sizeof(int)) != 0)
                        {
                            DwmSetWindowAttribute(handle, 19, ref darkMode, sizeof(int));
                        }
                    }
                }
            }
            catch
            {
                // Silently ignore on unsupported Windows builds
            }
        }

        // ── 1. Dark Precision (Default) ──────────────────────────────────
        private static void ApplyDarkPrecision()
        {
            SetSolid("AppBgBrush", Color.FromRgb(0x0A, 0x11, 0x1F));
            SetSolid("HeaderBgBrush", Color.FromRgb(0x07, 0x0D, 0x18));
            SetSolid("CardBrush", Color.FromRgb(0x10, 0x19, 0x2A));
            SetSolid("CardBorderBrush", Color.FromRgb(0x20, 0x34, 0x52));
            SetSolid("SurfaceDarkBrush", Color.FromRgb(0x07, 0x0C, 0x16));
            SetSolid("BorderColorBrush", Color.FromRgb(0x19, 0x2A, 0x44));
            SetSolid("ToolbarBgBrush", Color.FromRgb(0x0C, 0x14, 0x22));

            SetLinear("NeumorphicCardBrush", Color.FromRgb(0x14, 0x21, 0x36), Color.FromRgb(0x0D, 0x16, 0x26));
            SetLinear("NeumorphicCardBorderBrush", Color.FromRgb(0x28, 0x3E, 0x62), Color.FromRgb(0x08, 0x0F, 0x1C));

            SetSolid("NeumorphicSunkenBrush", Color.FromRgb(0x07, 0x0C, 0x16));
            SetLinear("NeumorphicSunkenBorderBrush", Color.FromRgb(0x04, 0x07, 0x0E), Color.FromRgb(0x1C, 0x2E, 0x4A));

            SetLinear("NeumorphicButtonBrush", Color.FromRgb(0x16, 0x24, 0x3A), Color.FromRgb(0x0E, 0x17, 0x26));
            SetLinear("NeumorphicButtonBorderBrush", Color.FromRgb(0x2C, 0x44, 0x6C), Color.FromRgb(0x08, 0x0E, 0x18));
            SetLinear("NeumorphicButtonHoverBrush", Color.FromRgb(0x1C, 0x2F, 0x4D), Color.FromRgb(0x12, 0x1D, 0x30));
            SetLinear("NeumorphicButtonPressedBrush", Color.FromRgb(0x08, 0x0E, 0x18), Color.FromRgb(0x0B, 0x13, 0x20));
            SetLinear("NeumorphicButtonPressedBorderBrush", Color.FromRgb(0x04, 0x07, 0x0E), Color.FromRgb(0x1E, 0x32, 0x50));

            SetSolid("PrimaryBrush", Color.FromRgb(0x00, 0xF0, 0xFF));
            SetSolid("PrimaryDarkBrush", Color.FromRgb(0x0A, 0x18, 0x30));
            SetSolid("PrimaryLightBrush", Color.FromRgb(0x38, 0xBD, 0xF8));
            SetSolid("AccentCyanBrush", Color.FromRgb(0x00, 0xF0, 0xFF));
            SetSolid("AccentTealBrush", Color.FromRgb(0x00, 0xF5, 0xD4));
            SetSolid("AccentBlueBrush", Color.FromRgb(0x1D, 0x4E, 0xD8));

            SetSolid("PrimaryTextBrush", Color.FromRgb(0xF8, 0xFA, 0xFC));
            SetSolid("SecondaryTextBrush", Color.FromRgb(0x94, 0xA3, 0xB8));
            SetSolid("MutedTextBrush", Color.FromRgb(0x64, 0x74, 0x8B));

            SetSolid("SelectionBrush", Color.FromRgb(0x0E, 0x23, 0x42));
            SetSolid("HoverBrush", Color.FromRgb(0x11, 0x1F, 0x36));

            SetSolid("DangerBrush", Color.FromRgb(0xF8, 0x71, 0x71));
            SetSolid("DangerHoverBrush", Color.FromRgb(0xEF, 0x44, 0x44));
            SetSolid("DangerBgBrush", Color.FromRgb(0x22, 0x12, 0x18));
            SetSolid("DangerBorderBrush", Color.FromRgb(0x5C, 0x1D, 0x24));

            SetSolid("SuccessBrush", Color.FromRgb(0x34, 0xD3, 0x99));
            SetSolid("SuccessHoverBrush", Color.FromRgb(0x10, 0xB9, 0x81));

            SetLinear("AccentGradientBrush", Color.FromRgb(0x00, 0xB4, 0xD8), Color.FromRgb(0x00, 0xF5, 0xD4));
            SetLinear("AccentGradientHoverBrush", Color.FromRgb(0x38, 0xBD, 0xF8), Color.FromRgb(0x5E, 0xEA, 0xD4));
        }

        // ── 2. Day Precision (Light Theme) ──────────────────────────────
        private static void ApplyDayPrecision()
        {
            SetSolid("AppBgBrush", Color.FromRgb(0xF1, 0xF5, 0xF9));          // Slate 100
            SetSolid("HeaderBgBrush", Color.FromRgb(0xFF, 0xFF, 0xFF));       // Pure White
            SetSolid("CardBrush", Color.FromRgb(0xFF, 0xFF, 0xFF));           // Crisp Card White
            SetSolid("CardBorderBrush", Color.FromRgb(0xCB, 0xD5, 0xE1));     // Slate 300
            SetSolid("SurfaceDarkBrush", Color.FromRgb(0xE2, 0xE8, 0xF0));    // Slate 200
            SetSolid("BorderColorBrush", Color.FromRgb(0xCB, 0xD5, 0xE1));    // Slate 300
            SetSolid("ToolbarBgBrush", Color.FromRgb(0xF8, 0xFA, 0xFC));      // Slate 50

            SetLinear("NeumorphicCardBrush", Color.FromRgb(0xFF, 0xFF, 0xFF), Color.FromRgb(0xF8, 0xFA, 0xFC));
            SetLinear("NeumorphicCardBorderBrush", Color.FromRgb(0xE2, 0xE8, 0xF0), Color.FromRgb(0xCB, 0xD5, 0xE1));

            SetSolid("NeumorphicSunkenBrush", Color.FromRgb(0xE2, 0xE8, 0xF0));
            SetLinear("NeumorphicSunkenBorderBrush", Color.FromRgb(0xCB, 0xD5, 0xE1), Color.FromRgb(0xE2, 0xE8, 0xF0));

            SetLinear("NeumorphicButtonBrush", Color.FromRgb(0xFF, 0xFF, 0xFF), Color.FromRgb(0xF1, 0xF5, 0xF9));
            SetLinear("NeumorphicButtonBorderBrush", Color.FromRgb(0xCB, 0xD5, 0xE1), Color.FromRgb(0x94, 0xA3, 0xB8));
            SetLinear("NeumorphicButtonHoverBrush", Color.FromRgb(0xE2, 0xE8, 0xF0), Color.FromRgb(0xCB, 0xD5, 0xE1));
            SetLinear("NeumorphicButtonPressedBrush", Color.FromRgb(0xCB, 0xD5, 0xE1), Color.FromRgb(0x94, 0xA3, 0xB8));
            SetLinear("NeumorphicButtonPressedBorderBrush", Color.FromRgb(0x94, 0xA3, 0xB8), Color.FromRgb(0x64, 0x74, 0x8B));

            SetSolid("PrimaryBrush", Color.FromRgb(0x02, 0x84, 0xC7));        // Sky 600
            SetSolid("PrimaryDarkBrush", Color.FromRgb(0x03, 0x69, 0xA1));    // Sky 700
            SetSolid("PrimaryLightBrush", Color.FromRgb(0x02, 0x84, 0xC7));
            SetSolid("AccentCyanBrush", Color.FromRgb(0x02, 0x84, 0xC7));     // Cerulean Blue
            SetSolid("AccentTealBrush", Color.FromRgb(0x0D, 0x94, 0x88));     // Teal 600
            SetSolid("AccentBlueBrush", Color.FromRgb(0x25, 0x63, 0xEB));     // Royal Blue 600

            SetSolid("PrimaryTextBrush", Color.FromRgb(0x0F, 0x17, 0x2A));    // Deep Slate 900 (High contrast)
            SetSolid("SecondaryTextBrush", Color.FromRgb(0x33, 0x41, 0x55));  // Slate 700
            SetSolid("MutedTextBrush", Color.FromRgb(0x64, 0x74, 0x8B));      // Slate 500

            SetSolid("SelectionBrush", Color.FromRgb(0xBA, 0xE6, 0xFD));      // Sky 200
            SetSolid("HoverBrush", Color.FromRgb(0xE2, 0xE8, 0xF0));          // Slate 200

            SetSolid("DangerBrush", Color.FromRgb(0xDC, 0x26, 0x26));         // Red 600
            SetSolid("DangerHoverBrush", Color.FromRgb(0xB9, 0x1C, 0x1C));
            SetSolid("DangerBgBrush", Color.FromRgb(0xFE, 0xE2, 0xE2));       // Red 100
            SetSolid("DangerBorderBrush", Color.FromRgb(0xFC, 0xA5, 0xA5));

            SetSolid("SuccessBrush", Color.FromRgb(0x16, 0xA3, 0x4A));        // Green 600
            SetSolid("SuccessHoverBrush", Color.FromRgb(0x15, 0x80, 0x3D));

            SetLinear("AccentGradientBrush", Color.FromRgb(0x02, 0x84, 0xC7), Color.FromRgb(0x0D, 0x94, 0x88));
            SetLinear("AccentGradientHoverBrush", Color.FromRgb(0x03, 0x69, 0xA1), Color.FromRgb(0x0F, 0x76, 0x6E));
        }

        // ── 3. Cyberpunk Neon ────────────────────────────────────────────
        private static void ApplyCyberpunkNeon()
        {
            SetSolid("AppBgBrush", Color.FromRgb(0x0B, 0x08, 0x13));          // Obsidian Purple
            SetSolid("HeaderBgBrush", Color.FromRgb(0x07, 0x05, 0x0D));
            SetSolid("CardBrush", Color.FromRgb(0x13, 0x0D, 0x21));
            SetSolid("CardBorderBrush", Color.FromRgb(0x3B, 0x1C, 0x54));
            SetSolid("SurfaceDarkBrush", Color.FromRgb(0x08, 0x05, 0x0F));
            SetSolid("BorderColorBrush", Color.FromRgb(0x2E, 0x13, 0x42));
            SetSolid("ToolbarBgBrush", Color.FromRgb(0x10, 0x0B, 0x1C));

            SetLinear("NeumorphicCardBrush", Color.FromRgb(0x1A, 0x12, 0x2E), Color.FromRgb(0x0E, 0x09, 0x19));
            SetLinear("NeumorphicCardBorderBrush", Color.FromRgb(0x58, 0x1C, 0x87), Color.FromRgb(0x2E, 0x10, 0x65));

            SetSolid("NeumorphicSunkenBrush", Color.FromRgb(0x08, 0x05, 0x0F));
            SetLinear("NeumorphicSunkenBorderBrush", Color.FromRgb(0x06, 0x03, 0x0C), Color.FromRgb(0x3B, 0x1C, 0x54));

            SetLinear("NeumorphicButtonBrush", Color.FromRgb(0x1B, 0x10, 0x30), Color.FromRgb(0x12, 0x09, 0x21));
            SetLinear("NeumorphicButtonBorderBrush", Color.FromRgb(0x7E, 0x22, 0xCE), Color.FromRgb(0x3B, 0x07, 0x64));
            SetLinear("NeumorphicButtonHoverBrush", Color.FromRgb(0x28, 0x16, 0x45), Color.FromRgb(0x18, 0x0E, 0x2B));
            SetLinear("NeumorphicButtonPressedBrush", Color.FromRgb(0x0E, 0x06, 0x1A), Color.FromRgb(0x15, 0x0A, 0x24));
            SetLinear("NeumorphicButtonPressedBorderBrush", Color.FromRgb(0x3B, 0x07, 0x64), Color.FromRgb(0x58, 0x1C, 0x87));

            SetSolid("PrimaryBrush", Color.FromRgb(0xF4, 0x3F, 0x5E));        // Hot Rose
            SetSolid("PrimaryDarkBrush", Color.FromRgb(0x1A, 0x05, 0x18));
            SetSolid("PrimaryLightBrush", Color.FromRgb(0xFB, 0x71, 0x85));
            SetSolid("AccentCyanBrush", Color.FromRgb(0xEC, 0x48, 0x99));     // Neon Pink
            SetSolid("AccentTealBrush", Color.FromRgb(0xA8, 0x55, 0xF7));     // Electric Violet
            SetSolid("AccentBlueBrush", Color.FromRgb(0x8B, 0x5C, 0xF6));     // Purple

            SetSolid("PrimaryTextBrush", Color.FromRgb(0xFA, 0xF5, 0xFF));
            SetSolid("SecondaryTextBrush", Color.FromRgb(0xC0, 0x84, 0xFC));
            SetSolid("MutedTextBrush", Color.FromRgb(0x93, 0x33, 0xEA));

            SetSolid("SelectionBrush", Color.FromRgb(0x3B, 0x07, 0x64));
            SetSolid("HoverBrush", Color.FromRgb(0x20, 0x10, 0x33));

            SetSolid("DangerBrush", Color.FromRgb(0xFB, 0x71, 0x85));
            SetSolid("DangerHoverBrush", Color.FromRgb(0xE1, 0x1D, 0x48));
            SetSolid("DangerBgBrush", Color.FromRgb(0x28, 0x0B, 0x14));
            SetSolid("DangerBorderBrush", Color.FromRgb(0x88, 0x13, 0x37));

            SetSolid("SuccessBrush", Color.FromRgb(0x34, 0xD3, 0x99));
            SetSolid("SuccessHoverBrush", Color.FromRgb(0x10, 0xB9, 0x81));

            SetLinear("AccentGradientBrush", Color.FromRgb(0xEC, 0x48, 0x99), Color.FromRgb(0xA8, 0x55, 0xF7));
            SetLinear("AccentGradientHoverBrush", Color.FromRgb(0xF4, 0x3F, 0x5E), Color.FromRgb(0xC0, 0x84, 0xFC));
        }

        // ── 4. Nordic Steel ──────────────────────────────────────────────
        private static void ApplyNordicSteel()
        {
            SetSolid("AppBgBrush", Color.FromRgb(0x0F, 0x17, 0x2A));          // Deep Cobalt Slate
            SetSolid("HeaderBgBrush", Color.FromRgb(0x0B, 0x11, 0x20));
            SetSolid("CardBrush", Color.FromRgb(0x1E, 0x29, 0x3B));
            SetSolid("CardBorderBrush", Color.FromRgb(0x33, 0x41, 0x55));
            SetSolid("SurfaceDarkBrush", Color.FromRgb(0x0B, 0x11, 0x20));
            SetSolid("BorderColorBrush", Color.FromRgb(0x25, 0x33, 0x47));
            SetSolid("ToolbarBgBrush", Color.FromRgb(0x13, 0x1C, 0x2E));

            SetLinear("NeumorphicCardBrush", Color.FromRgb(0x1E, 0x29, 0x3B), Color.FromRgb(0x16, 0x20, 0x32));
            SetLinear("NeumorphicCardBorderBrush", Color.FromRgb(0x47, 0x55, 0x69), Color.FromRgb(0x1E, 0x29, 0x3B));

            SetSolid("NeumorphicSunkenBrush", Color.FromRgb(0x0B, 0x11, 0x20));
            SetLinear("NeumorphicSunkenBorderBrush", Color.FromRgb(0x07, 0x0B, 0x14), Color.FromRgb(0x33, 0x41, 0x55));

            SetLinear("NeumorphicButtonBrush", Color.FromRgb(0x1E, 0x29, 0x3B), Color.FromRgb(0x15, 0x22, 0x38));
            SetLinear("NeumorphicButtonBorderBrush", Color.FromRgb(0x3B, 0x82, 0xF6), Color.FromRgb(0x1E, 0x29, 0x3B));
            SetLinear("NeumorphicButtonHoverBrush", Color.FromRgb(0x26, 0x35, 0x4D), Color.FromRgb(0x1C, 0x28, 0x3E));
            SetLinear("NeumorphicButtonPressedBrush", Color.FromRgb(0x0F, 0x17, 0x2A), Color.FromRgb(0x14, 0x1F, 0x33));
            SetLinear("NeumorphicButtonPressedBorderBrush", Color.FromRgb(0x1E, 0x29, 0x3B), Color.FromRgb(0x3B, 0x82, 0xF6));

            SetSolid("PrimaryBrush", Color.FromRgb(0x38, 0xBD, 0xF8));        // Ice Blue
            SetSolid("PrimaryDarkBrush", Color.FromRgb(0x0C, 0x23, 0x40));
            SetSolid("PrimaryLightBrush", Color.FromRgb(0x7D, 0xD3, 0xFC));
            SetSolid("AccentCyanBrush", Color.FromRgb(0x38, 0xBD, 0xF8));
            SetSolid("AccentTealBrush", Color.FromRgb(0x2D, 0xD4, 0xBF));
            SetSolid("AccentBlueBrush", Color.FromRgb(0x3B, 0x82, 0xF6));

            SetSolid("PrimaryTextBrush", Color.FromRgb(0xF8, 0xFA, 0xFC));
            SetSolid("SecondaryTextBrush", Color.FromRgb(0x94, 0xA3, 0xB8));
            SetSolid("MutedTextBrush", Color.FromRgb(0x64, 0x74, 0x8B));

            SetSolid("SelectionBrush", Color.FromRgb(0x1E, 0x3A, 0x5F));
            SetSolid("HoverBrush", Color.FromRgb(0x17, 0x25, 0x3D));

            SetSolid("DangerBrush", Color.FromRgb(0xF8, 0x71, 0x71));
            SetSolid("DangerHoverBrush", Color.FromRgb(0xEF, 0x44, 0x44));
            SetSolid("DangerBgBrush", Color.FromRgb(0x27, 0x13, 0x18));
            SetSolid("DangerBorderBrush", Color.FromRgb(0x7F, 0x1D, 0x1D));

            SetSolid("SuccessBrush", Color.FromRgb(0x34, 0xD3, 0x99));
            SetSolid("SuccessHoverBrush", Color.FromRgb(0x10, 0xB9, 0x81));

            SetLinear("AccentGradientBrush", Color.FromRgb(0x25, 0x63, 0xEB), Color.FromRgb(0x38, 0xBD, 0xF8));
            SetLinear("AccentGradientHoverBrush", Color.FromRgb(0x3B, 0x82, 0xF6), Color.FromRgb(0x7D, 0xD3, 0xFC));
        }

        // ── 5. Emerald Matrix ────────────────────────────────────────────
        private static void ApplyEmeraldMatrix()
        {
            SetSolid("AppBgBrush", Color.FromRgb(0x06, 0x12, 0x0D));          // Deep Forest Obsidian
            SetSolid("HeaderBgBrush", Color.FromRgb(0x03, 0x0A, 0x07));
            SetSolid("CardBrush", Color.FromRgb(0x0C, 0x1F, 0x17));
            SetSolid("CardBorderBrush", Color.FromRgb(0x17, 0x4D, 0x36));
            SetSolid("SurfaceDarkBrush", Color.FromRgb(0x04, 0x0D, 0x09));
            SetSolid("BorderColorBrush", Color.FromRgb(0x13, 0x38, 0x27));
            SetSolid("ToolbarBgBrush", Color.FromRgb(0x08, 0x17, 0x10));

            SetLinear("NeumorphicCardBrush", Color.FromRgb(0x10, 0x2A, 0x1F), Color.FromRgb(0x09, 0x18, 0x11));
            SetLinear("NeumorphicCardBorderBrush", Color.FromRgb(0x1E, 0x65, 0x47), Color.FromRgb(0x0D, 0x33, 0x23));

            SetSolid("NeumorphicSunkenBrush", Color.FromRgb(0x04, 0x0D, 0x09));
            SetLinear("NeumorphicSunkenBorderBrush", Color.FromRgb(0x02, 0x08, 0x05), Color.FromRgb(0x17, 0x4D, 0x36));

            SetLinear("NeumorphicButtonBrush", Color.FromRgb(0x0E, 0x26, 0x1C), Color.FromRgb(0x07, 0x17, 0x10));
            SetLinear("NeumorphicButtonBorderBrush", Color.FromRgb(0x10, 0xB9, 0x81), Color.FromRgb(0x04, 0x78, 0x57));
            SetLinear("NeumorphicButtonHoverBrush", Color.FromRgb(0x14, 0x36, 0x28), Color.FromRgb(0x0B, 0x20, 0x16));
            SetLinear("NeumorphicButtonPressedBrush", Color.FromRgb(0x04, 0x10, 0x0A), Color.FromRgb(0x0A, 0x1E, 0x14));
            SetLinear("NeumorphicButtonPressedBorderBrush", Color.FromRgb(0x04, 0x78, 0x57), Color.FromRgb(0x10, 0xB9, 0x81));

            SetSolid("PrimaryBrush", Color.FromRgb(0x10, 0xB9, 0x81));        // Emerald 500
            SetSolid("PrimaryDarkBrush", Color.FromRgb(0x02, 0x20, 0x14));
            SetSolid("PrimaryLightBrush", Color.FromRgb(0x34, 0xD3, 0x99));   // Emerald 400
            SetSolid("AccentCyanBrush", Color.FromRgb(0x10, 0xB9, 0x81));
            SetSolid("AccentTealBrush", Color.FromRgb(0x34, 0xD3, 0x99));
            SetSolid("AccentBlueBrush", Color.FromRgb(0x05, 0x96, 0x69));

            SetSolid("PrimaryTextBrush", Color.FromRgb(0xEC, 0xFD, 0xF5));
            SetSolid("SecondaryTextBrush", Color.FromRgb(0x6E, 0xE7, 0xB7));
            SetSolid("MutedTextBrush", Color.FromRgb(0x05, 0x96, 0x69));

            SetSolid("SelectionBrush", Color.FromRgb(0x06, 0x4E, 0x3B));
            SetSolid("HoverBrush", Color.FromRgb(0x0A, 0x28, 0x1C));

            SetSolid("DangerBrush", Color.FromRgb(0xF8, 0x71, 0x71));
            SetSolid("DangerHoverBrush", Color.FromRgb(0xEF, 0x44, 0x44));
            SetSolid("DangerBgBrush", Color.FromRgb(0x22, 0x10, 0x14));
            SetSolid("DangerBorderBrush", Color.FromRgb(0x7F, 0x1D, 0x1D));

            SetSolid("SuccessBrush", Color.FromRgb(0x34, 0xD3, 0x99));
            SetSolid("SuccessHoverBrush", Color.FromRgb(0x10, 0xB9, 0x81));

            SetLinear("AccentGradientBrush", Color.FromRgb(0x05, 0x96, 0x69), Color.FromRgb(0x34, 0xD3, 0x99));
            SetLinear("AccentGradientHoverBrush", Color.FromRgb(0x10, 0xB9, 0x81), Color.FromRgb(0x6E, 0xE7, 0xB7));
        }

        // ── Helper Utilities ─────────────────────────────────────────────

        private static void SetSolid(string key, Color color)
        {
            if (Application.Current == null) return;
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            Application.Current.Resources[key] = brush;
        }

        private static void SetLinear(string key, Color start, Color end)
        {
            if (Application.Current == null) return;
            var gradient = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(start, 0.0),
                    new GradientStop(end, 1.0)
                }
            };
            gradient.Freeze();
            Application.Current.Resources[key] = gradient;
        }
    }
}
