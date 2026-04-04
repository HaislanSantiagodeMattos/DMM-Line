using System.Windows;

namespace DMM_Line
{
    public partial class App : Application
    {
        private async void Application_Startup(object sender, StartupEventArgs e)
        {
            SplashScreenWindow splashScreenWindow = new();
            splashScreenWindow.Show();

            await Task.Delay(1800);

            MainWindow mainWindow = new();
            MainWindow = mainWindow;
            mainWindow.Show();

            splashScreenWindow.Close();
        }
    }
}
