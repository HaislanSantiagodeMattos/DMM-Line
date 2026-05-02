from __future__ import annotations

from pathlib import Path
from typing import Iterable

from docx import Document
from docx.enum.section import WD_SECTION
from docx.enum.style import WD_STYLE_TYPE
from docx.enum.table import WD_ALIGN_VERTICAL, WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Inches, Pt, RGBColor
from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parent
ASSETS = ROOT / "assets"
DOCX_PATH = ROOT / "TY720_Comunicacao.docx"

NAVY = "#10243f"
BLUE = "#2e73b8"
TEAL = "#1f8a70"
ORANGE = "#e58f2a"
RED = "#c94f4f"
LIGHT = "#edf4fb"
PALE = "#f7fafc"
DARK = "#203040"
GRAY = "#5d6b7a"


def load_font(size: int, bold: bool = False, mono: bool = False) -> ImageFont.FreeTypeFont:
    if mono:
        return ImageFont.truetype(r"C:\Windows\Fonts\consola.ttf", size=size)
    if bold:
        return ImageFont.truetype(r"C:\Windows\Fonts\segoeuib.ttf", size=size)
    return ImageFont.truetype(r"C:\Windows\Fonts\segoeui.ttf", size=size)


def ensure_dirs() -> None:
    ASSETS.mkdir(parents=True, exist_ok=True)


def draw_box(draw: ImageDraw.ImageDraw, xy: tuple[int, int, int, int], fill: str, outline: str, text: str,
             font: ImageFont.FreeTypeFont, text_fill: str = "white", radius: int = 18) -> None:
    draw.rounded_rectangle(xy, radius=radius, fill=fill, outline=outline, width=3)
    left, top, right, bottom = xy
    bbox = draw.multiline_textbbox((0, 0), text, font=font, spacing=6, align="center")
    tw = bbox[2] - bbox[0]
    th = bbox[3] - bbox[1]
    draw.multiline_text(
        ((left + right - tw) / 2, (top + bottom - th) / 2),
        text,
        font=font,
        fill=text_fill,
        align="center",
        spacing=6,
    )


def arrow(draw: ImageDraw.ImageDraw, start: tuple[int, int], end: tuple[int, int], fill: str, width: int = 7) -> None:
    draw.line([start, end], fill=fill, width=width)
    ex, ey = end
    sx, sy = start
    if abs(ex - sx) >= abs(ey - sy):
        direction = 1 if ex > sx else -1
        tip = [(ex, ey), (ex - 18 * direction, ey - 10), (ex - 18 * direction, ey + 10)]
    else:
        direction = 1 if ey > sy else -1
        tip = [(ex, ey), (ex - 10, ey - 18 * direction), (ex + 10, ey - 18 * direction)]
    draw.polygon(tip, fill=fill)


def create_architecture_diagram() -> Path:
    path = ASSETS / "01_arquitetura.png"
    img = Image.new("RGB", (1600, 680), PALE)
    draw = ImageDraw.Draw(img)
    title_font = load_font(34, bold=True)
    box_font = load_font(30, bold=True)
    small_font = load_font(22)

    draw.text((70, 40), "Arquitetura da comunicação do TY720", font=title_font, fill=NAVY)
    draw.text((70, 92), "O multímetro conversa com o software por meio do adaptador óptico/USB modelo 92015.", font=small_font, fill=GRAY)

    draw_box(draw, (70, 200, 400, 430), NAVY, BLUE, "DMM-Line\nno PC", box_font)
    draw_box(draw, (520, 200, 880, 430), BLUE, NAVY, "Porta COM\nUSB Serial", box_font)
    draw_box(draw, (1010, 160, 1380, 470), TEAL, NAVY, "Adaptador\n92015\nÓptico + USB", box_font)
    draw_box(draw, (1210, 530, 1540, 640), ORANGE, NAVY, "TY720", box_font)

    arrow(draw, (400, 315), (520, 315), BLUE)
    arrow(draw, (880, 315), (1010, 315), BLUE)
    arrow(draw, (1275, 470), (1375, 530), ORANGE)

    draw.text((463, 255), "9600 8N2\nCRLF", font=small_font, fill=NAVY, align="center")
    draw.text((1050, 495), "interface\nóptica traseira", font=small_font, fill=NAVY, align="center")
    img.save(path)
    return path


