using System.Text.Json;
using DMM_Line.Common.Theming;
using DMM_Line.ViewModels.Localization;

namespace DMM_Line.ViewModels.Services
{
    public interface IAppSettingsService
    {
        AppSettings Load();

        void Save(AppSettings settings);
    }

    public sealed class AppSettingsService : IAppSettingsService
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true
        };

        private readonly string _settingsFilePath;

        public AppSettingsService()
        {
            string appDataDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "DMM-Line");
            _settingsFilePath = Path.Combine(appDataDirectory, "appsettings.json");
        }

        public AppSettings Load()
        {
            try
            {
                if (!File.Exists(_settingsFilePath))
                {
                    return AppSettings.Default;
                }

                string json = File.ReadAllText(_settingsFilePath);
                AppSettings? settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                return settings ?? AppSettings.Default;
            }
            catch
            {
                return AppSettings.Default;
            }
        }

        public void Save(AppSettings settings)
        {
            string? directoryPath = Path.GetDirectoryName(_settingsFilePath);
            if (!string.IsNullOrWhiteSpace(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }

            string json = JsonSerializer.Serialize(settings, JsonOptions);
            File.WriteAllText(_settingsFilePath, json);
        }
    }

    public sealed record AppSettings(
        AppLanguage Language,
        AppThemeOption Theme,
        HpPowerLineFrequency Hp3478APowerLineFrequency,
        bool SimulationModeEnabled,
        string Ty720SerialPort)
    {
        public static AppSettings Default { get; } = new(
            AppLanguage.PortugueseBrazil,
            AppThemeOption.Light,
            HpPowerLineFrequency.Hz60,
            false,
            "COM3");
    }
}
