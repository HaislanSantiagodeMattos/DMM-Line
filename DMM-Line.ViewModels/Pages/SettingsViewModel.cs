using DMM_Line.Common.Theming;
using DMM_Line.ViewModels.Localization;

namespace DMM_Line.ViewModels.Pages
{
    public sealed class SettingsViewModel : LocalizedViewModelBase
    {
        private readonly IAppThemeService _appThemeService;
        private IReadOnlyList<ThemeOptionItem> _availableThemes;

        public SettingsViewModel(LocalizationService localizationService, IAppThemeService appThemeService)
            : base(localizationService)
        {
            _appThemeService = appThemeService;

            AvailableLanguages =
            [
                new LanguageOption(AppLanguage.PortugueseBrazil, "Português (Brasil)"),
                new LanguageOption(AppLanguage.English, "English")
            ];

            _availableThemes =
            [
                new ThemeOptionItem(AppThemeOption.Light, T("ThemeLight")),
                new ThemeOptionItem(AppThemeOption.Dark, T("ThemeDark"))
            ];
        }

        public IReadOnlyList<LanguageOption> AvailableLanguages { get; }

        public IReadOnlyList<ThemeOptionItem> AvailableThemes
        {
            get => _availableThemes;
            private set => SetProperty(ref _availableThemes, value);
        }

        public AppLanguage SelectedLanguage
        {
            get => LocalizationService.CurrentLanguage;
            set
            {
                if (LocalizationService.CurrentLanguage == value)
                {
                    return;
                }

                LocalizationService.CurrentLanguage = value;
                OnPropertyChanged(nameof(SelectedLanguage));
            }
        }

        public AppThemeOption SelectedTheme
        {
            get => _appThemeService.CurrentTheme;
            set
            {
                if (_appThemeService.CurrentTheme == value)
                {
                    return;
                }

                _appThemeService.SetTheme(value);
                OnPropertyChanged(nameof(SelectedTheme));
            }
        }

        public string Title => T("SettingsTitle");

        public string Subtitle => T("SettingsSubtitle");

        public string LanguageTitle => T("LanguageTitle");

        public string LanguageDescription => T("LanguageDescription");

        public string LanguageRestartWarning => T("LanguageRestartWarning");

        public string ThemeTitle => T("ThemeTitle");

        public string ThemeDescription => T("ThemeDescription");

        protected override void OnLanguageChanged()
        {
            AvailableThemes =
            [
                new ThemeOptionItem(AppThemeOption.Light, T("ThemeLight")),
                new ThemeOptionItem(AppThemeOption.Dark, T("ThemeDark"))
            ];

            OnPropertyChanged(nameof(SelectedLanguage));
            OnPropertyChanged(nameof(SelectedTheme));
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(Subtitle));
            OnPropertyChanged(nameof(LanguageTitle));
            OnPropertyChanged(nameof(LanguageDescription));
            OnPropertyChanged(nameof(LanguageRestartWarning));
            OnPropertyChanged(nameof(ThemeTitle));
            OnPropertyChanged(nameof(ThemeDescription));
        }
    }
}
