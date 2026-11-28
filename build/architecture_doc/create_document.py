from pathlib import Path
import re, subprocess, json
from docx import Document
from docx.shared import Cm, Pt, RGBColor
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_CELL_VERTICAL_ALIGNMENT
from PIL import Image, ImageDraw, ImageFont

ROOT=Path(__file__).resolve().parents[2]
WORK=Path(__file__).resolve().parent
ASSETS=WORK/'assets'; ASSETS.mkdir(exist_ok=True)
OUT=ROOT/'docs'/'DMM-Line_Arquitetura_e_Integracoes.docx'
doc=Document()
s=doc.sections[0]
s.page_width=Cm(21); s.page_height=Cm(29.7)
s.top_margin=Cm(1.8); s.bottom_margin=Cm(1.7); s.left_margin=Cm(2); s.right_margin=Cm(2)
s.header_distance=Cm(.7); s.footer_distance=Cm(.7)
for name in ['Normal','Title','Subtitle','Heading 1','Heading 2','Heading 3','Caption']:
    st=doc.styles[name]; st.font.name='Calibri'; st.font.color.rgb=RGBColor(0,0,0)
doc.styles['Normal'].font.size=Pt(10.5)
doc.styles['Normal'].paragraph_format.space_after=Pt(7)
doc.styles['Normal'].paragraph_format.line_spacing=1.1
doc.styles['Title'].font.size=Pt(30)
doc.styles['Heading 1'].font.size=Pt(20)
doc.styles['Heading 2'].font.size=Pt(12.5)
doc.styles['Heading 1'].paragraph_format.space_after=Pt(12)
doc.styles['Heading 2'].paragraph_format.space_before=Pt(11)
doc.styles['Caption'].font.size=Pt(9)
for st in doc.styles:
    for border in list(st.element.iter(qn('w:pBdr'))): border.getparent().remove(border)
lang=OxmlElement('w:lang'); lang.set(qn('w:val'),'pt-BR'); doc.styles['Normal'].element.get_or_add_rPr().append(lang)
header=s.header.paragraphs[0]; header.text='DMM-Line   |   Arquitetura e integrações'; header.runs[0].font.size=Pt(8)
foot=s.footer.paragraphs[0]; foot.alignment=WD_ALIGN_PARAGRAPH.RIGHT
foot.add_run('11 de novembro de 2026   •   ')
field=OxmlElement('w:fldSimple'); field.set(qn('w:instr'),'PAGE'); foot._p.append(field)
for r in foot.runs: r.font.size=Pt(8)
doc.core_properties.title='DMM Line Arquitetura e integrações'
doc.core_properties.subject='Documentação técnica da arquitetura implementada no projeto DMM-Line'
doc.core_properties.author=''
doc.core_properties.keywords='DMM-Line, WPF, MVVM, UML, VISA, SQLite'
pages=[]
def p(text,style=None): return doc.add_paragraph(text,style)
def h(text): doc.add_heading(text,2)
def page(title):
    if pages: doc.add_page_break()
    pages.append(title); doc.add_heading(title,1)
def ref(*paths):
    a=p('Base no código: '+'; '.join(paths)+'.')
    for r in a.runs:r.font.size=Pt(8);r.font.color.rgb=RGBColor.from_string('555555')
def table(headers,rows,widths=None,compact=False):
    t=doc.add_table(rows=1, cols=len(headers)); t.alignment=WD_TABLE_ALIGNMENT.CENTER; t.autofit=False
    for i,v in enumerate(headers): t.rows[0].cells[i].text=v
    for row in rows:
        for c,v in zip(t.add_row().cells,row): c.text=str(v)
    for ri,row in enumerate(t.rows):
        trpr=row._tr.get_or_add_trPr(); no=OxmlElement('w:cantSplit');trpr.append(no)
        if ri==0:
            repeat=OxmlElement('w:tblHeader');trpr.append(repeat)
        for ci,c in enumerate(row.cells):
            if widths:c.width=Cm(widths[ci])
            c.vertical_alignment=WD_CELL_VERTICAL_ALIGNMENT.CENTER
            pr=c._tc.get_or_add_tcPr()
            shade=OxmlElement('w:shd');shade.set(qn('w:fill'),'DCE6F1' if ri==0 else ('F5F7FA' if ri%2==0 else 'FFFFFF'));pr.append(shade)
            mar=OxmlElement('w:tcMar')
            for edge in ['top','left','bottom','right']:
                el=OxmlElement('w:'+edge);el.set(qn('w:w'),'45' if compact else '85');el.set(qn('w:type'),'dxa');mar.append(el)
            pr.append(mar)
            borders=OxmlElement('w:tcBorders')
            for edge in ['top','left','bottom','right']:
                el=OxmlElement('w:'+edge);el.set(qn('w:val'),'single');el.set(qn('w:sz'),'4');el.set(qn('w:color'),'D9D9D9');borders.append(el)
            pr.append(borders)
            for para in c.paragraphs:
                para.paragraph_format.space_after=Pt(1 if compact else 3);para.paragraph_format.line_spacing=1.0 if compact else 1.05
                for r in para.runs:r.font.size=Pt(8.5 if compact else 9);r.bold=ri==0
    p('')
    return t
figcount=0
def fig(name,caption,width=17):
    global figcount
    figcount+=1
    q=p('');q.alignment=WD_ALIGN_PARAGRAPH.CENTER;q.paragraph_format.keep_with_next=True
    imagepath=ASSETS/(name+'.png')
    iw,ih=Image.open(imagepath).size
    width=min(width,13.8*iw/ih)
    q.add_run().add_picture(str(imagepath),width=Cm(width))
    p(f'Figura {figcount}  {caption}','Caption')
def graph(name,source):
    f=ASSETS/(name+'.dot');f.write_text('digraph G { graph [bgcolor="white", pad="0.2", nodesep="0.35", ranksep="0.55", dpi=200]; node [shape=box, fontname="Calibri", fontsize=12, style="filled", fillcolor="#F2F6FA", color="#526A80", margin="0.16,0.12"]; edge [fontname="Calibri", fontsize=10, color="#526A80"]; '+source+' }',encoding='utf-8')
    subprocess.run([r'C:\Program Files\Graphviz\bin\dot.exe','-Tpng',str(f),'-o',str(ASSETS/(name+'.png'))],check=True)
def sequence(name,actors,messages):
    w=1800; gap=(w-180)/(len(actors)-1); height=150+len(messages)*100
    im=Image.new('RGB',(w,height),'white');d=ImageDraw.Draw(im)
    font=ImageFont.truetype(r'C:\Windows\Fonts\calibri.ttf',30)
    bold=ImageFont.truetype(r'C:\Windows\Fonts\calibrib.ttf',26)
    xs=[90+i*gap for i in range(len(actors))]
    for x,label in zip(xs,actors):
        d.rectangle((x-85,12,x+85,91),fill='#F2F6FA',outline='#526A80',width=2)
        d.multiline_text((x,50),label,font=bold,fill='black',anchor='mm',align='center',spacing=2)
        for y in range(100,height-15,18):d.line((x,y,x,y+8),fill='#8A98A6',width=2)
    for idx,(a,b,label,ret) in enumerate(messages):
        y=145+idx*100;x1=xs[a];x2=xs[b]
        if ret:
            steps=max(1,int(abs(x2-x1)/20))
            for z in range(steps):
                start=x1+(x2-x1)*z/steps;end=x1+(x2-x1)*(z+.55)/steps
                d.line((start,y,end,y),fill='#526A80',width=2)
        else:d.line((x1,y,x2,y),fill='#25445E',width=3)
        sign=1 if x2>x1 else -1
        d.polygon([(x2,y),(x2-sign*14,y-7),(x2-sign*14,y+7)],fill='#25445E')
        d.text(((x1+x2)/2,y-23),f'{idx+1}  {label}',font=font,fill='black',anchor='mm')
    im.save(ASSETS/(name+'.png'))