def create_sequence_diagram() -> Path:
    path = ASSETS / "02_sequencia.png"
    img = Image.new("RGB", (1600, 850), "white")
    draw = ImageDraw.Draw(img)
    title_font = load_font(34, bold=True)
    body_font = load_font(24)
    step_font = load_font(24, bold=True)

    draw.text((70, 36), "Procedimento para estabelecer a conexão", font=title_font, fill=NAVY)

    x_line = 230
    draw.line((x_line, 120, x_line, 770), fill=BLUE, width=6)

    steps = [
        ("1", "Acoplar o adaptador 92015\nna traseira do TY720,\ncom o cabo voltado para cima."),
        ("2", "Instalar o driver do 92015\ne conectar o cabo USB ao PC."),
        ("3", "No Windows, identificar a porta\nem Device Manager > Ports (COM e LPT)."),
        ("4", "Abrir o software e selecionar\na porta COM correta."),
        ("5", "Ligar o TY720 e deixar a função/faixa\nno painel frontal desejado."),
        ("6", "Abrir a serial com 9600 bps,\n8 bits, sem paridade, 2 stop bits,\nsem handshake e CRLF."),
    ]
    y = 145
    for number, text in steps:
        draw.ellipse((175, y - 5, 285, y + 105), fill=LIGHT, outline=BLUE, width=4)
        nb = draw.textbbox((0, 0), number, font=step_font)
        draw.text((230 - (nb[2] - nb[0]) / 2, y + 27), number, font=step_font, fill=NAVY)
        draw.rounded_rectangle((345, y - 18, 1450, y + 115), radius=18, outline="#c7d4e2", fill=PALE, width=3)
        draw.multiline_text((385, y + 10), text, font=body_font, fill=DARK, spacing=8)
        y += 108

    img.save(path)
    return path


def create_frame_diagram() -> Path:
    path = ASSETS / "03_trama_rr.png"
    img = Image.new("RGB", (1800, 760), "white")
    draw = ImageDraw.Draw(img)
    title_font = load_font(34, bold=True)
    mono_font = load_font(30, bold=True, mono=True)
    body_font = load_font(22)

    draw.text((70, 40), "Anatomia da resposta RR", font=title_font, fill=NAVY)
    draw.text((70, 92), "Exemplo oficial: RR,N,+432.10mVDC7<CrLf>", font=body_font, fill=GRAY)

    blocks = [
        ("RR", BLUE, "identificador\nda resposta"),
        ("N", TEAL, "status\nN/O/B"),
        ("+", ORANGE, "sinal"),
        ("432.10", NAVY, "valor medido"),
        ("m", RED, "prefixo\nauxiliar"),
        ("V", "#7e57c2", "unidade"),
        ("DC", "#00838f", "função"),
        ("7", "#546e7a", "checksum"),
        ("CRLF", "#90a4ae", "terminador"),
    ]

    x = 70
    y = 250
    widths = [150, 120, 100, 290, 100, 100, 170, 120, 180]
    for (label, color, desc), width in zip(blocks, widths):
        draw.rounded_rectangle((x, y, x + width, y + 120), radius=18, fill=color, outline=color)
        bbox = draw.textbbox((0, 0), label, font=mono_font)
        tw = bbox[2] - bbox[0]
        th = bbox[3] - bbox[1]
        draw.text((x + (width - tw) / 2, y + (120 - th) / 2 - 4), label, font=mono_font, fill="white")
        draw.line((x + width / 2, y + 120, x + width / 2, y + 175), fill="#9aa9b8", width=3)
        desc_bbox = draw.multiline_textbbox((0, 0), desc, font=body_font, spacing=5, align="center")
        dtw = desc_bbox[2] - desc_bbox[0]
        draw.multiline_text((x + (width - dtw) / 2, y + 188), desc, font=body_font, fill=DARK, align="center", spacing=5)
        x += width + 18

    draw.rounded_rectangle((70, 540, 1730, 660), radius=18, fill=PALE, outline="#dbe5ef", width=3)
    draw.text((100, 575), "Os blocos A/U/FF vêm concatenados; por isso o parser precisa separar prefixo, unidade, função e checksum pelo sufixo.", font=body_font, fill=DARK)
    img.save(path)
    return path


