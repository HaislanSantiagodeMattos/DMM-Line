using DMM_Line.ViewModels.Localization;

namespace DMM_Line.ViewModels.Pages
{
    public sealed class ReportViewModel : LocalizedViewModelBase
    {
        public ReportViewModel(LocalizationService localizationService)
            : base(localizationService)
        {
        }

        public string Title => T("ReportsTitle");

        public string Subtitle => T("ReportsSubtitle");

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