graph('components','''rankdir=TB;
 ui [label="«component» DMM-Line\nWPF Views • App • Reports\nComposition root"];
 vm [label="«component» DMM-Line.ViewModels\nEstado • Commands • Análise\nMapeamento de comandos"];
 infra [label="«component» DMM-Line.Infrastructure\nVISA • Serial • Simulação\nSQLite"];
 common [label="«component» DMM-Line.Common\nInterfaces • Records • Enums"];
 setup [label="«artifact» DMM-Line.Setup\nWindows Installer"];
 ui -> vm [style=dashed,label="ProjectReference"];
 ui -> infra [style=dashed,label="ProjectReference"];
 ui -> common [style=dashed]; vm -> common [style=dashed]; infra -> common [style=dashed]; setup -> ui [style=dashed,label="empacota saída"];
 {rank=same; vm; infra;}
''')
graph('classes','''rankdir=TB;
 iface [label="«interface»\nIInstrumentConnectionService\nDetectAsync • ConnectAsync\nQueryAsync • ReadAsync\nWriteAsync • TriggerAsync\nConnectionStateChanged"];
 hybrid [label="HybridInstrument\nConnectionService\nCurrentService"];
 real [label="VisaInstrument\nConnectionService\nConexões por Kind"];
 sim [label="SimulatedInstrument\nConnectionService\nLeituras sintéticas"];
 mode [label="«interface»\nISimulationModeService\nIsEnabled\nSimulationModeChanged"];
 visa [label="VisaSession\nVISA nativo • IDisposable"];
 serial [label="Ty720SerialSession\nSerialPort • IDisposable"];
 hybrid -> iface [style=dashed,arrowhead=empty,constraint=false]; real -> iface [style=dashed,arrowhead=empty,constraint=false]; sim -> iface [style=dashed,arrowhead=empty,constraint=false];
 {rank=min;iface;} iface -> hybrid [style=invis]; {rank=same;real;sim;mode;}
 hybrid -> real [dir=both,arrowtail=diamond,arrowhead=none,label="1"];hybrid -> sim [dir=both,arrowtail=diamond,arrowhead=none,label="1"];hybrid -> mode [style=dashed,label="consulta"];
 real -> visa [label="via context • 0..2"];real -> serial [label="via context • 0..1"];
''')
graph('states','''rankdir=TB;
 start [shape=circle,label="",width=.15,fillcolor="black"];
 idle [label="Pronta\nsem aquisição ativa",style="rounded,filled"];
 run [label="Em aquisição\nTasks por canal + supervisor",style="rounded,filled"];
 pause [label="Pausada\nStopwatch parado",style="rounded,filled"];
 closing [label="Encerrando\nCompleteAsync + DisposeAsync",style="rounded,filled"];
 temp [label="Temporário finalizado\naguarda destino",style="rounded,filled"];
 saved [label="Salvo\narquivo .dmm",style="rounded,filled"];
 start -> idle;idle -> run [label="Start [configuração e sessão válidas]"];
 run -> pause [label="Pause"];pause -> run [label="Start / Resume"];
 run -> closing [label="Stop ou duração ou falha"];pause -> closing [label="Stop"];
 closing -> temp [label="[sem destino agendado]"];closing -> saved [label="[destino agendado] / copiar"];
 temp -> saved [label="Save / copiar e remover temporário"];
 saved -> run [label="novo Start"];temp -> run [label="novo Start / novo temporário"];
''')
graph('data','''rankdir=TB;
 session [label="«logical aggregate» Ensaio .dmm\nUm arquivo SQLite por ensaio\nSem foreign keys explícitas"];
 meta [label="TestMetadata\nId = 1\nDescription\nSavedAtUtc"];
 conf [label="«3 tabelas» Configuration\nHantekConfiguration\nHpConfiguration\nTy720Configuration\nId = 1 em cada tabela"];
 meas [label="«3 tabelas» Measurements\nHantekMeasurements\nHpMeasurements\nTy720Measurements\nId • ElapsedSeconds\nRawMeasurement • NumericValue\nUnit • ActiveRange\nSequenceNumber • SegmentNumber\nSampleIndexInSegment\nSampleTimestamp • timestamps UTC\nTimestampSource • uncertainty"];
 session -> meta [dir=both,arrowtail=diamond,arrowhead=none,label="1"];
 session -> conf [dir=both,arrowtail=diamond,arrowhead=none,label="1 por instrumento"];
 session -> meas [dir=both,arrowtail=diamond,arrowhead=none,label="0..* por instrumento"];
''')
graph('deploy','''rankdir=TB;
 subgraph cluster_pc { label="«device» Estação Windows"; fontname="Calibri";fontsize=16;color="#8A98A6";
 app [label="«executionEnvironment»\n.NET 10 / WPF\n«artifact» DMM-Line.exe\n+ assemblies"];
 native [label="«executionEnvironment»\nVISA runtime\nvisa32.dll + driver"];
 serial [label="«executionEnvironment»\nVirtual COM\nSystem.IO.Ports + driver USB"];
 db [label="«artifacts» Arquivos locais\n.dmm • .dmm.tmp\nappsettings.json • PDF\nSQLite / JSON / SkiaSharp"];
 app -> native;app -> serial;app -> db;
 {rank=same;native;serial;db;}
 }
 h [label="«device» Hantek HDM3065\nUSB INSTR / SOCKET"];
 hp [label="«device» HP 3478A\nGPIB INSTR"];
 ty [label="«device» Yokogawa TY720\nUSB Virtual COM"];
 native -> h [label="SCPI"];native -> hp [label="comandos legados + trigger"];
 serial -> ty [label="ASCII RR • 9600 8N2"];
''')
sequence('startup',['Windows','App','Settings','Services','MainWindow'],[
 (0,1,'Application_Startup',False),(1,2,'Load appsettings.json',False),(2,1,'AppSettings ou Default',True),
 (1,3,'criar serviços e MainWindowViewModel',False),(1,4,'mostrar Splash • aguardar 1800 ms',False),
 (1,4,'new MainWindow(viewModel) • Show',False),(4,0,'Bindings e página Home disponíveis',True)])
sequence('acquisition',['Operador','View','ViewModel','Connection','Session'],[
 (0,1,'Start',False),(1,2,'validar canais e preparar sessão',False),(2,4,'CreateSessionAsync no temporário',False),
 (1,3,'Tasks por canal: query / trigger / read',False),(3,1,'resposta + janela temporal',True),
 (1,4,'AppendMeasurementAsync → Channel',False),(1,2,'supervisor atualiza UI a cada ~100 ms',False),
 (0,1,'Save: escolher destino e agendar',False),(1,4,'fim: CompleteAsync • drenar fila',False),
 (4,1,'writer concluído • DisposeAsync',True),(1,0,'copiar temporário para .dmm',True)])
sequence('analysis',['Operador','Analysis VM','SQLite','Analysis View','PDF'],[
 (0,1,'OpenSessionAsync',False),(1,2,'LoadAsync em ReadOnly',False),(2,1,'configurações + samples',True),
 (1,3,'PropertyChanged • SessionLoaded',False),(3,1,'séries • histogramas • métricas',False),
 (0,3,'ExportAnalysis_Click',False),(3,1,'BeginPdfExportAsync',False),(3,4,'snapshot dos gráficos + GeneratePdf',False),
 (4,1,'CompletePdfReportExport',True),(1,0,'abrir arquivo pelo Shell',True)])

# Conteúdo editorial. Cada quebra inicia uma unidade de leitura deliberada.
pages.append('Capa')
doc.add_paragraph('DMM Line', 'Title')
doc.add_paragraph('Arquitetura componentes e integrações','Subtitle')
p('Documentação técnica da implementação existente', 'Subtitle')
p('11 de novembro de 2026\nReferência de código 614e477\nAnálise do workspace local, incluindo alterações presentes na data da revisão')
h('Finalidade e conclusão')
p('O DMM-Line é uma aplicação desktop para aquisição, visualização e análise de medições de três famílias de multímetros. Sua arquitetura combina WPF e MVVM com serviços de comunicação e persistência abstraídos por interfaces. A integração física usa VISA para Hantek e HP e uma sessão serial própria para o Yokogawa TY720. Cada ensaio é armazenado em SQLite e pode ser reaberto para análise e exportação de relatórios.')
p('Este documento explica a estrutura da solução, a responsabilidade de cada componente e os fluxos que os conectam. Destina-se a desenvolvedores, mantenedores e profissionais que precisam compreender a operação da bancada e a rastreabilidade dos dados.')
h('Escopo e critérios de leitura')
p('A análise cobre os projetos da solução, o utilitário DmmInspector, os arquivos de configuração e empacotamento, os recursos de interface e a função dos materiais auxiliares. Os exemplos de fabricantes em Docs são material de referência e estão excluídos da compilação da aplicação. Os diretórios bin, obj, .vs e os arquivos intermediários de build não representam componentes adicionais do produto.')
p('Os diagramas descrevem o código atual em nível arquitetural; omitem propriedades repetitivas. Estados derivados e agrupamentos lógicos são identificados no texto. Não foram executados ensaios com instrumentos físicos, calibrações nem testes de desempenho. As observações sobre comportamento decorrem de análise estática, sem certificação metrológica.')
p('A pasta Infrastructure/Tests contém persistência de ensaios, e não uma suíte de unit tests. Não foi localizado um projeto de testes automatizados na solução. A alteração preexistente em DMM-Line.Setup.vdproj foi considerada na análise e preservada.')

page('1 Guia de leitura e visão funcional')
h('Organização do documento')
table(['Capítulos','Conteúdo'],[
('2 a 5','Camadas, inicialização, interface e contratos de integração'),('6 a 9','VISA e protocolos específicos de cada instrumento'),('10 a 15','Execução, timestamps, estados, persistência e leitura dos ensaios'),('16 a 18','Estatística, análise conjunta e exportação'),('19 a 22','Configurações, implantação, dependências e limitações'),('23 a 27','Extensão, catálogo dos arquivos e glossário')],[2.6,14.4])
h('Ciclo funcional')
p('O usuário configura ou detecta um instrumento na página Instruments. Após a conexão de pelo menos um equipamento, a navegação para Acquisition é habilitada. Nessa página são escolhidos a função, o range, a resolução ou NPLC, a taxa de amostragem e o período de coleta. A disponibilidade de cada opção depende do instrumento.')
p('Ao iniciar, a aplicação cria uma sessão de ensaio temporária. As leituras alimentam simultaneamente as séries do gráfico, a fila de atualização das tabelas e o serviço de persistência. O botão Save pode agendar o destino enquanto a aquisição continua. A cópia definitiva só ocorre após a conclusão do writer.')
p('Na página Analysis, um arquivo .dmm é carregado de forma independente da conexão física. O usuário pode examinar séries temporais, histogramas, janelas, seleções e grandezas derivadas. O relatório PDF é montado a partir de dados e imagens dos gráficos. Há também um método de exportação CSV de resumos no ViewModel.')
h('Fronteiras do produto')
p('Não há um backend HTTP, serviço remoto, broker de mensagens ou banco central no caminho de execução identificado. O processamento ocorre na estação Windows. A referência a SOCKET corresponde a um transporte VISA para instrumento; não representa uma API de aplicação. As interfaces compartilhadas permitem substituição de implementação, mas a composição é feita diretamente por construtores.')
ref('DMM-Line/App.xaml.cs','DMM-Line.ViewModels/MainWindowViewModel.cs','DMM-Line/Views/AcquisitionView.xaml.cs','DMM-Line.ViewModels/Pages/AnalysisViewModel.cs')

