using DMM_Line.ViewModels.Localization;

namespace DMM_Line.ViewModels.Pages
{
    public sealed class TestsViewModel : LocalizedViewModelBase
    {
        public TestsViewModel(LocalizationService localizationService)
            : base(localizationService)
        {
        }

        public string Title => T("TestsTitle");

        public string Subtitle => T("TestsSubtitle");

        public string PlaceholderHeadline => T("PlaceholderHeadline");

        public string PlaceholderBody => T("PlaceholderBody");

        protected override void OnLanguageChanged()
        {
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(Subtitle));
            OnPropertyChanged(nameof(PlaceholderHeadline));
            OnPropertyChanged(nameof(PlaceholderBody));
        }
    }
}