def create_flow_diagram() -> Path:
    path = ASSETS / "04_fluxo_aquisicao.png"
    img = Image.new("RGB", (1700, 760), PALE)
    draw = ImageDraw.Draw(img)
    title_font = load_font(34, bold=True)
    box_font = load_font(24, bold=True)
    body_font = load_font(22)

    draw.text((70, 40), "Fluxo da aquisição em tempo real", font=title_font, fill=NAVY)

    boxes = [
        ((90, 220, 360, 350), NAVY, "Abrir COM"),
        ((460, 220, 780, 350), BLUE, "Enviar\nRR,1 ou RR,2"),
        ((900, 220, 1240, 350), TEAL, "Receber linha\nRR,...<CrLf>"),
        ((1360, 220, 1610, 350), ORANGE, "Interpretar\ne exibir"),
    ]
    for xy, fill, text in boxes:
        draw_box(draw, xy, fill, fill, text, box_font)
    arrow(draw, (360, 285), (460, 285), BLUE)
    arrow(draw, (780, 285), (900, 285), BLUE)
    arrow(draw, (1240, 285), (1360, 285), BLUE)
    arrow(draw, (1485, 350), (1485, 480), ORANGE)
    arrow(draw, (1485, 480), (620, 480), ORANGE)
    arrow(draw, (620, 480), (620, 350), ORANGE)

    draw.rounded_rectangle((470, 515, 770, 650), radius=18, fill="white", outline="#c8d4e0", width=3)
    draw.multiline_text((510, 555), "se modo contínuo:\naguardar a próxima\nresposta", font=body_font, fill=DARK, spacing=8)
    draw.rounded_rectangle((1280, 515, 1620, 650), radius=18, fill="white", outline="#c8d4e0", width=3)
    draw.multiline_text((1315, 555), "ao parar:\nenviar RR,0<CrLf>", font=body_font, fill=DARK, spacing=8)

    img.save(path)
    return path


def set_cell_shading(cell, fill: str) -> None:
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:fill"), fill.replace("#", ""))
    tc_pr.append(shd)


def set_cell_text(cell, text: str, *, bold: bool = False, color: str = "000000", size: int = 10) -> None:
    cell.text = ""
    p = cell.paragraphs[0]
    p.alignment = WD_ALIGN_PARAGRAPH.LEFT
    run = p.add_run(text)
    run.bold = bold
    run.font.name = "Segoe UI"
    run.font.size = Pt(size)
    run.font.color.rgb = RGBColor.from_string(color.replace("#", ""))
    cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER


def add_table(document: Document, headers: Iterable[str], rows: list[list[str]], widths_cm: list[float]) -> None:
    table = document.add_table(rows=1, cols=len(headers))
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    table.style = "Table Grid"
    hdr = table.rows[0].cells
    for i, header in enumerate(headers):
        hdr[i].width = Cm(widths_cm[i])
        set_cell_shading(hdr[i], NAVY)
        set_cell_text(hdr[i], header, bold=True, color="FFFFFF", size=10)
    for row in rows:
        cells = table.add_row().cells
        for i, text in enumerate(row):
            cells[i].width = Cm(widths_cm[i])
            set_cell_shading(cells[i], "F7FAFC" if len(table.rows) % 2 == 0 else "EDF4FB")
            set_cell_text(cells[i], text, size=10)
    for row in table.rows:
        for cell in row.cells:
            cell.margin_top = Cm(0.12)
            cell.margin_bottom = Cm(0.12)
            cell.margin_left = Cm(0.15)
            cell.margin_right = Cm(0.15)
    document.add_paragraph()


