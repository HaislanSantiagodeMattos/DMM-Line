using System.Globalization;

namespace DMM_Line.ViewModels.Localization
{
    public sealed class LocalizationService
    {
        private readonly Dictionary<AppLanguage, IReadOnlyDictionary<string, string>> _translations =
            new()
            {
                [AppLanguage.PortugueseBrazil] = new Dictionary<string, string>
                {
                    ["NavHome"] = "Home",
                    ["NavInstruments"] = "Instrumentos",
                    ["NavAcquisition"] = "Aquisição",
                    ["NavTests"] = "Ensaios",
                    ["NavReports"] = "Relatórios",
                    ["NavSettings"] = "Configuração",
                    ["ShellSubtitle"] = "Coleta, acompanhamento e rastreabilidade de medições.",
                    ["HomeTitle"] = "Home",
                    ["HomeSubtitle"] = "Visão geral do sistema para acompanhar o estado da bancada.",
                    ["HomeCard1Title"] = "Conectividade",
                    ["HomeCard1Body"] = "Resumo do estado dos instrumentos e dos barramentos de comunicação.",
                    ["HomeCard2Title"] = "Aquisição",
                    ["HomeCard2Body"] = "Status rápido da coleta, intervalo configurado e última leitura válida.",
                    ["HomeCard3Title"] = "Rastreabilidade",
                    ["HomeCard3Body"] = "Acesso rápido ao histórico de ensaios e aos relatórios gerados.",
                    ["InstrumentsTitle"] = "Instrumentos",
                    ["InstrumentsSubtitle"] = "Descoberta, conexão e identificação dos multímetros suportados.",
                    ["AcquisitionTitle"] = "Aquisição",
                    ["AcquisitionSubtitle"] = "Configuração da coleta em tempo real e monitoramento do ensaio atual.",
                    ["TestsTitle"] = "Ensaios",
                    ["TestsSubtitle"] = "Histórico de execuções, revisão dos dados e reaproveitamento de configurações.",
                    ["ReportsTitle"] = "Relatórios",
                    ["ReportsSubtitle"] = "Emissão e exportação de relatórios consolidados dos ensaios realizados.",
                    ["SettingsTitle"] = "Configuração",
                    ["SettingsSubtitle"] = "Preferências gerais da aplicação, incluindo idioma e comportamento visual.",
                    ["LanguageTitle"] = "Idioma da aplicação",
                    ["LanguageDescription"] = "Selecione o idioma que será usado na interface.",
                    ["ThemeTitle"] = "Tema da aplicação",
                    ["ThemeDescription"] = "Selecione entre tema claro e tema escuro.",
                    ["ThemeLight"] = "Claro",
                    ["ThemeDark"] = "Escuro",
                    ["PlaceholderHeadline"] = "Área em preparação",
                    ["PlaceholderBody"] = "Este módulo já está conectado ao shell MVVM e pronto para receber a implementação funcional."
                },
                [AppLanguage.English] = new Dictionary<string, string>
                {
                    ["NavHome"] = "Home",
                    ["NavInstruments"] = "Instruments",
                    ["NavAcquisition"] = "Acquisition",
                    ["NavTests"] = "Tests",
                    ["NavReports"] = "Reports",
                    ["NavSettings"] = "Settings",
                    ["ShellSubtitle"] = "Measurement capture, tracking, and traceability.",
                    ["HomeTitle"] = "Home",
                    ["HomeSubtitle"] = "System overview to monitor the bench status.",
                    ["HomeCard1Title"] = "Connectivity",
                    ["HomeCard1Body"] = "Summary of instrument state and communication buses.",
                    ["HomeCard2Title"] = "Acquisition",
                    ["HomeCard2Body"] = "Quick status of the capture flow, configured interval, and latest valid reading.",
                    ["HomeCard3Title"] = "Traceability",
                    ["HomeCard3Body"] = "Quick access to test history and generated reports.",
                    ["InstrumentsTitle"] = "Instruments",
                    ["InstrumentsSubtitle"] = "Discovery, connection, and identification of supported multimeters.",
                    ["AcquisitionTitle"] = "Acquisition",
                    ["AcquisitionSubtitle"] = "Real-time capture setup and monitoring of the current run.",
                    ["TestsTitle"] = "Tests",
                    ["TestsSubtitle"] = "Execution history, data review, and configuration reuse.",
                    ["ReportsTitle"] = "Reports",
                    ["ReportsSubtitle"] = "Issuing and exporting consolidated reports for completed runs.",
                    ["SettingsTitle"] = "Settings",
                    ["SettingsSubtitle"] = "General application preferences, including language and visual behavior.",
                    ["LanguageTitle"] = "Application language",
                    ["LanguageDescription"] = "Select the language used by the interface.",
                    ["ThemeTitle"] = "Application theme",
                    ["ThemeDescription"] = "Select between light theme and dark theme.",
                    ["ThemeLight"] = "Light",
                    ["ThemeDark"] = "Dark",
                    ["PlaceholderHeadline"] = "Module scaffold",
                    ["PlaceholderBody"] = "This module is already connected to the MVVM shell and is ready for functional implementation."
                }
            };

        private AppLanguage _currentLanguage = AppLanguage.PortugueseBrazil;

        public event EventHandler? LanguageChanged;

        public AppLanguage CurrentLanguage
        {
            get => _currentLanguage;
            set
            {
                if (_currentLanguage == value)
                {
                    return;
                }

                _currentLanguage = value;
                ApplyCulture(value);
                LanguageChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public string Get(string key)
        {
            if (_translations[_currentLanguage].TryGetValue(key, out string? value))
            {
                return value;
            }

            return key;
        }

        private static void ApplyCulture(AppLanguage language)
        {
            CultureInfo culture = language == AppLanguage.PortugueseBrazil
                ? new CultureInfo("pt-BR")
                : new CultureInfo("en");

            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
        }
    }
}
