from __future__ import annotations

from pathlib import Path

from docx import Document
from docx.enum.section import WD_SECTION
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_CELL_VERTICAL_ALIGNMENT
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Inches, Pt, RGBColor


OUT = Path(r"C:\Users\haisl\source\repos\DMM-Line\build\Tutorial_Fonte_Digital7_WPF.docx")


BLUE = RGBColor(31, 78, 121)
LIGHT_BLUE = "D9EAF7"
PALE_BLUE = "EEF6FC"
GRAY = RGBColor(90, 90, 90)
CODE_BG = "F2F2F2"
WARN_BG = "FFF2CC"
OK_BG = "E2F0D9"


def set_cell_shading(cell, fill: str) -> None:
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = tc_pr.find(qn("w:shd"))
    if shd is None:
        shd = OxmlElement("w:shd")
        tc_pr.append(shd)
    shd.set(qn("w:fill"), fill)


def set_cell_border(cell, color: str = "B7C9D8") -> None:
    tc_pr = cell._tc.get_or_add_tcPr()
    borders = tc_pr.first_child_found_in("w:tcBorders")
    if borders is None:
        borders = OxmlElement("w:tcBorders")
        tc_pr.append(borders)
    for edge in ("top", "left", "bottom", "right"):
        tag = "w:{}".format(edge)
        element = borders.find(qn(tag))
        if element is None:
            element = OxmlElement(tag)
            borders.append(element)
        element.set(qn("w:val"), "single")
        element.set(qn("w:sz"), "6")
        element.set(qn("w:space"), "0")
        element.set(qn("w:color"), color)


def set_cell_margins(cell, top=90, start=120, bottom=90, end=120) -> None:
    tc_pr = cell._tc.get_or_add_tcPr()
    margins = tc_pr.first_child_found_in("w:tcMar")
    if margins is None:
        margins = OxmlElement("w:tcMar")
        tc_pr.append(margins)
    for m, v in (("top", top), ("start", start), ("bottom", bottom), ("end", end)):
        node = margins.find(qn(f"w:{m}"))
        if node is None:
            node = OxmlElement(f"w:{m}")
            margins.append(node)
        node.set(qn("w:w"), str(v))
        node.set(qn("w:type"), "dxa")


def set_repeat_table_header(row) -> None:
    tr_pr = row._tr.get_or_add_trPr()
    tbl_header = OxmlElement("w:tblHeader")
    tbl_header.set(qn("w:val"), "true")
    tr_pr.append(tbl_header)


def set_table_width(table, width_pct=100) -> None:
    tbl_pr = table._tbl.tblPr
    tbl_w = tbl_pr.find(qn("w:tblW"))
    if tbl_w is None:
        tbl_w = OxmlElement("w:tblW")
        tbl_pr.append(tbl_w)
    tbl_w.set(qn("w:w"), str(width_pct * 50))
    tbl_w.set(qn("w:type"), "pct")


def add_page_number(paragraph) -> None:
    paragraph.alignment = WD_ALIGN_PARAGRAPH.RIGHT
    run = paragraph.add_run("Pagina ")
    fld_begin = OxmlElement("w:fldChar")
    fld_begin.set(qn("w:fldCharType"), "begin")
    instr = OxmlElement("w:instrText")
    instr.set(qn("xml:space"), "preserve")
    instr.text = "PAGE"
    fld_sep = OxmlElement("w:fldChar")
    fld_sep.set(qn("w:fldCharType"), "separate")
    text = OxmlElement("w:t")
    text.text = "1"
    fld_end = OxmlElement("w:fldChar")
    fld_end.set(qn("w:fldCharType"), "end")
    run._r.append(fld_begin)
    run._r.append(instr)
    run._r.append(fld_sep)
    run._r.append(text)
    run._r.append(fld_end)


