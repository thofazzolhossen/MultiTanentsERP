using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using MultiTERP.Application.Reporting;

namespace MultiTERP.Infrastructure.Reporting;

/// <summary>
/// Builds a valid .docx WordprocessingML document with the free Office Open XML
/// format, so any module report can be downloaded as an editable Word file.
/// </summary>
public sealed class WordReportRenderer : IReportDocumentRenderer
{
    private const string W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private const int LandscapeWidth = 16838;
    private const int LandscapeHeight = 11906;
    private const int Margin = 720;
    private const int ContentWidth = LandscapeWidth - (Margin * 2);

    private const string ContentTypesXml = """
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
  <Default Extension="xml" ContentType="application/xml"/>
  <Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/>
  <Override PartName="/word/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml"/>
</Types>
""";

    private const string RootRelsXml = """
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/>
</Relationships>
""";

    private const string DocumentRelsXml = """
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>
</Relationships>
""";

    private const string StylesXml = """
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<w:styles xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
  <w:docDefaults>
    <w:rPrDefault>
      <w:rPr>
        <w:rFonts w:ascii="Calibri" w:hAnsi="Calibri" w:cs="Calibri"/>
        <w:sz w:val="18"/>
        <w:color w:val="16302E"/>
      </w:rPr>
    </w:rPrDefault>
    <w:pPrDefault>
      <w:pPr><w:spacing w:after="0" w:line="240" w:lineRule="auto"/></w:pPr>
    </w:pPrDefault>
  </w:docDefaults>
  <w:style w:type="paragraph" w:default="1" w:styleId="Normal">
    <w:name w:val="Normal"/>
  </w:style>
</w:styles>
""";

    public string Format => "docx";
    public string ContentType => "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
    public string FileExtension => "docx";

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
            WriteRaw(archive, "word/_rels/document.xml.rels", DocumentRelsXml);
            WriteRaw(archive, "word/styles.xml", StylesXml);

            var entry = archive.CreateEntry("word/document.xml", CompressionLevel.Optimal);
            using var entryStream = entry.Open();
            using var writer = XmlWriter.Create(entryStream, new XmlWriterSettings
            {
                Encoding = new UTF8Encoding(false),
                Indent = false,
                CloseOutput = false
            });
            WriteDocument(writer, document);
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

    private static void WriteDocument(XmlWriter writer, ReportDocument document)
    {
        var columnCount = document.Columns.Count;
        var fontSize = columnCount switch
        {
            >= 20 => 13,
            >= 14 => 15,
            _ => 17
        };

        writer.WriteStartDocument(true);
        writer.WriteStartElement("w", "document", W);
        writer.WriteStartElement("w", "body", W);

        WriteParagraph(writer, document.Title, 32, "103B3A", bold: true, after: 100, before: 0);
        if (!string.IsNullOrWhiteSpace(document.Subtitle))
        {
            WriteParagraph(writer, document.Subtitle, 18, "5F7A76", after: 70);
        }

        WriteParagraph(writer, ReportDocumentGeometry.MetaLine(document), 15, "5F7A76", after: 40);
        if (document.Filters.Count > 0)
        {
            WriteParagraph(writer, ReportDocumentGeometry.FilterLine(document), 15, "16302E", after: 140);
        }

        if (document.Rows.Count == 0)
        {
            WriteParagraph(writer, "No records found for the selected filters.", 18, "5F7A76", after: 0);
        }
        else
        {
            WriteTable(writer, document, fontSize);
        }

        writer.WriteStartElement("w", "sectPr", W);
        writer.WriteStartElement("w", "pgSz", W);
        writer.WriteAttributeString("w", "w", W, LandscapeWidth.ToString(CultureInfo.InvariantCulture));
        writer.WriteAttributeString("w", "h", W, LandscapeHeight.ToString(CultureInfo.InvariantCulture));
        writer.WriteAttributeString("w", "orient", W, "landscape");
        writer.WriteEndElement();

        writer.WriteStartElement("w", "pgMar", W);
        writer.WriteAttributeString("w", "top", W, Margin.ToString(CultureInfo.InvariantCulture));
        writer.WriteAttributeString("w", "right", W, Margin.ToString(CultureInfo.InvariantCulture));
        writer.WriteAttributeString("w", "bottom", W, Margin.ToString(CultureInfo.InvariantCulture));
        writer.WriteAttributeString("w", "left", W, Margin.ToString(CultureInfo.InvariantCulture));
        writer.WriteAttributeString("w", "header", W, "360");
        writer.WriteAttributeString("w", "footer", W, "360");
        writer.WriteAttributeString("w", "gutter", W, "0");
        writer.WriteEndElement();
        writer.WriteEndElement();

        writer.WriteEndElement(); // body
        writer.WriteEndElement(); // document
        writer.WriteEndDocument();
    }