page('2 Estrutura da solução e dependências')
fig('components','UML de componentes e dependências de compilação')
p('DMM-Line é o executable WPF e o composition root. Referencia Common, ViewModels e Infrastructure, conhece as implementações concretas e as injeta no MainWindowViewModel. DMM-Line.ViewModels depende apenas de Common entre os projetos internos. Infrastructure também depende apenas de Common. Common não referencia os demais projetos.')
p('Essa direção permite que os ViewModels operem com contratos, sem precisar importar o wrapper VISA ou Microsoft.Data.Sqlite. A separação é parcial: AppSettingsService grava JSON dentro de ViewModels, e parte da aquisição e da produção de relatórios permanece no projeto de interface.')
p('DMM-Line.Setup é um projeto Windows Installer incluído na solução. O utilitário tools/DmmInspector tem seu próprio csproj e não aparece no arquivo DMM-Line.slnx. Os scripts Python em tools e build produzem documentos auxiliares; não participam do runtime da aplicação.')
ref('DMM-Line.slnx','DMM-Line/DMM-Line.csproj','DMM-Line.ViewModels/DMM-Line.ViewModels.csproj','DMM-Line.Infrastructure/DMM-Line.Infrastructure.csproj','DMM-Line.Common/DMM-Line.Common.csproj')

page('3 Inicialização e composição dos serviços')
fig('startup','UML de sequência da inicialização')
p('Application_Startup carrega AppSettings e aplica idioma e tema antes de construir a janela principal. Cria Hp3478ASettingsService com a frequência de rede configurada e SimulationModeService com a opção de simulação. HybridInstrumentConnectionService recebe essa mesma instância de SimulationModeService.')
p('Os serviços de persistência, análise, workspace, diálogos e Shell são construídos uma vez nesse fluxo e passados ao MainWindowViewModel. Este cria e retém as cinco instâncias de página. Home recebe referências da aquisição e da análise; Analysis recebe a aquisição para reaplicar seleções de um ensaio carregado.')
p('O splash é exibido e o startup aguarda 1800 ms. Esse intervalo é uma espera fixa, não um indicador de progresso da detecção de hardware. MainWindow recebe o ViewModel como DataContext, é mostrada e o splash é fechado. O construtor opcional de MainWindow também contém uma composição alternativa quando não recebe um ViewModel; essa duplicação precisa ser mantida coerente.')
ref('DMM-Line/App.xaml.cs','DMM-Line/MainWindow.xaml.cs','DMM-Line/SplashScreenWindow.xaml.cs','DMM-Line.ViewModels/MainWindowViewModel.cs')

page('4 Interface e organização dos ViewModels')
table(['Componente','Responsabilidade e integração'],[
('MainWindowViewModel','CurrentPage e Commands de navegação; retém as cinco páginas e observa ConnectionStateChanged.'),
('HomeViewModel','Resumo da bancada, estado da aquisição, configurações e arquivos recentes do workspace.'),
('InstrumentsViewModel','Detect, Connect e Disconnect; endereços, identidade, mensagens e estado visual por instrumento.'),
('AcquisitionViewModel','Opções e validação, tradução para comandos, displays, amostras visíveis e preparação da sessão.'),
('AnalysisViewModel','Carregamento, filtros, séries, métricas, janelas, seleções, grandezas derivadas e fluxo de exportação.'),
('SettingsViewModel','Idioma, tema, simulação, frequência de rede do HP e envio do comando de calibração.')],[4.6,12.4])
h('Bindings e ciclo da View')
p('MainWindow.xaml usa DataTemplates para associar cada tipo de ViewModel à respectiva View. Um ContentControl apresenta CurrentPage. Os Commands são RelayCommand ou AsyncRelayCommand, da CommunityToolkit.Mvvm. A aquisição é habilitada quando qualquer InstrumentKind está conectado; se todos se desconectarem enquanto essa página está selecionada, o shell navega para Home.')
p('ViewModelBase deriva de ObservableObject e captura SynchronizationContext para DispatchToUi. LocalizedViewModelBase observa LanguageChanged e oferece T para obter textos. Cada página notifica as propriedades que dependem do idioma. Os ViewModels não exigem uma referência ao assembly WPF para esse mecanismo.')
h('Responsabilidades no code behind')
p('AcquisitionView executa Tasks de aquisição, gerencia CancellationTokenSource, Stopwatch, filas de atualização, gráfico e cópia do ensaio. AnalysisView configura ScottPlot, cursores, histogramas e snapshots usados no PDF. Portanto, a aplicação utiliza MVVM com lógica relevante nas Views. SevenSegmentText desenha caracteres geometricamente e oferece SevenSegment, FourteenSegment e DotMatrix; sua implementação não depende da fonte Digital-7.')
ref('DMM-Line/MainWindow.xaml','DMM-Line.ViewModels/ViewModelBase.cs','DMM-Line.ViewModels/LocalizedViewModelBase.cs','DMM-Line/Controls/SevenSegmentText.cs')

page('5 Contratos e seleção da implementação')
fig('classes','UML de classes dos serviços de comunicação')
p('IInstrumentConnectionService unifica detecção, conexão, desconexão, queries, leituras, escrita e trigger. InstrumentConnectionSettings identifica Kind, ResourceName e TimeoutMilliseconds, cujo default é 3000. InstrumentConnectionResult transporta Success, Message, Identity e ResolvedResourceName. O evento ConnectionStateChanged propaga a condição de conexão às páginas.')
p('HybridInstrumentConnectionService implementa a interface e mantém os serviços real e simulado. CurrentService é resolvido a cada chamada conforme ISimulationModeService.IsEnabled. Ao ativar simulação, as conexões reais são desconectadas; ao desativá-la, DisconnectAll encerra as simuladas. O serviço encaminha eventos das duas implementações.')
p('A simulação interpreta comandos e mantém função, range, estado de aquisição e respostas sintéticas. Serve para exercitar interface e fluxos sem hardware. Não reproduz, por si só, a precisão, o timing ou todas as falhas de um equipamento físico. Alterar o modo durante uma operação deve ser considerado um cenário de integração, pois a seleção da implementação é dinâmica.')
ref('DMM-Line.Common/Instruments','DMM-Line.Infrastructure/Instruments/HybridInstrumentConnectionService.cs','DMM-Line.Infrastructure/Instruments/SimulatedInstrumentConnectionService.cs')

page('6 Comunicação real e integração VISA')
h('Sessões e concorrência')
p('VisaInstrumentConnectionService mantém dois ConcurrentDictionary indexados por InstrumentKind: um para os contexts VISA de Hantek e HP e outro para o context serial do TY720. Cada context contém sessão, settings e SemaphoreSlim. O semáforo serializa operações sobre o mesmo equipamento, enquanto equipamentos diferentes podem ser consultados em paralelo.')
p('As operações bloqueantes de I/O são executadas com Task.Run. A interface assíncrona preserva a responsividade da aplicação, mas não transforma a API nativa em I/O cancelável. O CancellationToken é usado nas esperas e nos pontos de verificação; a duração de uma chamada nativa já iniciada continua sujeita ao timeout do transporte.')
h('Wrapper nativo')
p('VisaSession encapsula a abertura do resource manager e do instrumento, enumeração de recursos, Write, Query, Read e leitura de binary block. VisaNative declara os entry points da biblioteca visa32.dll por interop. A instalação do pacote NuGet da aplicação não substitui esse runtime externo. VisaException carrega o status VISA e distingue timeout, I/O error e perda de conexão.')
p('A configuração da sessão define timeout, termination character LF e envio de END. A terminação por caractere é habilitada para SOCKET. O wrapper permite timeout temporário e restaura o valor anterior após a operação. A leitura de binary block interpreta o cabeçalho de tamanho e lê o payload correspondente; a API expõe texto para as rotas de medições implementadas.')
h('Reconexão e liberação')
p('O context Hantek é criado com AutoReconnect habilitado. ExecuteWithReconnect pode reabrir a sessão para falhas elegíveis e repetir a operação. O HP é criado sem essa política automática. O serviço também possui tratamento específico para recuperação de leitura da memória do Hantek. Ao desconectar, tenta devolver o controle local antes de liberar recursos; no TY720, envia RR,0 e fecha a porta.')
p('Detect e Connect não são equivalentes. Detect normalmente abre uma sessão transitória para verificar um candidato; Connect resolve o recurso, cria o context persistente e publica o evento. Um recurso detectado pode deixar de estar disponível antes da conexão.')
ref('DMM-Line.Infrastructure/Instruments/VisaInstrumentConnectionService.cs','DMM-Line.Infrastructure/Instruments/Visa/VisaSession.cs','DMM-Line.Infrastructure/Instruments/Visa/VisaNative.cs','DMM-Line.Infrastructure/Instruments/Visa/VisaException.cs')