def add_code(doc: Document, code: str) -> None:
    table = doc.add_table(rows=1, cols=1)
    table.autofit = True
    set_table_width(table)
    cell = table.cell(0, 0)
    set_cell_shading(cell, CODE_BG)
    set_cell_border(cell, "D0D0D0")
    set_cell_margins(cell, top=110, start=130, bottom=110, end=130)
    p = cell.paragraphs[0]
    p.paragraph_format.space_after = Pt(0)
    for index, line in enumerate(code.strip("\n").splitlines()):
        if index:
            p.add_run().add_break()
        run = p.add_run(line)
        run.font.name = "Consolas"
        run._element.rPr.rFonts.set(qn("w:eastAsia"), "Consolas")
        run.font.size = Pt(9)


def add_note(doc: Document, title: str, body: str, fill: str) -> None:
    table = doc.add_table(rows=1, cols=1)
    set_table_width(table)
    cell = table.cell(0, 0)
    set_cell_shading(cell, fill)
    set_cell_border(cell, "B8A25A" if fill == WARN_BG else "7CA66A")
    set_cell_margins(cell, top=130, start=150, bottom=130, end=150)
    p = cell.paragraphs[0]
    p.paragraph_format.space_after = Pt(2)
    run = p.add_run(title)
    run.bold = True
    run.font.color.rgb = BLUE
    p2 = cell.add_paragraph(body)
    p2.paragraph_format.space_after = Pt(0)
    p2.paragraph_format.line_spacing = 1.08


def add_bullets(doc: Document, items: list[str]) -> None:
    for item in items:
        p = doc.add_paragraph(style="List Bullet")
        p.add_run(item)


def add_numbered(doc: Document, items: list[str]) -> None:
    for item in items:
        p = doc.add_paragraph(style="List Number")
        p.add_run(item)


def add_checklist_table(doc: Document, rows: list[tuple[str, str]]) -> None:
    table = doc.add_table(rows=1, cols=3)
    table.style = "Table Grid"
    set_table_width(table)
    headers = ["OK", "Verificacao", "Resultado esperado"]
    for idx, text in enumerate(headers):
        cell = table.cell(0, idx)
        set_cell_shading(cell, LIGHT_BLUE)
        set_cell_border(cell)
        set_cell_margins(cell)
        cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
        run = cell.paragraphs[0].add_run(text)
        run.bold = True
        run.font.color.rgb = BLUE
    set_repeat_table_header(table.rows[0])
    for check, expected in rows:
        cells = table.add_row().cells
        values = ["[ ]", check, expected]
        for idx, value in enumerate(values):
            cell = cells[idx]
            set_cell_border(cell)
            set_cell_margins(cell)
            cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
            para = cell.paragraphs[0]
            if idx == 0:
                para.alignment = WD_ALIGN_PARAGRAPH.CENTER
            para.add_run(value)
    widths = [Cm(1.2), Cm(7.1), Cm(8.0)]
    for row in table.rows:
        for idx, width in enumerate(widths):
            row.cells[idx].width = width


def format_document(doc: Document) -> None:
    section = doc.sections[0]
    section.top_margin = Cm(1.8)
    section.bottom_margin = Cm(1.7)
    section.left_margin = Cm(2.0)
    section.right_margin = Cm(2.0)

    styles = doc.styles
    normal = styles["Normal"]
    normal.font.name = "Aptos"
    normal._element.rPr.rFonts.set(qn("w:eastAsia"), "Aptos")
    normal.font.size = Pt(10.5)
    normal.paragraph_format.space_after = Pt(6)
    normal.paragraph_format.line_spacing = 1.08

    for name, size, color in [
        ("Title", 24, BLUE),
        ("Heading 1", 16, BLUE),
        ("Heading 2", 13, BLUE),
        ("Heading 3", 11, BLUE),
    ]:
        style = styles[name]
        style.font.name = "Aptos Display" if name in ("Title", "Heading 1") else "Aptos"
        style._element.rPr.rFonts.set(qn("w:eastAsia"), style.font.name)
        style.font.size = Pt(size)
        style.font.color.rgb = color
        style.font.bold = True
        style.paragraph_format.space_before = Pt(12 if name != "Title" else 0)
        style.paragraph_format.space_after = Pt(5)

    for section in doc.sections:
        footer = section.footer.paragraphs[0]
        footer.style = doc.styles["Normal"]
        footer.runs.clear()
        run = footer.add_run("DMM-Line - Tutorial de fonte embutida em WPF")
        run.font.size = Pt(8.5)
        run.font.color.rgb = GRAY
        add_page_number(section.footer.add_paragraph())


