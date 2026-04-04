using System.Windows;
using DMM_Line.ViewModels;
using DMM_Line.ViewModels.Localization;

namespace DMM_Line
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            DataContext = new MainWindowViewModel(new LocalizationService(), new AppThemeService());
        }
    }
}
