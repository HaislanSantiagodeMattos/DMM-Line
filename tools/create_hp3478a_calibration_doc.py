from pathlib import Path

from docx import Document
from docx.enum.section import WD_SECTION
from docx.enum.table import WD_ALIGN_VERTICAL, WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Pt, RGBColor


ACCENT = RGBColor(27, 79, 114)
LIGHT = RGBColor(235, 243, 247)
TEXT = RGBColor(36, 36, 36)
MUTED = RGBColor(90, 90, 90)


def set_page(section):
    section.top_margin = Cm(2.2)
    section.bottom_margin = Cm(2.0)
    section.left_margin = Cm(2.2)
    section.right_margin = Cm(2.0)


def set_cell_shading(cell, fill):
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:fill"), fill)
    tc_pr.append(shd)


def set_repeat_table_header(row):
    tr_pr = row._tr.get_or_add_trPr()
    tbl_header = OxmlElement("w:tblHeader")
    tbl_header.set(qn("w:val"), "true")
    tr_pr.append(tbl_header)


def add_hyperlink(paragraph, text, url):
    part = paragraph.part
    r_id = part.relate_to(url, "http://schemas.openxmlformats.org/officeDocument/2006/relationships/hyperlink", is_external=True)
    hyperlink = OxmlElement("w:hyperlink")
    hyperlink.set(qn("r:id"), r_id)
    new_run = OxmlElement("w:r")
    r_pr = OxmlElement("w:rPr")
    color = OxmlElement("w:color")
    color.set(qn("w:val"), "0563C1")
    r_pr.append(color)
    underline = OxmlElement("w:u")
    underline.set(qn("w:val"), "single")
    r_pr.append(underline)
    new_run.append(r_pr)
    t = OxmlElement("w:t")
    t.text = text
    new_run.append(t)
    hyperlink.append(new_run)
    paragraph._p.append(hyperlink)


def para(document, text="", style=None):
    p = document.add_paragraph(style=style)
    if text:
        run = p.add_run(text)
        run.font.color.rgb = TEXT
    p.paragraph_format.space_after = Pt(6)
    return p


def heading(document, text, level=1):
    p = document.add_paragraph(style=f"Heading {level}")
    run = p.add_run(text)
    run.font.color.rgb = ACCENT
    if level == 1:
        p.paragraph_format.space_before = Pt(10)
        p.paragraph_format.space_after = Pt(4)
    else:
        p.paragraph_format.space_before = Pt(8)
        p.paragraph_format.space_after = Pt(2)
    return p


def bullet(document, text, level=0):
    p = document.add_paragraph()
    p.paragraph_format.left_indent = Cm(0.45 if level == 0 else 0.95)
    p.paragraph_format.first_line_indent = Cm(-0.3)
    run = p.add_run("- " + text)
    run.font.color.rgb = TEXT
    p.paragraph_format.space_after = Pt(2)
    return p


def table(document, headers, rows, widths=None):
    tbl = document.add_table(rows=1, cols=len(headers))
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    tbl.style = "Table Grid"
    hdr = tbl.rows[0]
    set_repeat_table_header(hdr)
    for idx, text in enumerate(headers):
        cell = hdr.cells[idx]
        cell.text = text
        set_cell_shading(cell, "D9EAF2")
        cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
        for p in cell.paragraphs:
            p.alignment = WD_ALIGN_PARAGRAPH.CENTER
            for r in p.runs:
                r.font.bold = True
                r.font.color.rgb = ACCENT
                r.font.size = Pt(9.5)
    for row_vals in rows:
        row = tbl.add_row()
        for idx, text in enumerate(row_vals):
            cell = row.cells[idx]
            cell.text = text
            cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
            for p in cell.paragraphs:
                p.paragraph_format.space_after = Pt(0)
                p.paragraph_format.space_before = Pt(0)
                p.alignment = WD_ALIGN_PARAGRAPH.LEFT if idx else WD_ALIGN_PARAGRAPH.CENTER
                for r in p.runs:
                    r.font.size = Pt(9.5)
                    r.font.color.rgb = TEXT
    if widths:
        for row in tbl.rows:
            for idx, width in enumerate(widths):
                row.cells[idx].width = Cm(width)
    document.add_paragraph()
    return tbl


