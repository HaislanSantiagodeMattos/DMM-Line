using System.Windows;
using DMM_Line.Infrastructure.Instruments;
using DMM_Line.ViewModels;
using DMM_Line.ViewModels.Localization;

namespace DMM_Line
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            LocalizationService localizationService = new();
            AppThemeService themeService = new();
            VisaInstrumentConnectionService instrumentConnectionService = new();
            DataContext = new MainWindowViewModel(localizationService, themeService, instrumentConnectionService);
        }
    }
}
