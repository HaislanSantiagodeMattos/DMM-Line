using DMM_Line.ViewModels.Localization;

namespace DMM_Line.ViewModels
{
    public abstract class LocalizedViewModelBase : ViewModelBase
    {
        protected LocalizedViewModelBase(LocalizationService localizationService)
        {
            LocalizationService = localizationService;
            LocalizationService.LanguageChanged += HandleLanguageChanged;
        }

        protected LocalizationService LocalizationService { get; }

        protected string T(string key) => LocalizationService.Get(key);

        protected virtual void OnLanguageChanged()
        {
        }

        private void HandleLanguageChanged(object? sender, EventArgs e)
        {
            OnLanguageChanged();
        }
    }
}
