using DMM_Line.Common.Theming;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace DMM_Line
{
    public sealed class AppThemeService : IAppThemeService
    {
        public event EventHandler<AppThemeOption>? ThemeChanged;

        public AppThemeService()
        {
            ApplyCustomShellBrushes(CurrentTheme);
        }

        public AppThemeOption CurrentTheme =>
            ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Dark
                ? AppThemeOption.Dark
                : AppThemeOption.Light;

        public void SetTheme(AppThemeOption theme)
        {
            ApplicationThemeManager.Apply(
                theme == AppThemeOption.Dark ? ApplicationTheme.Dark : ApplicationTheme.Light,
                WindowBackdropType.None,
                true);

            ApplyCustomShellBrushes(theme);
            ThemeChanged?.Invoke(this, theme);
        }

        private static void ApplyCustomShellBrushes(AppThemeOption theme)
        {
            ResourceDictionary resources = Application.Current.Resources;

            if (theme == AppThemeOption.Dark)
            {
                SetBrush(resources, "ShellWindowBackgroundBrush", "#FF10141D");
                SetBrush(resources, "ShellPaneBackgroundBrush", "#FF1B2230");
                SetBrush(resources, "ShellPaneBorderBrush", "#FF2E3749");
                SetBrush(resources, "ShellPrimaryForegroundBrush", "#FFE8ECF4");
                SetBrush(resources, "ShellSecondaryForegroundBrush", "#B8E8ECF4");
                SetBrush(resources, "ShellContentBackgroundBrush", "#FF151B26");
                SetBrush(resources, "ShellStatusPanelBackgroundBrush", "#FF243041");
                SetBrush(resources, "ShellTabHeaderBackgroundBrush", "#FF1F2735");
                SetBrush(resources, "ShellTabHeaderHoverBackgroundBrush", "#FF252F3F");
                SetBrush(resources, "ShellTabHeaderSelectedBackgroundBrush", "#FF2B3646");
                SetBrush(resources, "ShellTabHeaderBorderBrush", "#FF3B475B");
                SetBrush(resources, "ShellTabHeaderSelectedBorderBrush", "#FF6F85A9");
                SetBrush(resources, "ShellTabHeaderForegroundBrush", "#FFC7D2E3");
                SetBrush(resources, "ShellTabHeaderSelectedForegroundBrush", "#FFF3F6FB");
                SetLogo(resources, "pack://application:,,,/DMM-Line;component/Assets/Images/Logo_450_dark.png");
                return;
            }

            SetBrush(resources, "ShellWindowBackgroundBrush", "#FFEAF1F8");
            SetBrush(resources, "ShellPaneBackgroundBrush", "#FFF2F6FA");
            SetBrush(resources, "ShellPaneBorderBrush", "#FFD6E0EA");
            SetBrush(resources, "ShellPrimaryForegroundBrush", "#FF1A237E");
            SetBrush(resources, "ShellSecondaryForegroundBrush", "#FF4B5563");
            SetBrush(resources, "ShellContentBackgroundBrush", "#FFF8FAFD");
            SetBrush(resources, "ShellStatusPanelBackgroundBrush", "#FFF0F5FC");
            SetBrush(resources, "ShellTabHeaderBackgroundBrush", "#FFF1F5F9");
            SetBrush(resources, "ShellTabHeaderHoverBackgroundBrush", "#FFE8EEF5");
            SetBrush(resources, "ShellTabHeaderSelectedBackgroundBrush", "#FFF8FAFD");
            SetBrush(resources, "ShellTabHeaderBorderBrush", "#FFD5DEE8");
            SetBrush(resources, "ShellTabHeaderSelectedBorderBrush", "#FF9AAFD6");
            SetBrush(resources, "ShellTabHeaderForegroundBrush", "#FF475569");
            SetBrush(resources, "ShellTabHeaderSelectedForegroundBrush", "#FF1E293B");
            SetLogo(resources, "pack://application:,,,/DMM-Line;component/Assets/Images/Logo_450.png");
        }

        private static void SetBrush(ResourceDictionary resources, string key, string hex)
        {
            if (resources.Contains(key))
            {
                resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            }
        }

        private static void SetLogo(ResourceDictionary resources, string uri)
        {
            if (resources.Contains("ShellLogoImageSource"))
            {
                resources["ShellLogoImageSource"] = new BitmapImage(new Uri(uri, UriKind.Absolute));
            }
        }
    }
}
