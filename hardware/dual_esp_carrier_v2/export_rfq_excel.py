#!/usr/bin/env python3
"""
Generate a formatted multi-sheet Excel (.xlsx) RFQ BOM for WindDragons Dual ESP32-C6 Carrier V2.2.

Zero external dependencies (pure Python 3 stdlib OOXML generator). Combines:
  1. Connectors_and_Modules - All 24 THT connector footprints (20 physical parts), external modules
                            (Waveshare ESP32-C6-LCD-1.47, Quectel LC29H, GY-BNO055), RF pigtail/antenna,
                            and mating cable harnesses.
  2. PCBA_Top_BOM           - All 38 grouped lines / 92 Top-Side PCBA components parsed directly from
                            jlcpcb_pcba/Dual_ESP_Carrier_V2.2_BOM.csv (with LCSC Part #s).
  3. Complete_RFQ_BOM       - Master consolidated RFQ table with editable Unit Price column and live formulas.
  4. Technical_Notes_RFQ    - PCB fabrication, assembly side, and mechanical/inspection notes for suppliers.
"""

from __future__ import annotations

import csv
import datetime
import os
import sys
import zipfile
from dataclasses import dataclass
from typing import Any
from xml.sax.saxutils import escape

BASE_DIR = os.path.dirname(os.path.abspath(__file__))
BOARD_REV = "V2.2"
PCBA_PREFIX = f"Dual_ESP_Carrier_{BOARD_REV}"
BOM_CSV_PATH = os.path.join(BASE_DIR, "jlcpcb_pcba", f"{PCBA_PREFIX}_BOM.csv")
XLSX_OUT_PATH = os.path.join(BASE_DIR, "jlcpcb_pcba", f"{PCBA_PREFIX}_RFQ_BOM.xlsx")


@dataclass
class CellSpec:
    value: Any = ""
    style: int = 0
    formula: str | None = None
    is_num: bool = False
    cached_val: float | int | None = None


class SharedStrings:
    """Deduplicated ECMA-376 xl/sharedStrings.xml table."""

    def __init__(self) -> None:
        self.strings: list[str] = []
        self.index: dict[str, int] = {}
        self.total_count: int = 0

    def intern(self, text: str) -> int:
        self.total_count += 1
        idx = self.index.get(text)
        if idx is None:
            idx = len(self.strings)
            self.index[text] = idx
            self.strings.append(text)
        return idx

    def to_xml(self) -> str:
        items = "\n".join(f'  <si><t xml:space="preserve">{escape(s)}</t></si>' for s in self.strings)
        return (
            '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>\n'
            f'<sst xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" '
            f'count="{self.total_count}" uniqueCount="{len(self.strings)}">\n'
            f"{items}\n"
            "</sst>"
        )


def _col_letter(idx_1based: int) -> str:
    res = []
    n = idx_1based
    while n > 0:
        n, rem = divmod(n - 1, 26)
        res.append(chr(ord("A") + rem))
    return "".join(reversed(res))


def _styles_xml() -> str:
    # Style IDs:
    #  0: Default
    #  1: Title banner (Calibri 13pt bold #0F172A)
    #  2: Header (Calibri 10pt bold #FFFFFF, fill #1E3A5F, thin border, wrap, center)
    #  3: Body left (thin border, wrap)
    #  4: Body alt left (#F8FAFC fill, thin border, wrap)
    #  5: Body int center (numFmt 3 #,##0, thin border)
    #  6: Body int alt center (#F8FAFC fill, numFmt 3 #,##0, thin border)
    #  7: Input currency editable (#FEF9C3 fill, numFmt 4 #,##0.00, thin border, right)
    #  8: Calc currency (numFmt 4 #,##0.00, thin border, right)
    #  9: Calc currency alt (#F8FAFC fill, numFmt 4 #,##0.00, thin border, right)
    # 10: Bold label left (#E2E8F0 fill, thin border, wrap)
    # 11: Total label (bold, #E2E8F0 fill, total border, left)
    # 12: Total int (bold, #E2E8F0 fill, total border, numFmt 3 #,##0, center)
    # 13: Total currency (bold, #E2E8F0 fill, total border, numFmt 4 #,##0.00, right)
    # 14: Hyperlink left (blue underlined, thin border, wrap)
    # 15: Hyperlink alt left (#F8FAFC fill, blue underlined, thin border, wrap)
    return """<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
  <fonts count="5">
    <font><sz val="10"/><color rgb="FF1F2937"/><name val="Calibri"/><family val="2"/></font>
    <font><b/><sz val="10"/><color rgb="FFFFFFFF"/><name val="Calibri"/><family val="2"/></font>
    <font><b/><sz val="10"/><color rgb="FF111827"/><name val="Calibri"/><family val="2"/></font>
    <font><b/><sz val="13"/><color rgb="FF0F172A"/><name val="Calibri"/><family val="2"/></font>
    <font><u/><sz val="10"/><color rgb="FF0563C1"/><name val="Calibri"/><family val="2"/></font>
  </fonts>
  <fills count="6">
    <fill><patternFill patternType="none"/></fill>
    <fill><patternFill patternType="gray125"/></fill>
    <fill><patternFill patternType="solid"><fgColor rgb="FF1E3A5F"/><bgColor indexed="64"/></patternFill></fill>
    <fill><patternFill patternType="solid"><fgColor rgb="FFF8FAFC"/><bgColor indexed="64"/></patternFill></fill>
    <fill><patternFill patternType="solid"><fgColor rgb="FFE2E8F0"/><bgColor indexed="64"/></patternFill></fill>
    <fill><patternFill patternType="solid"><fgColor rgb="FFFEF9C3"/><bgColor indexed="64"/></patternFill></fill>
  </fills>
  <borders count="3">
    <border><left/><right/><top/><bottom/><diagonal/></border>
    <border>
      <left style="thin"><color rgb="FFCBD5E1"/></left>
      <right style="thin"><color rgb="FFCBD5E1"/></right>
      <top style="thin"><color rgb="FFCBD5E1"/></top>
      <bottom style="thin"><color rgb="FFCBD5E1"/></bottom>
      <diagonal/>
    </border>
    <border>
      <left style="thin"><color rgb="FF94A3B8"/></left>
      <right style="thin"><color rgb="FF94A3B8"/></right>
      <top style="thin"><color rgb="FF1E3A5F"/></top>
      <bottom style="medium"><color rgb="FF1E3A5F"/></bottom>
      <diagonal/>
    </border>
  </borders>
  <cellStyleXfs count="1">
    <xf numFmtId="0" fontId="0" fillId="0" borderId="0"/>
  </cellStyleXfs>
  <cellXfs count="16">
    <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>
    <xf numFmtId="0" fontId="3" fillId="0" borderId="0" xfId="0" applyFont="1" applyAlignment="1"><alignment horizontal="left" vertical="center"/></xf>
    <xf numFmtId="0" fontId="1" fillId="2" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center" wrapText="1"/></xf>
    <xf numFmtId="0" fontId="0" fillId="0" borderId="1" xfId="0" applyFont="1" applyBorder="1" applyAlignment="1"><alignment horizontal="left" vertical="top" wrapText="1"/></xf>
    <xf numFmtId="0" fontId="0" fillId="3" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="left" vertical="top" wrapText="1"/></xf>
    <xf numFmtId="3" fontId="0" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyFont="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="top"/></xf>
    <xf numFmtId="3" fontId="0" fillId="3" borderId="1" xfId="0" applyNumberFormat="1" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="top"/></xf>
    <xf numFmtId="4" fontId="0" fillId="5" borderId="1" xfId="0" applyNumberFormat="1" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="right" vertical="top"/></xf>
    <xf numFmtId="4" fontId="0" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyFont="1" applyBorder="1" applyAlignment="1"><alignment horizontal="right" vertical="top"/></xf>
    <xf numFmtId="4" fontId="0" fillId="3" borderId="1" xfId="0" applyNumberFormat="1" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="right" vertical="top"/></xf>
    <xf numFmtId="0" fontId="2" fillId="4" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="left" vertical="center" wrapText="1"/></xf>
    <xf numFmtId="0" fontId="2" fillId="4" borderId="2" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="left" vertical="center"/></xf>
    <xf numFmtId="3" fontId="2" fillId="4" borderId="2" xfId="0" applyNumberFormat="1" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
    <xf numFmtId="4" fontId="2" fillId="4" borderId="2" xfId="0" applyNumberFormat="1" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="right" vertical="center"/></xf>
    <xf numFmtId="0" fontId="4" fillId="0" borderId="1" xfId="0" applyFont="1" applyBorder="1" applyAlignment="1"><alignment horizontal="left" vertical="top" wrapText="1"/></xf>
    <xf numFmtId="0" fontId="4" fillId="3" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="left" vertical="top" wrapText="1"/></xf>
  </cellXfs>
  <cellStyles count="1">
    <cellStyle name="Normal" xfId="0" builtinId="0"/>
  </cellStyles>
  <dxfs count="0"/>
  <tableStyles count="0" defaultTableStyle="TableStyleMedium2" defaultPivotStyle="PivotStyleLight16"/>
</styleSheet>
"""