def build_document(diagrams: list[Path]) -> None:
    doc = Document()
    section = doc.sections[0]
    section.top_margin = Cm(1.8)
    section.bottom_margin = Cm(1.8)
    section.left_margin = Cm(1.9)
    section.right_margin = Cm(1.9)

    styles = doc.styles
    normal = styles["Normal"]
    normal.font.name = "Segoe UI"
    normal.font.size = Pt(10.5)

    if "CaptionTY720" not in styles:
        style = styles.add_style("CaptionTY720", WD_STYLE_TYPE.PARAGRAPH)
        style.font.name = "Segoe UI"
        style.font.size = Pt(9)
        style.font.italic = True
        style.font.color.rgb = RGBColor.from_string("5D6B7A")

    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run = p.add_run("Comunicação do Multímetro Yokogawa TY720")
    run.bold = True
    run.font.name = "Segoe UI"
    run.font.size = Pt(23)
    run.font.color.rgb = RGBColor.from_string("10243F")

    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run = p.add_run("Visão técnica da conexão, dos comandos e das respostas de aquisição")
    run.font.name = "Segoe UI"
    run.font.size = Pt(12)
    run.font.color.rgb = RGBColor.from_string("5D6B7A")

    intro = doc.add_paragraph()
    intro.alignment = WD_ALIGN_PARAGRAPH.CENTER
    intro.paragraph_format.space_before = Pt(12)
    intro.paragraph_format.space_after = Pt(24)
    intro.add_run(
        "Este documento resume o funcionamento do TY720 com o adaptador 92015, "
        "mostrando o caminho físico da comunicação, a configuração serial fixa, "
        "os comandos usados para aquisição e a anatomia das respostas retornadas."
    )

    box = doc.add_paragraph()
    box.paragraph_format.space_after = Pt(18)
    box_run = box.add_run(
        "Resumo executivo: o TY720 não recebe configuração remota de função/faixa por esse protocolo. "
        "O software abre a porta COM do adaptador, envia comandos como RR,1 ou RR,2 e interpreta as linhas "
        "RR,...<CrLf> devolvidas pelo instrumento."
    )
    box_run.bold = True

    doc.add_picture(str(diagrams[0]), width=Inches(6.8))
    cap = doc.add_paragraph("Figura 1. Caminho completo da comunicação do DMM-Line até o TY720.", style="CaptionTY720")
    cap.alignment = WD_ALIGN_PARAGRAPH.CENTER

    doc.add_heading("1. Estabelecimento da conexão", level=1)
    p = doc.add_paragraph()
    p.add_run("Procedimento recomendado").bold = True
    steps = [
        "Desligar o TY720 e remover as pontas de prova antes de acoplar o adaptador 92015.",
        "Prender o adaptador na traseira do instrumento com o cabo apontando para cima.",
        "Instalar o driver do 92015 e conectar o cabo USB ao computador.",
        "Localizar a porta criada em Device Manager > Ports (COM and LPT).",
        "No software, selecionar a porta COM correta e só então iniciar a sessão serial.",
        "No TY720, definir no painel frontal a função e a faixa a serem monitoradas.",
    ]
    for step in steps:
        doc.add_paragraph(step, style="List Number")

    doc.add_picture(str(diagrams[1]), width=Inches(6.8))
    cap = doc.add_paragraph("Figura 2. Sequência de conexão do adaptador 92015 até a abertura da serial.", style="CaptionTY720")
    cap.alignment = WD_ALIGN_PARAGRAPH.CENTER

    doc.add_heading("2. Parâmetros fixos da sessão serial", level=1)
    doc.add_paragraph(
        "A documentação do pacote 92015 informa que a comunicação do TY720 é fixa. "
        "O software não negocia esses parâmetros; ele deve abrir a sessão exatamente com a configuração abaixo."
    )
    add_table(
        doc,
        ["Parâmetro", "Valor"],
        [
            ["Baud rate", "9600 bps"],
            ["Data bits", "8"],
            ["Paridade", "None"],
            ["Stop bits", "2"],
            ["Handshake", "None"],
            ["Terminador", "<CrLf> fixo"],
        ],
        [6.0, 8.8],
    )

    doc.add_heading("3. Comandos de aquisição e memória", level=1)
    doc.add_paragraph(
        "O comando central para medição em tempo real é RR. Há também comandos para memória save-mode e logging-mode."
    )
    add_table(
        doc,
        ["Comando", "Uso", "Resposta esperada"],
        [
            ["RR,1<CrLf>", "Solicita uma leitura única em tempo real.", "RR,S,MDDDDDDAUFFx<CrLf>"],
            ["RR,2<CrLf>", "Inicia aquisição contínua em tempo real.", "Uma sequência de linhas RR,S,MDDDDDDAUFFx<CrLf>"],
            ["RR,0<CrLf>", "Interrompe a aquisição contínua.", "Sem payload de leitura; encerra o fluxo contínuo"],
            ["RS,nn<CrLf>", "Lê um registro da memória save-mode do TY720 (00 a 99).", "RS,S,MDDDDDDAUFFx<CrLf> ou RS5<CrLf>"],
            ["RL,nnnn<CrLf>", "Lê um registro da memória logging-mode (0000 a 9999).", "RL,S,MDDDDDDAUFFx<CrLf> ou RLE<CrLf>"],
            ["RN<CrLf>", "Lê a quantidade de registros gravados em logging-mode.", "RN,nnnnnx<CrLf>"],
            ["RI<CrLf>", "Lê o intervalo configurado do logging-mode.", "RI,nnnnx<CrLf>"],
        ],
        [3.7, 6.9, 5.1],
    )

    doc.add_heading("4. Estrutura das respostas", level=1)
    doc.add_paragraph(
        "A resposta de medição vem como uma linha de texto com campos concatenados. "
        "O parser precisa separar o final da string para descobrir prefixo, unidade, função e checksum."
    )
    doc.add_picture(str(diagrams[2]), width=Inches(7.1))
    cap = doc.add_paragraph("Figura 3. Quebra lógica da resposta RR em seus campos.", style="CaptionTY720")
    cap.alignment = WD_ALIGN_PARAGRAPH.CENTER

    add_table(
        doc,
        ["Campo", "Descrição"],
        [
            ["S", "Status da medição: N = normal, O = overload, B = low battery."],
            ["M", "Sinal da leitura: + ou -."],
            ["DDDDDD", "Parte numérica da medição."],
            ["A", "Prefixo auxiliar, por exemplo m, k, M, n."],
            ["U", "Unidade física, por exemplo V, A, OHM, F, C."],
            ["FF", "Função de medição, como DC, AC ou combinações equivalentes."],
            ["x", "Checksum da linha retornada."],
        ],
        [3.8, 11.0],
    )

    doc.add_paragraph("Exemplos de respostas vistas na prática:", style="List Bullet")
    for sample in [
        "RR,N,+0.0933VDCF",
        "RR,B,+0.0107VAC9",
        "RR,N,-0.0002ADCF",
        "RR,N,+0.8998MOHM6",
    ]:
        p = doc.add_paragraph(style="List Bullet 2")
        run = p.add_run(sample)
        run.font.name = "Consolas"

    doc.add_heading("5. Fluxo operacional de leitura", level=1)
    doc.add_paragraph(
        "Em uma implementação típica, o software abre a porta COM, envia o comando RR adequado, "
        "recebe linhas terminadas em CRLF e atualiza display, tabela e gráfico. "
        "Se a sessão for contínua, o loop só termina após o envio de RR,0."
    )
    doc.add_picture(str(diagrams[3]), width=Inches(6.2))
    cap = doc.add_paragraph("Figura 4. Ciclo de aquisição em tempo real.", style="CaptionTY720")
    cap.alignment = WD_ALIGN_PARAGRAPH.CENTER

    doc.add_heading("6. Limites e comportamento do protocolo", level=1)
    limits = [
        "A função e a faixa do TY720 são definidas no painel frontal; o protocolo consultado aqui é de leitura e memória, não de configuração remota do modo de medição.",
        "O software do fabricante informa recepção máxima de 32767 pontos em tempo real.",
        "O manual mostra a existência de checksum em cada resposta, mas o trecho consultado não detalha o algoritmo usado para calculá-lo.",
        "Durante a aquisição, a função PRINT do multímetro não deve estar ativa.",
        "O parser deve tolerar sufixos reais como VAC, VDCF, MOHM, nF e C.",
    ]
    for item in limits:
        doc.add_paragraph(item, style="List Bullet")

    doc.save(DOCX_PATH)


def main() -> None:
    ensure_dirs()
    diagrams = [
        create_architecture_diagram(),
        create_sequence_diagram(),
        create_frame_diagram(),
        create_flow_diagram(),
    ]
    build_document(diagrams)
    print(DOCX_PATH)


if __name__ == "__main__":
    main()
