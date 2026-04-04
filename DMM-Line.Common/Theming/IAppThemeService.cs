namespace DMM_Line.Common.Theming
{
    public interface IAppThemeService
    {
        AppThemeOption CurrentTheme { get; }

        void SetTheme(AppThemeOption theme);
    }
}
