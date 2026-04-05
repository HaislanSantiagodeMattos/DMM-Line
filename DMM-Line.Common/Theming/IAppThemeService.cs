namespace DMM_Line.Common.Theming
{
    public interface IAppThemeService
    {
        AppThemeOption CurrentTheme { get; }

        event EventHandler<AppThemeOption>? ThemeChanged;

        void SetTheme(AppThemeOption theme);
    }
}