    private static void WriteTable(XmlWriter writer, ReportDocument document, int fontSize)
    {
        var columnWidths = CalculateColumnWidths(document);

        writer.WriteStartElement("w", "tbl", W);
        writer.WriteStartElement("w", "tblPr", W);

        writer.WriteStartElement("w", "tblW", W);
        writer.WriteAttributeString("w", "w", W, ContentWidth.ToString(CultureInfo.InvariantCulture));
        writer.WriteAttributeString("w", "type", W, "dxa");
        writer.WriteEndElement();

        writer.WriteStartElement("w", "tblLayout", W);
        writer.WriteAttributeString("w", "type", W, "fixed");
        writer.WriteEndElement();

        writer.WriteStartElement("w", "tblBorders", W);
        WriteBorder(writer, "top");
        WriteBorder(writer, "left");
        WriteBorder(writer, "bottom");
        WriteBorder(writer, "right");
        WriteBorder(writer, "insideH");
        WriteBorder(writer, "insideV");
        writer.WriteEndElement();

        writer.WriteStartElement("w", "tblCellMar", W);
        WriteCellMargin(writer, "top", 30);
        WriteCellMargin(writer, "left", 50);
        WriteCellMargin(writer, "bottom", 30);
        WriteCellMargin(writer, "right", 50);
        writer.WriteEndElement();

        writer.WriteEndElement(); // tblPr

        writer.WriteStartElement("w", "tblGrid", W);
        foreach (var width in columnWidths)
        {
            writer.WriteStartElement("w", "gridCol", W);
            writer.WriteAttributeString("w", "w", W, width.ToString(CultureInfo.InvariantCulture));
            writer.WriteEndElement();
        }
        writer.WriteEndElement(); // tblGrid

        // Header row repeats at the top of each page.
        writer.WriteStartElement("w", "tr", W);
        writer.WriteStartElement("w", "trPr", W);
        writer.WriteStartElement("w", "tblHeader", W);
        writer.WriteEndElement();
        writer.WriteStartElement("w", "cantSplit", W);
        writer.WriteEndElement();
        writer.WriteEndElement();

        for (var index = 0; index < document.Columns.Count; index++)
        {
            var column = document.Columns[index];
            WriteCell(
                writer,
                columnWidths[index],
                column.Header,
                fontSize,
                header: true,
                alignRight: ReportDocumentGeometry.IsNumeric(column),
                shaded: true);
        }
        writer.WriteEndElement(); // header row

        for (var rowIndex = 0; rowIndex < document.Rows.Count; rowIndex++)
        {
            var row = document.Rows[rowIndex];
            var alternate = rowIndex % 2 == 1;

            writer.WriteStartElement("w", "tr", W);
            for (var columnIndex = 0; columnIndex < document.Columns.Count; columnIndex++)
            {
                var column = document.Columns[columnIndex];
                var cell = columnIndex < row.Count ? row[columnIndex] : new ReportCell(string.Empty);
                var bold = column.Key is "netPay" or "netTotal";
                WriteCell(
                    writer,
                    columnWidths[columnIndex],
                    cell.Text,
                    fontSize,
                    header: false,
                    alignRight: ReportDocumentGeometry.IsNumeric(column),
                    shaded: alternate,
                    bold: bold);
            }
            writer.WriteEndElement();
        }

        writer.WriteEndElement(); // tbl
    }

    private static int[] CalculateColumnWidths(ReportDocument document)
    {
        var weights = ReportDocumentGeometry.ColumnWeights(document);
        var sum = weights.Sum();
        var widths = new int[weights.Length];
        var assigned = 0;

        for (var index = 0; index < weights.Length; index++)
        {
            var width = (int)Math.Floor(ContentWidth * (weights[index] / sum));
            widths[index] = Math.Max(width, 360);
            assigned += widths[index];
        }

        if (assigned != ContentWidth && widths.Length > 0)
        {
            widths[^1] = Math.Max(360, widths[^1] + (ContentWidth - assigned));
        }

        return widths;
    }

