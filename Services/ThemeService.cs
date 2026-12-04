using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace ModelCopier.Services
{
    /// <summary>
    /// Manages visual themes across the application:
    /// Core: Dark Precision, Day Precision, Nordic Steel.
    /// Inspired by top WPF UI libraries &amp; community themes:
    /// Fluent Mica Dark, Fluent Mica Light, Material Indigo, MahApps Cobalt,
    /// Catppuccin Mocha, Tokyo Night, and Dracula Slate.
    /// </summary>
    public static class ThemeService
    {
        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private sealed record ThemePalette(
            bool IsDark,
            Color AppBg,
            Color HeaderBg,
            Color Card,
            Color CardBorder,
            Color SurfaceDark,
            Color BorderColor,
            Color ToolbarBg,
            Color CardGradStart,
            Color CardGradEnd,
            Color CardBorderGradStart,
            Color CardBorderGradEnd,
            Color SunkenBg,
            Color SunkenBorderStart,
            Color SunkenBorderEnd,
            Color ButtonGradStart,
            Color ButtonGradEnd,
            Color ButtonBorderStart,
            Color ButtonBorderEnd,
            Color ButtonHoverStart,
            Color ButtonHoverEnd,
            Color ButtonPressedStart,
            Color ButtonPressedEnd,
            Color Primary,
            Color PrimaryDark,
            Color PrimaryLight,
            Color AccentCyan,
            Color AccentTeal,
            Color AccentBlue,
            Color PrimaryText,
            Color SecondaryText,
            Color MutedText,
            Color Selection,
            Color Hover,
            Color Danger,
            Color DangerHover,
            Color DangerBg,
            Color DangerBorder,
            Color Success,
            Color SuccessHover,
            Color AccentGradStart,
            Color AccentGradEnd,
            Color AccentGradHoverStart,
            Color AccentGradHoverEnd,
            Color AccentForeground);

        public static readonly IReadOnlyList<string> AvailableThemes = new List<string>
        {
            "Grand Theft Auto",
            "Cyberpunk 2077",
            "Modern Warfare",
            "F1 Telemetry",
            "Dark Precision",
            "Day Precision",
            "Nordic Steel",
            "Fluent Mica Dark",
            "Fluent Mica Light",
            "Material Indigo",
            "MahApps Cobalt",
            "Catppuccin Mocha",
            "Tokyo Night",
            "Dracula Slate",
            "Aurora Prism",
            "Zen Minimal",
            "Sketchbook Ink",
            "Tron Tactical"
        };

        private static readonly Dictionary<string, ThemePalette> Palettes = new(StringComparer.OrdinalIgnoreCase)
        {
            // 0. Grand Theft Auto (Los Santos HUD: Money Emerald, Wanted-Star Gold & Coast Cyan)
            ["Grand Theft Auto"] = new ThemePalette(
                IsDark: true,
                AppBg: Hex("#0A0D10"),                 // Los Santos Asphalt Night
                HeaderBg: Hex("#11161B"),              // Matte Pause Header Charcoal
                Card: Hex("#141A20"),                  // Armored HUD Slate
                CardBorder: Hex("#6622C55E"),            // Money Emerald Micro-Border
                SurfaceDark: Hex("#0D1216"),           // Recessed Charcoal
                BorderColor: Hex("#2A3B34"),
                ToolbarBg: Hex("#192229"),
                CardGradStart: Hex("#1B232B"),
                CardGradEnd: Hex("#0E1318"),
                CardBorderGradStart: Hex("#AA22C55E"),   // Grove Emerald Trim
                CardBorderGradEnd: Hex("#8838BDF8"),     // Coast Cyan Trim
                SunkenBg: Hex("#070A0D"),
                SunkenBorderStart: Hex("#8822C55E"),
                SunkenBorderEnd: Hex("#66FACC15"),
                ButtonGradStart: Hex("#1F2A33"),
                ButtonGradEnd: Hex("#12181E"),
                ButtonBorderStart: Hex("#8822C55E"),
                ButtonBorderEnd: Hex("#6638BDF8"),
                ButtonHoverStart: Hex("#293844"),
                ButtonHoverEnd: Hex("#19222B"),
                ButtonPressedStart: Hex("#0B0F13"),
                ButtonPressedEnd: Hex("#161E26"),
                Primary: Hex("#22C55E"),                 // GTA Money Green
                PrimaryDark: Hex("#0C2618"),
                PrimaryLight: Hex("#F8FAFC"),            // Crisp White Button/Label Text
                AccentCyan: Hex("#4ADE80"),              // Bright Grove Green Accent
                AccentTeal: Hex("#FACC15"),              // Wanted Star Gold
                AccentBlue: Hex("#38BDF8"),              // Michael / Coast Sky Blue
                PrimaryText: Hex("#FFFFFF"),
                SecondaryText: Hex("#D1D9E0"),
                MutedText: Hex("#8B99A8"),
                Selection: Hex("#122D21"),
                Hover: Hex("#182522"),
                Danger: Hex("#EF4444"),                  // Wasted / 5-Star Crimson
                DangerHover: Hex("#DC2626"),
                DangerBg: Hex("#2A1014"),
                DangerBorder: Hex("#EF4444"),
                Success: Hex("#22C55E"),
                SuccessHover: Hex("#4ADE80"),
                AccentGradStart: Hex("#22C55E"),         // Cash Green -> Emerald -> Coast Teal
                AccentGradEnd: Hex("#0D9488"),
                AccentGradHoverStart: Hex("#4ADE80"),
                AccentGradHoverEnd: Hex("#14B8A6"),
                AccentForeground: Hex("#05140B")),

            // 1. Cyberpunk 2077 (Night City: Obsidian + Electric Yellow + Samurai Crimson + Netrunner Cyan)
            ["Cyberpunk 2077"] = new ThemePalette(
                IsDark: true,
                AppBg: Hex("#08090F"),                 // Night City Obsidian
                HeaderBg: Hex("#10121E"),              // Arasaka Header Slate
                Card: Hex("#131624"),                  // Cyberdeck Surface
                CardBorder: Hex("#66FCEE09"),            // Electric Yellow Rim
                SurfaceDark: Hex("#0B0C16"),           // Recessed Asphalt
                BorderColor: Hex("#2E334D"),
                ToolbarBg: Hex("#181C2E"),
                CardGradStart: Hex("#1A1E30"),
                CardGradEnd: Hex("#0D0F1A"),
                CardBorderGradStart: Hex("#CCFCEE09"),   // Cyberpunk Yellow
                CardBorderGradEnd: Hex("#99FF003C"),     // Samurai Crimson
                SunkenBg: Hex("#06070C"),
                SunkenBorderStart: Hex("#88FCEE09"),
                SunkenBorderEnd: Hex("#7700F0FF"),
                ButtonGradStart: Hex("#1F243B"),
                ButtonGradEnd: Hex("#121524"),
                ButtonBorderStart: Hex("#99FCEE09"),
                ButtonBorderEnd: Hex("#77FF003C"),
                ButtonHoverStart: Hex("#2A304E"),
                ButtonHoverEnd: Hex("#181D32"),
                ButtonPressedStart: Hex("#090B12"),
                ButtonPressedEnd: Hex("#141828"),
                Primary: Hex("#FCEE09"),                 // Night City Electric Yellow
                PrimaryDark: Hex("#242105"),
                PrimaryLight: Hex("#F8FAFC"),
                AccentCyan: Hex("#00F0FF"),              // Netrunner Ice Cyan
                AccentTeal: Hex("#FCEE09"),              // Electric Yellow
                AccentBlue: Hex("#FF003C"),              // Samurai Crimson
                PrimaryText: Hex("#F8FAFC"),
                SecondaryText: Hex("#CBD5E1"),
                MutedText: Hex("#8B95B2"),
                Selection: Hex("#262208"),
                Hover: Hex("#1D2136"),
                Danger: Hex("#FF003C"),                  // Samurai Crimson
                DangerHover: Hex("#E11D48"),
                DangerBg: Hex("#2D0814"),
                DangerBorder: Hex("#FF003C"),
                Success: Hex("#00F0FF"),
                SuccessHover: Hex("#38BDF8"),
                AccentGradStart: Hex("#FCEE09"),         // Electric Yellow -> Cyan
                AccentGradEnd: Hex("#00E5FF"),
                AccentGradHoverStart: Hex("#FEF08A"),
                AccentGradHoverEnd: Hex("#38BDF8"),
                AccentForeground: Hex("#08090F")),

            // 2. Modern Warfare (NVG Tactical: Matte Charcoal + Phosphor Green + Desert Sand Amber)
            ["Modern Warfare"] = new ThemePalette(
                IsDark: true,
                AppBg: Hex("#0C0F0D"),                 // Matte Tactical Obsidian
                HeaderBg: Hex("#131814"),              // Olive Gunmetal Deck
                Card: Hex("#161D18"),                  // Tactical Armor Plate
                CardBorder: Hex("#5522C55E"),            // NVG Green Seam
                SurfaceDark: Hex("#0E1310"),           // Dark Olive Well
                BorderColor: Hex("#29382D"),
                ToolbarBg: Hex("#1C261F"),
                CardGradStart: Hex("#1D2620"),
                CardGradEnd: Hex("#101511"),
                CardBorderGradStart: Hex("#9939FF14"),   // Phosphor Green Rim
                CardBorderGradEnd: Hex("#88D9A05B"),     // Desert Sand Amber Rim
                SunkenBg: Hex("#080B09"),
                SunkenBorderStart: Hex("#7722C55E"),
                SunkenBorderEnd: Hex("#66D9A05B"),
                ButtonGradStart: Hex("#232F26"),
                ButtonGradEnd: Hex("#141C16"),
                ButtonBorderStart: Hex("#7722C55E"),
                ButtonBorderEnd: Hex("#66D9A05B"),
                ButtonHoverStart: Hex("#2D3D31"),
                ButtonHoverEnd: Hex("#1A241D"),
                ButtonPressedStart: Hex("#0B0F0C"),
                ButtonPressedEnd: Hex("#18201A"),
                Primary: Hex("#22C55E"),                 // NVG Phosphor Green
                PrimaryDark: Hex("#0C2412"),
                PrimaryLight: Hex("#F1F5F2"),
                AccentCyan: Hex("#39FF14"),              // NVG Active Green
                AccentTeal: Hex("#D9A05B"),              // Desert Sand Amber
                AccentBlue: Hex("#60A5FA"),              // Blue-Force Tracker
                PrimaryText: Hex("#F3F7F4"),
                SecondaryText: Hex("#C2D1C6"),
                MutedText: Hex("#839488"),
                Selection: Hex("#142E1B"),
                Hover: Hex("#1A261E"),
                Danger: Hex("#EF4444"),                  // Hostile Contact Crimson
                DangerHover: Hex("#DC2626"),
                DangerBg: Hex("#2A1010"),
                DangerBorder: Hex("#EF4444"),
                Success: Hex("#39FF14"),
                SuccessHover: Hex("#4ADE80"),
                AccentGradStart: Hex("#22C55E"),         // NVG Green -> Tactical Amber
                AccentGradEnd: Hex("#D9A05B"),
                AccentGradHoverStart: Hex("#4ADE80"),
                AccentGradHoverEnd: Hex("#F59E0B"),
                AccentForeground: Hex("#08110A")),

            // 3. F1 Telemetry (Pit-Wall Carbon + Fastest-Lap Sector Purple + Timing Teal + Racing Red)
            ["F1 Telemetry"] = new ThemePalette(
                IsDark: true,
                AppBg: Hex("#0B0C10"),                 // Pit-Wall Carbon Fiber
                HeaderBg: Hex("#12141B"),              // Race Control Header
                Card: Hex("#151821"),                  // Telemetry Slate
                CardBorder: Hex("#66A855F7"),            // Purple Sector Border
                SurfaceDark: Hex("#0E1016"),           // Recessed Carbon
                BorderColor: Hex("#2C3142"),
                ToolbarBg: Hex("#1B1F2B"),
                CardGradStart: Hex("#1C202B"),
                CardGradEnd: Hex("#101219"),
                CardBorderGradStart: Hex("#AAE10600"),   // F1 Racing Scarlet
                CardBorderGradEnd: Hex("#99A855F7"),     // Purple Sector Highlight
                SunkenBg: Hex("#07080B"),
                SunkenBorderStart: Hex("#88A855F7"),
                SunkenBorderEnd: Hex("#7700D2BE"),
                ButtonGradStart: Hex("#222634"),
                ButtonGradEnd: Hex("#141720"),
                ButtonBorderStart: Hex("#88A855F7"),
                ButtonBorderEnd: Hex("#6600D2BE"),
                ButtonHoverStart: Hex("#2D3345"),
                ButtonHoverEnd: Hex("#1A1E2A"),
                ButtonPressedStart: Hex("#0A0C11"),
                ButtonPressedEnd: Hex("#181C27"),
                Primary: Hex("#E10600"),                 // F1 Scarlet
                PrimaryDark: Hex("#2B0709"),
                PrimaryLight: Hex("#F8FAFC"),
                AccentCyan: Hex("#00D2BE"),              // Petronas Timing Teal
                AccentTeal: Hex("#A855F7"),              // Fastest-Lap Purple Sector
                AccentBlue: Hex("#22C55E"),              // Personal Best Green Sector
                PrimaryText: Hex("#FFFFFF"),
                SecondaryText: Hex("#D1D5DB"),
                MutedText: Hex("#8A93A6"),
                Selection: Hex("#231538"),
                Hover: Hex("#1C1F2B"),
                Danger: Hex("#E10600"),                  // Red Flag Scarlet
                DangerHover: Hex("#B91C1C"),
                DangerBg: Hex("#2D090A"),
                DangerBorder: Hex("#E10600"),
                Success: Hex("#00D2BE"),
                SuccessHover: Hex("#2DD4BF"),
                AccentGradStart: Hex("#E10600"),         // Scarlet -> Purple Sector -> Timing Teal
                AccentGradEnd: Hex("#A855F7"),
                AccentGradHoverStart: Hex("#EF4444"),
                AccentGradHoverEnd: Hex("#00D2BE"),
                AccentForeground: Hex("#FFFFFF")),

            // 1. Dark Precision
            ["Dark Precision"] = new ThemePalette(
                IsDark: true,
                AppBg: Hex("#0A111F"),
                HeaderBg: Hex("#070D18"),
                Card: Hex("#10192A"),
                CardBorder: Hex("#203452"),
                SurfaceDark: Hex("#070C16"),
                BorderColor: Hex("#192A44"),
                ToolbarBg: Hex("#0C1422"),
                CardGradStart: Hex("#142136"),
                CardGradEnd: Hex("#0D1626"),
                CardBorderGradStart: Hex("#283E62"),
                CardBorderGradEnd: Hex("#080F1C"),
                SunkenBg: Hex("#070C16"),
                SunkenBorderStart: Hex("#04070E"),
                SunkenBorderEnd: Hex("#1C2E4A"),
                ButtonGradStart: Hex("#16243A"),
                ButtonGradEnd: Hex("#0E1726"),
                ButtonBorderStart: Hex("#2C446C"),
                ButtonBorderEnd: Hex("#080E18"),
                ButtonHoverStart: Hex("#1C2F4D"),
                ButtonHoverEnd: Hex("#121D30"),
                ButtonPressedStart: Hex("#080E18"),
                ButtonPressedEnd: Hex("#0B1320"),
                Primary: Hex("#00F0FF"),
                PrimaryDark: Hex("#0A1830"),
                PrimaryLight: Hex("#38BDF8"),
                AccentCyan: Hex("#00F0FF"),
                AccentTeal: Hex("#00F5D4"),
                AccentBlue: Hex("#1D4ED8"),
                PrimaryText: Hex("#F8FAFC"),
                SecondaryText: Hex("#94A3B8"),
                MutedText: Hex("#64748B"),
                Selection: Hex("#0E2342"),
                Hover: Hex("#111F36"),
                Danger: Hex("#F87171"),
                DangerHover: Hex("#EF4444"),
                DangerBg: Hex("#221218"),
                DangerBorder: Hex("#5C1D24"),
                Success: Hex("#34D399"),
                SuccessHover: Hex("#10B981"),
                AccentGradStart: Hex("#00B4D8"),
                AccentGradEnd: Hex("#00F5D4"),
                AccentGradHoverStart: Hex("#38BDF8"),
                AccentGradHoverEnd: Hex("#5EEAD4"),
                AccentForeground: Hex("#040D1A")),

            // 2. Day Precision (Light Theme)
            ["Day Precision"] = new ThemePalette(
                IsDark: false,
                AppBg: Hex("#F1F5F9"),
                HeaderBg: Hex("#FFFFFF"),
                Card: Hex("#FFFFFF"),
                CardBorder: Hex("#CBD5E1"),
                SurfaceDark: Hex("#E2E8F0"),
                BorderColor: Hex("#CBD5E1"),
                ToolbarBg: Hex("#F8FAFC"),
                CardGradStart: Hex("#FFFFFF"),
                CardGradEnd: Hex("#F8FAFC"),
                CardBorderGradStart: Hex("#E2E8F0"),
                CardBorderGradEnd: Hex("#CBD5E1"),
                SunkenBg: Hex("#E2E8F0"),
                SunkenBorderStart: Hex("#CBD5E1"),
                SunkenBorderEnd: Hex("#E2E8F0"),
                ButtonGradStart: Hex("#FFFFFF"),
                ButtonGradEnd: Hex("#F1F5F9"),
                ButtonBorderStart: Hex("#CBD5E1"),
                ButtonBorderEnd: Hex("#94A3B8"),
                ButtonHoverStart: Hex("#E2E8F0"),
                ButtonHoverEnd: Hex("#CBD5E1"),
                ButtonPressedStart: Hex("#CBD5E1"),
                ButtonPressedEnd: Hex("#94A3B8"),
                Primary: Hex("#0284C7"),
                PrimaryDark: Hex("#0369A1"),
                PrimaryLight: Hex("#0284C7"),
                AccentCyan: Hex("#0284C7"),
                AccentTeal: Hex("#0D9488"),
                AccentBlue: Hex("#2563EB"),
                PrimaryText: Hex("#0F172A"),
                SecondaryText: Hex("#334155"),
                MutedText: Hex("#64748B"),
                Selection: Hex("#BAE6FD"),
                Hover: Hex("#E2E8F0"),
                Danger: Hex("#DC2626"),
                DangerHover: Hex("#B91C1C"),
                DangerBg: Hex("#FEE2E2"),
                DangerBorder: Hex("#FCA5A5"),
                Success: Hex("#16A34A"),
                SuccessHover: Hex("#15803D"),
                AccentGradStart: Hex("#0284C7"),
                AccentGradEnd: Hex("#0D9488"),
                AccentGradHoverStart: Hex("#0369A1"),
                AccentGradHoverEnd: Hex("#0F766E"),
                AccentForeground: Hex("#FFFFFF")),

            // 3. Nordic Steel (Nordic Fjord & Frost)
            ["Nordic Steel"] = new ThemePalette(
                IsDark: true,
                AppBg: Hex("#0F172A"),
                HeaderBg: Hex("#0B1120"),
                Card: Hex("#1E293B"),
                CardBorder: Hex("#334155"),
                SurfaceDark: Hex("#0B1120"),
                BorderColor: Hex("#253347"),
                ToolbarBg: Hex("#131C2E"),
                CardGradStart: Hex("#1E293B"),
                CardGradEnd: Hex("#162032"),
                CardBorderGradStart: Hex("#475569"),
                CardBorderGradEnd: Hex("#1E293B"),
                SunkenBg: Hex("#0B1120"),
                SunkenBorderStart: Hex("#070B14"),
                SunkenBorderEnd: Hex("#334155"),
                ButtonGradStart: Hex("#1E293B"),
                ButtonGradEnd: Hex("#152238"),
                ButtonBorderStart: Hex("#3B82F6"),
                ButtonBorderEnd: Hex("#1E293B"),
                ButtonHoverStart: Hex("#26354D"),
                ButtonHoverEnd: Hex("#1C283E"),
                ButtonPressedStart: Hex("#0F172A"),
                ButtonPressedEnd: Hex("#141F33"),
                Primary: Hex("#38BDF8"),
                PrimaryDark: Hex("#0C2340"),
                PrimaryLight: Hex("#7DD3FC"),
                AccentCyan: Hex("#38BDF8"),
                AccentTeal: Hex("#2DD4BF"),
                AccentBlue: Hex("#3B82F6"),
                PrimaryText: Hex("#F8FAFC"),
                SecondaryText: Hex("#94A3B8"),
                MutedText: Hex("#64748B"),
                Selection: Hex("#1E3A5F"),
                Hover: Hex("#17253D"),
                Danger: Hex("#F87171"),
                DangerHover: Hex("#EF4444"),
                DangerBg: Hex("#271318"),
                DangerBorder: Hex("#7F1D1D"),
                Success: Hex("#34D399"),
                SuccessHover: Hex("#10B981"),
                AccentGradStart: Hex("#2563EB"),
                AccentGradEnd: Hex("#38BDF8"),
                AccentGradHoverStart: Hex("#3B82F6"),
                AccentGradHoverEnd: Hex("#7DD3FC"),
                AccentForeground: Hex("#FFFFFF")),

            // 4. Fluent Mica Dark (Inspired by WPF-UI / Windows 11 Dark)
            ["Fluent Mica Dark"] = new ThemePalette(
                IsDark: true,
                AppBg: Hex("#202020"),
                HeaderBg: Hex("#191919"),
                Card: Hex("#2B2B2B"),
                CardBorder: Hex("#3D3D3D"),
                SurfaceDark: Hex("#1C1C1C"),
                BorderColor: Hex("#353535"),
                ToolbarBg: Hex("#242424"),
                CardGradStart: Hex("#2F2F2F"),
                CardGradEnd: Hex("#272727"),
                CardBorderGradStart: Hex("#464646"),
                CardBorderGradEnd: Hex("#202020"),
                SunkenBg: Hex("#1A1A1A"),
                SunkenBorderStart: Hex("#141414"),
                SunkenBorderEnd: Hex("#383838"),
                ButtonGradStart: Hex("#363636"),
                ButtonGradEnd: Hex("#2C2C2C"),
                ButtonBorderStart: Hex("#4C4C4C"),
                ButtonBorderEnd: Hex("#262626"),
                ButtonHoverStart: Hex("#404040"),
                ButtonHoverEnd: Hex("#343434"),
                ButtonPressedStart: Hex("#222222"),
                ButtonPressedEnd: Hex("#282828"),
                Primary: Hex("#60CDFF"),
                PrimaryDark: Hex("#003E73"),
                PrimaryLight: Hex("#99E0FF"),
                AccentCyan: Hex("#60CDFF"),
                AccentTeal: Hex("#4CC2FF"),
                AccentBlue: Hex("#0078D4"),
                PrimaryText: Hex("#FFFFFF"),
                SecondaryText: Hex("#C6C6C6"),
                MutedText: Hex("#8A8A8A"),
                Selection: Hex("#0F395C"),
                Hover: Hex("#333333"),
                Danger: Hex("#FF99A4"),
                DangerHover: Hex("#E81123"),
                DangerBg: Hex("#3B181C"),
                DangerBorder: Hex("#73232A"),
                Success: Hex("#6CCB5F"),
                SuccessHover: Hex("#3F9E35"),
                AccentGradStart: Hex("#60CDFF"),
                AccentGradEnd: Hex("#4CC2FF"),
                AccentGradHoverStart: Hex("#7BD6FF"),
                AccentGradHoverEnd: Hex("#99E0FF"),
                AccentForeground: Hex("#000000")),

            // 5. Fluent Mica Light (Inspired by WPF-UI / Windows 11 Light)
            ["Fluent Mica Light"] = new ThemePalette(
                IsDark: false,
                AppBg: Hex("#F3F3F3"),
                HeaderBg: Hex("#FAFAFA"),
                Card: Hex("#FFFFFF"),
                CardBorder: Hex("#E2E2E2"),
                SurfaceDark: Hex("#EAEAEA"),
                BorderColor: Hex("#DFDFDF"),
                ToolbarBg: Hex("#F7F7F7"),
                CardGradStart: Hex("#FFFFFF"),
                CardGradEnd: Hex("#FBFBFB"),
                CardBorderGradStart: Hex("#E6E6E6"),
                CardBorderGradEnd: Hex("#D4D4D4"),
                SunkenBg: Hex("#EDEDED"),
                SunkenBorderStart: Hex("#D6D6D6"),
                SunkenBorderEnd: Hex("#E8E8E8"),
                ButtonGradStart: Hex("#FFFFFF"),
                ButtonGradEnd: Hex("#F7F7F7"),
                ButtonBorderStart: Hex("#DCDCDC"),
                ButtonBorderEnd: Hex("#C2C2C2"),
                ButtonHoverStart: Hex("#F5F5F5"),
                ButtonHoverEnd: Hex("#EBEBEB"),
                ButtonPressedStart: Hex("#E5E5E5"),
                ButtonPressedEnd: Hex("#DADADA"),
                Primary: Hex("#0067C0"),
                PrimaryDark: Hex("#003E75"),
                PrimaryLight: Hex("#005FB8"),
                AccentCyan: Hex("#0067C0"),
                AccentTeal: Hex("#0078D4"),
                AccentBlue: Hex("#005FB8"),
                PrimaryText: Hex("#1B1B1B"),
                SecondaryText: Hex("#5C5C5C"),
                MutedText: Hex("#7A7A7A"),
                Selection: Hex("#D4E9FA"),
                Hover: Hex("#EDEDED"),
                Danger: Hex("#C42B1C"),
                DangerHover: Hex("#A4262C"),
                DangerBg: Hex("#FDE7E9"),
                DangerBorder: Hex("#F1B5BB"),
                Success: Hex("#0F7B0F"),
                SuccessHover: Hex("#0B5A0B"),
                AccentGradStart: Hex("#0067C0"),
                AccentGradEnd: Hex("#0078D4"),
                AccentGradHoverStart: Hex("#005FB8"),
                AccentGradHoverEnd: Hex("#106EBE"),
                AccentForeground: Hex("#FFFFFF")),

            // 6. Material Indigo (Inspired by MaterialDesignInXAML)
            ["Material Indigo"] = new ThemePalette(
                IsDark: true,
                AppBg: Hex("#121212"),
                HeaderBg: Hex("#1A1B26"),
                Card: Hex("#1E1E24"),
                CardBorder: Hex("#32344A"),
                SurfaceDark: Hex("#16161B"),
                BorderColor: Hex("#2B2D42"),
                ToolbarBg: Hex("#1A1B22"),
                CardGradStart: Hex("#232533"),
                CardGradEnd: Hex("#1B1C26"),
                CardBorderGradStart: Hex("#3F51B5"),
                CardBorderGradEnd: Hex("#1F2130"),
                SunkenBg: Hex("#14151B"),
                SunkenBorderStart: Hex("#0D0E12"),
                SunkenBorderEnd: Hex("#32354D"),
                ButtonGradStart: Hex("#292C3E"),
                ButtonGradEnd: Hex("#1E202E"),
                ButtonBorderStart: Hex("#5C6BC0"),
                ButtonBorderEnd: Hex("#25283B"),
                ButtonHoverStart: Hex("#343850"),
                ButtonHoverEnd: Hex("#26293B"),
                ButtonPressedStart: Hex("#191B26"),
                ButtonPressedEnd: Hex("#202230"),
                Primary: Hex("#7986CB"),
                PrimaryDark: Hex("#283593"),
                PrimaryLight: Hex("#9FA8DA"),
                AccentCyan: Hex("#26C6DA"),
                AccentTeal: Hex("#4DD0E1"),
                AccentBlue: Hex("#3F51B5"),
                PrimaryText: Hex("#F5F5F7"),
                SecondaryText: Hex("#B0B3C6"),
                MutedText: Hex("#787C94"),
                Selection: Hex("#283058"),
                Hover: Hex("#25283B"),
                Danger: Hex("#EF5350"),
                DangerHover: Hex("#E53935"),
                DangerBg: Hex("#2B1416"),
                DangerBorder: Hex("#7A2024"),
                Success: Hex("#66BB6A"),
                SuccessHover: Hex("#43A047"),
                AccentGradStart: Hex("#3F51B5"),
                AccentGradEnd: Hex("#00ACC1"),
                AccentGradHoverStart: Hex("#5C6BC0"),
                AccentGradHoverEnd: Hex("#26C6DA"),
                AccentForeground: Hex("#FFFFFF")),

            // 7. MahApps Cobalt (Inspired by MahApps.Metro Dark Cobalt)
            ["MahApps Cobalt"] = new ThemePalette(
                IsDark: true,
                AppBg: Hex("#1B1B1C"),
                HeaderBg: Hex("#141415"),
                Card: Hex("#252526"),
                CardBorder: Hex("#3F3F46"),
                SurfaceDark: Hex("#1E1E1E"),
                BorderColor: Hex("#333337"),
                ToolbarBg: Hex("#202022"),
                CardGradStart: Hex("#2A2A2D"),
                CardGradEnd: Hex("#222224"),
                CardBorderGradStart: Hex("#46464E"),
                CardBorderGradEnd: Hex("#1E1E20"),
                SunkenBg: Hex("#18181A"),
                SunkenBorderStart: Hex("#101012"),
                SunkenBorderEnd: Hex("#3E3E42"),
                ButtonGradStart: Hex("#333337"),
                ButtonGradEnd: Hex("#28282B"),
                ButtonBorderStart: Hex("#007ACC"),
                ButtonBorderEnd: Hex("#2D2D30"),
                ButtonHoverStart: Hex("#3E3E42"),
                ButtonHoverEnd: Hex("#303034"),
                ButtonPressedStart: Hex("#1E1E20"),
                ButtonPressedEnd: Hex("#252528"),
                Primary: Hex("#1BA1E2"),
                PrimaryDark: Hex("#004C80"),
                PrimaryLight: Hex("#52B9EB"),
                AccentCyan: Hex("#1BA1E2"),
                AccentTeal: Hex("#38BDF8"),
                AccentBlue: Hex("#007ACC"),
                PrimaryText: Hex("#F1F1F1"),
                SecondaryText: Hex("#B4B4B8"),
                MutedText: Hex("#7D7D82"),
                Selection: Hex("#094771"),
                Hover: Hex("#2E2E32"),
                Danger: Hex("#F14C4C"),
                DangerHover: Hex("#D13438"),
                DangerBg: Hex("#2D1617"),
                DangerBorder: Hex("#6E2224"),
                Success: Hex("#4EC9B0"),
                SuccessHover: Hex("#37A891"),
                AccentGradStart: Hex("#007ACC"),
                AccentGradEnd: Hex("#1BA1E2"),
                AccentGradHoverStart: Hex("#1C97EA"),
                AccentGradHoverEnd: Hex("#3DB5F0"),
                AccentForeground: Hex("#FFFFFF")),

            // 8. Catppuccin Mocha (Top Modern Community Theme)
            ["Catppuccin Mocha"] = new ThemePalette(
                IsDark: true,
                AppBg: Hex("#1E1E2E"),
                HeaderBg: Hex("#181825"),
                Card: Hex("#242436"),
                CardBorder: Hex("#45475A"),
                SurfaceDark: Hex("#11111B"),
                BorderColor: Hex("#313244"),
                ToolbarBg: Hex("#1B1B29"),
                CardGradStart: Hex("#29293D"),
                CardGradEnd: Hex("#202030"),
                CardBorderGradStart: Hex("#585B70"),
                CardBorderGradEnd: Hex("#181825"),
                SunkenBg: Hex("#181825"),
                SunkenBorderStart: Hex("#11111B"),
                SunkenBorderEnd: Hex("#45475A"),
                ButtonGradStart: Hex("#313244"),
                ButtonGradEnd: Hex("#242436"),
                ButtonBorderStart: Hex("#585B70"),
                ButtonBorderEnd: Hex("#1E1E2E"),
                ButtonHoverStart: Hex("#45475A"),
                ButtonHoverEnd: Hex("#313244"),
                ButtonPressedStart: Hex("#181825"),
                ButtonPressedEnd: Hex("#242436"),
                Primary: Hex("#89B4FA"),
                PrimaryDark: Hex("#243554"),
                PrimaryLight: Hex("#B4BEFE"),
                AccentCyan: Hex("#89DCEB"),
                AccentTeal: Hex("#94E2D5"),
                AccentBlue: Hex("#7287FD"),
                PrimaryText: Hex("#CDD6F4"),
                SecondaryText: Hex("#A6ADC8"),
                MutedText: Hex("#7F849C"),
                Selection: Hex("#313244"),
                Hover: Hex("#2A2B3D"),
                Danger: Hex("#F38BA8"),
                DangerHover: Hex("#E64553"),
                DangerBg: Hex("#2D1C26"),
                DangerBorder: Hex("#7C394E"),
                Success: Hex("#A6E3A1"),
                SuccessHover: Hex("#40A02B"),
                AccentGradStart: Hex("#89B4FA"),
                AccentGradEnd: Hex("#94E2D5"),
                AccentGradHoverStart: Hex("#B4BEFE"),
                AccentGradHoverEnd: Hex("#A6E3A1"),
                AccentForeground: Hex("#11111B")),

            // 9. Tokyo Night (Inspired by Tokyo Night Storm)
            ["Tokyo Night"] = new ThemePalette(
                IsDark: true,
                AppBg: Hex("#1A1B26"),
                HeaderBg: Hex("#16161E"),
                Card: Hex("#24283B"),
                CardBorder: Hex("#3B4261"),
                SurfaceDark: Hex("#15161E"),
                BorderColor: Hex("#292E42"),
                ToolbarBg: Hex("#1F2335"),
                CardGradStart: Hex("#292E42"),
                CardGradEnd: Hex("#1F2335"),
                CardBorderGradStart: Hex("#414868"),
                CardBorderGradEnd: Hex("#16161E"),
                SunkenBg: Hex("#16161E"),
                SunkenBorderStart: Hex("#101016"),
                SunkenBorderEnd: Hex("#3B4261"),
                ButtonGradStart: Hex("#292E42"),
                ButtonGradEnd: Hex("#1F2335"),
                ButtonBorderStart: Hex("#565F89"),
                ButtonBorderEnd: Hex("#16161E"),
                ButtonHoverStart: Hex("#343B58"),
                ButtonHoverEnd: Hex("#262B40"),
                ButtonPressedStart: Hex("#16161E"),
                ButtonPressedEnd: Hex("#1E2130"),
                Primary: Hex("#7AA2F7"),
                PrimaryDark: Hex("#1F2B4D"),
                PrimaryLight: Hex("#7DCFFF"),
                AccentCyan: Hex("#7DCFFF"),
                AccentTeal: Hex("#73DACA"),
                AccentBlue: Hex("#3D59A1"),
                PrimaryText: Hex("#C0CAF5"),
                SecondaryText: Hex("#9AA5CE"),
                MutedText: Hex("#565F89"),
                Selection: Hex("#283457"),
                Hover: Hex("#292E42"),
                Danger: Hex("#F7768E"),
                DangerHover: Hex("#DB4B4B"),
                DangerBg: Hex("#2C1922"),
                DangerBorder: Hex("#752B3E"),
                Success: Hex("#9ECE6A"),
                SuccessHover: Hex("#73BA4E"),
                AccentGradStart: Hex("#7AA2F7"),
                AccentGradEnd: Hex("#73DACA"),
                AccentGradHoverStart: Hex("#89B4FA"),
                AccentGradHoverEnd: Hex("#7DCFFF"),
                AccentForeground: Hex("#15161E")),

            // 10. Dracula Slate (Inspired by Dracula Official Theme)
            ["Dracula Slate"] = new ThemePalette(
                IsDark: true,
                AppBg: Hex("#282A36"),
                HeaderBg: Hex("#21222C"),
                Card: Hex("#303341"),
                CardBorder: Hex("#44475A"),
                SurfaceDark: Hex("#1E1F29"),
                BorderColor: Hex("#3E4153"),
                ToolbarBg: Hex("#252732"),
                CardGradStart: Hex("#343746"),
                CardGradEnd: Hex("#2B2D3A"),
                CardBorderGradStart: Hex("#6272A4"),
                CardBorderGradEnd: Hex("#21222C"),
                SunkenBg: Hex("#21222C"),
                SunkenBorderStart: Hex("#191A21"),
                SunkenBorderEnd: Hex("#44475A"),
                ButtonGradStart: Hex("#383B4D"),
                ButtonGradEnd: Hex("#2D303E"),
                ButtonBorderStart: Hex("#6272A4"),
                ButtonBorderEnd: Hex("#21222C"),
                ButtonHoverStart: Hex("#44475A"),
                ButtonHoverEnd: Hex("#343746"),
                ButtonPressedStart: Hex("#21222C"),
                ButtonPressedEnd: Hex("#282A36"),
                Primary: Hex("#BD93F9"),
                PrimaryDark: Hex("#352754"),
                PrimaryLight: Hex("#8BE9FD"),
                AccentCyan: Hex("#8BE9FD"),
                AccentTeal: Hex("#50FA7B"),
                AccentBlue: Hex("#6272A4"),
                PrimaryText: Hex("#F8F8F2"),
                SecondaryText: Hex("#B4BAD4"),
                MutedText: Hex("#6272A4"),
                Selection: Hex("#44475A"),
                Hover: Hex("#383A4A"),
                Danger: Hex("#FF5555"),
                DangerHover: Hex("#E03E3E"),
                DangerBg: Hex("#381D24"),
                DangerBorder: Hex("#80333B"),
                Success: Hex("#50FA7B"),
                SuccessHover: Hex("#38C75D"),
                AccentGradStart: Hex("#BD93F9"),
                AccentGradEnd: Hex("#8BE9FD"),
                AccentGradHoverStart: Hex("#CAA6FF"),
                AccentGradHoverEnd: Hex("#A4F0FF"),
                AccentForeground: Hex("#1E1F29")),

            // 11. Aurora Prism (Vibrant Multi-Color Theme)
            ["Aurora Prism"] = new ThemePalette(
                IsDark: true,
                AppBg: Hex("#140F29"),
                HeaderBg: Hex("#0E0A1F"),
                Card: Hex("#1D163B"),
                CardBorder: Hex("#4A2E7A"),
                SurfaceDark: Hex("#110C24"),
                BorderColor: Hex("#37235E"),
                ToolbarBg: Hex("#171130"),
                CardGradStart: Hex("#261A4A"),
                CardGradEnd: Hex("#181133"),
                CardBorderGradStart: Hex("#EC4899"),
                CardBorderGradEnd: Hex("#3B82F6"),
                SunkenBg: Hex("#0F0B20"),
                SunkenBorderStart: Hex("#090614"),
                SunkenBorderEnd: Hex("#4C2D82"),
                ButtonGradStart: Hex("#2B1F54"),
                ButtonGradEnd: Hex("#1E153D"),
                ButtonBorderStart: Hex("#F472B6"),
                ButtonBorderEnd: Hex("#38BDF8"),
                ButtonHoverStart: Hex("#3B2870"),
                ButtonHoverEnd: Hex("#291C54"),
                ButtonPressedStart: Hex("#140D2B"),
                ButtonPressedEnd: Hex("#1D143B"),
                Primary: Hex("#00F5D4"),
                PrimaryDark: Hex("#2A154D"),
                PrimaryLight: Hex("#FF70A6"),
                AccentCyan: Hex("#00F5D4"),
                AccentTeal: Hex("#FFBE0B"),
                AccentBlue: Hex("#8B5CF6"),
                PrimaryText: Hex("#FFFDF9"),
                SecondaryText: Hex("#C4B5FD"),
                MutedText: Hex("#9F8FEF"),
                Selection: Hex("#362066"),
                Hover: Hex("#281B4D"),
                Danger: Hex("#FF5C8A"),
                DangerHover: Hex("#E11D48"),
                DangerBg: Hex("#381224"),
                DangerBorder: Hex("#9D174D"),
                Success: Hex("#2EE59D"),
                SuccessHover: Hex("#10B981"),
                AccentGradStart: Hex("#00F5D4"),
                AccentGradEnd: Hex("#FF70A6"),
                AccentGradHoverStart: Hex("#5EEAD4"),
                AccentGradHoverEnd: Hex("#FF9EBB"),
                AccentForeground: Hex("#120929")),

            // 12. Zen Minimal (Distraction-Free Neutral Palette)
            ["Zen Minimal"] = new ThemePalette(
                IsDark: true,
                AppBg: Hex("#1C1D21"),
                HeaderBg: Hex("#17181B"),
                Card: Hex("#23252A"),
                CardBorder: Hex("#34373F"),
                SurfaceDark: Hex("#1A1B1F"),
                BorderColor: Hex("#2E3038"),
                ToolbarBg: Hex("#202227"),
                CardGradStart: Hex("#25272C"),
                CardGradEnd: Hex("#212328"),
                CardBorderGradStart: Hex("#3A3D45"),
                CardBorderGradEnd: Hex("#2B2D33"),
                SunkenBg: Hex("#18191D"),
                SunkenBorderStart: Hex("#141518"),
                SunkenBorderEnd: Hex("#32353D"),
                ButtonGradStart: Hex("#2C2E35"),
                ButtonGradEnd: Hex("#24262C"),
                ButtonBorderStart: Hex("#434650"),
                ButtonBorderEnd: Hex("#2B2D33"),
                ButtonHoverStart: Hex("#353841"),
                ButtonHoverEnd: Hex("#2C2E36"),
                ButtonPressedStart: Hex("#1E2025"),
                ButtonPressedEnd: Hex("#23252B"),
                Primary: Hex("#94A3B8"),
                PrimaryDark: Hex("#2D333B"),
                PrimaryLight: Hex("#CBD5E1"),
                AccentCyan: Hex("#8FA8BE"),
                AccentTeal: Hex("#84A98C"),
                AccentBlue: Hex("#526478"),
                PrimaryText: Hex("#E5E7EB"),
                SecondaryText: Hex("#9CA3AF"),
                MutedText: Hex("#6B7280"),
                Selection: Hex("#2F3540"),
                Hover: Hex("#2A2D35"),
                Danger: Hex("#D98282"),
                DangerHover: Hex("#B85C5C"),
                DangerBg: Hex("#291E20"),
                DangerBorder: Hex("#52363A"),
                Success: Hex("#84A98C"),
                SuccessHover: Hex("#6B9073"),
                AccentGradStart: Hex("#64748B"),
                AccentGradEnd: Hex("#84A98C"),
                AccentGradHoverStart: Hex("#7C8DA4"),
                AccentGradHoverEnd: Hex("#97BA9F"),
                AccentForeground: Hex("#111317")),

            // 13. Sketchbook Ink (Hand-Drawn Architectural Sketch)
            ["Sketchbook Ink"] = new ThemePalette(
                IsDark: false,
                AppBg: Hex("#FAF5E8"),
                HeaderBg: Hex("#F5ECD7"),
                Card: Hex("#FFFDF8"),
                CardBorder: Hex("#2D2A24"),
                SurfaceDark: Hex("#EFE6D2"),
                BorderColor: Hex("#3E3A32"),
                ToolbarBg: Hex("#F4EBD7"),
                CardGradStart: Hex("#FFFDF8"),
                CardGradEnd: Hex("#F9F3E4"),
                CardBorderGradStart: Hex("#2D2A24"),
                CardBorderGradEnd: Hex("#4A453B"),
                SunkenBg: Hex("#EFE6D2"),
                SunkenBorderStart: Hex("#3B372F"),
                SunkenBorderEnd: Hex("#6E6759"),
                ButtonGradStart: Hex("#FFFDF7"),
                ButtonGradEnd: Hex("#F3EAD6"),
                ButtonBorderStart: Hex("#2D2A24"),
                ButtonBorderEnd: Hex("#3E3A32"),
                ButtonHoverStart: Hex("#EFE5CF"),
                ButtonHoverEnd: Hex("#E4D8BE"),
                ButtonPressedStart: Hex("#DFD1B4"),
                ButtonPressedEnd: Hex("#D4C4A4"),
                Primary: Hex("#1D4ED8"),
                PrimaryDark: Hex("#1E3A8A"),
                PrimaryLight: Hex("#1D4ED8"),
                AccentCyan: Hex("#1D4ED8"),
                AccentTeal: Hex("#C2410C"),
                AccentBlue: Hex("#2B2A29"),
                PrimaryText: Hex("#23201C"),
                SecondaryText: Hex("#4D4840"),
                MutedText: Hex("#736C61"),
                Selection: Hex("#DBEAFE"),
                Hover: Hex("#EFE5CF"),
                Danger: Hex("#B91C1C"),
                DangerHover: Hex("#991B1B"),
                DangerBg: Hex("#FEE2E2"),
                DangerBorder: Hex("#2D2A24"),
                Success: Hex("#15803D"),
                SuccessHover: Hex("#166534"),
                AccentGradStart: Hex("#1D4ED8"),
                AccentGradEnd: Hex("#2563EB"),
                AccentGradHoverStart: Hex("#1E40AF"),
                AccentGradHoverEnd: Hex("#1D4ED8"),
                AccentForeground: Hex("#FFFDF8")),

            // 14. Tron Tactical (Inspired by INEDI TRON Cyber-HUD Reference)
            ["Tron Tactical"] = new ThemePalette(
                IsDark: true,
                AppBg: Hex("#02060C"),
                HeaderBg: Hex("#040B17"),
                Card: Hex("#050E1C"),
                CardBorder: Hex("#0088FF"),
                SurfaceDark: Hex("#030812"),
                BorderColor: Hex("#0A4D7A"),
                ToolbarBg: Hex("#040B16"),
                CardGradStart: Hex("#071428"),
                CardGradEnd: Hex("#030914"),
                CardBorderGradStart: Hex("#00B4FF"),
                CardBorderGradEnd: Hex("#FF7A00"),
                SunkenBg: Hex("#02050A"),
                SunkenBorderStart: Hex("#0088CC"),
                SunkenBorderEnd: Hex("#0A2A4A"),
                ButtonGradStart: Hex("#081930"),
                ButtonGradEnd: Hex("#040D1C"),
                ButtonBorderStart: Hex("#00B4FF"),
                ButtonBorderEnd: Hex("#FF7A00"),
                ButtonHoverStart: Hex("#0D2645"),
                ButtonHoverEnd: Hex("#06162B"),
                ButtonPressedStart: Hex("#020710"),
                ButtonPressedEnd: Hex("#051224"),
                Primary: Hex("#00B4FF"),
                PrimaryDark: Hex("#031830"),
                PrimaryLight: Hex("#60C5FF"),
                AccentCyan: Hex("#00B4FF"),
                AccentTeal: Hex("#FF8800"),
                AccentBlue: Hex("#0284C7"),
                PrimaryText: Hex("#F0F8FF"),
                SecondaryText: Hex("#7DD3FC"),
                MutedText: Hex("#4D84AA"),
                Selection: Hex("#082442"),
                Hover: Hex("#071C36"),
                Danger: Hex("#FF6B2B"),
                DangerHover: Hex("#EA580C"),
                DangerBg: Hex("#240E06"),
                DangerBorder: Hex("#C2410C"),
                Success: Hex("#00E5FF"),
                SuccessHover: Hex("#00B4D8"),
                AccentGradStart: Hex("#00A8FF"),
                AccentGradEnd: Hex("#FF7A00"),
                AccentGradHoverStart: Hex("#38BDF8"),
                AccentGradHoverEnd: Hex("#FF9E3D"),
                AccentForeground: Hex("#02060C"))
        };

        public static event Action? ThemeChanged;

        public static string CurrentTheme { get; private set; } = "Grand Theft Auto";

        public static bool IsCurrentThemeDark { get; private set; } = true;

        public static void ApplyTheme(string? themeName)
        {
            string resolvedName = ResolveThemeName(themeName);
            CurrentTheme = resolvedName;

            var palette = Palettes[resolvedName];
            IsCurrentThemeDark = palette.IsDark;
            bool isGta = resolvedName.Equals("Grand Theft Auto", StringComparison.OrdinalIgnoreCase);
            bool isCyberpunk = resolvedName.Equals("Cyberpunk 2077", StringComparison.OrdinalIgnoreCase);
            bool isMw = resolvedName.Equals("Modern Warfare", StringComparison.OrdinalIgnoreCase);
            bool isF1 = resolvedName.Equals("F1 Telemetry", StringComparison.OrdinalIgnoreCase);

            SetSolid("AppBgBrush", palette.AppBg);
            SetSolid("HeaderBgBrush", palette.HeaderBg);
            SetSolid("CardBrush", palette.Card);
            SetSolid("CardBorderBrush", palette.CardBorder);
            SetSolid("SurfaceDarkBrush", palette.SurfaceDark);
            SetSolid("BorderColorBrush", palette.BorderColor);
            SetSolid("ToolbarBgBrush", palette.ToolbarBg);

            SetLinear("NeumorphicCardBrush", palette.CardGradStart, palette.CardGradEnd);
            SetLinear("NeumorphicCardBorderBrush", palette.CardBorderGradStart, palette.CardBorderGradEnd);

            SetSolid("NeumorphicSunkenBrush", palette.SunkenBg);
            SetLinear("NeumorphicSunkenBorderBrush", palette.SunkenBorderStart, palette.SunkenBorderEnd);

            SetLinear("NeumorphicButtonBrush", palette.ButtonGradStart, palette.ButtonGradEnd);
            SetLinear("NeumorphicButtonBorderBrush", palette.ButtonBorderStart, palette.ButtonBorderEnd);
            SetLinear("NeumorphicButtonHoverBrush", palette.ButtonHoverStart, palette.ButtonHoverEnd);
            SetLinear("NeumorphicButtonPressedBrush", palette.ButtonPressedStart, palette.ButtonPressedEnd);
            SetLinear("NeumorphicButtonPressedBorderBrush", palette.SunkenBorderStart, palette.SunkenBorderEnd);

            SetSolid("PrimaryBrush", palette.Primary);
            SetSolid("PrimaryDarkBrush", palette.PrimaryDark);
            SetSolid("PrimaryLightBrush", palette.PrimaryLight);
            SetSolid("AccentCyanBrush", palette.AccentCyan);
            SetSolid("AccentTealBrush", palette.AccentTeal);
            SetSolid("AccentBlueBrush", palette.AccentBlue);

            SetSolid("PrimaryTextBrush", palette.PrimaryText);
            SetSolid("SecondaryTextBrush", palette.SecondaryText);
            SetSolid("MutedTextBrush", palette.MutedText);

            SetSolid("SelectionBrush", palette.Selection);
            SetSolid("HoverBrush", palette.Hover);

            SetSolid("DangerBrush", palette.Danger);
            SetSolid("DangerHoverBrush", palette.DangerHover);
            SetSolid("DangerBgBrush", palette.DangerBg);
            SetSolid("DangerBorderBrush", palette.DangerBorder);

            SetSolid("SuccessBrush", palette.Success);
            SetSolid("SuccessHoverBrush", palette.SuccessHover);

            if (isGta)
                SetTriGradient("AccentGradientBrush", Hex("#4ADE80"), Hex("#22C55E"), Hex("#14B8A6"));
            else if (isCyberpunk)
                SetTriGradient("AccentGradientBrush", Hex("#FCEE09"), Hex("#F59E0B"), Hex("#00E5FF"));
            else if (isMw)
                SetTriGradient("AccentGradientBrush", Hex("#39FF14"), Hex("#22C55E"), Hex("#D9A05B"));
            else if (isF1)
                SetTriGradient("AccentGradientBrush", Hex("#E10600"), Hex("#A855F7"), Hex("#00D2BE"));
            else
                SetLinear("AccentGradientBrush", palette.AccentGradStart, palette.AccentGradEnd);

            SetLinear("AccentGradientHoverBrush", palette.AccentGradHoverStart, palette.AccentGradHoverEnd);
            SetSolid("AccentForegroundBrush", palette.AccentForeground);

            if (Application.Current != null)
            {
                bool isSketch = resolvedName.Equals("Sketchbook Ink", StringComparison.OrdinalIgnoreCase);
                bool isGameHud = isGta || isCyberpunk || isMw || isF1;
                bool isHud = isGameHud
                          || resolvedName.Equals("Tron Tactical", StringComparison.OrdinalIgnoreCase);

                SetSolid("HudBracketBrush", isHud ? palette.AccentCyan : Colors.Transparent);
                Application.Current.Resources["GameAccentStripeVisibility"] = isGameHud ? Visibility.Visible : Visibility.Collapsed;
                if (isCyberpunk)
                    SetTriGradient("GameAccentStripeBrush", Hex("#FCEE09"), Hex("#FF003C"), Hex("#00F0FF"));
                else if (isMw)
                    SetTriGradient("GameAccentStripeBrush", Hex("#22C55E"), Hex("#39FF14"), Hex("#D9A05B"));
                else if (isF1)
                    SetTriGradient("GameAccentStripeBrush", Hex("#E10600"), Hex("#A855F7"), Hex("#00D2BE"));
                else
                    SetTriGradient("GameAccentStripeBrush", Hex("#22C55E"), Hex("#FACC15"), Hex("#38BDF8"));

                SetSolid("DataGridBgBrush", palette.Card);
                SetSolid("DataGridRowBgBrush", palette.Card);
                SetSolid("DataGridAltRowBgBrush", palette.ToolbarBg);
                Application.Current.Resources["DataGridSelectedBorderThickness"] = new Thickness(
                    isGameHud ? 1.5 : 2.0,
                    isGameHud ? 1.5 : 0.0,
                    isGameHud ? 1.5 : 0.0,
                    isGameHud ? 1.5 : 0.0);

                Application.Current.Resources["AppFontFamily"] = new FontFamily(isSketch ? "Ink Free, Segoe Print, Segoe UI" : "Segoe UI");
                Application.Current.Resources["DisplayFontFamily"] = new FontFamily(
                    isSketch ? "Ink Free, Segoe Print, Segoe UI"
                             : (isHud ? "Bahnschrift SemiBold, Segoe UI" : "Segoe UI"));
                Application.Current.Resources["CardStrokeThickness"] = new Thickness(isSketch ? 2.0 : 1.0);
                Application.Current.Resources["ButtonStrokeThickness"] = new Thickness(isSketch ? 1.6 : 1.0);
                Application.Current.Resources["CardCornerRadius"] = new CornerRadius(isHud ? 4 : 14);
                Application.Current.Resources["SunkenCornerRadius"] = new CornerRadius(isHud ? 3 : 10);
                Application.Current.Resources["ButtonCornerRadius"] = new CornerRadius(isHud ? 3 : 8);
                Application.Current.Resources["PillCornerRadius"] = new CornerRadius(isHud ? 3 : 14);
            }

            UpdateWindowTitlebars(palette.IsDark);
            ThemeChanged?.Invoke();
        }

        public static string ResolveThemeName(string? themeName)
        {
            if (string.IsNullOrWhiteSpace(themeName))
                return "Grand Theft Auto";

            if (themeName.Equals("Nordic Style", StringComparison.OrdinalIgnoreCase))
                return "Nordic Steel";

            if (Palettes.ContainsKey(themeName))
                return themeName;

            return "Grand Theft Auto";
        }

        public static void ApplyWindowTitlebarTheme(Window window)
        {
            try
            {
                var handle = new WindowInteropHelper(window).Handle;
                if (handle != IntPtr.Zero)
                {
                    int darkMode = IsCurrentThemeDark ? 1 : 0;
                    if (DwmSetWindowAttribute(handle, 20, ref darkMode, sizeof(int)) != 0)
                    {
                        DwmSetWindowAttribute(handle, 19, ref darkMode, sizeof(int));
                    }
                }
            }
            catch
            {
                // Silently ignore on unsupported Windows builds
            }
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

        private static Color Hex(string hex) => (Color)ColorConverter.ConvertFromString(hex);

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

        private static void SetTriGradient(string key, Color start, Color middle, Color end)
        {
            if (Application.Current == null) return;
            var gradient = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 0),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(start, 0.0),
                    new GradientStop(middle, 0.52),
                    new GradientStop(end, 1.0)
                }
            };
            gradient.Freeze();
            Application.Current.Resources[key] = gradient;
        }
    }
}