page('7 Integração com Hantek HDM3065')
h('Descoberta e configuração')
p('A detecção tenta o recurso informado quando concreto e acrescenta recursos VISA encontrados com os padrões USB?*INSTR e ?*SOCKET. Cada candidato recebe *IDN?; a identidade precisa conter HDM. Connect abre o recurso resolvido, consulta novamente a identidade, envia *CLS e mantém a sessão com reconexão habilitada.')
p('HantekHdm3065Functions concentra funções, ranges e taxas disponíveis. As funções incluem tensão e corrente DC/AC, resistência de dois ou quatro fios, frequência, capacitância, continuidade, diode test e temperatura. NPLC oferece 0.02, 0.2, 1, 10 e 100 PLC. As opções de taxa são políticas codificadas da aplicação; não constituem garantia de throughput real.')
p('ApplyHantekConfigurationAsync traduz a função para SCPI, altera a função quando necessário, escreve SENS:<function>:NPLC e lê NPLC? para confirmar. Também aplica o range e valida o estado retornado, incluindo auto range e terminal de corrente quando pertinente. O ViewModel conserva a última função e NPLC aplicados para reduzir comandos repetidos.')
h('Três caminhos de aquisição')
table(['Condição no código','Estratégia'],[
('Taxa até 5 Sa/s','Leitura unitária preparada por PrepareHantekSingleReadAsync e executada no loop padrão.'),
('Taxa acima de 5 Sa/s com Auto','Queries em lotes; tamanho preferido ceil(taxa × 0,5), limitado entre 4 e 32 leituras.'),
('Taxa acima de 5 Sa/s com range fixo','Aquisição buffered em segmentos de até 1000 amostras; leitura progressiva da memória.')],[6,11])
p('No modo buffered, o loop consulta a disponibilidade e transfere lotes limitados, evitando solicitar o segmento inteiro a cada leitura. A revisão de configuração permite reiniciar a configuração de coleta conforme as alterações. Se a rota rápida ficar indisponível, a View informa a condição e tenta a leitura unitária. O desempenho passa a depender da duração das queries e dos limites físicos do equipamento.')
p('Os metadados ActiveRange e ConfirmedRangeValue têm papéis diferentes: o primeiro acompanha amostras quando conhecido; o segundo registra a confirmação disponível no snapshot inicial. Não se deve presumir que o snapshot represente toda mudança de range durante o ensaio.')
ref('DMM-Line.ViewModels/Instruments/HantekHdm3065Functions.cs','DMM-Line.ViewModels/Pages/AcquisitionViewModel.cs','DMM-Line/Views/AcquisitionView.xaml.cs')

page('8 Integração com HP 3478A')
h('Recurso GPIB e identificação')
p('A descoberta considera o endereço solicitado e enumera GPIB?*INSTR. Quando há primary address no texto informado, candidatos correspondentes têm preferência. DetectHp considera a abertura bem-sucedida da sessão como sucesso; não confirma o modelo por *IDN?. A ausência dessa verificação deve ser levada em conta quando há mais de um equipamento no barramento.')
p('A inicialização chama AssertRemote. O protocolo do HP usa comandos legados e trigger VISA, em vez de assumir o conjunto SCPI do Hantek. Hp3478AFunctions faz o mapeamento de função, range e número de dígitos. ApplyHpConfigurationAsync concatena esses códigos em uma única escrita.')
table(['Parâmetro','Representação implementada'],[
('Função','F1 V DC; F2 V AC; F3 resistência 2W; F4 resistência 4W; F5 A DC; F6 A AC.'),
('Resolução','N3, N4 e N5 para 3.5, 4.5 e 5.5 digits.'),
('Range','RA para Auto; códigos R-2 até R7 conforme função e faixa selecionadas.'),
('Trigger','T5 para as funções AC e resistência; T3 nas demais condições previstas.'),
('Leitura','TriggerAsync seguido de ReadAsync no caminho de aquisição do HP.')],[3.1,13.9])
h('Taxas e frequência de rede')
p('IHp3478ASettingsService publica a frequência de 50 ou 60 Hz. O código usa essa escolha para limitar as taxas apresentadas. Os máximos teóricos codificados para 60 Hz são 60, 20 e 2,3 leituras/s, respectivamente para 3.5, 4.5 e 5.5 digits; para 50 Hz, são 50, 17 e 1,9. A lista efetiva é filtrada a partir das opções 48, 16, 5, 2 e 1 rdg/s.')
p('A escolha no software não altera a seleção física de frequência de rede do instrumento. O código exibe essa dependência na página Settings. A taxa solicitada também não elimina o tempo de integração, de settling, do barramento ou do trigger.')
h('Comando de calibração')
p('ExecuteHpCalibrationCommand só é habilitado quando o HP está conectado. O método envia C e mostra uma orientação para confirmar o procedimento no instrumento e nas fontes padrão. O aplicativo não implementa nesse fluxo um processo completo de calibração com padrões, tolerâncias, rastreabilidade e certificado.')
ref('DMM-Line.ViewModels/Instruments/Hp3478AFunctions.cs','DMM-Line.ViewModels/Services/Hp3478ASettingsService.cs','DMM-Line.ViewModels/Pages/SettingsViewModel.cs','DMM-Line.Infrastructure/Instruments/VisaInstrumentConnectionService.cs')

page('9 Integração com Yokogawa TY720')
h('Transporte serial próprio')
p('Embora seja acessado pelo serviço chamado VisaInstrumentConnectionService, o TY720 não passa pelo wrapper VISA. Ty720SerialSession usa System.IO.Ports.SerialPort, com 9600 bps, oito data bits, sem parity, dois stop bits, sem handshake e terminador CRLF. O default configurado é COM3, persistido em AppSettings.')
p('DetectTy720 tenta a porta solicitada e depois as demais portas enumeradas. Envia RR,1 e aceita uma resposta iniciada por RR,. A identidade retornada é um texto construído pelo software. Após abrir a conexão persistente, CreateTy720Context tenta RR,0. A desconexão também usa RR,0 antes de liberar a sessão.')
h('Comandos e interpretação')
table(['Elemento','Comportamento'],[
('RR,1','Consulta pontual usada na detecção e na leitura unitária.'),('RR,2','Constante ConsecutiveAcquisitionMode; inicia emissão consecutiva no caminho específico.'),('RR,0','Interrompe o modo consecutivo.'),('Ty720Functions','Parser da resposta RR, status, sinal, valor, prefixo, unidade e função; gera dados normalizados e informações de display.')],[4.4,12.6])
p('Query descarta os buffers de entrada e saída antes de enviar o comando e aguarda uma linha. No modo consecutivo, Write inicia a emissão e Read recebe as linhas sem repetir o comando de consulta. Essas operações são serializadas pelo SyncRoot do context. TryQuery converte TimeoutException em ausência de resposta.')
h('Função monitorada e ritmo de aquisição')
p('A configuração real da função ocorre no painel frontal. A seleção do aplicativo orienta unidade, display e tratamento; a rotina de aplicação possui tratamento especial para a simulação, sem equivaler a uma configuração remota completa do instrumento real. O parser pode usar a função e a unidade efetivamente retornadas para a apresentação.')
p('As opções usuais são 5, 2, 1 e 0,5 Sa/s. Resistência oferece 4, 2, 1 e 0,5; frequência oferece 1 e 0,5. Capacitância usa uma opção de 0,03 Sa/s e um loop dedicado com modo consecutivo. Esse tratamento reconhece que uma conversão longa não deve ser tratada como uma consulta rápida comum. As taxas são escolhas da aplicação, sujeitas ao modo e ao range físico.')
ref('DMM-Line.Infrastructure/Instruments/Ty720SerialSession.cs','DMM-Line.ViewModels/Instruments/Ty720Functions.cs','DMM-Line/Views/AcquisitionView.xaml.cs')

page('10 Execução integrada da aquisição')
fig('acquisition','UML de sequência do início à gravação definitiva')
p('O início valida os canais conectados, a função, a taxa e a duração. A sessão temporária deve existir antes de BeginAcquisition. A View cria um CancellationTokenSource, uma base de tempo e um Stopwatch, limpa as séries e inicia uma Task por canal e uma Task supervisora. Task.WhenAll agrega o encerramento; MonitorAcquisitionCompletionAsync observa falhas e finaliza a persistência.')
p('Cada resposta válida passa por CapturePreparedSampleAsync. O método acrescenta o ponto ao gráfico, acumula uma atualização de tabela e envia AcquisitionTestMeasurement para a sessão. O supervisor usa Dispatcher para atualizar a interface e executar o refresh aproximadamente a cada 100 ms. Assim, a frequência de repaint não é a frequência de amostragem.')
ref('DMM-Line/Views/AcquisitionView.xaml.cs','DMM-Line.ViewModels/Pages/AcquisitionViewModel.cs')

page('11 Base de tempo e qualidade das amostras')
h('Tempo monotônico e UTC')
p('AcquisitionTimebase ancora DateTime.UtcNow em Stopwatch.GetTimestamp. GetUtc converte a diferença monotônica em segundos para obter timestamps posteriores. O Stopwatch de duração ativa é separado: Pause o interrompe, mas o relógio monotônico continua avançando. Por isso ElapsedSeconds e a diferença entre horários UTC podem divergir após uma pausa.')
p('SampleTimestamp é preenchido com a estimativa convertida para horário local. EstimatedMeasurementTimestampUtc conserva a estimativa UTC, e ReceivedTimestampUtc conserva o recebimento. Os campos não devem ser usados como sinônimos. A aplicação não demonstra uma sincronização de relógio com o instrumento nem um trigger físico comum aos três equipamentos.')
table(['TimestampSource','Significado no caminho implementado'],[
('HostQueryWindow','Leitura unitária Hantek: usa o ponto médio da janela de solicitação e resposta. Lotes Auto também usam a janela da query.'),
('HostTrigger','HP: o ponto médio da janela do host é marcado como HostTrigger; não é um timestamp fornecido pelo equipamento.'),
('HostReception','TY720: horário de recebimento no host; no modo consecutivo, uncertainty fica sem valor.'),
('NominalCadence','Buffered Hantek: posições temporais estimadas pela cadência nominal dentro do segmento.'),
('Instrument e LegacyUnknown','Valores do contrato; Instrument não implica que os caminhos atuais recebam clock do equipamento. LegacyUnknown identifica origem não conhecida, inclusive em arquivos antigos.')],[4.3,12.7])
h('Sequência e incerteza')
p('SequenceNumber é incrementado por canal. SegmentNumber e SampleIndexInSegment descrevem a posição de amostras buffered. No loop unitário, SegmentNumber é zero. Para queries unitárias não TY720, a uncertainty corresponde à metade da janela de resposta; para TY720 unitário, usa o maior valor entre intervalo configurado e duração da query. São indicadores do algoritmo do host, não um orçamento completo de incerteza metrológica.')
h('Validade numérica e apresentação')
p('MeasurementNumeric.IsUsable rejeita NaN, Infinity e magnitudes absolutas iguais ou superiores a 10³⁰. A aquisição possui parsing de notação científica e tratamento específico para RR. MeasurementPresentation e os helpers de instrumento normalizam nomes, modos e unidades. Prefixos de engenharia usados no display ou no gráfico não devem ser aplicados novamente ao NumericValue já normalizado.')
ref('DMM-Line/Views/AcquisitionView.xaml.cs — AcquisitionTimebase e SampleTiming','DMM-Line.Common/Measurements/MeasurementNumeric.cs','DMM-Line.ViewModels/Formatting/MeasurementPresentation.cs')

