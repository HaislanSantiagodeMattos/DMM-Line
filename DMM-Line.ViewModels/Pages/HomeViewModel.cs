using DMM_Line.ViewModels.Localization;

namespace DMM_Line.ViewModels.Pages
{
    public sealed class HomeViewModel : LocalizedViewModelBase
    {
        public HomeViewModel(LocalizationService localizationService)
            : base(localizationService)
        {
        }

        public string Title => T("HomeTitle");

        public string Subtitle => T("HomeSubtitle");

        public string Card1Title => T("HomeCard1Title");

        public string Card1Body => T("HomeCard1Body");

        public string Card2Title => T("HomeCard2Title");

        public string Card2Body => T("HomeCard2Body");

        public string Card3Title => T("HomeCard3Title");

        public string Card3Body => T("HomeCard3Body");

        protected override void OnLanguageChanged()
        {
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(Subtitle));
            OnPropertyChanged(nameof(Card1Title));
            OnPropertyChanged(nameof(Card1Body));
            OnPropertyChanged(nameof(Card2Title));
            OnPropertyChanged(nameof(Card2Body));
            OnPropertyChanged(nameof(Card3Title));
            OnPropertyChanged(nameof(Card3Body));
        }
    }
}
