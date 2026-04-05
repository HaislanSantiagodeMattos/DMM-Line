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
                    ["InstrumentsSubtitle"] = "Configuração inicial dos multímetros suportados para comunicação e identificação.",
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
                    ["InstrumentsHpRateValue"] = "Single / Trigger",
                    ["InstrumentsHpStatus"] = "Pronto para configurar o endereço GPIB e iniciar a detecção do instrumento.",
                    ["InstrumentsHpRemoteMode"] = "Habilitar modo remoto",
                    ["InstrumentsHpReadOnTrigger"] = "Ler por trigger externo",
                    ["AcquisitionTitle"] = "Aquisição",
                    ["AcquisitionSubtitle"] = "Configuração da coleta em tempo real e monitoramento do ensaio atual.",
                    ["AcquisitionDisplayTitle"] = "Leitura instantânea",
                    ["AcquisitionDisplayMode"] = "VDC",
                    ["AcquisitionDisplayRange"] = "Auto Range",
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
                    ["AcquisitionSamplesLabel"] = "Amostras",
                    ["AcquisitionSaveRawLabel"] = "Salvar amostras brutas",
                    ["AcquisitionHistogramLabel"] = "Atualizar histograma",
                    ["AcquisitionPauseButton"] = "Pausar",
                    ["AcquisitionStopButton"] = "Parar",
                    ["AcquisitionChartTitle"] = "Análise gráfica",
                    ["AcquisitionChartSubtitle"] = "Acompanhe a curva principal e o histograma da aquisição em andamento.",
                    ["AcquisitionSignalTab"] = "Gráfico cartesiano",
                    ["AcquisitionHistogramTab"] = "Histograma",
                    ["AcquisitionPlotPlaceholder"] = "ScottPlot: série temporal",
                    ["AcquisitionHistogramPlaceholder"] = "ScottPlot: distribuição / histograma",
                    ["TestsTitle"] = "Ensaios",
                    ["TestsSubtitle"] = "Histórico de execuções, revisão dos dados e reaproveitamento de configurações.",
                    ["ReportsTitle"] = "Relatórios",
                    ["ReportsSubtitle"] = "Emissão e exportação de relatórios consolidados dos ensaios realizados.",
                    ["SettingsTitle"] = "Configuração",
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
                    ["InstrumentsSubtitle"] = "Initial setup of supported multimeters for communication and identification.",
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
                    ["InstrumentsHantekValidateIdn"] = "Validate *IDN? on connection",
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
                    ["AcquisitionDisplayRange"] = "Auto Range",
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
                    ["AcquisitionFunctionVoltageDc"] = "Voltage DC",
                    ["AcquisitionFunctionVoltageAc"] = "Voltage AC",
                    ["AcquisitionFunctionResistance"] = "Resistance",
                    ["AcquisitionFunctionCurrentDc"] = "Current DC",
                    ["AcquisitionRangeAuto"] = "Automatic",
                    ["AcquisitionNplcDefault"] = "10 PLC",
                    ["AcquisitionTriggerImmediate"] = "Immediate",
                    ["AcquisitionTriggerExternal"] = "External",
                    ["AcquisitionControlTitle"] = "Acquisition control",
                    ["AcquisitionPeriodLabel"] = "Acquisition period",
                    ["AcquisitionSamplingLabel"] = "Sampling rate",
                    ["AcquisitionElapsedLabel"] = "Stopwatch",
                    ["AcquisitionSamplesLabel"] = "Samples",
                    ["AcquisitionSaveRawLabel"] = "Save raw samples",
                    ["AcquisitionHistogramLabel"] = "Update histogram",
                    ["AcquisitionPauseButton"] = "Pause",
                    ["AcquisitionStopButton"] = "Stop",
                    ["AcquisitionChartTitle"] = "Graph analysis",
                    ["AcquisitionChartSubtitle"] = "Monitor the main curve and histogram of the current acquisition.",
                    ["AcquisitionSignalTab"] = "Cartesian plot",
                    ["AcquisitionHistogramTab"] = "Histogram",
                    ["AcquisitionPlotPlaceholder"] = "ScottPlot: time series",
                    ["AcquisitionHistogramPlaceholder"] = "ScottPlot: distribution / histogram",
                    ["TestsTitle"] = "Tests",
                    ["TestsSubtitle"] = "Execution history, data review, and configuration reuse.",
                    ["ReportsTitle"] = "Reports",
                    ["ReportsSubtitle"] = "Issuing and exporting consolidated reports for completed runs.",
                    ["SettingsTitle"] = "Settings",
                    ["SettingsSubtitle"] = "General application preferences, including language and visual behavior.",
                    ["LanguageTitle"] = "Application language",
                    ["LanguageDescription"] = "Select the language used by the interface.",
                    ["LanguageRestartWarning"] = "After changing the language, close and reopen the application to fully apply the interface.",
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