page('12 Estados pausa e encerramento')
fig('states','UML de estados conceituais derivados dos flags e callbacks existentes',15)
p('O diagrama é uma abstração dos flags IsAcquisitionRunning, IsAcquisitionPaused e das referências de sessão e arquivo. Não existe um enum único de estado nem uma state machine central. Start durante uma pausa retoma o Stopwatch e os loops. Stop cancela o token e atualiza o ViewModel; o fechamento real da sessão ocorre de forma assíncrona no monitor.')
p('Pausar a lógica do host não garante que uma conversão ou uma operação nativa em andamento pare imediatamente. Os loops possuem verificações e rotinas específicas para cada modo. O encerramento por duração é supervisionado pelo host, sujeito ao tempo de retorno das chamadas de I/O.')
p('No finally do monitor, CompleteAsync e DisposeAsync são aguardados e as falhas são consolidadas antes da cópia. Unloaded da AcquisitionView remove assinaturas de eventos, mas não contém um cancelamento explícito da Task de aquisição. A navegação durante a coleta merece validação específica, pois as instâncias de ViewModel persistem e as Views são materializadas por DataTemplates.')
ref('DMM-Line/Views/AcquisitionView.xaml.cs','DMM-Line.ViewModels/Pages/AcquisitionViewModel.cs — BeginAcquisition a StopAcquisition')

page('13 Persistência e protocolo de salvamento')
h('Criação do arquivo de trabalho')
p('PrepareTemporaryTestSessionAsync cria uma pasta em %TEMP%/DMM-Line/Acquisition e um nome Acquisition_<UTC>_<GUID>.dmm.tmp. O serviço recebe a descrição e os snapshots de configuração dos três instrumentos, inclusive a indicação de conexão. A criação do schema e desses registros ocorre antes de a sessão ser devolvida à View.')
p('SqliteAcquisitionTestFileService usa ReadWriteCreate, Cache Shared e Pooling false. Se o caminho recebido já existir, o serviço o apaga antes de criar o banco. No fluxo da interface, o GUID reduz a colisão do temporário. Qualquer outro consumidor desse contrato precisa conhecer a semântica de substituição do arquivo.')
h('Producer consumer')
p('A sessão usa Channel.CreateUnbounded<MeasurementEnvelope> com SingleReader true e SingleWriter false. Os loops dos instrumentos são producers; AppendMeasurementAsync enfileira o envelope. Uma Task dedicada abre a conexão e percorre ReadAllAsync para executar os INSERTs parametrizados. O nome da tabela é escolhido a partir de InstrumentKind, e os valores são parâmetros.')
p('O Channel desacopla a espera de escrita em disco da recepção de dados. Contudo, não tem capacidade máxima nem backpressure por limite de tamanho. Se o writer ficar mais lento que os producers, a fila pode crescer em memória. Não há transação explícita em lote no loop apresentado; cada amostra é inserida por um comando próprio.')
h('Conclusão e cópia')
p('CompleteAsync marca a sessão como concluída, fecha o writer do Channel e aguarda a Task consumir a fila. DisposeAsync repete a garantia de conclusão e libera o CancellationTokenSource interno. O sucesso de AppendMeasurementAsync representa aceitação na fila; a conclusão do writer é a fronteira usada para considerar a gravação encerrada.')
p('Save escolhe o destino. Se a sessão ainda estiver ativa, o destino fica em _pendingTestSaveFilePath. Após drenar e fechar a sessão, FinalizePendingTestSaveAsync usa um SemaphoreSlim, copia o temporário com overwrite e tenta removê-lo. Se a remoção falhar após a cópia, o salvamento continua sendo considerado concluído. A cópia entre arquivos não constitui um protocolo atômico de publicação ou recuperação após queda de energia.')
p('Uma falha ao enfileirar sinaliza erro e cancela a aquisição. Uma falha posterior do writer é observada na conclusão e impede a cópia automática. O snapshot de configuração é inicial; o schema não possui uma tabela de histórico de alterações de configuração ao longo do ensaio.')
ref('DMM-Line.Infrastructure/Tests/SqliteAcquisitionTestFileService.cs','DMM-Line.ViewModels/Pages/AcquisitionViewModel.cs — PrepareTemporaryTestSessionAsync','DMM-Line/Views/AcquisitionView.xaml.cs — FinalizePendingTestSaveAsync')

page('14 Estrutura dos arquivos de ensaio')
fig('data','UML de composição lógica do arquivo SQLite',17)
p('Um .dmm reúne um ensaio completo. Há sete tabelas: TestMetadata, três Configuration e três Measurements. TestMetadata e cada Configuration usam Id INTEGER PRIMARY KEY CHECK (Id = 1). As tabelas de amostras usam Id INTEGER PRIMARY KEY AUTOINCREMENT. As associações da figura são conceituais; o SQL não declara foreign keys entre essas tabelas.')
table(['Grupo','Campos e semântica'],[
('Identificação','Description e SavedAtUtc. O timestamp é escrito quando o metadata é inserido na criação da sessão.'),
('Configuração Hantek','IsConnected, MeasurementType, Nplc, SampleRate, RangeValue, ConfirmedRangeValue, SavedAtUtc.'),
('Configuração HP','IsConnected, MeasurementType, Resolution, SampleRate, RangeValue, ConfirmedRangeValue, PowerLineFrequency, SavedAtUtc.'),
('Configuração TY720','IsConnected, MeasurementType, SampleRate, ConnectionMode, ResourceName, SavedAtUtc.'),
('Valores de medição','RawMeasurement preserva a resposta; NumericValue pode ser NULL; Unit e ActiveRange fornecem contexto.'),
('Ordenação e tempo','ElapsedSeconds, sequência, segmento, índice, três timestamps, TimestampSource e TimestampUncertaintyMilliseconds.')],[4.1,12.9])
p('Timestamps são serializados em formato round trip O. Valores double são gravados como REAL. Não foi identificado um campo formal de versão do schema ou uma migration versionada na implementação. A compatibilidade depende das verificações de estrutura realizadas pelo leitor.')
ref('DMM-Line.Infrastructure/Tests/SqliteAcquisitionTestFileService.cs — CreateSchemaAsync','DMM-Line.Common/Tests/AcquisitionTestPersistence.cs')

page('15 Leitura e compatibilidade dos ensaios')
h('Serviço de análise')
p('IAcquisitionAnalysisService.LoadAsync retorna AcquisitionAnalysisDocument com caminho, LoadedAtUtc, descrição, configurações e listas de AcquisitionAnalysisSample para Hantek, TY720 e HP. SqliteAcquisitionAnalysisService abre a base em ReadOnly com Cache Shared. A leitura não depende de um instrumento conectado.')
p('O serviço verifica tabelas por sqlite_master e colunas por PRAGMA table_info. Essa inspeção permite carregar arquivos anteriores sem TestMetadata, sem a configuração do TY720, sem ConfirmedRangeValue ou sem os metadados temporais mais recentes, nos casos tratados pelo código.')
p('Quando os metadados de timing existem, as amostras são ordenadas por SequenceNumber e Id. Na rota legada, a ordenação usa Id e a sequência é derivada de Id - 1; TimestampSource fica em LegacyUnknown. Campos opcionais ausentes são substituídos por defaults ou valores sem informação. Isso preserva a leitura possível, sem reconstruir a precisão temporal original.')
h('Normalização e materialização')
p('Os helpers de leitura convertem booleanos, valores numéricos opcionais e timestamps. MeasurementNumeric é utilizado para filtrar valores fora do intervalo utilizável. No ViewModel, BuildSeries trabalha com amostras que têm NumericValue, ordena por ElapsedSeconds e sequência e cria uma representação numérica própria.')
p('ElapsedSeconds finito e não negativo é preservado como eixo do tempo. Para valores inválidos, o cálculo usa a diferença do SampleTimestamp em relação ao início global. Os registros brutos continuam no documento de análise, enquanto as séries numéricas representam o conjunto elegível para cálculo e plotagem.')
h('Limites de compatibilidade')
p('O leitor possui compatibilidade estrutural explícita, mas não é um validador universal de qualquer arquivo SQLite. Corrupção, schema arbitrário ou incompatibilidade não prevista podem causar exceções. OpenSessionAsync apresenta os erros por IUserDialogService. Arquivos grandes são materializados em listas; não existe uma consulta paginada das séries nessa rota.')
p('LoadedAtUtc representa a abertura no software. SavedAtUtc do metadata não é automaticamente a data de cópia definitiva para o caminho escolhido. Para rastreabilidade, esses instantes precisam ser interpretados separadamente do timestamp de cada amostra.')
ref('DMM-Line.Infrastructure/Tests/SqliteAcquisitionAnalysisService.cs','DMM-Line.Common/Tests/AcquisitionAnalysis.cs','DMM-Line.ViewModels/Pages/AnalysisViewModel.cs — LoadSessionAsync e BuildSeries')

