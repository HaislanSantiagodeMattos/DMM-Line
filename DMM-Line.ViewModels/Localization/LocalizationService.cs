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
                    ["NavTests"] = "Análise",
                    ["NavReports"] = "Relatórios",
                    ["NavSettings"] = "Configurações",
                    ["ShellSubtitle"] = "Coleta, acompanhamento e rastreabilidade de medições.",

                    ["HomeTitle"] = "Home",
                    ["HomeSubtitle"] = "Visão geral do sistema para acompanhar o estado da bancada.",
                    ["HomeCard1Title"] = "Conectividade",
                    ["HomeCard1Body"] = "Resumo do estado dos instrumentos e dos barramentos de comunicação.",
                    ["HomeCard2Title"] = "Aquisição",
                    ["HomeCard2Body"] = "Status rápido da coleta, intervalo configurado e última leitura válida.",
                    ["HomeCard3Title"] = "Rastreabilidade",
                    ["HomeCard3Body"] = "Acesso rápido ao histórico de análises e aos relatórios gerados.",

                    ["InstrumentsTitle"] = "Instrumentos",
                    ["InstrumentsSubtitle"] = "Configuração de conexão dos multímetros suportados para comunicação e identificação.",
                    ["InstrumentsCardCommunicationTitle"] = "Comunicação",
                    ["InstrumentsCardConnectionTitle"] = "Conexão",
                    ["InstrumentsCardConfigurationTitle"] = "Configuração inicial",
                    ["InstrumentsCardConnectButton"] = "Conectar",
                    ["InstrumentsCardDisconnectButton"] = "Desconectar",
                    ["InstrumentsCardDetectButton"] = "Detectar",
                    ["InstrumentsCardApplyButton"] = "Aplicar",
                    ["InstrumentsHantekSummary"] = "Multímetro de bancada com interface USB e leitura SCPI para aquisição automatizada.",
                    ["InstrumentsHantekInterfaceLabel"] = "Interface",
                    ["InstrumentsHantekAddressLabel"] = "Recurso VISA",
                    ["InstrumentsHantekRateLabel"] = "Taxa de aquisição",
                    ["InstrumentsHantekInterfaceValue"] = "USB",
                    ["InstrumentsHantekAddressValue"] = "USB0::0x0000::0x0000::INSTR",
                    ["InstrumentsHantekRateValue"] = "2 leituras/s",
                    ["InstrumentsHantekStatus"] = "Pronto para configurar a interface USB e iniciar a detecção do instrumento.",
                    ["InstrumentsHantekAutoReconnect"] = "Reconectar automaticamente",
                    ["InstrumentsHantekValidateIdn"] = "Validar *IDN? na conexão",
                    ["InstrumentsHpSummary"] = "Multímetro HP via GPIB para integração com medições legadas e rotinas de bancada.",
                    ["InstrumentsHpInterfaceLabel"] = "Interface",
                    ["InstrumentsHpAddressLabel"] = "Endereço GPIB",
                    ["InstrumentsHpRateLabel"] = "Modo de leitura",
                    ["InstrumentsHpInterfaceValue"] = "GPIB",
                    ["InstrumentsHpAddressValue"] = "GPIB0::22::INSTR",
                    ["InstrumentsHpRateValue"] = "Única / Trigger",
                    ["InstrumentsHpStatus"] = "Pronto para configurar o endereço GPIB e iniciar a detecção do instrumento.",
                    ["InstrumentsHpRemoteMode"] = "Habilitar modo remoto",
                    ["InstrumentsHpReadOnTrigger"] = "Ler por trigger externo",

                    ["AcquisitionTitle"] = "Aquisição",
                    ["AcquisitionSubtitle"] = "Configuração da coleta em tempo real e monitoramento do ensaio atual.",
                    ["AcquisitionDisplayTitle"] = "Leitura instantânea",
                    ["AcquisitionDisplayMode"] = "VDC",
                    ["AcquisitionDisplayRange"] = "Faixa automática",
                    ["AcquisitionDisplayStatus"] = "Instrumento pronto",
                    ["AcquisitionDisplayUnit"] = "V",
                    ["AcquisitionMeterConfigTitle"] = "Configuração do multímetro",
                    ["AcquisitionFunctionLabel"] = "Função",
                    ["AcquisitionRangeLabel"] = "Faixa",
                    ["AcquisitionNplcLabel"] = "NPLC / velocidade",
                    ["AcquisitionTriggerLabel"] = "Trigger",
                    ["AcquisitionAutoZeroLabel"] = "Habilitar Auto Zero",
                    ["AcquisitionApplyConfigButton"] = "Aplicar configuração",
                    ["AcquisitionSingleReadButton"] = "Ler uma vez",
                    ["AcquisitionStartButton"] = "Iniciar aquisição",
                    ["AcquisitionFunctionVoltageDc"] = "Tensão DC",
                    ["AcquisitionFunctionVoltageAc"] = "Tensão AC",
                    ["AcquisitionFunctionResistance"] = "Resistência",
                    ["AcquisitionFunctionCurrentDc"] = "Corrente DC",
                    ["AcquisitionRangeAuto"] = "Automática",
                    ["AcquisitionNplcDefault"] = "10 PLC",
                    ["AcquisitionTriggerImmediate"] = "Imediato",
                    ["AcquisitionTriggerExternal"] = "Externo",
                    ["AcquisitionControlTitle"] = "Controle da aquisição",
                    ["AcquisitionPeriodLabel"] = "Período da coleta",
                    ["AcquisitionSamplingLabel"] = "Taxa de amostragem",
                    ["AcquisitionElapsedLabel"] = "Cronômetro",
                    ["AcquisitionSaveRawLabel"] = "Salvar amostras brutas",
                    ["AcquisitionPauseButton"] = "Pausar",
                    ["AcquisitionStopButton"] = "Parar",
                    ["AcquisitionChartTitle"] = "Análise gráfica",
                    ["AcquisitionSignalTab"] = "Gráfico cartesiano",
                    ["AcquisitionPlotPlaceholder"] = "ScottPlot: série temporal",

                    ["TestsTitle"] = "Análise",
                    ["TestsSubtitle"] = "Leitura analítica da aquisição com máximos, mínimos, médias e medições entre cursores.",
                    ["ReportsTitle"] = "Relatórios",
                    ["ReportsSubtitle"] = "Emissão e exportação de relatórios consolidados dos ensaios realizados.",

                    ["SettingsTitle"] = "Configurações",
                    ["SettingsSubtitle"] = "Preferências gerais da aplicação, incluindo idioma e comportamento visual.",
                    ["LanguageTitle"] = "Idioma da aplicação",
                    ["LanguageDescription"] = "Selecione o idioma que será usado na interface.",
                    ["LanguageRestartWarning"] = "Após alterar o idioma, feche e abra a aplicação para aplicar toda a interface corretamente.",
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
                    ["NavTests"] = "Analysis",
                    ["NavReports"] = "Reports",
                    ["NavSettings"] = "Settings",
                    ["ShellSubtitle"] = "Measurement capture, monitoring, and traceability.",

                    ["HomeTitle"] = "Home",
                    ["HomeSubtitle"] = "System overview for monitoring the bench status.",
                    ["HomeCard1Title"] = "Connectivity",
                    ["HomeCard1Body"] = "Summary of instrument status and communication buses.",
                    ["HomeCard2Title"] = "Acquisition",
                    ["HomeCard2Body"] = "Quick status of the capture flow, configured interval, and latest valid reading.",
                    ["HomeCard3Title"] = "Traceability",
                    ["HomeCard3Body"] = "Quick access to analysis history and generated reports.",

                    ["InstrumentsTitle"] = "Instruments",
                    ["InstrumentsSubtitle"] = "Connection setup for supported multimeters used for communication and identification.",
                    ["InstrumentsCardCommunicationTitle"] = "Communication",
                    ["InstrumentsCardConnectionTitle"] = "Connection",
                    ["InstrumentsCardConfigurationTitle"] = "Initial setup",
                    ["InstrumentsCardConnectButton"] = "Connect",
                    ["InstrumentsCardDisconnectButton"] = "Disconnect",
                    ["InstrumentsCardDetectButton"] = "Detect",
                    ["InstrumentsCardApplyButton"] = "Apply",
                    ["InstrumentsHantekSummary"] = "Bench multimeter with USB interface and SCPI readings for automated acquisition.",
                    ["InstrumentsHantekInterfaceLabel"] = "Interface",
                    ["InstrumentsHantekAddressLabel"] = "VISA resource",
                    ["InstrumentsHantekRateLabel"] = "Acquisition rate",
                    ["InstrumentsHantekInterfaceValue"] = "USB",
                    ["InstrumentsHantekAddressValue"] = "USB0::0x0000::0x0000::INSTR",
                    ["InstrumentsHantekRateValue"] = "2 readings/s",
                    ["InstrumentsHantekStatus"] = "Ready to configure the USB interface and start instrument detection.",
                    ["InstrumentsHantekAutoReconnect"] = "Reconnect automatically",
                    ["InstrumentsHantekValidateIdn"] = "Validate *IDN? during connection",
                    ["InstrumentsHpSummary"] = "HP multimeter over GPIB for legacy measurement integration and bench routines.",
                    ["InstrumentsHpInterfaceLabel"] = "Interface",
                    ["InstrumentsHpAddressLabel"] = "GPIB address",
                    ["InstrumentsHpRateLabel"] = "Read mode",
                    ["InstrumentsHpInterfaceValue"] = "GPIB",
                    ["InstrumentsHpAddressValue"] = "GPIB0::22::INSTR",
                    ["InstrumentsHpRateValue"] = "Single / Trigger",
                    ["InstrumentsHpStatus"] = "Ready to configure the GPIB address and start instrument detection.",
                    ["InstrumentsHpRemoteMode"] = "Enable remote mode",
                    ["InstrumentsHpReadOnTrigger"] = "Read on external trigger",

                    ["AcquisitionTitle"] = "Acquisition",
                    ["AcquisitionSubtitle"] = "Real-time capture setup and monitoring of the current run.",
                    ["AcquisitionDisplayTitle"] = "Instant reading",
                    ["AcquisitionDisplayMode"] = "VDC",
                    ["AcquisitionDisplayRange"] = "Auto range",
                    ["AcquisitionDisplayStatus"] = "Instrument ready",
                    ["AcquisitionDisplayUnit"] = "V",
                    ["AcquisitionMeterConfigTitle"] = "Meter configuration",
                    ["AcquisitionFunctionLabel"] = "Function",
                    ["AcquisitionRangeLabel"] = "Range",
                    ["AcquisitionNplcLabel"] = "NPLC / speed",
                    ["AcquisitionTriggerLabel"] = "Trigger",
                    ["AcquisitionAutoZeroLabel"] = "Enable Auto Zero",
                    ["AcquisitionApplyConfigButton"] = "Apply configuration",
                    ["AcquisitionSingleReadButton"] = "Read once",
                    ["AcquisitionStartButton"] = "Start acquisition",
                    ["AcquisitionFunctionVoltageDc"] = "DC voltage",
                    ["AcquisitionFunctionVoltageAc"] = "AC voltage",
                    ["AcquisitionFunctionResistance"] = "Resistance",
                    ["AcquisitionFunctionCurrentDc"] = "DC current",
                    ["AcquisitionRangeAuto"] = "Automatic",
                    ["AcquisitionNplcDefault"] = "10 PLC",
                    ["AcquisitionTriggerImmediate"] = "Immediate",
                    ["AcquisitionTriggerExternal"] = "External",
                    ["AcquisitionControlTitle"] = "Acquisition control",
                    ["AcquisitionPeriodLabel"] = "Acquisition period",
                    ["AcquisitionSamplingLabel"] = "Sampling rate",
                    ["AcquisitionElapsedLabel"] = "Stopwatch",
                    ["AcquisitionSaveRawLabel"] = "Save raw samples",
                    ["AcquisitionPauseButton"] = "Pause",
                    ["AcquisitionStopButton"] = "Stop",
                    ["AcquisitionChartTitle"] = "Graph analysis",
                    ["AcquisitionSignalTab"] = "Cartesian plot",
                    ["AcquisitionPlotPlaceholder"] = "ScottPlot: time series",

                    ["TestsTitle"] = "Analysis",
                    ["TestsSubtitle"] = "Analytical view of the acquisition with maxima, minima, averages, and cursor-to-cursor measurements.",
                    ["ReportsTitle"] = "Reports",
                    ["ReportsSubtitle"] = "Generate and export consolidated reports from completed runs.",

                    ["SettingsTitle"] = "Settings",
                    ["SettingsSubtitle"] = "General application preferences, including language and visual behavior.",
                    ["LanguageTitle"] = "Application language",
                    ["LanguageDescription"] = "Select the language used by the interface.",
                    ["LanguageRestartWarning"] = "After changing the language, close and reopen the application to fully apply the interface.",
                    ["ThemeTitle"] = "Application theme",
                    ["ThemeDescription"] = "Select between the light and dark themes.",
                    ["ThemeLight"] = "Light",
                    ["ThemeDark"] = "Dark",
                    ["PlaceholderHeadline"] = "Area under preparation",
                    ["PlaceholderBody"] = "This module is already connected to the MVVM shell and ready for functional implementation."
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
