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
                SetLogo(resources, "pack://application:,,,/DMM-Line;component/Assets/Images/Logo_450_dark.png");
                return;
            }

            SetBrush(resources, "ShellWindowBackgroundBrush", "#FFF3F6FB");
            SetBrush(resources, "ShellPaneBackgroundBrush", "#FFF5F5F5");
            SetBrush(resources, "ShellPaneBorderBrush", "#FFD9D9D9");
            SetBrush(resources, "ShellPrimaryForegroundBrush", "#FF1A237E");
            SetBrush(resources, "ShellSecondaryForegroundBrush", "#AA000000");
            SetBrush(resources, "ShellContentBackgroundBrush", "#FFF7FAFC");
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
