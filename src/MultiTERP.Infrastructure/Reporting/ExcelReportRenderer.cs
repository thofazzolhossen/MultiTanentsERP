using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using MultiTERP.Application.Reporting;

namespace MultiTERP.Infrastructure.Reporting;

/// <summary>
/// Builds a valid .xlsx workbook directly with the free Office Open XML format,
/// so no paid spreadsheet SDK is required. Any module can render through this.
/// </summary>
public sealed class ExcelReportRenderer : IReportDocumentRenderer
{
    private const int HeaderRow = 4;
    private const int FirstDataRow = 5;

    private const string ContentTypesXml = """
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
  <Default Extension="xml" ContentType="application/xml"/>
  <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
  <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
  <Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>
</Types>
""";

    private const string RootRelsXml = """
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
</Relationships>
""";

    private const string WorkbookXml = """
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
  <bookViews><workbookView xWindow="0" yWindow="0" windowWidth="28000" windowHeight="16000"/></bookViews>
  <sheets><sheet name="Report" sheetId="1" r:id="rId1"/></sheets>
</workbook>
""";

    private const string WorkbookRelsXml = """
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
  <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>
</Relationships>
""";

    private const string StylesXml = """
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
  <numFmts count="3">
    <numFmt numFmtId="164" formatCode="#,##0.00"/>
    <numFmt numFmtId="165" formatCode="0.##"/>
    <numFmt numFmtId="166" formatCode="0"/>
  </numFmts>
  <fonts count="5">
    <font><sz val="10"/><name val="Calibri"/><family val="2"/></font>
    <font><b/><sz val="16"/><color rgb="FF103B3A"/><name val="Calibri"/><family val="2"/></font>
    <font><b/><sz val="10"/><color rgb="FFFFFFFF"/><name val="Calibri"/><family val="2"/></font>
    <font><b/><sz val="10"/><color rgb="FF16302E"/><name val="Calibri"/><family val="2"/></font>
    <font><sz val="9"/><color rgb="FF5F7A76"/><name val="Calibri"/><family val="2"/></font>
  </fonts>
  <fills count="4">
    <fill><patternFill patternType="none"/></fill>
    <fill><patternFill patternType="gray125"/></fill>
    <fill><patternFill patternType="solid"><fgColor rgb="FF0D9488"/><bgColor indexed="64"/></patternFill></fill>
    <fill><patternFill patternType="solid"><fgColor rgb="FFF0FDFA"/><bgColor indexed="64"/></patternFill></fill>
  </fills>
  <borders count="2">
    <border><left/><right/><top/><bottom/><diagonal/></border>
    <border>
      <left style="thin"><color rgb="FFDCE7E4"/></left>
      <right style="thin"><color rgb="FFDCE7E4"/></right>
      <top style="thin"><color rgb="FFDCE7E4"/></top>
      <bottom style="thin"><color rgb="FFDCE7E4"/></bottom>
      <diagonal/>
    </border>
  </borders>
  <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
  <cellXfs count="14">
    <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>
    <xf numFmtId="0" fontId="1" fillId="0" borderId="0" xfId="0" applyFont="1" applyAlignment="1"><alignment vertical="center"/></xf>
    <xf numFmtId="0" fontId="4" fillId="0" borderId="0" xfId="0" applyFont="1" applyAlignment="1"><alignment vertical="center" wrapText="1"/></xf>
    <xf numFmtId="0" fontId="2" fillId="2" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center" wrapText="1"/></xf>
    <xf numFmtId="0" fontId="0" fillId="0" borderId="1" xfId="0" applyBorder="1" applyAlignment="1"><alignment horizontal="left" vertical="top" wrapText="1"/></xf>
    <xf numFmtId="164" fontId="0" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyBorder="1" applyAlignment="1"><alignment horizontal="right" vertical="top"/></xf>
    <xf numFmtId="165" fontId="0" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyBorder="1" applyAlignment="1"><alignment horizontal="right" vertical="top"/></xf>
    <xf numFmtId="166" fontId="0" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyBorder="1" applyAlignment="1"><alignment horizontal="right" vertical="top"/></xf>
    <xf numFmtId="0" fontId="0" fillId="3" borderId="1" xfId="0" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="left" vertical="top" wrapText="1"/></xf>
    <xf numFmtId="164" fontId="0" fillId="3" borderId="1" xfId="0" applyNumberFormat="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="right" vertical="top"/></xf>
    <xf numFmtId="165" fontId="0" fillId="3" borderId="1" xfId="0" applyNumberFormat="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="right" vertical="top"/></xf>
    <xf numFmtId="166" fontId="0" fillId="3" borderId="1" xfId="0" applyNumberFormat="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="right" vertical="top"/></xf>
    <xf numFmtId="0" fontId="3" fillId="0" borderId="1" xfId="0" applyFont="1" applyBorder="1" applyAlignment="1"><alignment horizontal="left" vertical="top" wrapText="1"/></xf>
    <xf numFmtId="164" fontId="3" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyFont="1" applyBorder="1" applyAlignment="1"><alignment horizontal="right" vertical="top"/></xf>
  </cellXfs>
  <cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>
  <dxfs count="0"/>
  <tableStyles count="0" defaultTableStyle="TableStyleMedium2" defaultPivotStyle="PivotStyleLight16"/>
</styleSheet>
""";