def _theme_xml() -> str:
    return """<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<a:theme xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main" name="Office Theme">
  <a:themeElements>
    <a:clrScheme name="Office">
      <a:dk1><a:sysClr val="windowText" lastClr="000000"/></a:dk1>
      <a:lt1><a:sysClr val="window" lastClr="FFFFFF"/></a:lt1>
      <a:dk2><a:srgbClr val="1F497D"/></a:dk2>
      <a:lt2><a:srgbClr val="EEECE1"/></a:lt2>
      <a:accent1><a:srgbClr val="4F81BD"/></a:accent1>
      <a:accent2><a:srgbClr val="C0504D"/></a:accent2>
      <a:accent3><a:srgbClr val="9BBB59"/></a:accent3>
      <a:accent4><a:srgbClr val="8064A2"/></a:accent4>
      <a:accent5><a:srgbClr val="4BACC6"/></a:accent5>
      <a:accent6><a:srgbClr val="F79646"/></a:accent6>
      <a:hlink><a:srgbClr val="0000FF"/></a:hlink>
      <a:folHlink><a:srgbClr val="800080"/></a:folHlink>
    </a:clrScheme>
    <a:fontScheme name="Office">
      <a:majorFont><a:latin typeface="Calibri"/><a:ea typeface=""/><a:cs typeface=""/></a:majorFont>
      <a:minorFont><a:latin typeface="Calibri"/><a:ea typeface=""/><a:cs typeface=""/></a:minorFont>
    </a:fontScheme>
    <a:fmtScheme name="Office">
      <a:fillStyleLst>
        <a:solidFill><a:schemeClr val="phClr"/></a:solidFill>
        <a:solidFill><a:schemeClr val="phClr"/></a:solidFill>
        <a:solidFill><a:schemeClr val="phClr"/></a:solidFill>
      </a:fillStyleLst>
      <a:lnStyleLst>
        <a:ln w="9525"><a:solidFill><a:schemeClr val="phClr"/></a:solidFill></a:ln>
        <a:ln w="25400"><a:solidFill><a:schemeClr val="phClr"/></a:solidFill></a:ln>
        <a:ln w="38100"><a:solidFill><a:schemeClr val="phClr"/></a:solidFill></a:ln>
      </a:lnStyleLst>
      <a:effectStyleLst>
        <a:effectStyle><a:effectLst/></a:effectStyle>
        <a:effectStyle><a:effectLst/></a:effectStyle>
        <a:effectStyle><a:effectLst/></a:effectStyle>
      </a:effectStyleLst>
      <a:bgFillStyleLst>
        <a:solidFill><a:schemeClr val="phClr"/></a:solidFill>
        <a:solidFill><a:schemeClr val="phClr"/></a:solidFill>
        <a:solidFill><a:schemeClr val="phClr"/></a:solidFill>
      </a:bgFillStyleLst>
    </a:fmtScheme>
  </a:themeElements>
</a:theme>
"""


def _worksheet_xml(
    rows: list[list[CellSpec]],
    col_widths: list[float],
    sst: SharedStrings,
    row_heights: dict[int, float] | None = None,
    freeze_rows: int = 1,
    auto_filter_ref: str | None = None,
    tab_selected: bool = False,
) -> str:
    row_heights = row_heights or {}
    max_col = len(col_widths)
    dim_ref = f"A1:{_col_letter(max_col)}{max(1, len(rows))}"
    tab_attr = ' tabSelected="1"' if tab_selected else ""

    parts: list[str] = [
        '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>',
        '<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" '
        'xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">',
        f'  <dimension ref="{dim_ref}"/>',
        '  <sheetViews>',
        f'    <sheetView{tab_attr} workbookViewId="0">',
    ]
    if freeze_rows > 0:
        top_left = f"A{freeze_rows + 1}"
        parts.append(
            f'      <pane ySplit="{freeze_rows}" topLeftCell="{top_left}" '
            'activePane="bottomLeft" state="frozen"/>'
        )
        parts.append(f'      <selection pane="bottomLeft" activeCell="{top_left}" sqref="{top_left}"/>')
    else:
        parts.append('      <selection activeCell="A1" sqref="A1"/>')
    parts.extend([
        '    </sheetView>',
        '  </sheetViews>',
        '  <sheetFormatPr defaultRowHeight="18"/>',
        '  <cols>',
    ])
    for idx, w in enumerate(col_widths, start=1):
        parts.append(f'    <col min="{idx}" max="{idx}" width="{w:.2f}" customWidth="1"/>')
    parts.append("  </cols>")
    parts.append("  <sheetData>")

    for r_idx, row in enumerate(rows, start=1):
        ht_attr = f' ht="{row_heights[r_idx]:.1f}" customHeight="1"' if r_idx in row_heights else ""
        parts.append(f'    <row r="{r_idx}" spans="1:{max_col}"{ht_attr}>')
        for c_idx, cell in enumerate(row, start=1):
            ref = f"{_col_letter(c_idx)}{r_idx}"
            if cell.formula is not None:
                if isinstance(cell.cached_val, str):
                    parts.append(
                        f'      <c r="{ref}" s="{cell.style}" t="str">'
                        f'<f>{escape(cell.formula)}</f><v>{escape(cell.cached_val)}</v></c>'
                    )
                else:
                    v_val = 0 if cell.cached_val is None else cell.cached_val
                    parts.append(f'      <c r="{ref}" s="{cell.style}"><f>{escape(cell.formula)}</f><v>{v_val}</v></c>')
            elif cell.is_num and cell.value != "" and cell.value is not None:
                parts.append(f'      <c r="{ref}" s="{cell.style}"><v>{cell.value}</v></c>')
            elif cell.value == "" or cell.value is None:
                parts.append(f'      <c r="{ref}" s="{cell.style}"/>')
            else:
                sidx = sst.intern(str(cell.value))
                parts.append(f'      <c r="{ref}" s="{cell.style}" t="s"><v>{sidx}</v></c>')
        parts.append("    </row>")

    parts.append("  </sheetData>")
    if auto_filter_ref:
        parts.append(f'  <autoFilter ref="{auto_filter_ref}"/>')
    parts.append('  <pageMargins left="0.7" right="0.7" top="0.75" bottom="0.75" header="0.3" footer="0.3"/>')
    parts.append('  <pageSetup orientation="landscape" paperSize="9"/>')
    parts.append("</worksheet>")
    return "\n".join(parts)


