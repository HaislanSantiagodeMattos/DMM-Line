from pathlib import Path
import json
from pypdf import PdfReader
from pdf2image import convert_from_path
from PIL import Image, ImageDraw, ImageFont
root=Path(__file__).resolve().parent
out=root/'render';out.mkdir(exist_ok=True)
pdf=PdfReader(root/'review.pdf').pages
rendered=convert_from_path(str(root/'review.pdf'),dpi=130,output_folder=str(out),fmt='png',paths_only=True,output_file='raster')
report=[]
for i,page in enumerate(pdf):
    Path(rendered[i]).replace(out/f'page-{i+1}.png')
    text=page.extract_text()
    report.append({'page':i+1,'words':len(text.split()),'text':text})
(root/'render_report.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
font=ImageFont.truetype(r'C:\Windows\Fonts\calibri.ttf',20)
for start in range(0,len(pdf),6):
    canvas=Image.new('RGB',(1200,1720),'#CCD2D8');d=ImageDraw.Draw(canvas)
    for offset in range(min(6,len(pdf)-start)):
        im=Image.open(out/f'page-{start+offset+1}.png');im.thumbnail((380,800))
        x=(offset%3)*400+10;y=(offset//3)*860+40
        canvas.paste(im,(x,y));d.text((x,y-28),str(start+offset+1),font=font,fill='black')
    canvas.save(out/f'contact-{start//6+1}.png')
print(f'{len(pdf)} páginas renderizadas')
for item in report:print(item['page'],item['words'],item['text'][:85].replace('\n',' | '))