    public string Format => "xlsx";
    public string ContentType => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    public string FileExtension => "xlsx";

    public byte[] Render(ReportDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (document.Columns.Count == 0)
        {
            throw new InvalidOperationException("A report must define at least one column.");
        }

        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteRaw(archive, "[Content_Types].xml", ContentTypesXml);
            WriteRaw(archive, "_rels/.rels", RootRelsXml);
            WriteRaw(archive, "xl/workbook.xml", WorkbookXml);
            WriteRaw(archive, "xl/_rels/workbook.xml.rels", WorkbookRelsXml);
            WriteRaw(archive, "xl/styles.xml", StylesXml);

            var sheet = archive.CreateEntry("xl/worksheets/sheet1.xml", CompressionLevel.Optimal);
            using var entryStream = sheet.Open();
            using var writer = XmlWriter.Create(entryStream, new XmlWriterSettings
            {
                Encoding = new UTF8Encoding(false),
                Indent = false,
                CloseOutput = false
            });
            WriteSheet(writer, document);
        }

        return stream.ToArray();
    }

    private static void WriteRaw(ZipArchive archive, string path, string xml)
    {
        var entry = archive.CreateEntry(path, CompressionLevel.Optimal);
        using var stream = entry.Open();
        var bytes = new UTF8Encoding(false).GetBytes(xml);
        stream.Write(bytes, 0, bytes.Length);
    }

    private static void WriteSheet(XmlWriter writer, ReportDocument document)
    {
        var columnCount = document.Columns.Count;
        var lastColumn = ColumnName(columnCount);
        var lastRow = Math.Max(HeaderRow, HeaderRow + document.Rows.Count);

        writer.WriteStartDocument(true);
        writer.WriteStartElement("worksheet", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");

        writer.WriteStartElement("dimension");
        writer.WriteAttributeString("ref", $"A1:{lastColumn}{lastRow}");
        writer.WriteEndElement();

        writer.WriteStartElement("sheetViews");
        writer.WriteStartElement("sheetView");
        writer.WriteAttributeString("tabSelected", "1");
        writer.WriteAttributeString("workbookViewId", "0");
        writer.WriteStartElement("pane");
        writer.WriteAttributeString("ySplit", HeaderRow.ToString(CultureInfo.InvariantCulture));
        writer.WriteAttributeString("topLeftCell", $"A{FirstDataRow}");
        writer.WriteAttributeString("activePane", "bottomLeft");
        writer.WriteAttributeString("state", "frozen");
        writer.WriteEndElement();
        writer.WriteEndElement();
        writer.WriteEndElement();

        writer.WriteStartElement("sheetFormatPr");
        writer.WriteAttributeString("defaultRowHeight", "15");
        writer.WriteEndElement();

        writer.WriteStartElement("cols");
        for (var index = 0; index < columnCount; index++)
        {
            var minimumWidth = document.Columns[index].Type == ReportColumnType.Text ? 12 : 13;
            var width = Math.Clamp(ReportDocumentGeometry.EstimateWidth(document, index) + 2, minimumWidth, 44);
            writer.WriteStartElement("col");
            writer.WriteAttributeString("min", (index + 1).ToString(CultureInfo.InvariantCulture));
            writer.WriteAttributeString("max", (index + 1).ToString(CultureInfo.InvariantCulture));
            writer.WriteAttributeString("width", width.ToString(CultureInfo.InvariantCulture));
            writer.WriteAttributeString("customWidth", "1");
            writer.WriteEndElement();
        }
        writer.WriteEndElement();

        writer.WriteStartElement("sheetData");

        WriteMergedTextRow(writer, 1, columnCount, document.Title, 1, 24);
        WriteMergedTextRow(writer, 2, columnCount, ReportDocumentGeometry.MetaLine(document), 2, 16);
        WriteMergedTextRow(writer, 3, columnCount, ReportDocumentGeometry.FilterLine(document), 2, 18);

        writer.WriteStartElement("row");
        writer.WriteAttributeString("r", HeaderRow.ToString(CultureInfo.InvariantCulture));
        writer.WriteAttributeString("ht", "28");
        writer.WriteAttributeString("customHeight", "1");
        for (var index = 0; index < columnCount; index++)
        {
            WriteInlineCell(writer, HeaderRow, index + 1, document.Columns[index].Header, 3);
        }
        writer.WriteEndElement();

        for (var rowIndex = 0; rowIndex < document.Rows.Count; rowIndex++)
        {
            var excelRow = FirstDataRow + rowIndex;
            var row = document.Rows[rowIndex];
            var alternate = rowIndex % 2 == 1;

            writer.WriteStartElement("row");
            writer.WriteAttributeString("r", excelRow.ToString(CultureInfo.InvariantCulture));

            for (var columnIndex = 0; columnIndex < columnCount; columnIndex++)
            {
                var column = document.Columns[columnIndex];
                var cell = columnIndex < row.Count ? row[columnIndex] : new ReportCell(string.Empty);
                var text = ReportTextSanitizer.Clean(cell.Text);
                var bold = column.Key is "netPay" or "netTotal";

                if (column.Type == ReportColumnType.Text)
                {
                    var style = alternate ? 8 : bold ? 12 : 4;
                    WriteInlineCell(writer, excelRow, columnIndex + 1, text, style);
                }
                else if (cell.NumericValue.HasValue)
                {
                    var style = column.Type switch
                    {
                        ReportColumnType.Quantity => alternate ? 10 : 6,
                        ReportColumnType.Integer => alternate ? 11 : 7,
                        _ => bold ? 13 : alternate ? 9 : 5
                    };
                    WriteNumericCell(writer, excelRow, columnIndex + 1, cell.NumericValue.Value, style);
                }
                else
                {
                    WriteInlineCell(writer, excelRow, columnIndex + 1, text, alternate ? 8 : 4);
                }
            }

            writer.WriteEndElement();
        }

        writer.WriteEndElement(); // sheetData

        writer.WriteStartElement("autoFilter");
        writer.WriteAttributeString("ref", $"A{HeaderRow}:{lastColumn}{lastRow}");
        writer.WriteEndElement();

        writer.WriteStartElement("mergeCells");
        writer.WriteAttributeString("count", "3");
        WriteMergeCell(writer, $"A1:{lastColumn}1");
        WriteMergeCell(writer, $"A2:{lastColumn}2");
        WriteMergeCell(writer, $"A3:{lastColumn}3");
        writer.WriteEndElement();

        writer.WriteStartElement("pageMargins");
        writer.WriteAttributeString("left", "0.25");
        writer.WriteAttributeString("right", "0.25");
        writer.WriteAttributeString("top", "0.5");
        writer.WriteAttributeString("bottom", "0.5");
        writer.WriteAttributeString("header", "0.3");
        writer.WriteAttributeString("footer", "0.3");
        writer.WriteEndElement();

        writer.WriteStartElement("pageSetup");
        writer.WriteAttributeString("paperSize", "9");
        writer.WriteAttributeString("orientation", "landscape");
        writer.WriteAttributeString("fitToWidth", "1");
        writer.WriteAttributeString("fitToHeight", "0");
        writer.WriteEndElement();

        writer.WriteEndElement(); // worksheet
        writer.WriteEndDocument();
    }

    private static void WriteMergedTextRow(
        XmlWriter writer,
        int rowNumber,
        int columnCount,
        string? value,
        int style,
        float height)
    {
        writer.WriteStartElement("row");
        writer.WriteAttributeString("r", rowNumber.ToString(CultureInfo.InvariantCulture));
        writer.WriteAttributeString("ht", height.ToString(CultureInfo.InvariantCulture));
        writer.WriteAttributeString("customHeight", "1");
        WriteInlineCell(writer, rowNumber, 1, value, style);
        for (var column = 2; column <= columnCount; column++)
        {
            writer.WriteStartElement("c");
            writer.WriteAttributeString("r", $"{ColumnName(column)}{rowNumber}");
            writer.WriteAttributeString("s", style.ToString(CultureInfo.InvariantCulture));
            writer.WriteEndElement();
        }
        writer.WriteEndElement();
    }

    private static void WriteInlineCell(XmlWriter writer, int row, int column, string? value, int style)
    {
        writer.WriteStartElement("c");
        writer.WriteAttributeString("r", $"{ColumnName(column)}{row}");
        writer.WriteAttributeString("s", style.ToString(CultureInfo.InvariantCulture));
        writer.WriteAttributeString("t", "inlineStr");
        writer.WriteStartElement("is");
        writer.WriteStartElement("t");
        writer.WriteAttributeString("xml", "space", null, "preserve");
        writer.WriteString(ReportTextSanitizer.Clean(value));
        writer.WriteEndElement();
        writer.WriteEndElement();
        writer.WriteEndElement();
    }

    private static void WriteNumericCell(XmlWriter writer, int row, int column, decimal value, int style)
    {
        writer.WriteStartElement("c");
        writer.WriteAttributeString("r", $"{ColumnName(column)}{row}");
        writer.WriteAttributeString("s", style.ToString(CultureInfo.InvariantCulture));
        writer.WriteStartElement("v");
        writer.WriteString(value.ToString(CultureInfo.InvariantCulture));
        writer.WriteEndElement();
        writer.WriteEndElement();
    }

    private static void WriteMergeCell(XmlWriter writer, string reference)
    {
        writer.WriteStartElement("mergeCell");
        writer.WriteAttributeString("ref", reference);
        writer.WriteEndElement();
    }

    private static string ColumnName(int columnNumber)
    {
        var name = string.Empty;
        while (columnNumber > 0)
        {
            columnNumber--;
            name = (char)('A' + columnNumber % 26) + name;
            columnNumber /= 26;
        }

        return name;
    }
}