def main() -> None:
    doc = Document()
    format_document(doc)

    title = doc.add_paragraph(style="Title")
    title.alignment = WD_ALIGN_PARAGRAPH.CENTER
    title.add_run("Tutorial: fonte Digital-7 Mono embutida no WPF")

    subtitle = doc.add_paragraph()
    subtitle.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run = subtitle.add_run(
        "Como incluir uma fonte no projeto para que ela acompanhe a aplicacao "
        "em instalacoes feitas em outros computadores"
    )
    run.font.size = Pt(12)
    run.font.color.rgb = GRAY

    meta = doc.add_table(rows=4, cols=2)
    set_table_width(meta, 88)
    meta_rows = [
        ("Projeto de referencia", "DMM-Line"),
        ("Tecnologia", "WPF com .NET 10"),
        ("Fonte usada", "Digital-7 Mono"),
        ("Padrao validado", "Mesmo conceito aplicado no projeto ITest"),
    ]
    for i, (k, v) in enumerate(meta_rows):
        for j, text in enumerate((k, v)):
            cell = meta.cell(i, j)
            set_cell_border(cell)
            set_cell_margins(cell)
            if j == 0:
                set_cell_shading(cell, PALE_BLUE)
                cell.paragraphs[0].add_run(text).bold = True
            else:
                cell.paragraphs[0].add_run(text)

    doc.add_paragraph()
    add_note(
        doc,
        "Resumo executivo",
        "Para a fonte acompanhar a aplicacao, ela deve ser adicionada ao projeto como Resource "
        "e referenciada por uma URI pack://application em um recurso global FontFamily. As views "
        "devem usar esse recurso global com StaticResource. Nao dependa do nome da fonte instalada "
        "no Windows, porque em outro computador ela pode nao existir.",
        OK_BG,
    )

    doc.add_heading("1. Problema que este procedimento resolve", level=1)
    doc.add_paragraph(
        "Em WPF, escrever FontFamily=\"Digital-7 Mono\" usa uma fonte instalada no Windows. "
        "Isso funciona no computador de desenvolvimento quando a fonte esta instalada no sistema, "
        "mas falha silenciosamente em outro computador: o WPF substitui por outra fonte."
    )
    doc.add_paragraph(
        "O objetivo deste tutorial e fazer a fonte viajar junto com o executavel e com o instalador, "
        "sem exigir que o usuario instale a fonte manualmente no Windows."
    )

    doc.add_heading("2. Conceito correto no WPF", level=1)
    add_bullets(
        doc,
        [
            "A fonte deve estar dentro do projeto, por exemplo em Assets\\Fonts.",
            "O arquivo .ttf ou .otf deve ter Build Action igual a Resource.",
            "A referencia no XAML deve usar o nome interno da familia da fonte, nao necessariamente o nome do arquivo.",
            "A forma mais robusta e declarar um FontFamily global no App.xaml e reutilizar esse recurso nas views.",
            "O dropdown de fontes do Visual Studio pode nao mostrar a fonte embutida. Isso e normal.",
        ],
    )

    doc.add_heading("3. Estrutura recomendada de pastas", level=1)
    doc.add_paragraph("Organize as fontes em uma pasta propria dentro do projeto WPF:")
    add_code(
        doc,
        r"""
DMM-Line
  DMM-Line
    Assets
      Fonts
        digital-7 (mono).ttf
        digital-7 (mono italic).ttf
      Images
        ...
    App.xaml
    DMM-Line.csproj
    Views
      AcquisitionView.xaml
""",
    )

    doc.add_page_break()
    doc.add_heading("4. Passo a passo no Visual Studio", level=1)
    add_numbered(
        doc,
        [
            "Crie a pasta Assets\\Fonts dentro do projeto WPF.",
            "Adicione os arquivos da fonte, por exemplo digital-7 (mono).ttf e digital-7 (mono italic).ttf.",
            "Selecione cada arquivo de fonte no Solution Explorer.",
            "Na janela Properties, configure Build Action como Resource.",
            "Nao use Copy always como mecanismo principal para a fonte funcionar no WPF; o importante e ela ser Resource. CopyToOutputDirectory pode ser usado para manter paridade com outro projeto, mas a resolucao por pack URI usa o recurso embutido.",
            "Compile o projeto e corrija qualquer referencia XAML antiga que ainda use FontFamily=\"Digital-7 Mono\".",
        ],
    )

    doc.add_heading("5. Configuracao no arquivo .csproj", level=1)
    doc.add_paragraph(
        "No DMM-Line, o arquivo .csproj ficou com as fontes declaradas como Resource. "
        "A forma abaixo tambem inclui CopyToOutputDirectory para manter um padrao semelhante ao usado no ITest."
    )
    add_code(
        doc,
        r"""
<ItemGroup>
  <None Remove="Assets\Fonts\digital-7 %28mono italic%29.ttf" />
  <None Remove="Assets\Fonts\digital-7 %28mono%29.ttf" />
</ItemGroup>

<ItemGroup>
  <Resource Include="Assets\Fonts\digital-7 (mono italic).ttf">
    <CopyToOutputDirectory>Always</CopyToOutputDirectory>
  </Resource>
  <Resource Include="Assets\Fonts\digital-7 (mono).ttf">
    <CopyToOutputDirectory>Always</CopyToOutputDirectory>
  </Resource>
</ItemGroup>
""",
    )
    add_note(
        doc,
        "Atencao ao nome do arquivo",
        "O nome do arquivo pode ter espacos e parenteses. No item None Remove, o Visual Studio pode gravar "
        "os parenteses codificados como %28 e %29. Isso e aceitavel. No Resource Include, o caminho pode aparecer "
        "com os parenteses normais.",
        WARN_BG,
    )

    doc.add_page_break()
    doc.add_heading("6. Declarar a fonte globalmente no App.xaml", level=1)
    doc.add_paragraph(
        "O padrao mais limpo e declarar a fonte uma vez em App.xaml. Essa foi a diferenca importante "
        "em relacao a tentativa inicial, que usava uma URI relativa diretamente dentro da view."
    )
    add_code(
        doc,
        r"""
<Application.Resources>
  <ResourceDictionary>
    <ResourceDictionary.MergedDictionaries>
      <ui:ThemesDictionary Theme="Light" />
      <ui:ControlsDictionary />
    </ResourceDictionary.MergedDictionaries>

    <FontFamily x:Key="AppDigitalMonoFont">
      pack://application:,,,/Assets/Fonts/#Digital-7 Mono
    </FontFamily>

    <!-- demais recursos da aplicacao -->
  </ResourceDictionary>
</Application.Resources>
""",
    )
    doc.add_paragraph(
        "A parte apos o caractere # deve ser o nome interno da familia da fonte. Para este arquivo, "
        "o nome interno confirmado foi Digital-7 Mono."
    )

    doc.add_heading("7. Usar a fonte nas views", level=1)
    doc.add_paragraph(
        "Nas views, use o recurso declarado em App.xaml. Exemplo aplicado em AcquisitionView.xaml:"
    )
    add_code(
        doc,
        r"""
<TextBlock x:Name="txt_DisplayValue"
           FontFamily="{StaticResource AppDigitalMonoFont}"
           FontSize="42"
           FontWeight="SemiBold"
           Foreground="#FF68C0FF"
           Text="{Binding HantekDisplayValue}" />
""",
    )
    doc.add_paragraph("Evite estas formas quando a intencao for empacotar a fonte:")
    add_code(
        doc,
        r"""
<!-- Depende da fonte instalada no Windows -->
FontFamily="Digital-7 Mono"

<!-- URI relativa dentro de uma view; pode resolver de forma inesperada -->
FontFamily="./Assets/Fonts/#Digital-7 Mono"

<!-- Incorreto: falta o # antes do nome interno da familia -->
FontFamily="./Assets/Fonts/Digital-7 Mono"
""",
    )

    doc.add_page_break()
    doc.add_heading("8. Comparacao com o projeto ITest", level=1)
    doc.add_paragraph(
        "O projeto ITest usa o mesmo principio: declara fontes como Resource no .csproj e cria recursos "
        "FontFamily globais no App.xaml."
    )
    table = doc.add_table(rows=1, cols=3)
    table.style = "Table Grid"
    set_table_width(table)
    for idx, header in enumerate(["Item", "ITest", "DMM-Line recomendado"]):
        cell = table.cell(0, idx)
        set_cell_shading(cell, LIGHT_BLUE)
        set_cell_border(cell)
        set_cell_margins(cell)
        cell.paragraphs[0].add_run(header).bold = True
    set_repeat_table_header(table.rows[0])
    rows = [
        ("Pasta", "Resources\\Fonts", "Assets\\Fonts"),
        ("Build Action", "Resource", "Resource"),
        ("Declaracao global", "AppDigitalMonoFont no App.xaml", "AppDigitalMonoFont no App.xaml"),
        ("URI", "pack://application:,,,/Resources/Fonts/#Digital-7 Mono", "pack://application:,,,/Assets/Fonts/#Digital-7 Mono"),
        ("Uso nas telas", "{StaticResource AppDigitalMonoFont}", "{StaticResource AppDigitalMonoFont}"),
    ]
    for row_values in rows:
        cells = table.add_row().cells
        for idx, value in enumerate(row_values):
            cell = cells[idx]
            set_cell_border(cell)
            set_cell_margins(cell)
            cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
            cell.paragraphs[0].add_run(value)

    doc.add_page_break()
    doc.add_heading("9. Como validar antes de gerar o instalador", level=1)
    add_checklist_table(
        doc,
        [
            ("Buscar FontFamily vazio", "Nao deve existir FontFamily=\"\" no projeto."),
            ("Buscar uso direto da fonte", "Evitar FontFamily=\"Digital-7 Mono\" nas telas que dependem da fonte empacotada."),
            ("Compilar Debug", "O projeto deve compilar sem erro de XAML."),
            ("Abrir a tela em runtime", "A tela deve exibir os numeros com aparencia Digital-7 Mono."),
            ("Publicar Release", "dotnet publish -c Release deve concluir com sucesso."),
            ("Instalar em maquina sem a fonte", "A tela deve manter a fonte, mesmo sem Digital-7 Mono instalada no Windows."),
        ],
    )

    doc.add_heading("10. Comandos uteis de verificacao", level=1)
    doc.add_paragraph("Buscar referencias problemáticas no projeto:")
    add_code(
        doc,
        r"""
rg -n 'FontFamily=""|FontFamily="Digital-7 Mono"|\.\/Assets\/Fonts' DMM-Line
""",
    )
    doc.add_paragraph("Compilar o projeto WPF:")
    add_code(
        doc,
        r"""
dotnet build C:\Users\haisl\source\repos\DMM-Line\DMM-Line\DMM-Line.csproj
""",
    )
    doc.add_paragraph("Publicar em Release:")
    add_code(
        doc,
        r"""
dotnet publish C:\Users\haisl\source\repos\DMM-Line\DMM-Line\DMM-Line.csproj -c Release
""",
    )

    doc.add_page_break()
    doc.add_heading("11. Problemas comuns e diagnostico", level=1)
    issues = doc.add_table(rows=1, cols=3)
    issues.style = "Table Grid"
    set_table_width(issues)
    for idx, header in enumerate(["Sintoma", "Causa comum", "Correcao"]):
        cell = issues.cell(0, idx)
        set_cell_shading(cell, LIGHT_BLUE)
        set_cell_border(cell)
        set_cell_margins(cell)
        cell.paragraphs[0].add_run(header).bold = True
    set_repeat_table_header(issues.rows[0])
    issue_rows = [
        (
            "Fonte nao aparece no dropdown do Visual Studio",
            "Fonte esta embutida como Resource, nao instalada no Windows.",
            "Isso e esperado. Valide em runtime, nao pelo dropdown.",
        ),
        (
            "Em runtime a fonte vira outra",
            "Nome interno apos # esta errado, ou URI nao aponta para a pasta correta.",
            "Confirme o nome interno da fonte e use pack://application:,,,/Assets/Fonts/#Digital-7 Mono.",
        ),
        (
            "XamlParseException / FontFamilyConverter",
            "Alguma propriedade FontFamily ficou vazia ou invalida.",
            "Busque FontFamily=\"\" e substitua por StaticResource.",
        ),
        (
            "Funciona no PC de desenvolvimento, mas nao no cliente",
            "A tela dependia da fonte instalada no Windows.",
            "Inclua a fonte como Resource e use o recurso global FontFamily.",
        ),
        (
            "Instalador nao mostra arquivo .ttf na pasta final",
            "Fontes WPF Resource ficam embutidas no assembly.",
            "Isso pode estar correto. Confirme que a tela renderiza em maquina sem a fonte instalada.",
        ),
    ]
    for row_values in issue_rows:
        cells = issues.add_row().cells
        for idx, value in enumerate(row_values):
            cell = cells[idx]
            set_cell_border(cell)
            set_cell_margins(cell)
            cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
            cell.paragraphs[0].add_run(value)

    doc.add_heading("12. Observacoes para o Setup Project", level=1)
    doc.add_paragraph(
        "Quando a fonte esta como Resource, ela entra no assembly principal da aplicacao. Portanto, ao usar "
        "Publish Items no Setup Project, o instalador leva a DLL/EXE publicada que ja contem esse recurso."
    )
    add_bullets(
        doc,
        [
            "Nao e necessario instalar a fonte no Windows do cliente.",
            "Nao e necessario adicionar a fonte na pasta Fonts do sistema.",
            "Nao use Primary Output para projeto .NET moderno; use Publish Items.",
            "Sempre teste o instalador em uma maquina onde Digital-7 Mono nao esteja instalada.",
        ],
    )

    doc.add_heading("13. Receita final recomendada", level=1)
    add_code(
        doc,
        r"""
1. Adicionar digital-7 (mono).ttf em Assets\Fonts.
2. Marcar o arquivo como Resource.
3. Declarar em App.xaml:
   <FontFamily x:Key="AppDigitalMonoFont">
     pack://application:,,,/Assets/Fonts/#Digital-7 Mono
   </FontFamily>
4. Usar nas views:
   FontFamily="{StaticResource AppDigitalMonoFont}"
5. Publicar o projeto.
6. Gerar o instalador com Publish Items.
7. Testar em computador sem a fonte instalada no Windows.
""",
    )

    add_note(
        doc,
        "Conclusao",
        "A fonte acompanha a aplicacao quando e tratada como Resource WPF e referenciada por pack URI. "
        "O instalador nao precisa registrar a fonte no Windows, porque o WPF carrega a fonte a partir do assembly da aplicacao.",
        OK_BG,
    )

    OUT.parent.mkdir(parents=True, exist_ok=True)
    doc.save(OUT)


if __name__ == "__main__":
    main()