def note_box(document, title, lines):
    tbl = document.add_table(rows=1, cols=1)
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    tbl.autofit = True
    cell = tbl.cell(0, 0)
    set_cell_shading(cell, "EEF6FA")
    cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
    p = cell.paragraphs[0]
    p.paragraph_format.space_after = Pt(3)
    r = p.add_run(title)
    r.bold = True
    r.font.color.rgb = ACCENT
    r.font.size = Pt(10.5)
    for line in lines:
        p = cell.add_paragraph()
        p.paragraph_format.left_indent = Cm(0.4)
        p.paragraph_format.first_line_indent = Cm(-0.25)
        p.paragraph_format.space_after = Pt(1)
        r = p.add_run("- " + line)
        r.font.size = Pt(9.5)
        r.font.color.rgb = TEXT
    document.add_paragraph()


def build_doc(out_path: Path):
    doc = Document()
    styles = doc.styles
    styles["Normal"].font.name = "Aptos"
    styles["Normal"].font.size = Pt(10.5)
    styles["Normal"].font.color.rgb = TEXT
    for name in ["Heading 1", "Heading 2", "Heading 3", "Title", "Subtitle"]:
        if name in styles:
            styles[name].font.name = "Aptos"

    section = doc.sections[0]
    set_page(section)

    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_before = Pt(90)
    r = p.add_run("Calibração do Multímetro HP 3478A")
    r.bold = True
    r.font.size = Pt(24)
    r.font.color.rgb = ACCENT

    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_after = Pt(6)
    r = p.add_run("Procedimento detalhado baseado no manual de serviço e em referências práticas de bancada")
    r.font.size = Pt(12)
    r.font.color.rgb = MUTED

    meta = doc.add_paragraph()
    meta.alignment = WD_ALIGN_PARAGRAPH.CENTER
    meta.paragraph_format.space_before = Pt(16)
    for label, value in [
        ("Data", "27/04/2026"),
        ("Instrumento", "HP 3478A Digital Multimeter"),
        ("Escopo", "DCV, ACV, ohms, DCI, observações sobre ACI e retenção da RAM de calibração"),
    ]:
        run = meta.add_run(f"{label}: ")
        run.bold = True
        run.font.color.rgb = ACCENT
        run2 = meta.add_run(value + "\n")
        run2.font.color.rgb = TEXT

    doc.add_page_break()

    heading(doc, "1. Objetivo", 1)
    para(
        doc,
        "Este documento descreve como realizar a calibração do HP 3478A com foco em execução prática de bancada, "
        "sequência correta, dependências entre funções, mensagens de erro esperadas e cuidados para não perder a calibração armazenada.",
    )
    para(
        doc,
        "O HP 3478A não usa trimpots internos para calibração de rotina. A calibração é eletrônica: o instrumento mede um zero "
        "e depois um valor de referência conhecido, calcula constantes internas e grava os resultados na memória de calibração.",
    )

    note_box(
        doc,
        "Pontos críticos antes de começar",
        [
            "A calibração só faz sentido quando a referência externa é claramente melhor que o próprio 3478A.",
            "O instrumento deve aquecer por pelo menos 1 hora antes de qualquer ajuste ou teste de desempenho.",
            "A ordem das etapas é relevante: DC volts vem antes de DCI, e DC volts também sustenta o ajuste de AC volts.",
            "A memória de calibração é retida por bateria; se a retenção falhar, o instrumento pode exibir UNCALIBRATED.",
        ],
    )

    heading(doc, "2. Fontes técnicas utilizadas", 1)
    para(doc, "Fontes principais consultadas para este documento:")
    srcs = [
        ("HP 3478A Technical Manual (military/service manual)", "https://hpwiki.org/_media/digital_voltmeters_and_multimeters:hp3478a_service_mil.pdf"),
        ("ManualsLib mirror do HP 3478A Technical Manual", "https://www.manualslib.com/manual/1016815/Hp-3478a.html"),
        ("Tom Verbeure: backup da calibração e troca da bateria", "https://tomverbeure.github.io/2022/12/02/HP3478A-Multimeter-Calibration-Data-Backup-and-Battery-Replacement.html"),
        ("PyMeasure HP3478A: leitura e escrita da memória de calibração", "https://pymeasure.readthedocs.io/en/latest/api/instruments/hp/hp3478A.html"),
    ]
    for label, url in srcs:
        p = doc.add_paragraph(style="List Bullet")
        r = p.add_run(label + " - ")
        r.font.color.rgb = TEXT
        add_hyperlink(p, url, url)

    heading(doc, "3. Pré-requisitos de bancada", 1)
    table(
        doc,
        ["Item", "Requisito prático"],
        [
            ("Ambiente", "Temperatura estável, baixa deriva térmica e tempo suficiente para aquecimento do instrumento e dos padrões."),
            ("Aquecimento", "Ligar o HP 3478A e aguardar no mínimo 1 hora antes da calibração ou dos testes de desempenho."),
            ("Cabos", "Usar cabos limpos, curtos, de boa qualidade e com contatos confiáveis. Para ohms, preferir ligação Kelvin no modo 4 fios."),
            ("Referências", "Usar padrões melhores que o erro total permitido do 3478A. Sem isso, o resultado deixa de ser rastreável."),
            ("Registro", "Anotar leituras antes e depois, faixa usada, valor aplicado, data, temperatura aproximada e padrão utilizado."),
        ],
        widths=[4.2, 11.8],
    )

    heading(doc, "4. Instrumentação recomendada", 1)
    para(
        doc,
        "O manual original cita combinações de instrumentos HP, Fluke, Guildline, Systron Donner e Valhalla. "
        "Os modelos exatos não são obrigatórios; o importante é a classe metrológica.",
    )
    table(
        doc,
        ["Função a calibrar", "Padrão necessário", "Observação"],
        [
            ("DC volts", "Fonte DC estável + DMM padrão de maior exatidão", "É a base da calibração. Se DCV estiver errado, as demais etapas perdem valor."),
            ("AC volts", "Calibrador AC ou fonte AC RMS confiável", "O ajuste oficial usa 3 V AC a 1 kHz; a referência precisa ser limpa e estável."),
            ("Ohms", "Resistores padrão", "Escolher 2 fios ou 4 fios antes de calibrar; o manual não recomenda calibrar os dois modos ao mesmo tempo."),
            ("DC current", "Fonte/calibrador de corrente", "Executar somente depois de DCV válido."),
            ("AC current", "Calibrador de AC current", "O próprio manual trata esta calibração como opcional em várias situações."),
        ],
        widths=[4.0, 6.0, 6.0],
    )

    heading(doc, "5. Controles e mensagens do HP 3478A", 1)
    table(
        doc,
        ["Item", "Significado operacional"],
        [
            ("CAL ENABLE", "A chave frontal deve ficar na posição de habilitação apenas durante a gravação da calibração. Com ela desabilitada, a RAM não deve aceitar escrita."),
            ("Shift + LOCAL (CAL)", "Entra no fluxo de calibração da função/faixa selecionada."),
            ("SGL/TRIG", "Confirma etapas: captura do zero e gravação do valor aplicado."),
            ("UNCALIBRATED", "Checksum global da RAM de calibração inválido; exige recalibração ou restauração da memória."),
            ("ENABLE CAL", "Tentativa de calibração com a chave CAL ENABLE desabilitada."),
            ("VALUE ERROR", "Valor aplicado não está dentro da janela esperada para a etapa atual."),
            ("ACI VAL ERR", "Normalmente indica dependência não satisfeita ou valor inválido durante ajuste de corrente AC."),
            ("CAL", "Pode indicar faixa específica com dado de calibração inválido."),
        ],
        widths=[3.5, 12.5],
    )

    heading(doc, "6. Fluxo geral da calibração", 1)
    bullet(doc, "Confirmar que o instrumento aqueceu por no mínimo 1 hora.")
    bullet(doc, "Conectar o padrão correto para a função que será calibrada.")
    bullet(doc, "Selecionar a função e a faixa manualmente. Não deixar em autorange.")
    bullet(doc, "Colocar o disparo em Single Trigger.")
    bullet(doc, "Habilitar a chave CAL ENABLE.")
    bullet(doc, "Executar a etapa de zero com a entrada em curto adequado.")
    bullet(doc, "Executar a etapa de ganho aplicando o valor de referência indicado para a faixa.")
    bullet(doc, "Confirmar e avançar para a próxima faixa na ordem correta.")
    bullet(doc, "Ao terminar, voltar a chave CAL ENABLE para a posição desabilitada.")

    note_box(
        doc,
        "Lógica interna do ajuste",
        [
            "O instrumento tira múltiplas leituras do sinal aplicado, calcula uma média e compara com o valor informado.",
            "A primeira parte do ajuste corrige offset; a segunda corrige ganho.",
            "Por isso, curto limpo no zero e estabilidade do padrão são mais importantes do que velocidade.",
        ],
    )

    heading(doc, "7. Sequência detalhada por função", 1)
    heading(doc, "7.1 DC volts", 2)
    para(
        doc,
        "DC volts é a etapa mais importante. O procedimento oficial exige uma sequência por faixa, sempre com zero seguido de valor de referência. "
        "As faixas são 30 mV, 300 mV, 3 V, 30 V e 300 V.",
    )
    bullet(doc, "Selecionar DCV e a faixa manual correspondente.")
    bullet(doc, "Curto entre HI e LO para a etapa de zero.")
    bullet(doc, "Pressionar Shift + LOCAL (CAL) e confirmar com SGL/TRIG.")
    bullet(doc, "Aplicar o valor de referência da faixa.")
    bullet(doc, "Pressionar novamente Shift + LOCAL (CAL), ajustar o valor apresentado com UpRange/DownRange se necessário, e confirmar com SGL/TRIG.")
    bullet(doc, "Repetir para a próxima faixa.")
    table(
        doc,
        ["Faixa DCV", "Zero", "Valor de referência típico"],
        [
            ("30 mV", "Curto HI-LO", "30 mV"),
            ("300 mV", "Curto HI-LO", "300 mV"),
            ("3 V", "Curto HI-LO", "3 V"),
            ("30 V", "Curto HI-LO", "30 V"),
            ("300 V", "Curto HI-LO", "300 V"),
        ],
        widths=[3.2, 4.8, 8.0],
    )
    para(
        doc,
        "Na prática, a referência aplicada não precisa ser exatamente nominal, mas deve estar muito próxima do valor esperado e deve ser informada corretamente ao instrumento. "
        "Se a diferença for grande ou se houver instabilidade, VALUE ERROR é a resposta mais provável.",
    )

    heading(doc, "7.2 DC current", 2)
    para(
        doc,
        "DC current depende da calibração correta de DC volts. O manual faz primeiro os zeros das faixas de corrente e depois o ganho com corrente aplicada. "
        "As faixas são 300 mA e 3 A.",
    )
    bullet(doc, "Selecionar DCI em faixa manual.")
    bullet(doc, "Curto entre A e LO para o zero da faixa.")
    bullet(doc, "Entrar em CAL e confirmar a captura do zero.")
    bullet(doc, "Aplicar a corrente de referência adequada.")
    bullet(doc, "Informar/confirmar o valor e gravar com SGL/TRIG.")
    table(
        doc,
        ["Faixa DCI", "Zero", "Ponto de ganho citado na prática do manual"],
        [
            ("300 mA", "Curto A-LO", "100 mA"),
            ("3 A", "Curto A-LO", "1 A"),
        ],
        widths=[3.2, 4.8, 8.0],
    )
    para(
        doc,
        "Sem um calibrador de corrente confiável, esta etapa tende a introduzir mais erro do que corrigir. "
        "Para bancada comum, é preferível não recalibrar DCI do que fazê-lo com referência fraca.",
    )

    heading(doc, "7.3 AC volts", 2)
    para(
        doc,
        "O ajuste oficial de AC volts é enxuto: depois de DC volts estar correto, aplica-se um ponto de AC em 1 kHz. "
        "O manual descreve o uso de 3 V AC a 1 kHz; as demais faixas passam a usar constantes derivadas dessa calibração.",
    )
    bullet(doc, "Selecionar ACV em faixa manual apropriada.")
    bullet(doc, "Aplicar 3 V AC RMS a 1 kHz, com boa pureza espectral e baixa distorção.")
    bullet(doc, "Entrar no modo de calibração e confirmar o valor.")
    bullet(doc, "Verificar depois as faixas de ACV em testes de desempenho, mesmo quando a calibração em si usa um único ponto.")

    heading(doc, "7.4 Ohms", 2)
    para(
        doc,
        "Para resistência, a decisão prática mais importante é escolher antecipadamente se o instrumento será calibrado em 2 fios ou em 4 fios. "
        "O manual indica que os modos não devem ser calibrados simultaneamente na mesma intervenção.",
    )
    bullet(doc, "Selecionar R2W ou R4W conforme o modo desejado.")
    bullet(doc, "Executar a etapa de zero conforme o procedimento da função.")
    bullet(doc, "Aplicar o resistor padrão correto para cada faixa.")
    bullet(doc, "Manter boa higiene térmica e de contato: pressão mecânica, limpeza dos terminais e tempo de estabilização são determinantes.")
    table(
        doc,
        ["Faixa de ohms", "Modo suportado", "Observação prática"],
        [
            ("30 Ω", "2W ou 4W", "Em baixa resistência, terminais e contato contam muito."),
            ("300 Ω", "2W ou 4W", "Boa faixa para validar repetibilidade."),
            ("3 kΩ", "2W ou 4W", "Normalmente simples de acertar com resistor padrão estável."),
            ("30 kΩ", "2W ou 4W", "Evitar correntes de fuga e toque manual nos terminais."),
            ("300 kΩ", "2W ou 4W", "Aguardar estabilização para reduzir deriva de superfície."),
            ("3 MΩ", "2W ou 4W", "Limpeza e isolamento importam mais."),
            ("30 MΩ", "2W ou 4W", "Faixa sensível a contaminação, umidade e cabo inadequado."),
        ],
        widths=[3.4, 4.0, 8.6],
    )

    heading(doc, "7.5 AC current", 2)
    para(
        doc,
        "A calibração de corrente AC aparece como opcional em boa parte da prática de manutenção do 3478A. "
        "Se DC current e AC volts estiverem corretos e os testes de desempenho forem satisfatórios, muitas bancadas preferem não recalibrar ACI.",
    )
    bullet(doc, "Se for realmente necessário, usar calibrador de corrente AC adequado e seguir a ordem prescrita pelo manual.")
    bullet(doc, "Em caso de erro ACI VAL ERR, revisar primeiro os pré-requisitos das funções dependentes.")

    heading(doc, "8. Checklist operacional detalhado", 1)
    table(
        doc,
        ["Passo", "Ação", "Critério de aceitação"],
        [
            ("1", "Inspecionar cabos, conectores e chave seletora de terminais", "Sem folga, oxidação ou instabilidade evidente"),
            ("2", "Ligar o instrumento e aguardar aquecimento", "1 hora mínima cumprida"),
            ("3", "Confirmar disponibilidade dos padrões", "Referências compatíveis com a função/faixa"),
            ("4", "Desligar autorange e selecionar trigger simples", "Faixa fixa e repetível"),
            ("5", "Habilitar CAL ENABLE", "Instrumento aceita entrar no modo de calibração"),
            ("6", "Executar zero da faixa", "Sem VALUE ERROR"),
            ("7", "Aplicar referência nominal da faixa", "Leitura estável dentro da janela de ajuste"),
            ("8", "Confirmar gravação", "Sem mensagem de erro"),
            ("9", "Repetir para as demais faixas", "Sequência concluída sem saltos"),
            ("10", "Desabilitar CAL ENABLE", "Proteção contra escrita restaurada"),
            ("11", "Executar verificação final", "Leituras coerentes em pontos de teste independentes"),
        ],
        widths=[1.3, 9.0, 6.0],
    )

    heading(doc, "9. Validação após a calibração", 1)
    para(
        doc,
        "Calibrar e validar não são a mesma coisa. Depois do ajuste, o correto é medir alguns pontos independentes dos usados na calibração para verificar consistência. "
        "Se possível, validar pelo menos um ponto intermediário em cada função principal.",
    )
    bullet(doc, "DCV: confirmar pelo menos um ponto abaixo do fundo de escala e outro próximo ao ponto de calibração.")
    bullet(doc, "ACV: verificar em 1 kHz e, se o uso real exigir, em outras frequências da faixa de trabalho.")
    bullet(doc, "Ohms: testar ao menos um resistor intermediário por década.")
    bullet(doc, "DCI: confirmar linearidade básica em corrente menor que o ponto de ganho utilizado.")

    heading(doc, "10. Memória de calibração, bateria e backup", 1)
    para(
        doc,
        "O HP 3478A armazena os dados de calibração em uma SRAM CMOS de 256 x 4 bits mantida por bateria de 3 V. "
        "Se essa retenção falhar, o instrumento pode perder os coeficientes e sinalizar UNCALIBRATED.",
    )
    bullet(doc, "Antes de trocar a bateria, fazer backup da memória de calibração via GPIB é a abordagem mais segura.")
    bullet(doc, "Com CAL ENABLE desabilitado, a leitura da RAM de calibração não deve modificar os dados.")
    bullet(doc, "Escrita de volta na RAM exige CAL ENABLE habilitado e dados coerentes com checksum válido.")
    para(
        doc,
        "Ferramentas modernas como PyMeasure já expõem propriedades para leitura e escrita do bloco de calibração. "
        "Isso é útil para preservação antes de reparos, mas não substitui a calibração metrológica.",
    )

    note_box(
        doc,
        "Recomendação prática de manutenção",
        [
            "Se o instrumento ainda está calibrado e o objetivo imediato é trocar a bateria, preservar os dados existentes costuma ser mais valioso que tentar recalibrar sem padrões adequados.",
            "A troca de bateria com o equipamento energizado é tecnicamente possível, mas operacionalmente arriscada e não é recomendada.",
        ],
    )

    heading(doc, "11. Erros comuns e como evitar", 1)
    table(
        doc,
        ["Problema", "Causa provável", "Ação corretiva"],
        [
            ("VALUE ERROR", "Valor aplicado fora da janela ou referência instável", "Confirmar faixa, estabilidade e valor real do padrão"),
            ("ENABLE CAL", "Chave CAL ENABLE desabilitada", "Habilitar a chave e repetir"),
            ("UNCALIBRATED", "RAM perdeu dados ou checksum inválido", "Restaurar backup ou executar recalibração completa"),
            ("Resultado pior após ajuste", "Padrão de referência insuficiente", "Reverter via backup, quando disponível, e recalibrar com melhor padrão"),
            ("Ohms errático", "Contato, temperatura ou contaminação", "Limpar, aguardar estabilização e usar ligação adequada"),
        ],
        widths=[3.8, 6.0, 6.2],
    )

    heading(doc, "12. Quando não recalibrar", 1)
    bullet(doc, "Quando você não possui referências melhores do que o HP 3478A.")
    bullet(doc, "Quando o instrumento está consistente e o trabalho exige apenas repetibilidade relativa, não exatidão absoluta rastreável.")
    bullet(doc, "Quando a intenção real é apenas trocar bateria ou preservar a calibração existente.")
    para(
        doc,
        "Em muitos casos de bancada, a decisão mais competente é verificar desempenho, documentar o desvio encontrado e manter a calibração existente em vez de forçar um ajuste mal referenciado.",
    )

    heading(doc, "13. Conclusão", 1)
    para(
        doc,
        "A calibração do HP 3478A é acessível do ponto de vista operacional, porque é feita pelo painel frontal e não por ajustes analógicos internos. "
        "O fator limitante real não é a interface do instrumento, mas a qualidade dos padrões externos e a disciplina de execução.",
    )
    para(
        doc,
        "Se a bancada dispõe de boas referências, a sequência oficial do manual permite restaurar o desempenho do instrumento de forma consistente. "
        "Sem essas referências, a melhor prática normalmente é preservar a calibração existente, fazer backup da RAM e limitar-se a testes de verificação.",
    )

    sec = doc.add_section(WD_SECTION.NEW_PAGE)
    set_page(sec)
    heading(doc, "Apêndice A. Resumo rápido de sequência", 1)
    table(
        doc,
        ["Ordem", "Função", "Comentário"],
        [
            ("1", "DC volts", "Base de toda a calibração"),
            ("2", "DC current", "Depende de DC volts correto"),
            ("3", "AC volts", "Ajuste oficial em 3 V AC, 1 kHz"),
            ("4", "Ohms", "Escolher 2 fios ou 4 fios"),
            ("5", "AC current", "Opcional em muitos cenários"),
        ],
        widths=[1.8, 4.0, 10.4],
    )

    heading(doc, "Apêndice B. Referências", 1)
    for label, url in srcs:
        p = doc.add_paragraph(style="List Number")
        r = p.add_run(label + " - ")
        r.font.color.rgb = TEXT
        add_hyperlink(p, url, url)

    doc.save(out_path)


if __name__ == "__main__":
    output = Path(r"C:\Users\haisl\source\repos\DMM-Line\build\Calibracao_HP_3478A.docx")
    output.parent.mkdir(parents=True, exist_ok=True)
    build_doc(output)
    print(output)