def write_xlsx(path: str, sheets: list[dict[str, Any]]) -> None:
    """Write an ECMA-376 compliant multi-sheet .xlsx OOXML workbook using Python stdlib only."""
    now_iso = datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    sst = SharedStrings()
    sheet_xmls = [
        _worksheet_xml(
            rows=sh["rows"],
            col_widths=sh["widths"],
            sst=sst,
            row_heights=sh.get("row_heights"),
            freeze_rows=sh.get("freeze_rows", 1),
            auto_filter_ref=sh.get("auto_filter"),
            tab_selected=(i == 1),
        )
        for i, sh in enumerate(sheets, start=1)
    ]

    override_sheets = "\n".join(
        f'  <Override PartName="/xl/worksheets/sheet{i}.xml" '
        'ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>'
        for i in range(1, len(sheets) + 1)
    )
    content_types = f"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
  <Default Extension="xml" ContentType="application/xml"/>
  <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
  <Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>
  <Override PartName="/xl/theme/theme1.xml" ContentType="application/vnd.openxmlformats-officedocument.theme+xml"/>
  <Override PartName="/xl/sharedStrings.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sharedStrings+xml"/>
  <Override PartName="/docProps/core.xml" ContentType="application/vnd.openxmlformats-package.core-properties+xml"/>
  <Override PartName="/docProps/app.xml" ContentType="application/vnd.openxmlformats-officedocument.extended-properties+xml"/>
{override_sheets}
</Types>"""

    root_rels = """<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
  <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties" Target="docProps/core.xml"/>
  <Relationship Id="rId3" Type="http://schemas.openxmlformats.org/package/2006/relationships/extended-properties" Target="docProps/app.xml"/>
</Relationships>"""

    wb_sheets = "\n".join(
        f'    <sheet name="{escape(sh["name"])}" sheetId="{i}" r:id="rId{i}"/>'
        for i, sh in enumerate(sheets, start=1)
    )
    workbook_xml = f"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"
          xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
  <fileVersion appName="xl" lastEdited="7" lowestEdited="7" rupBuild="25000"/>
  <workbookPr date1904="false"/>
  <bookViews>
    <workbookView xWindow="0" yWindow="0" windowWidth="24000" windowHeight="15000" activeTab="0"/>
  </bookViews>
  <sheets>
{wb_sheets}
  </sheets>
  <calcPr calcId="191029" fullCalcOnLoad="1"/>
</workbook>"""

    wb_rels_items = "\n".join(
        f'  <Relationship Id="rId{i}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet{i}.xml"/>'
        for i in range(1, len(sheets) + 1)
    )
    styles_rid = f"rId{len(sheets) + 1}"
    sst_rid = f"rId{len(sheets) + 2}"
    theme_rid = f"rId{len(sheets) + 3}"
    wb_rels = f"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
{wb_rels_items}
  <Relationship Id="{styles_rid}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>
  <Relationship Id="{sst_rid}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/sharedStrings" Target="sharedStrings.xml"/>
  <Relationship Id="{theme_rid}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/theme" Target="theme/theme1.xml"/>
</Relationships>"""

    core_xml = f"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<cp:coreProperties xmlns:cp="http://schemas.openxmlformats.org/package/2006/metadata/core-properties"
                   xmlns:dc="http://purl.org/dc/elements/1.1/"
                   xmlns:dcterms="http://purl.org/dc/terms/"
                   xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
  <dc:title>WindDragons Dual ESP32-C6 Carrier V2.2 - RFQ BOM</dc:title>
  <dc:creator>WindDragons Hardware Generator</dc:creator>
  <dcterms:created xsi:type="dcterms:W3CDTF">{now_iso}</dcterms:created>
  <dcterms:modified xsi:type="dcterms:W3CDTF">{now_iso}</dcterms:modified>
</cp:coreProperties>"""

    titles_xml = "\n".join(f"      <vt:lpstr>{escape(sh['name'])}</vt:lpstr>" for sh in sheets)
    app_xml = f"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Properties xmlns="http://schemas.openxmlformats.org/officeDocument/2006/extended-properties"
            xmlns:vt="http://schemas.openxmlformats.org/officeDocument/2006/docPropsVTypes">
  <Application>Microsoft Excel</Application>
  <HeadingPairs>
    <vt:vector size="2" baseType="variant">
      <vt:variant><vt:lpstr>Worksheets</vt:lpstr></vt:variant>
      <vt:variant><vt:i4>{len(sheets)}</vt:i4></vt:variant>
    </vt:vector>
  </HeadingPairs>
  <TitlesOfParts>
    <vt:vector size="{len(sheets)}" baseType="lpstr">
{titles_xml}
    </vt:vector>
  </TitlesOfParts>
