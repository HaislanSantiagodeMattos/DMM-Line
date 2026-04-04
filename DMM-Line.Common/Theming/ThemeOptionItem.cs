namespace DMM_Line.Common.Theming
{
    public sealed class ThemeOptionItem
    {
        public ThemeOptionItem(AppThemeOption theme, string displayName)
        {
            Theme = theme;
            DisplayName = displayName;
        }

        public AppThemeOption Theme { get; }

        public string DisplayName { get; }
    }
}