page('16 Análise estatística e visualização')
h('Preparação e escopo')
p('LoadSessionAsync guarda o documento, limpa o escopo manual anterior, atualiza descrição e nome do arquivo, reconstrói os filtros e recalcula a análise. O ViewModel produz PlotSeriesDefinition, HistogramDefinition, linhas de medições, janelas e resumos. AnalysisView consome essas estruturas para desenhar com ScottPlot e reagir a mudanças de seleção, tamanho e cursores.')
p('O escopo pode considerar o período completo, primeira metade, segunda metade ou último quarto. ApplyCursorWindow ordena os dois limites e os intersecta com o filtro temporal. Os cursores também permitem calcular médias no intervalo. A seleção de linhas nas tabelas tem cálculos próprios; selecionar linhas e mover cursores são mecanismos distintos.')
h('Fórmulas implementadas')
table(['Métrica','Definição e consequência'],[
('Average','Média aritmética dos valores elegíveis.'),
('StandardDeviation','Raiz da soma de (x − média)² dividida por n. É o desvio padrão populacional, sem correção n − 1.'),
('Outliers','Contagem de |x − média| > 3σ. Para menos de três valores ou σ praticamente zero, retorna zero.'),
('Sample rate estimada','(n − 1) / (último tempo − primeiro tempo), quando há pelo menos dois pontos e duração positiva.'),
('Janelas','De quatro a oito grupos, conforme clamp(n/100, 4, 8), divididos por quantidade de amostras.')],[4.2,12.8])
p('Cada janela inclui média, mínimo, máximo, delta, desvio e contagem de outliers. ResolveWindowStatus classifica como Crítico quando o desvio relativo excede 5% ou a taxa de outliers excede 10%; Atenção quando excedem 1,5% ou 3%; nos demais casos, Estável. Se a média é zero, o código usa dispersão relativa zero. Esses limiares são heurísticas do produto, não limites de aceitação metrológica informados pelo usuário.')
h('Responsabilidade visual')
p('AnalysisView gera séries temporais, histogramas, linhas estatísticas e uma curva de tendência baseada em kernel density estimation. Também controla eixos, unidades, overlays e interação dos cursores. Parte dos cálculos de histogramas é feita nessa View. A aparência do gráfico pode refletir um recorte diferente da série completa; o PDF registra ambas as representações temporais.')
ref('DMM-Line.ViewModels/Pages/AnalysisViewModel.cs — RefreshAnalysis e helpers estatísticos','DMM-Line/Views/AnalysisView.xaml.cs — ConfigureHistogramPlot e AppendHistogramTrendCurve')

page('17 Pareamento e grandezas derivadas')
h('Sincronização lógica entre séries')
p('Synchronize percorre duas listas temporais com índices independentes. Se a diferença absoluta de ElapsedSeconds não excede a tolerância, forma um par e avança nas duas listas. Caso contrário, avança apenas na série cujo ponto é anterior. O método não interpola valores e não reutiliza automaticamente o mesmo ponto em vários pares.')
p('A tolerância é o maior valor entre 50 ms e 1,5 vez o maior intervalo estimado das duas séries. Se a taxa não puder ser estimada, o intervalo de fallback é 250 ms. Assim, um par representa proximidade temporal conforme a política do software, e não simultaneidade física comprovada. Pausas e estratégias distintas de timestamp precisam ser consideradas ao comparar canais.')
h('Operações elétricas')
table(['Grandeza','Origem e cálculo'],[
('Power','Par V e A: P = V × I, em W.'),
('Resistance','Par V e A: R = V / I, em unidade de resistência; divisões próximas de zero são descartadas.'),
('Current','Par V e resistência: I = V / R.'),
('Voltage','Par A e resistência: V = I × R.'),
('Energy','Par V e A: soma de P atual × Δt / 3600, em Wh; primeiro par contribui com Δt = 0.')],[3.4,13.6])
p('BuildDerivedQuantityOptions habilita opções conforme as unidades normalizadas das duas séries. BuildDerivedSamples usa o tempo médio dos dois pontos como ElapsedSeconds e escolhe o menor SampleTimestamp do par. Valores NaN e Infinity são descartados. O acúmulo de energia é retangular com a potência do ponto atual; não usa a regra trapezoidal.')
h('Métricas conjuntas')
p('O ViewModel também calcula correlação linear, médias derivadas e regressão para thermal drift quando uma das séries é temperatura. Correlation usa covariância normalizada e retorna ausência de valor quando as variâncias não permitem o cálculo. RegressionSlope retorna a inclinação por mínimos quadrados; não incorpora uma ponderação por uncertainty dos timestamps.')
p('Os caminhos de resumo e de série derivada usam guardas de divisão diferentes em alguns pontos: o resumo de resistência descarta |I| < 10⁻⁹, enquanto a série derivada exige |I| ≥ 10⁻¹². Esse detalhe pode produzir conjuntos elegíveis diferentes perto de zero. Os cálculos não equivalem a uma avaliação completa de uncertainty, erro de fase ou comportamento AC do circuito.')
ref('DMM-Line.ViewModels/Pages/AnalysisViewModel.cs — Synchronize, BuildDerivedSamples, BuildPowerMetric, BuildResistanceMetric e RegressionSlope')

page('18 Exportação e geração de relatórios')
fig('analysis','UML de sequência da abertura do ensaio e da exportação PDF')
p('ExportAnalysis_Click pede o destino por BeginPdfExportAsync, reúne AnalysisPdfReportData na View e executa GeneratePdf em Task.Run. Os snapshots são obtidos antes desse processamento. O relatório inclui identificação, descrição, métricas, série temporal completa, série visualizada, estatísticas, gráficos derivados quando disponíveis e tabelas de análise.')
p('AnalysisPdfReportDocument usa SKDocument e SKCanvas, do SkiaSharp, para produzir páginas com geometria A4 aproximada de 595 × 842 pontos. O componente controla espaço disponível, quebras de página, gráficos, fontes e rodapé. Ele recebe dados de relatório e bytes de imagens; não consulta o SQLite diretamente. Os native assets Win32 são dependências do desenho.')
p('CompletePdfReportExport limpa o estado de exportação, informa o resultado e chama IShellLauncherService.OpenFile. O Shell abre o PDF com a associação do Windows. Falhas seguem para FailPdfReportExport. O método ExportAnalysisAsync do ViewModel gera CSV com Section, Label e Value, resumos, janelas, etapas e métricas conjuntas; o botão de exportação examinado na View usa o fluxo PDF.')
p('ApplyLoadedConfiguration copia seleções de função, range, NPLC e resolução para AcquisitionViewModel. Isso não reconstitui integralmente todos os parâmetros do ensaio, nem garante uma aplicação física completa em equipamentos desconectados; a execução dos comandos depende do fluxo de configuração da aquisição.')
ref('DMM-Line/Views/AnalysisView.xaml.cs','DMM-Line/Reports/AnalysisPdfReportDocument.cs','DMM-Line.ViewModels/Pages/AnalysisViewModel.cs','DMM-Line/Services/ShellLauncherService.cs')

page('19 Configuração localização e workspace')
h('Preferências persistidas')
p('AppSettingsService grava JSON em %APPDATA%/DMM-Line/appsettings.json. O record contém Language, Theme, Hp3478APowerLineFrequency, SimulationModeEnabled e Ty720SerialPort. Os defaults são PortugueseBrazil, Light, Hz60, false e COM3. Load retorna os defaults quando o arquivo não existe, a desserialização retorna null ou ocorre uma exceção; Save cria a pasta e escreve o arquivo.')
p('Os setters de SettingsViewModel aplicam a alteração ao serviço correspondente e persistem as preferências. A porta TY720 é tratada por InstrumentsViewModel e preservada nas gravações das demais configurações. Endereços Hantek e HP são inicializados pelos textos de configuração e não fazem parte desse record de preferências.')
h('Idioma e tema')
p('LocalizationService mantém textos para Português-BR e English, altera a cultura e publica LanguageChanged. LocalizedViewModelBase encaminha o evento para as páginas. Parte dos textos usa chaves; parte usa condicionais de idioma diretamente no código. Logo, a tradução de um recurso novo pode exigir alteração em mais de um arquivo.')
p('IAppThemeService expõe CurrentTheme, SetTheme e ThemeChanged. AppThemeService integra os recursos e brushes WPF com WPF-UI. As Views dos gráficos observam mudanças de tema para atualizar cores, superfícies e eixos. A identidade visual é composta pelos arquivos de imagem em Assets/Images e pelo controle SevenSegmentText.')
h('Acesso a arquivos e interação Windows')
table(['Serviço','Contrato e caminho'],[
('WorkspaceFileService','Documents/DMM-Line/Test e Documents/DMM-Line/Report; criação, contagem e busca do arquivo mais recente.'),
('UserDialogService','OpenFileDialog, SaveFileDialog, confirmação YesNoCancel e MessageBox de erro.'),
('ShellLauncherService','Process.Start com UseShellExecute para abrir arquivos por associação do Windows.'),
('Interfaces Common/Workspace','Isolam os ViewModels dos diálogos WPF e da abertura concreta por Shell.')],[4.5,12.5])
p('O sistema não implementa nesse fluxo controle de acesso próprio, criptografia dos ensaios ou sincronização remota. Arquivos e preferências seguem o acesso do usuário Windows. O fallback silencioso de Load favorece a inicialização, mas não fornece diagnóstico visível de uma preferência corrompida.')
ref('DMM-Line.ViewModels/Services/AppSettingsService.cs','DMM-Line.ViewModels/Localization/LocalizationService.cs','DMM-Line/AppThemeService.cs','DMM-Line/Services','DMM-Line.Common/Workspace')

