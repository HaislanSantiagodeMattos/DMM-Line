# DMM-Line

[Português (Brasil)](#português-brasil) · [English (US)](#english-us)

![Demonstração do DMM-Line / DMM-Line demo](docs/dmm-line-demo.gif)

## Português (Brasil)

O DMM-Line é um aplicativo Windows para adquirir e analisar medições de multímetros digitais. Com ele, você pode acompanhar as leituras durante um ensaio, salvar os dados em um arquivo `.dmm` e reabrir o ensaio para analisar os resultados e gerar um relatório em PDF.

### Instrumentos e conexões

| Multímetro | Conexão |
| --- | --- |
| HP 3478A | GPIB via VISA |
| Hantek HDM3065 | USB via VISA |
| Yokogawa TY720 | Porta serial (COM) |

Para usar USB ou GPIB, instale um runtime VISA compatível com sua interface. Para experimentar o aplicativo sem um multímetro conectado, ative o modo de simulação nas configurações.

### Executar a partir do código-fonte

No Windows, instale o SDK do .NET indicado em [global.json](global.json) (versão de referência `10.0.201`). Na raiz do repositório, execute o comando abaixo para restaurar as dependências, compilar o projeto e abrir o aplicativo.

```powershell
dotnet run --project DMM-Line/DMM-Line.csproj
```

Para registrar o primeiro ensaio, conecte um multímetro na tela **Instrumentos**, abra **Aquisição**, selecione a função de medição e inicie a coleta. Ao terminar, salve o arquivo `.dmm`. Na tela **Análise**, abra esse arquivo para examinar as leituras.

## English (US)

DMM-Line is a Windows application for collecting and analyzing readings from digital multimeters. You can monitor readings during a test, save them to a `.dmm` file, and reopen the test to review the results and generate a PDF report.

### Instruments and connections

| Multimeter | Connection |
| --- | --- |
| HP 3478A | GPIB via VISA |
| Hantek HDM3065 | USB via VISA |
| Yokogawa TY720 | Serial port (COM) |

For USB or GPIB, install a VISA runtime compatible with your interface. To try the application without connecting a multimeter, enable simulation mode in Settings.

### Run from source

On Windows, install the .NET SDK specified in [global.json](global.json) (baseline version `10.0.201`). From the repository root, run the following command to restore dependencies, build the project, and launch the application.

```powershell
dotnet run --project DMM-Line/DMM-Line.csproj
```

To record your first test, connect a multimeter on the **Instruments** page, open **Acquisition**, select a measurement function, and start collecting readings. When you're finished, save the `.dmm` file. Open it on the **Analysis** page to review the readings.
