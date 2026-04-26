from docx import Document
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.shared import Cm, Pt, RGBColor
from pathlib import Path

out = Path(r'C:\Users\haisl\source\repos\DMM-Line\DMM-Line\Assets\Templates\Report Template.docx')
accent = '000080'
doc = Document()
section = doc.sections[0]
section.top_margin = Cm(1.5)
section.bottom_margin = Cm(1.8)
section.left_margin = Cm(2.5)
section.right_margin = Cm(1.8)

styles = doc.styles
styles['Normal'].font.name = 'Calibri'
styles['Normal'].font.size = Pt(10)
for style_name in ['Heading 1', 'Heading 2']:
    style = styles[style_name]
    style.font.name = 'Calibri'
    style.font.color.rgb = RGBColor.from_string(accent)
    style.font.bold = True

header = section.header.paragraphs[0]
header.alignment = WD_ALIGN_PARAGRAPH.RIGHT
run = header.add_run('DMM-Line | Relatório de análise')
run.font.name = 'Calibri'
run.font.size = Pt(9)
run.font.color.rgb = RGBColor.from_string(accent)
run.bold = True

footer = section.footer.paragraphs[0]
footer.alignment = WD_ALIGN_PARAGRAPH.RIGHT
run = footer.add_run('DMM-Line')
run.font.name = 'Calibri'
run.font.size = Pt(8)
run.font.color.rgb = RGBColor.from_string(accent)

p = doc.add_paragraph()
p.alignment = WD_ALIGN_PARAGRAPH.CENTER
r = p.add_run('DMM-Line')
r.font.name = 'Calibri'
r.font.size = Pt(22)
r.font.color.rgb = RGBColor.from_string(accent)
r.bold = True

p = doc.add_paragraph()
p.alignment = WD_ALIGN_PARAGRAPH.CENTER
r = p.add_run('Template base para relatório PDF de análise')
r.font.name = 'Calibri'
r.font.size = Pt(12)
r.font.color.rgb = RGBColor(80, 80, 80)

doc.add_paragraph('Este template define a base visual utilizada na exportação do relatório. O conteúdo final é preenchido automaticamente pela aplicação conforme o idioma da interface e os dados disponíveis no formulário de Análise.')

heading = doc.add_heading('Estrutura prevista', level=1)
heading.paragraph_format.space_before = Pt(12)
items = [
    'Identificação do ensaio',
    'Resumo estatístico',
    'Série temporal completa',
    'Série temporal visualizada com zoom e cursores',
    'Histogramas e métricas por instrumento disponível',
    'Série e estatísticas derivadas quando aplicável',
    'Consolidação por etapa e métricas conjuntas',
    'Descrição do ensaio',
]
for item in items:
    p = doc.add_paragraph(style='List Bullet')
    r = p.add_run(item)
    r.font.name = 'Calibri'
    r.font.size = Pt(10)

p = doc.add_paragraph()
p.paragraph_format.space_before = Pt(12)
r = p.add_run('Cor de destaque: #000080')
r.font.name = 'Calibri'
r.font.size = Pt(10)
r.font.color.rgb = RGBColor.from_string(accent)
r.bold = True

doc.save(out)
print(out)