page('20 Implantação e dependências externas')
fig('deploy','UML de deployment da estação e dos instrumentos')
p('A aplicação depende de Windows e dos componentes .NET/WPF do target net10.0-windows. Hantek e HP exigem um runtime VISA e drivers compatíveis com o transporte e o adaptador. O TY720 requer uma porta Virtual COM funcional e driver correspondente. Esses requisitos externos precisam ser verificados na estação; não são satisfeitos apenas pelas referências gerenciadas.')
p('SQLitePCLRaw é configurado por SqliteProviderInitializer com SQLite3Provider_winsqlite3 e Lazy para inicialização única. O banco usa a biblioteca SQLite fornecida no Windows por esse provider. Os relatórios dependem de SkiaSharp e de seus native assets. A arquitetura e o carregamento de DLLs devem ser compatíveis com o processo instalado.')
p('O projeto Setup define TargetPlatform = 1 e instalação em ProgramFiles64Folder, indicando empacotamento x64 nesse formato de projeto. O arquivo também contém um bootstrapper de .NET Framework 4.7.2, enquanto o aplicativo é .NET 10. Esse item deve ser revisado no processo de distribuição; não demonstra que a aplicação seja baseada em .NET Framework nem que o runtime .NET 10 seja instalado automaticamente.')
ref('DMM-Line.Setup/DMM-Line.Setup.vdproj','DMM-Line/DMM-Line.csproj','DMM-Line.Infrastructure/Data/SqliteProviderInitializer.cs','DMM-Line.Infrastructure/Instruments/Visa/VisaNative.cs')

page('21 Dependências build e ferramentas auxiliares')
table(['Projeto ou arquivo','Dependência ou configuração declarada'],[
('global.json','SDK 10.0.201; rollForward latestFeature.'),
('DMM-Line','net10.0-windows; WinExe; UseWPF; Nullable e ImplicitUsings habilitados.'),
('Interface e gráficos','WPF-UI 4.3.0; ScottPlot.WPF 5.1.59.'),
('Relatórios','SkiaSharp 3.119.0; SkiaSharp.NativeAssets.Win32 3.119.0.'),
('ViewModels','CommunityToolkit.Mvvm 8.4.2.'),
('Infrastructure','Microsoft.Data.Sqlite.Core 10.0.10; SQLitePCLRaw.provider.winsqlite3 2.1.11; System.IO.Ports 10.0.10.'),
('tools/DmmInspector','Executable net10.0 com os mesmos pacotes SQLite declarados na infraestrutura.'),
('DMM-Line.Setup','Projeto .vdproj; ProductVersion 1.0.0; fabricante Da Vinci Desenvolvimento Digital.')],[5,12])
h('Organização de build')
p('A solução .slnx reúne os quatro projetos C# da aplicação e o installer. O build do executable restaura e compila os projetos referenciados. O .vdproj exige uma ferramenta compatível com projetos de Setup; não se deve pressupor que um build do executable gere o MSI. Para validar somente o aplicativo, o alvo natural é DMM-Line/DMM-Line.csproj.')
p('DMM-Line.csproj remove Docs de Compile, Page, Resource e EmbeddedResource e os inclui como None. Também exclui Views/DAQ_View.xaml e o respectivo code-behind. Assim, o protótipo DAQ_View e os projetos de exemplo dos fabricantes não fazem parte da interface compilada. Assets são declarados como Resource ou Content conforme sua finalidade.')
h('Ferramentas e materiais de apoio')
p('DmmInspector percorre arquivos .dmm de uma pasta fornecida por argumento ou do caminho default codificado. Mostra colunas de configuração, um registro de configuração e algumas amostras Hantek. É uma ferramenta de inspeção de banco, sem validar todo o ensaio nem substituir testes automatizados.')
p('tools/create_hp3478a_calibration_doc.py produz um documento de calibração. Os scripts e documentos em build registram trabalhos auxiliares anteriores de comunicação, relatórios e displays. Os manuais e SDKs em Docs/HDM3065, Docs/HP3478A e Docs/TY720 apoiam a manutenção. Esta análise não usa os exemplos desses SDKs como prova de funcionalidades integradas ao produto.')
ref('global.json','DMM-Line.slnx','DMM-Line/DMM-Line.csproj','tools/DmmInspector/Program.cs','tools/create_hp3478a_calibration_doc.py')

page('22 Limitações observadas e validação recomendada')
p('Os pontos a seguir são conclusões da análise do código. Não representam falhas reproduzidas em bancada. As recomendações descrevem trabalho futuro e não foram implementadas durante a produção desta documentação.')
table(['Evidência observada','Implicação e validação recomendada'],[
('Aquisição orquestrada em AcquisitionView','O ciclo de coleta depende do ciclo da View. Validar navegação, recriação visual e fechamento da janela durante execução; considerar um serviço de aquisição independente.'),
('Channel sem limite e listas em memória','Coletas longas podem ampliar consumo de memória. Medir filas e uso de memória com disco lento e ensaios extensos.'),
('INSERT por amostra sem batch explícito','O throughput depende da escrita SQLite. Medir latência e avaliar transações em lote com critérios de durabilidade.'),
('Arquivo final criado por File.Copy','Interrupção durante a cópia pode deixar destino incompleto. Avaliar publicação por arquivo intermediário e política de recuperação de temporários.'),
('Snapshot inicial de configuração','Mudanças durante o ensaio não têm histórico próprio. Avaliar eventos de configuração e associação a segmentos.'),
('Timestamps estimados e pares por tolerância','Resultados conjuntos podem incluir desalinhamento temporal. Validar com sinal comum e documentar uncertainty compatível com o uso.'),
('DetectHp aceita abertura GPIB','A abertura confirma acesso ao recurso, não o modelo. Verificar endereço e equipamento antes da operação.'),
('Setup contém requisito legado','Revisar bootstrapper e runtime .NET 10 em máquina limpa, incluindo VISA, drivers e native assets.'),
('Sem projeto de unit tests na solução','O modo simulado não constitui evidência automática. Priorizar testes de parser, timing, SQLite, compatibilidade e fórmulas.'),
('Falhas de Load das preferências viram Default','Uma configuração inválida pode passar sem diagnóstico. Avaliar log e aviso de recuperação de preferências.')],[6.1,10.9])
p('Também merecem validação a troca do modo de simulação com sessão ativa, a drenagem da fila após erro, o cancelamento durante timeout nativo e as diferenças de guardas numéricas entre resumo e séries derivadas. Não foram identificados na solução um pipeline de CI ou um mecanismo central de logging persistente para esses fluxos.')
ref('DMM-Line/Views/AcquisitionView.xaml.cs','DMM-Line.Infrastructure/Tests/SqliteAcquisitionTestFileService.cs','DMM-Line.Infrastructure/Instruments/HybridInstrumentConnectionService.cs','DMM-Line.Setup/DMM-Line.Setup.vdproj')

page('23 Orientações para manutenção e extensão')
h('Adicionar um instrumento')
p('O primeiro ponto de extensão é InstrumentKind, seguido dos contratos e configurações necessários em Common. A implementação real deve encapsular sessão, timeout, serialização e descarte, respeitando IInstrumentConnectionService. A simulação deve aceitar os comandos efetivamente usados pela aplicação e gerar respostas coerentes com o parser correspondente.')
p('No ViewModel de instrumentos, incluir endereço, detecção, conexão e estado. No de aquisição, fornecer funções, ranges, taxas, aplicação da configuração e interpretação da resposta. A View atual contém branches por InstrumentKind e loops especializados; ela também precisará ser estendida. MainWindowViewModel, Home, XAMLs, schema e leitor possuem referências explícitas aos três modelos existentes.')
p('Essa extensão não é um plugin automaticamente descoberto. A solução usa decisões explícitas em enums, switches e construtores. Extrair estratégias de aquisição e uma configuração genérica pode reduzir o número de pontos alterados, mas isso seria uma evolução da arquitetura atual.')
h('Evoluir o formato de arquivo')
p('Alterar os records em Common, CreateSchemaAsync e os INSERTs do writer em conjunto. Atualizar o leitor para lidar com o novo campo e com arquivos antigos. Formalizar uma versão do schema tornaria a evolução mais previsível. Preservar RawMeasurement permite revisar o parsing sem descartar a resposta original.')
h('Acrescentar análise ou relatório')
p('Colocar regras numéricas em componentes testáveis e manter claro quais séries e escopos alimentam o resultado. Quando a regra usa pares, declarar tolerância, tratamento de divisões e valores descartados. Atualizar as estruturas retornadas ao gráfico e os dados de relatório; o PDF não recebe automaticamente qualquer nova propriedade adicionada à tela.')
h('Critérios de verificação sugeridos')
p('Para parser e apresentação, cobrir notação científica, prefixos, sinal, overload e respostas RR. Para persistência, cobrir arquivo sem colunas novas, writer com falha, cancelamento e salvamento agendado. Para aquisição, cobrir pausa, término por duração e mudança de configuração. Para análise, usar conjuntos conhecidos para média, σ populacional, outliers, pareamento e energia. Na bancada, confirmar as sequências de comando e os tempos efetivos por transporte.')
ref('DMM-Line.Common/Instruments/InstrumentKind.cs','DMM-Line.ViewModels/Pages/AcquisitionViewModel.cs','DMM-Line/Views/AcquisitionView.xaml.cs','DMM-Line.Infrastructure/Tests','DMM-Line/Reports/AnalysisPdfReportDocument.cs')

