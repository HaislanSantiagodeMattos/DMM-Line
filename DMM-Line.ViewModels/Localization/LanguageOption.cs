namespace DMM_Line.ViewModels.Localization
{
    public sealed class LanguageOption
    {
        public LanguageOption(AppLanguage language, string displayName)
        {
            Language = language;
            DisplayName = displayName;
        }

        public AppLanguage Language { get; }

        public string DisplayName { get; }
    }
}