    private static void WriteCell(
        XmlWriter writer,
        int width,
        string? value,
        int fontSizeHalfPoints,
        bool header,
        bool alignRight,
        bool shaded,
        bool bold = false)
    {
        writer.WriteStartElement("w", "tc", W);
        writer.WriteStartElement("w", "tcPr", W);

        writer.WriteStartElement("w", "tcW", W);
        writer.WriteAttributeString("w", "w", W, width.ToString(CultureInfo.InvariantCulture));
        writer.WriteAttributeString("w", "type", W, "dxa");
        writer.WriteEndElement();

        if (header)
        {
            WriteShading(writer, "0D9488");
        }
        else if (shaded)
        {
            WriteShading(writer, "F0FDFA");
        }

        writer.WriteStartElement("w", "vAlign", W);
        writer.WriteAttributeString("w", "val", W, "top");
        writer.WriteEndElement();

        writer.WriteEndElement(); // tcPr

        writer.WriteStartElement("w", "p", W);
        writer.WriteStartElement("w", "pPr", W);
        writer.WriteStartElement("w", "spacing", W);
        writer.WriteAttributeString("w", "before", W, "0");
        writer.WriteAttributeString("w", "after", W, "0");
        writer.WriteAttributeString("w", "line", W, "240");
        writer.WriteAttributeString("w", "lineRule", W, "auto");
        writer.WriteEndElement();
        if (alignRight)
        {
            writer.WriteStartElement("w", "jc", W);
            writer.WriteAttributeString("w", "val", W, "right");
            writer.WriteEndElement();
        }
        writer.WriteEndElement(); // pPr

        writer.WriteStartElement("w", "r", W);
        writer.WriteStartElement("w", "rPr", W);
        writer.WriteStartElement("w", "rFonts", W);
        writer.WriteAttributeString("w", "ascii", W, "Calibri");
        writer.WriteAttributeString("w", "hAnsi", W, "Calibri");
        writer.WriteAttributeString("w", "cs", W, "Calibri");
        writer.WriteEndElement();
        if (header || bold)
        {
            writer.WriteStartElement("w", "b", W);
            writer.WriteEndElement();
        }
        writer.WriteStartElement("w", "color", W);
        writer.WriteAttributeString("w", "val", W, header ? "FFFFFF" : "16302E");
        writer.WriteEndElement();
        writer.WriteStartElement("w", "sz", W);
        writer.WriteAttributeString("w", "val", W, fontSizeHalfPoints.ToString(CultureInfo.InvariantCulture));
        writer.WriteEndElement();
        writer.WriteEndElement(); // rPr

        writer.WriteStartElement("w", "t", W);
        writer.WriteAttributeString("xml", "space", "http://www.w3.org/XML/1998/namespace", "preserve");
        writer.WriteString(ReportTextSanitizer.Clean(value));
        writer.WriteEndElement();
        writer.WriteEndElement(); // r

        writer.WriteEndElement(); // p
        writer.WriteEndElement(); // tc
    }

    private static void WriteParagraph(
        XmlWriter writer,
        string? text,
        int fontSizeHalfPoints,
        string color,
        bool bold = false,
        int after = 0,
        int before = 0)
    {
        writer.WriteStartElement("w", "p", W);
        writer.WriteStartElement("w", "pPr", W);
        writer.WriteStartElement("w", "spacing", W);
        writer.WriteAttributeString("w", "before", W, before.ToString(CultureInfo.InvariantCulture));
        writer.WriteAttributeString("w", "after", W, after.ToString(CultureInfo.InvariantCulture));
        writer.WriteAttributeString("w", "line", W, "240");
        writer.WriteAttributeString("w", "lineRule", W, "auto");
        writer.WriteEndElement();
        writer.WriteEndElement();

        writer.WriteStartElement("w", "r", W);
        writer.WriteStartElement("w", "rPr", W);
        writer.WriteStartElement("w", "rFonts", W);
        writer.WriteAttributeString("w", "ascii", W, "Calibri");
        writer.WriteAttributeString("w", "hAnsi", W, "Calibri");
        writer.WriteAttributeString("w", "cs", W, "Calibri");
        writer.WriteEndElement();
        if (bold)
        {
            writer.WriteStartElement("w", "b", W);
            writer.WriteEndElement();
        }
        writer.WriteStartElement("w", "color", W);
        writer.WriteAttributeString("w", "val", W, color);
        writer.WriteEndElement();
        writer.WriteStartElement("w", "sz", W);
        writer.WriteAttributeString("w", "val", W, fontSizeHalfPoints.ToString(CultureInfo.InvariantCulture));
        writer.WriteEndElement();
        writer.WriteEndElement();

        writer.WriteStartElement("w", "t", W);
        writer.WriteAttributeString("xml", "space", "http://www.w3.org/XML/1998/namespace", "preserve");
        writer.WriteString(ReportTextSanitizer.Clean(text));
        writer.WriteEndElement();
        writer.WriteEndElement(); // r
        writer.WriteEndElement(); // p
    }

    private static void WriteBorder(XmlWriter writer, string side)
    {
        writer.WriteStartElement("w", side, W);
        writer.WriteAttributeString("w", "val", W, "single");
        writer.WriteAttributeString("w", "sz", W, "4");
        writer.WriteAttributeString("w", "space", W, "0");
        writer.WriteAttributeString("w", "color", W, "DCE7E4");
        writer.WriteEndElement();
    }

    private static void WriteCellMargin(XmlWriter writer, string side, int value)
    {
        writer.WriteStartElement("w", side, W);
        writer.WriteAttributeString("w", "w", W, value.ToString(CultureInfo.InvariantCulture));
        writer.WriteAttributeString("w", "type", W, "dxa");
        writer.WriteEndElement();
    }

    private static void WriteShading(XmlWriter writer, string fill)
    {
        writer.WriteStartElement("w", "shd", W);
        writer.WriteAttributeString("w", "val", W, "clear");
        writer.WriteAttributeString("w", "color", W, "auto");
        writer.WriteAttributeString("w", "fill", W, fill);
        writer.WriteEndElement();
    }
}