# Inventário gerado a partir dos fontes de produto, com localização verificável.
groups=[('24 Catálogo dos contratos e infraestrutura',['DMM-Line.Common','DMM-Line.Infrastructure']),('25 Catálogo dos ViewModels',['DMM-Line.ViewModels']),('26 Catálogo da interface e materiais auxiliares',['DMM-Line'])]
descriptions={
'ViewModelBase.cs':'Base observável e despacho pelo SynchronizationContext.', 'LocalizedViewModelBase.cs':'Assinatura de idioma e acesso a textos localizados.',
'MainWindowViewModel.cs':'Composição das páginas e navegação do shell.', 'HomeViewModel.cs':'Resumo operacional e arquivos recentes.',
'InstrumentsViewModel.cs':'Detecção, conexão, desconexão e endereços.', 'AcquisitionViewModel.cs':'Configuração, comandos, display e estado da coleta.',
'AnalysisViewModel.cs':'Filtros, séries, estatística e exportação.', 'SettingsViewModel.cs':'Preferências e comando de calibração HP.',
'AppSettingsService.cs':'Contrato, record e persistência JSON das preferências.', 'Hp3478ASettingsService.cs':'Contrato e frequência de rede HP.',
'LocalizationService.cs':'Textos e mudança de cultura.', 'LanguageOption.cs':'Item de seleção de idioma.', 'AppLanguage.cs':'Idiomas disponíveis.',
'HantekHdm3065Functions.cs':'Funções, ranges, NPLC e comandos Hantek.', 'Hp3478AFunctions.cs':'Funções, ranges, resolução e ritmo HP.',
'Ty720Functions.cs':'Funções, parser RR e unidades TY720.', 'MeasurementPresentation.cs':'Normalização de nomes, modos e unidades.',
'SimulationModeService.cs':'Contrato e evento do modo simulado.', 'MeasurementNumeric.cs':'Validade e limite de magnitude numérica.',
'AcquisitionTestPersistence.cs':'Contratos da sessão e records de configuração e medição.', 'AcquisitionAnalysis.cs':'Contrato de leitura e records de análise.',
'SqliteAcquisitionTestFileService.cs':'Schema, snapshot e writer assíncrono SQLite.', 'SqliteAcquisitionAnalysisService.cs':'Leitura read only e compatibilidade de schema.',
'SqliteProviderInitializer.cs':'Inicialização única do provider winsqlite3.',
'HybridInstrumentConnectionService.cs':'Seleção real ou simulada e eventos.', 'VisaInstrumentConnectionService.cs':'Contexts, descoberta e operações reais.',
'SimulatedInstrumentConnectionService.cs':'Respostas e estado sintéticos.', 'Ty720SerialSession.cs':'SerialPort e protocolo de linha ASCII.',
'VisaSession.cs':'Wrapper de sessões e operações VISA.', 'VisaNative.cs':'Declarações nativas da biblioteca VISA.', 'VisaException.cs':'Status e classificação de erros VISA.',
'InstrumentKind.cs':'Enum dos três instrumentos.', 'IInstrumentConnectionService.cs':'Contrato de comunicação assíncrona.',
'InstrumentConnectionSettings.cs':'Kind, resource e timeout.', 'InstrumentConnectionResult.cs':'Resultado, identidade e resource resolvido.',
'InstrumentConnectionStateChangedEventArgs.cs':'Payload do evento de conexão.',
'AppThemeOption.cs':'Enum de temas.', 'IAppThemeService.cs':'Contrato de aplicação e notificação de tema.', 'ThemeOptionItem.cs':'Item de seleção de tema.',
'FileDialogRequest.cs':'Parâmetros de diálogos de arquivo.', 'IUserDialogService.cs':'Contrato de diálogos e mensagens.',
'IWorkspaceFileService.cs':'Contrato de pastas, contagem e arquivo recente.', 'IShellLauncherService.cs':'Contrato de abertura de arquivo.', 'WorkspaceFileInfo.cs':'Dados de arquivo do workspace.',
'App.xaml.cs':'Startup e composição concreta.', 'App.xaml':'Recursos globais WPF e estilos.', 'AppThemeService.cs':'Temas, brushes e integração WPF-UI.',
'MainWindow.xaml':'Layout do shell, DataTemplates e navegação.', 'MainWindow.xaml.cs':'DataContext e composição alternativa.',
'SplashScreenWindow.xaml':'Layout de abertura.', 'SplashScreenWindow.xaml.cs':'Janela de abertura.', 'AssemblyInfo.cs':'Metadados WPF e ThemeInfo.',
'AcquisitionView.xaml':'Controles, tabelas e gráfico de aquisição.', 'AcquisitionView.xaml.cs':'Loops, timing, supervisor e salvamento.',
'AnalysisView.xaml':'Controles e gráficos de análise.', 'AnalysisView.xaml.cs':'Plotagem, cursores, histogramas e exportação PDF.',
'HomeView.xaml':'Resumo operacional.', 'HomeView.xaml.cs':'Inicialização da View.',
'InstrumentsView.xaml':'Formulário de conexão dos instrumentos.', 'InstrumentsView.xaml.cs':'Inicialização da View.',
'Settings.xaml':'Formulário de preferências.', 'Settings.xaml.cs':'Inicialização da View.',
'DAQ_View.xaml':'Protótipo excluído de Page no csproj.', 'DAQ_View.xaml.cs':'Protótipo excluído de Compile no csproj.',
'SevenSegmentText.cs':'Control WPF com desenho geométrico de caracteres.', 'AnalysisPdfReportDocument.cs':'Dados e renderização paginada de PDF.',
'WorkspaceFileService.cs':'Pastas, contagem e arquivos recentes.', 'UserDialogService.cs':'Implementação Windows dos diálogos.', 'ShellLauncherService.cs':'Abertura por associação do Windows.'}
for title,dirs in groups:
    page(title)
    p('Os caminhos abaixo são relativos à raiz do repositório. O catálogo agrupa código de produto; arquivos gerados e SDKs de fabricantes não são listados como classes da aplicação.')
    rows=[]
    for folder in dirs:
        for f in sorted((ROOT/folder).rglob('*')):
            if f.suffix not in ['.cs','.xaml']:continue
            if any(x in f.parts for x in ['bin','obj','Docs']):continue
            rel=f.relative_to(ROOT).as_posix()
            # Compacta o prefixo comum sem perder a identificação do projeto.
            rows.append((rel,descriptions.get(f.name,'Suporte ao componente conforme seu namespace.')))
    table(['Arquivo','Responsabilidade'],rows,[10.1,6.9],compact=True)
    if dirs==['DMM-Line']:
        h('Itens complementares')
        p('DMM-Line.slnx organiza a solução; global.json fixa a política do SDK. Os arquivos .csproj declaram targets, referências e recursos. DMM-Line.Setup/DMM-Line.Setup.vdproj define o installer. tools/DmmInspector contém o utilitário de inspeção. Assets/Images reúne logos, ícones e imagens de instrumentos. Docs reúne os manuais e exemplos excluídos do build. build contém documentos e scripts auxiliares; .gitignore exclui artefatos usuais do Visual Studio e de compilação.')

page('27 Glossário e rastreabilidade da revisão')
table(['Termo técnico','Significado neste projeto'],[
('MVVM','Separação entre View, ViewModel e dados ou serviços; implementada com lógica adicional no code-behind.'),
('Composition root','Ponto que cria as implementações concretas e conecta suas dependências.'),
('VISA','API de comunicação de instrumentos usada pelo wrapper nativo para Hantek e HP.'),
('SCPI','Comandos textuais usados principalmente na integração Hantek.'),
('GPIB','Barramento acessado por resource VISA na integração HP.'),
('Virtual COM','Porta serial apresentada ao Windows na integração TY720.'),
('NPLC','Number of Power Line Cycles; parâmetro de integração apresentado para Hantek.'),
('Range e auto range','Faixa de medição selecionada ou controlada automaticamente pelo instrumento.'),
('Buffered acquisition','Coleta que usa memória de leituras do equipamento e transferência em lotes.'),
('Channel','Fila assíncrona entre producers de medição e o writer SQLite.'),
('TimestampSource','Origem declarada da estimativa temporal de uma amostra.'),
('UML','Notação usada para componentes, classes, sequência, estados e deployment neste documento.')],[4.4,12.6])
h('Base de evidência')
p('Revisão produzida em 11 de novembro de 2026, a partir do workspace DMM-Line e do commit de referência 614e477. O conteúdo reflete os arquivos locais examinados, incluindo o installer modificado anteriormente. Cada capítulo identifica suas fontes principais em caminhos relativos. Esses caminhos e os nomes de métodos permitem localizar a implementação sem depender de números de linha que mudam com futuras edições.')
p('A análise prioriza o comportamento demonstrado pelo código e pelas declarações de projeto. Os nomes de interfaces e classes permanecem em inglês. Os diagramas representam dependências e interações selecionadas, e não um dump de todas as propriedades. O diagrama de dados indica associações lógicas, sem afirmar relacionamentos SQL não declarados.')
h('Validação realizada e limites')
p('Foram conferidos os projetos e suas referências, a composição dos serviços, os caminhos reais e simulados de comunicação, os fluxos de aquisição e salvamento, o schema SQLite e sua leitura, os algoritmos centrais de análise e a geração de relatórios. A produção do documento inclui verificação do arquivo Word e inspeção visual de suas páginas renderizadas. Não houve alteração funcional no código da aplicação, build de validação, teste automatizado, comunicação com hardware ou operação de calibração nesta revisão.')

doc.save(OUT)
(WORK/'outline.json').write_text(json.dumps({'sections':pages,'figures':figcount,'output':str(OUT)},ensure_ascii=False,indent=2),encoding='utf-8')
print(str(OUT))
print(f'{len(pages)} unidades editoriais; {figcount} diagramas UML')