</Properties>"""

    os.makedirs(os.path.dirname(path), exist_ok=True)
    with zipfile.ZipFile(path, "w", zipfile.ZIP_DEFLATED) as zf:
        zf.writestr("[Content_Types].xml", content_types)
        zf.writestr("_rels/.rels", root_rels)
        zf.writestr("docProps/core.xml", core_xml)
        zf.writestr("docProps/app.xml", app_xml)
        zf.writestr("xl/workbook.xml", workbook_xml)
        zf.writestr("xl/_rels/workbook.xml.rels", wb_rels)
        zf.writestr("xl/styles.xml", _styles_xml())
        zf.writestr("xl/theme/theme1.xml", _theme_xml())
        zf.writestr("xl/sharedStrings.xml", sst.to_xml())
        for i, ws_xml in enumerate(sheet_xmls, start=1):
            zf.writestr(f"xl/worksheets/sheet{i}.xml", ws_xml)


def _classify_pcba_row(comment: str, designators: list[str], footprint: str) -> tuple[str, str]:
    refs_set = set(designators)
    if refs_set == {"JOY1"}:
        mount = "THT (Top)"
    elif refs_set == {"J_USBC"}:
        mount = "SMD + THT Shield (Top)"
    else:
        mount = "SMD (Top)"

    if refs_set & {"U_WDIR", "U_WCNT", "U_WSPD", "R_WPU", "C_W1", "C_W2"}:
        subsys = "Anemometer Sub-Board (ANEMO_SUB)"
    elif refs_set & {"U_C6", "SW_C6_BOOT", "SW_C6_RST", "C_C6_EN", "C_C6_VDD", "R_C6_EN", "R_IO8_PU"}:
        subsys = "Onboard ESP32-C6-WROOM-1 & Controls"
    elif refs_set & {"U_LORA", "C_LORA"}:
        subsys = "LoRa SX1278 433 MHz Radio"
    elif refs_set & {"U_HALL", "C_HALL", "C_SRV"}:
        subsys = "Winch + Anchor Hall Sub-Board"
    elif refs_set & {"U_ADS1", "U_ADS2", "F_BAL", "C_ADS1", "C_ADS2", "R_I2C_SDA", "R_I2C_SCL"} or any(
        r.startswith(("R_C", "C_F")) and len(r) <= 5 for r in designators
    ):
        subsys = "3S-6S LiPo Cell Balance Monitor"
    elif refs_set & {"U_BUCK", "L2", "C_BIN", "C_BOUT1", "C_BOUT2", "C_BST2", "R_FB1", "R_FB2", "D_5V", "R_LED2", "F1", "Q_PROT", "R_QG", "R_SW_PU", "R_SW_PD"}:
        subsys = "5V Buck Regulator & Power Protection"
    elif refs_set & {"U_LDO", "D_LDO_5V", "D_LDO_USB", "D_WS_5V", "C_LDO_IN", "C_LDO_OUT"}:
        subsys = "3.3V LDO & Dual-OR Supply"
    elif refs_set & {"JOY1", "SW1", "SW2", "SW3", "SW4", "R_2S_TOP", "R_2S_BOT"}:
        subsys = "User Controls / Telemetry"
    else:
        subsys = "2S LiPo USB-C / Solar Charger"

    if comment in ("100nF", "22uF", "1uF", "10k", "100k", "15k", "51k", "33k", "110k", "120k", "4.7k", "B5819W"):
        subsys = "Shared / Power & Signal Passives"
    return mount, subsys


def load_pcba_bom(csv_path: str) -> list[dict[str, Any]]:
    rows = []
    with open(csv_path, "r", encoding="utf-8-sig", newline="") as f:
        reader = csv.DictReader(f)
        for row in reader:
            comment = row["Comment"].strip()
            des_raw = row["Designator"].strip()
            designators = [d.strip() for d in des_raw.split(",") if d.strip()]
            fp = row["Footprint"].strip()
            lcsc = row["LCSC Part #"].strip()
            mount, subsys = _classify_pcba_row(comment, designators, fp)
            rows.append({
                "comment": comment,
                "designator": ", ".join(designators),
                "qty": len(designators),
                "footprint": fp,
                "lcsc": lcsc,
                "mount": mount,
                "subsys": subsys,
            })
    return rows


def _link_cell(url: str, alt: bool) -> CellSpec:
    if url:
        return CellSpec(
            None,
            style=(15 if alt else 14),
            formula=f'HYPERLINK("{url}","{url}")',
            cached_val=url,
        )
    return CellSpec("", style=(4 if alt else 3))


# THT Connectors (20 physical items covering all 24 THT PCB footprints)
THT_CONNECTORS = [
    {
        "category": "THT Connector (JST-XH)",
        "designator": "J_SOLAR, J_SW_EXT, J_PWR_SRV, J_LIMIT, J_WATER",
        "qty": 5,
        "mpn": "JST S2B-XH-A(LF)(SN)",
        "desc": "JST-XH 2-Pin Right-Angle Header, White, P2.50mm (Side Entry)",
        "lcsc": "C157931",
        "url": "https://www.lcsc.com/product-detail/C157931.html",
        "side": "Top",
        "pitch": "2.50",
        "purpose": "Solar 5-6V & Ext Hull Switch (Right Edge); BEC IN / Anchor Limit / Water Sensor (Top Edge)",
    },
    {
        "category": "THT Connector (JST-XH)",
        "designator": "J_LIPO_2S",
        "qty": 1,
        "mpn": "JST S3B-XH-A(LF)(SN)",
        "desc": "JST-XH 3-Pin Right-Angle Header, White, P2.50mm (Side Entry)",
        "lcsc": "C157928",
        "url": "https://www.lcsc.com/product-detail/C157928.html",
        "side": "Top",
        "pitch": "2.50",
        "purpose": "2S LiPo Balance/Power Port (GND / 4.2V / 8.4V) on Right Edge",
    },
    {
        "category": "THT Connector (JST-XH)",
        "designator": "J_IMU, J_WIND",
        "qty": 2,
        "mpn": "JST S4B-XH-A(LF)(SN)",
        "desc": "JST-XH 4-Pin Right-Angle Header, White, P2.50mm (Side Entry)",
        "lcsc": "C157925",
        "url": "https://www.lcsc.com/product-detail/C157925.html",
        "side": "Top",
        "pitch": "2.50",
        "purpose": "Dedicated GY-BNO055 IMU & Anemometer I2C Ports (GND/3V3/SDA/SCL) on Left Edge",
    },
    {
        "category": "THT Connector (JST-XH)",
        "designator": "J_WINCH_HUB",
        "qty": 1,
        "mpn": "JST S6B-XH-A-1(LF)(SN)",
        "desc": "JST-XH 6-Pin Right-Angle Header, White, P2.50mm (Side Entry, compatible w/ S6B-XH-A)",
        "lcsc": "C157919",
        "url": "https://www.lcsc.com/product-detail/C157919.html",
        "side": "Top",
        "pitch": "2.50",
        "purpose": "6-Wire Winch+Hall Sub-Board Hub on Bottom-Left Edge (GND, 3V3, HAL, 5V, WIN, RCK)",
    },
    {
        "category": "THT Header (2.54mm)",
        "designator": "ESC, RUD, WIN, RCK, STRB",
        "qty": 1,
        "mpn": "Pin Header 3x5 Male 2.54mm Right-Angle",
        "desc": "3-Row 5-Column (15-Pin) 90 deg Male Pin Header Block, RC Receiver Style (- / + / S), cut from 3x40P R/A (Pololu #2669 / Samtec TSW-105-08-G-T-RA)",
        "lcsc": "Pololu #2669 (3x5)",
        "url": "https://www.pololu.com/product/2669",
        "side": "Top",
        "pitch": "2.54",
        "purpose": "RC Servo/ESC/Strobe Block on Left Edge (5 PCB footprints: ESC, RUD, WIN, RCK, STRB)",
    },
    {
        "category": "THT Header (2.54mm)",
        "designator": "J_BAL_MOT",
        "qty": 1,
        "mpn": "Pin Header 1x7 Male 2.54mm Right-Angle (Unshrouded)",
        "desc": "1x7-Pin 90 deg Male Pin Header, Unshrouded, P2.54mm (XFCN PZ254R-11-07P)",
        "lcsc": "C492415",
        "url": "https://www.lcsc.com/product-detail/C492415.html",
        "side": "Top",
        "pitch": "2.54",
        "purpose": "Motor 3S-6S LiPo Balance Connector (GND..6S) on Left Edge",
    },
    {
        "category": "THT Header (2.54mm)",
        "designator": "J_PWR_ESP",
        "qty": 1,
        "mpn": "Pin Header 1x2 Male 2.54mm Vertical",
        "desc": "1x2-Pin Straight Vertical Male Pin Header, P2.54mm (XFCN PZ254V-11-02P)",
        "lcsc": "C492401",
        "url": "https://www.lcsc.com/product-detail/C492401.html",
        "side": "Top",
        "pitch": "2.54",
        "purpose": "5V Aux Bench Output Header (Bottom-Right Main Board)",
    },
    {
        "category": "THT Header (2.54mm)",
        "designator": "J_EXP_WS",
        "qty": 1,
        "mpn": "Pin Header 1x6 Male 2.54mm Vertical",
        "desc": "1x6-Pin Straight Vertical Male Pin Header, P2.54mm (XFCN PZ254V-11-06P)",
        "lcsc": "C492405",
        "url": "https://www.lcsc.com/product-detail/C492405.html",
        "side": "Top",
        "pitch": "2.54",
        "purpose": "Waveshare ESP32-C6 Free GPIO Expansion (GND, 3V3, IO4, IO5, IO12, IO13)",
    },
    {
        "category": "THT Header (2.54mm)",
        "designator": "J_EXP_C6",
        "qty": 1,
        "mpn": "Pin Header 1x5 Male 2.54mm Vertical",
        "desc": "1x5-Pin Straight Vertical Male Pin Header, P2.54mm (XFCN PZ254V-11-05P)",
        "lcsc": "C492404",
        "url": "https://www.lcsc.com/product-detail/C492404.html",
        "side": "Top",
        "pitch": "2.54",
        "purpose": "Onboard ESP32-C6-WROOM-1 Free GPIO Expansion (GND, 3V3_C6, IO8, IO2/ADC, TX0/IO16)",
    },
    {
        "category": "THT Socket (2.54mm)",
        "designator": "J1, J2",
        "qty": 2,
        "mpn": "Female Pin Header Socket 1x9 2.54mm Vertical",
        "desc": "1x9-Pin Female Header Socket (H=8.5mm), P2.54mm, Top Mount (HCTL PM254-1-09-Z-8.5)",
        "lcsc": "C2897372",
        "url": "https://www.lcsc.com/product-detail/C2897372.html",
        "side": "Top",
        "pitch": "2.54",
        "purpose": "Sockets for Waveshare ESP32-C6-LCD-1.47 Module (Master MCU)",
    },
    {
        "category": "THT Socket (2.54mm)",
        "designator": "J6",
        "qty": 1,
        "mpn": "Female Pin Header Socket 1x7 2.54mm Vertical",
        "desc": "1x7-Pin Female Header Socket (H=8.5mm), P2.54mm, BOTTOM Mount (Kinghelm KH-2.54FH-1X7P-H8.5)",
        "lcsc": "C2932672",
        "url": "https://www.lcsc.com/product-detail/C2932672.html",
        "side": "Bottom",
        "pitch": "2.54",
        "purpose": "Socket on Bottom Face for Quectel LC29H GNSS Module (Rover only; omit on Base)",
    },
    {
        "category": "THT Header (Sub-Board)",
        "designator": "J_WINCH_SUB",
        "qty": 1,
        "mpn": "Pin Header 1x6 Male 2.54mm Vertical (or 90 deg)",
        "desc": "1x6-Pin Male Pin Header, P2.54mm (Straight: C492405; 90 deg R/A option: C492414)",
        "lcsc": "C492405 / C492414",
        "url": "https://www.lcsc.com/product-detail/C492405.html",
        "side": "Top",
        "pitch": "2.54",
        "purpose": "Winch+Hall Sub-Board 6-Wire Input from J_WINCH_HUB",
    },
    {
        "category": "THT Header (Sub-Board)",
        "designator": "SRV_WIN, SRV_RCK",
        "qty": 2,
        "mpn": "Pin Header 1x3 Male 2.54mm Vertical (or 90 deg)",
        "desc": "1x3-Pin Male Pin Header, P2.54mm (XFCN PZ254V-11-03P)",
        "lcsc": "C2937625",
        "url": "https://www.lcsc.com/product-detail/C2937625.html",
        "side": "Top",
        "pitch": "2.54",
        "purpose": "Winch Servo & Latch Servo Headers on Breakaway Sub-Board",
    },
]

EXTERNAL_MODULES_AND_RF = [
    {
        "category": "External Module",
        "designator": "MOD_LCD (J1, J2)",
        "qty": 1,
        "mpn": "Waveshare ESP32-C6-LCD-1.47",
        "desc": "Waveshare ESP32-C6 Dev Board w/ 1.47\" 172x320 IPS LCD, MicroSD, USB-C, 2x9P 2.54mm Headers",
        "lcsc": "Waveshare",
        "url": "https://www.waveshare.com/esp32-c6-lcd-1.47.htm",
        "side": "Top Socket",
        "pitch": "2.54",
        "purpose": "Master ESP32-C6 MCU + Display (plug-in into J1/J2)",
    },
    {
        "category": "External Module",
        "designator": "MOD_GPS (J6)",
        "qty": 1,
        "mpn": "Quectel LC29H GNSS Module",
        "desc": "Quectel LC29H (AA/DA) Dual-Band L1+L5 GNSS 7-Pin 2.54mm Breakout (PPS,T2,R2,R1,T1,G,V)",
        "lcsc": "LC29H 7P",
        "url": "https://www.waveshare.com/wiki/LC29H(XX)_GPS/RTK_HAT",
        "side": "Bottom Socket",
        "pitch": "2.54",
        "purpose": "GNSS Receiver for Rover (plug-in into J6 on Bottom face; not fitted on Base)",
    },
    {
        "category": "External Module",
        "designator": "MOD_IMU (J_IMU)",
        "qty": 1,
        "mpn": "GY-BNO055",
        "desc": "GY-BNO055 Bosch 9-DOF Absolute Orientation IMU Breakout Board (I2C 0x28, 3.3V)",
        "lcsc": "GY-BNO055",
        "url": "https://www.bosch-sensortec.com/products/smart-sensor-systems/bno055/",
        "side": "External Cable",
        "pitch": "2.54",
        "purpose": "Rover Compass / IMU via J_IMU 4-pin cable (PS0=0, PS1=0 open)",
    },
    {
        "category": "RF Cable / Adapter",
        "designator": "RF_PIGTAIL (U_LORA)",
        "qty": 1,
        "mpn": "IPEX1 (U.FL) to RP-SMA Female Bulkhead Pigtail (Center Pin)",
        "desc": "50 Ohm RG1.13 Coaxial Pigtail Cable (~100-150mm), IPEX Gen1 (U.FL/MHF1) Plug to RP-SMA Female Bulkhead (external thread + CENTER PIN) w/ Washer & Nut",
        "lcsc": "Adafruit #852 ref",
        "url": "https://www.adafruit.com/product/852",
        "side": "Top (U_LORA)",
        "pitch": "-",
        "purpose": "Internal RF Feed from Onboard Ra-02 (U_LORA U.FL) to C.A.T.A.P.U.L.T. Box LORA 433 RP-SMA Port",
    },
    {
        "category": "RF Cable / Extension",
        "designator": "RF_HULL_JUMPER (Box <-> Hull)",
        "qty": 1,
        "mpn": "RP-SMA Male (90 deg or Straight) to RP-SMA Female Bulkhead RG316 (200mm)",
        "desc": "50 Ohm RG316 Coaxial Extension Jumper (~200mm), RP-SMA Male Plug (internal thread + CENTER HOLE, 90 deg preferred or straight) to RP-SMA Female Bulkhead Jack (external thread + CENTER PIN, w/ Nut, Washer & Waterproof O-Ring)",
        "lcsc": "095-902-535-006 ref",
        "url": "https://www.amphenolrf.com/095-902-535-006.html",
        "side": "Box <-> Hull Q1",
        "pitch": "-",
        "purpose": "Connects C.A.T.A.P.U.L.T. Box LORA 433 RP-SMA port to Buoy Hull Q1 Antenna Boss (distinct from GPS SMA)",
    },
    {
        "category": "RF Antenna",
        "designator": "RF_ANT (RF_PIGTAIL)",
        "qty": 1,
        "mpn": "433 MHz LoRa Antenna RP-SMA Male Straight Fixed (Center Hole, 50 Ohm)",
        "desc": "433 MHz Sealed Rubber-Ducky Whip Antenna, STRAIGHT FIXED (no 90 deg hinge), ~170-190mm (quarter-wave), RP-SMA Male (internal thread + CENTER HOLE), 50 Ohm, VSWR <= 1.5, ~2.5-3 dBi real gain",
        "lcsc": "ANT-433-CW-QW ref",
        "url": "https://www.te.com/usa-en/product-ANT-433-CW-QW.html",
        "side": "External RP-SMA",
        "pitch": "-",
        "purpose": "Mandatory 433 MHz Straight Fixed Marine Antenna before powering U_LORA (Ra-02)",
    },
]

MATING_CABLES = [
    {
        "category": "Cable Harness",
        "designator": "CBL_XH2P",
        "qty": 5,
        "mpn": "JST-XH 2P Female Housing + Crimped Silicone Leads",
        "desc": "XHP-2 Female Plug + SXH-001T-P0.6 Contacts w/ 200-300mm 24AWG Silicone Wires",
        "lcsc": "C144401 (XHP-2)",
        "url": "https://www.lcsc.com/product-detail/C144401.html",
        "side": "External Harness",
        "pitch": "2.50",
        "purpose": "Mating harnesses for J_SOLAR, J_SW_EXT, J_PWR_SRV, J_LIMIT, J_WATER",
    },
    {
        "category": "Cable Harness",
        "designator": "CBL_XH4P",
        "qty": 2,
        "mpn": "JST-XH 4P Female Housing + Crimped Silicone Leads",
        "desc": "XHP-4 Female Plug + SXH-001T-P0.6 Contacts w/ 26-28AWG Silicone Wires (~500mm for mast)",
        "lcsc": "C144403 (XHP-4)",
        "url": "https://www.lcsc.com/product-detail/C144403.html",
        "side": "External Harness",
        "pitch": "2.50",
        "purpose": "Mating harnesses for J_IMU (GY-BNO055) & J_WIND (ANEMO_SUB)",
    },
    {
        "category": "Cable Harness",
        "designator": "CBL_WINCH6P",
        "qty": 1,
        "mpn": "JST-XH 6P (XHP-6) to 6-Pin 2.54mm Female Harness",
        "desc": "JST-XH 6P Plug (XHP-6 + SXH-001T-P0.6) to 1x6 2.54mm Female DuPont Housing (~250mm)",
        "lcsc": "C144405 (XHP-6)",
        "url": "https://www.lcsc.com/product-detail/C144405.html",
        "side": "External Harness",
        "pitch": "2.50 / 2.54",
        "purpose": "Connects Main Board J_WINCH_HUB (S6B-XH-A-1) <-> Breakaway Sub-Board J_WINCH_SUB",
    },
]


def _build_connectors_modules_sheet(pcba_bom: list[dict[str, Any]]) -> dict[str, Any]:
    headers = [
        "Category", "Designator(s)", "Qty", "MPN / Model",
        "Description / Package", "LCSC / Ref #", "Reference Link",
        "Mount Side", "Pitch (mm)", "Purpose / Subsystem",
        "Unit Price", "Line Total",
    ]
    rows: list[list[CellSpec]] = [[CellSpec(h, style=2) for h in headers]]
    items = THT_CONNECTORS + EXTERNAL_MODULES_AND_RF + MATING_CABLES
    for idx, it in enumerate(items, start=2):
        alt = (idx % 2 == 1)
        st_txt = 4 if alt else 3
        st_int = 6 if alt else 5
        st_calc = 9 if alt else 8
        rows.append([
            CellSpec(it["category"], style=st_txt),
            CellSpec(it["designator"], style=st_txt),
            CellSpec(it["qty"], style=st_int, is_num=True),
            CellSpec(it["mpn"], style=st_txt),
            CellSpec(it["desc"], style=st_txt),
            CellSpec(it["lcsc"], style=st_txt),
            _link_cell(it["url"], alt),
            CellSpec(it["side"], style=st_txt),
            CellSpec(it["pitch"], style=st_txt),
            CellSpec(it["purpose"], style=st_txt),
            CellSpec("", style=7),
            CellSpec(None, style=st_calc, formula=f"C{idx}*K{idx}", cached_val=0),
        ])
    last_data = len(rows)
    total_qty = sum(it["qty"] for it in items)
    rows.append([
        CellSpec("TOTAL (Connectors + Modules + Cables)", style=11),
        CellSpec(f"{len(items)} lines", style=11),
        CellSpec(None, style=12, formula=f"SUM(C2:C{last_data})", cached_val=total_qty),
        CellSpec("", style=11),
        CellSpec(f"Includes 20 physical connectors (24 PCB THT footprints) + {len(EXTERNAL_MODULES_AND_RF)} modules/RF + 8 cables (3 harness types)", style=11),
        CellSpec("", style=11),
        CellSpec("", style=11),
        CellSpec("", style=11),
        CellSpec("", style=11),
        CellSpec("", style=11),
        CellSpec("", style=11),
        CellSpec(None, style=13, formula=f"SUM(L2:L{last_data})", cached_val=0),
    ])
    row_heights = {1: 28.0, len(rows): 24.0}
    return {
        "name": "Connectors_and_Modules",
        "rows": rows,
        "widths": [22, 26, 7, 38, 48, 18, 48, 15, 11, 46, 13, 14],
        "row_heights": row_heights,
        "freeze_rows": 1,
        "auto_filter": f"A1:L{last_data}",
    }


def _build_pcba_sheet(pcba_bom: list[dict[str, Any]]) -> dict[str, Any]:
    headers = [
        "Item #", "Comment / Value", "Designator(s)", "Qty", "Footprint",
        "LCSC Part #", "LCSC Link", "Mount Type", "Subsystem",
        "Unit Price", "Line Total",
    ]
    rows: list[list[CellSpec]] = [[CellSpec(h, style=2) for h in headers]]
    for i, it in enumerate(pcba_bom, start=1):
        r = i + 1
        alt = (r % 2 == 1)
        st_txt = 4 if alt else 3
        st_int = 6 if alt else 5
        st_calc = 9 if alt else 8
        lcsc_url = f"https://www.lcsc.com/product-detail/{it['lcsc']}.html" if it["lcsc"] else ""
        rows.append([
            CellSpec(i, style=st_int, is_num=True),
            CellSpec(it["comment"], style=st_txt),
            CellSpec(it["designator"], style=st_txt),
            CellSpec(it["qty"], style=st_int, is_num=True),
            CellSpec(it["footprint"], style=st_txt),
            CellSpec(it["lcsc"], style=st_txt),
            _link_cell(lcsc_url, alt),
            CellSpec(it["mount"], style=st_txt),
            CellSpec(it["subsys"], style=st_txt),
            CellSpec("", style=7),
            CellSpec(None, style=st_calc, formula=f"D{r}*J{r}", cached_val=0),
        ])
    last_data = len(rows)
    pcba_qty = sum(it["qty"] for it in pcba_bom)
    rows.append([
        CellSpec("", style=11),
        CellSpec("TOTAL PCBA (Top-Side Factory Assembly)", style=11),
        CellSpec(f"{len(pcba_bom)} lines", style=11),
        CellSpec(None, style=12, formula=f"SUM(D2:D{last_data})", cached_val=pcba_qty),
        CellSpec("", style=11),
        CellSpec("", style=11),
        CellSpec("", style=11),
        CellSpec("", style=11),
        CellSpec("", style=11),
        CellSpec("", style=11),
        CellSpec(None, style=13, formula=f"SUM(K2:K{last_data})", cached_val=0),
    ])
    return {
        "name": "PCBA_Top_BOM",
        "rows": rows,
        "widths": [8, 22, 42, 7, 32, 13, 46, 22, 34, 13, 14],
        "row_heights": {1: 28.0, len(rows): 24.0},
        "freeze_rows": 1,
        "auto_filter": f"A1:K{last_data}",
    }


def _build_master_rfq_sheet(pcba_bom: list[dict[str, Any]]) -> dict[str, Any]:
    headers = [
        "Line #", "Category", "Designator(s)", "Qty", "MPN / Comment",
        "Package / Description", "LCSC / Supplier Ref", "Reference Link",
        "Mount / Side", "Unit Price", "Line Total",
    ]
    rows: list[list[CellSpec]] = [[CellSpec(h, style=2) for h in headers]]
    line_no = 0
    grand_qty = 0

    for it in pcba_bom:
        line_no += 1
        r = line_no + 1
        grand_qty += it["qty"]
        alt = (r % 2 == 1)
        st_txt, st_int, st_calc = (4, 6, 9) if alt else (3, 5, 8)
        lcsc_url = f"https://www.lcsc.com/product-detail/{it['lcsc']}.html" if it["lcsc"] else ""
        rows.append([
            CellSpec(line_no, style=st_int, is_num=True),
            CellSpec(f"PCBA - {it['subsys']}", style=st_txt),
            CellSpec(it["designator"], style=st_txt),
            CellSpec(it["qty"], style=st_int, is_num=True),
            CellSpec(it["comment"], style=st_txt),
            CellSpec(it["footprint"], style=st_txt),
            CellSpec(it["lcsc"], style=st_txt),
            _link_cell(lcsc_url, alt),
            CellSpec(it["mount"], style=st_txt),
            CellSpec("", style=7),
            CellSpec(None, style=st_calc, formula=f"D{r}*J{r}", cached_val=0),
        ])

    for it in THT_CONNECTORS + EXTERNAL_MODULES_AND_RF + MATING_CABLES:
        line_no += 1
        r = line_no + 1
        grand_qty += it["qty"]
        alt = (r % 2 == 1)
        st_txt, st_int, st_calc = (4, 6, 9) if alt else (3, 5, 8)
        rows.append([
            CellSpec(line_no, style=st_int, is_num=True),
            CellSpec(it["category"], style=st_txt),
            CellSpec(it["designator"], style=st_txt),
            CellSpec(it["qty"], style=st_int, is_num=True),
            CellSpec(it["mpn"], style=st_txt),
            CellSpec(it["desc"], style=st_txt),
            CellSpec(it["lcsc"], style=st_txt),
            _link_cell(it["url"], alt),
            CellSpec(it["side"], style=st_txt),
            CellSpec("", style=7),
            CellSpec(None, style=st_calc, formula=f"D{r}*J{r}", cached_val=0),
        ])

    last_data = len(rows)
    pcba_qty = sum(it["qty"] for it in pcba_bom)
    rows.append([
        CellSpec("", style=11),
        CellSpec("GRAND TOTAL (1 Complete PCB + Modules + Cables)", style=11),
        CellSpec(f"{line_no} lines", style=11),
        CellSpec(None, style=12, formula=f"SUM(D2:D{last_data})", cached_val=grand_qty),
        CellSpec("", style=11),
        CellSpec(f"{pcba_qty} PCBA + 20 physical connectors (24 footprints) + {len(EXTERNAL_MODULES_AND_RF)} modules/RF + 8 cables", style=11),
        CellSpec("", style=11),
        CellSpec("", style=11),
        CellSpec("", style=11),
        CellSpec("", style=11),
        CellSpec(None, style=13, formula=f"SUM(K2:K{last_data})", cached_val=0),
    ])
    return {
        "name": "Complete_RFQ_BOM",
        "rows": rows,
        "widths": [8, 32, 38, 7, 34, 46, 18, 48, 22, 13, 14],
        "row_heights": {1: 28.0, len(rows): 24.0},
        "freeze_rows": 1,
        "auto_filter": f"A1:K{last_data}",
    }


def _build_notes_sheet(pcba_bom: list[dict[str, Any]]) -> dict[str, Any]:
    pcba_qty = sum(it["qty"] for it in pcba_bom)
    tht_qty = sum(it["qty"] for it in THT_CONNECTORS)
    mod_qty = sum(it["qty"] for it in EXTERNAL_MODULES_AND_RF)
    cbl_qty = sum(it["qty"] for it in MATING_CABLES)

    rows: list[list[CellSpec]] = [
        [CellSpec("WindDragons Dual ESP32-C6 Carrier V2.2 - Technical Specifications for Quotation (RFQ)", style=1), CellSpec("", style=0)],
        [CellSpec("Section / Parameter", style=2), CellSpec("Specification / Supplier Instruction", style=2)],
    ]
    entries = [
        ("PCB Dimensions & Layers", "100.0 x 100.0 mm, 2-layer (FR4, 1.6 mm thickness, 1 oz Cu, Lead-Free HASL or ENIG surface finish)."),
        ("Panelization / Integrated Breakaway Sub-Boards", "The PCB includes 2 breakaway sub-boards already panelized within 100x100 mm via routed slots + mouse-bites:\n1) Winch + Anchor Hall Sub-Board (compact 54.0 x 7.2 mm, bottom edge X=36..90 mm, screwless 45-deg slide-in; main board bottom edge 100 mm full-width with M3 H3/H4 at Y=87.5 mm)\n2) Anemometer Sub-Board ANEMO_SUB (25.2 x 9.2 mm, top-right corner). Populate all SMDs prior to depaneling."),
        ("PCBA Assembly Side", f"Top-Side Only (all {pcba_qty} components in sheet PCBA_Top_BOM on Top / F.Cu): 90 SMDs (incl. SS34 D_USB/D_SOL, LDL1117S33R U_LDO, B5819W D_WS_5V) + 2 Top THT parts (JOY1 + J_USBC shield tabs)."),
        ("Quantity Summary (per 1 unit)", None),
        ("THT Connectors - TOP vs BOTTOM Side", "• 19 physical connectors on TOP side (9x right-angle JST-XH: 5x S2B, 1x S3B, 2x S4B, 1x S6B + 8x 2.54mm Pin Headers incl. J_EXP_WS & J_EXP_C6 + 2x 1x9 female sockets J1/J2).\n• IMPORTANT: J6 (1x7 2.54mm female socket for Quectel LC29H GPS) mounts on the BOTTOM side (soldered from Top, housing on Bottom). Omit for Base Station."),
        ("Plug-in External Modules (Socket / Cable)", "1) Waveshare ESP32-C6-LCD-1.47 -> plugs into J1/J2 (Top).\n2) Quectel LC29H GNSS (7-pin, Rover) -> plugs into J6 (Bottom).\n3) GY-BNO055 IMU -> connects via 4-pin cable to J_IMU (keep PS0/PS1 jumpers open).\n4) LoRa 433 MHz RF Chain (always connect antenna BEFORE powering U_LORA Ra-02; RP-SMA is intentional to prevent swapping with GPS SMA):\n   a) Internal box pigtail: IPEX1 (U.FL) -> RP-SMA Female bulkhead (center pin) mounted in C.A.T.A.P.U.L.T. box LORA 433 hole.\n   b) Box-to-hull jumper (Rover): RG316 ~200mm RP-SMA Male (90 deg preferred or straight, center hole) -> RP-SMA Female bulkhead (center pin, w/ O-ring) mounted in buoy hull Q1 antenna boss.\n   c) Antenna: 433 MHz STRAIGHT FIXED (~173mm, no hinge) RP-SMA Male (center hole) screwed onto hull bulkhead (or directly onto box on Base)."),
        ("Critical Polarity / Orientation Inspection", "• U_C6 (ESP32-C6-WROOM-1-N8): PCB antenna facing south (over ANTENNA KEEPOUT zone), Pin 1 at 180 deg.\n• U_LORA (Ra-02): U.FL connector facing south (180 deg), pads aligned clear of C_BIN.\n• JOY1 (Alps RKJXV122400R): verify potentiometer/switch pin orientation per Dual_ESP_Carrier_V2_3d_top.png.\n• J_USBC: receptacle protrudes 1.40 mm past right board edge.\n• J_SW_EXT (S2B-XH-A): right-angle external hull power switch port on right edge (onboard SW_PWR removed in V2.2).\n• D_CHG: active-low sink on IP2326 LED pin (cathode toward R_LED1); verify cathode mark on D_CHG & D_WS_5V."),
        ("Anemometer Sub-Board (ANEMO_SUB) - Optional Coaxial", f"Includes {sum(it['qty'] for it in pcba_bom if 'Anemometer' in it['subsys'])} Top-SMT components (U_WDIR AS5600-ASOM, U_WSPD DRV5033AJQDBZR, U_WCNT PCF8583T, R_WPU 10k, 2x 100nF). Bottom side completely flat."),
        ("Files Included in Package", f"• Gerbers + Excellon Drill (PTH/NPTH): {PCBA_PREFIX}_Gerber.zip\n• PCBA BOM & Pick-and-Place (CPL): {PCBA_PREFIX}_BOM.csv, {PCBA_PREFIX}_CPL.csv\n• Complete RFQ Excel: {PCBA_PREFIX}_RFQ_BOM.xlsx"),
    ]

    pcba_sum_row = len(pcba_bom) + 2
    master_sum_row = len(pcba_bom) + len(THT_CONNECTORS) + len(EXTERNAL_MODULES_AND_RF) + len(MATING_CABLES) + 2
    for idx, (k, v) in enumerate(entries, start=3):
        alt = (idx % 2 == 1)
        st_k = 10
        st_v = 4 if alt else 3
        if k == "Quantity Summary (per 1 unit)":
            rows.append([
                CellSpec(k, style=st_k),
                CellSpec(
                    f"PCBA Top: {pcba_qty} pcs ({len(pcba_bom)} lines) | "
                    f"THT Connectors: {tht_qty} pcs (24 footprints) | "
                    f"Modules/RF: {mod_qty} pcs | Cables: {cbl_qty} pcs | "
                    f"TOTAL: {pcba_qty + tht_qty + mod_qty + cbl_qty} items",
                    style=st_v,
                ),
            ])
        else:
            rows.append([CellSpec(k, style=st_k), CellSpec(v, style=st_v)])

    row_heights = {1: 30.0, 2: 24.0, 4: 44.0, 7: 44.0, 8: 68.0, 9: 84.0, 10: 36.0, 11: 36.0}
    return {
        "name": "Technical_Notes_RFQ",
        "rows": rows,
        "widths": [36, 98],
        "row_heights": row_heights,
        "freeze_rows": 2,
        "auto_filter": None,
    }


def main() -> int:
    if not os.path.exists(BOM_CSV_PATH):
        print(f"ERROR: Missing BOM CSV at {BOM_CSV_PATH}", file=sys.stderr)
        return 1
    pcba_bom = load_pcba_bom(BOM_CSV_PATH)
    sheets = [
        _build_connectors_modules_sheet(pcba_bom),
        _build_pcba_sheet(pcba_bom),
        _build_master_rfq_sheet(pcba_bom),
        _build_notes_sheet(pcba_bom),
    ]
    write_xlsx(XLSX_OUT_PATH, sheets)
    pcba_total = sum(it["qty"] for it in pcba_bom)
    tht_total = sum(it["qty"] for it in THT_CONNECTORS)
    mod_total = sum(it["qty"] for it in EXTERNAL_MODULES_AND_RF)
    cbl_total = sum(it["qty"] for it in MATING_CABLES)
    print(
        f"Exported RFQ Excel: {XLSX_OUT_PATH}\n"
        f"  Sheets: {[s['name'] for s in sheets]}\n"
        f"  Counts: {pcba_total} PCBA ({len(pcba_bom)} rows) + {tht_total} THT physical connectors "
        f"({len(THT_CONNECTORS)} rows / 24 PCB footprints) + {mod_total} external modules/RF + "
        f"{cbl_total} cable harnesses = {pcba_total + tht_total + mod_total + cbl_total} total units"
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
