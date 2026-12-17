using Skyhoshi.Launchbox.AuditExport.DuplicationFinder;
using System.IO;
using System.IO.Compression;
using System.Xml;

namespace Skyhoshi.Launchbox.AuditExport
{
    public static class ExcelWorkbookExporter
    {
        private const string SpreadsheetNamespace = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private const string OfficeRelationshipNamespace = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        private const string PackageRelationshipNamespace = "http://schemas.openxmlformats.org/package/2006/relationships";
        private const string ContentTypeNamespace = "http://schemas.openxmlformats.org/package/2006/content-types";
        private static readonly string[] ColumnNames = { "A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K" };
        private static readonly string[] Headers =
        {
            "Duplicate group", "Row type", "Game title", "Platform", "Genre(s)", "Release year",
            "Developer", "Publisher", "Series", "Players", "Rating"
        };

        public static void Export(IReadOnlyList<GameGroup> groups, string filePath)
        {
            ArgumentNullException.ThrowIfNull(groups);
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

            using var file = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None);
            using var archive = new ZipArchive(file, ZipArchiveMode.Create);
            WriteContentTypes(archive);
            WritePackageRelationships(archive);
            WriteWorkbook(archive);
            WriteWorkbookRelationships(archive);
            WriteStyles(archive);
            WriteWorksheet(archive, groups);
        }

        private static void WriteContentTypes(ZipArchive archive)
        {
            WriteXmlEntry(archive, "[Content_Types].xml", writer =>
            {
                writer.WriteStartElement("Types", ContentTypeNamespace);
                writer.WriteStartElement("Default", ContentTypeNamespace);
                writer.WriteAttributeString("Extension", "rels");
                writer.WriteAttributeString("ContentType", "application/vnd.openxmlformats-package.relationships+xml");
                writer.WriteEndElement();
                writer.WriteStartElement("Default", ContentTypeNamespace);
                writer.WriteAttributeString("Extension", "xml");
                writer.WriteAttributeString("ContentType", "application/xml");
                writer.WriteEndElement();
                writer.WriteStartElement("Override", ContentTypeNamespace);
                writer.WriteAttributeString("PartName", "/xl/workbook.xml");
                writer.WriteAttributeString("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml");
                writer.WriteEndElement();
                writer.WriteStartElement("Override", ContentTypeNamespace);
                writer.WriteAttributeString("PartName", "/xl/worksheets/sheet1.xml");
                writer.WriteAttributeString("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml");
                writer.WriteEndElement();
                writer.WriteStartElement("Override", ContentTypeNamespace);
                writer.WriteAttributeString("PartName", "/xl/styles.xml");
                writer.WriteAttributeString("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml");
                writer.WriteEndElement();
                writer.WriteEndElement();
            });
        }

        private static void WritePackageRelationships(ZipArchive archive)
        {
            WriteXmlEntry(archive, "_rels/.rels", writer =>
            {
                writer.WriteStartElement("Relationships", PackageRelationshipNamespace);
                WriteRelationship(writer, "rId1", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument", "xl/workbook.xml");
                writer.WriteEndElement();
            });
        }

        private static void WriteWorkbook(ZipArchive archive)
        {
            WriteXmlEntry(archive, "xl/workbook.xml", writer =>
            {
                writer.WriteStartElement("workbook", SpreadsheetNamespace);
                writer.WriteAttributeString("xmlns", "r", null, OfficeRelationshipNamespace);
                writer.WriteStartElement("sheets", SpreadsheetNamespace);
                writer.WriteStartElement("sheet", SpreadsheetNamespace);
                writer.WriteAttributeString("name", "Duplicates");
                writer.WriteAttributeString("sheetId", "1");
                writer.WriteAttributeString("r", "id", OfficeRelationshipNamespace, "rId1");
                writer.WriteEndElement();
                writer.WriteEndElement();
                writer.WriteEndElement();
            });
        }

        private static void WriteWorkbookRelationships(ZipArchive archive)
        {
            WriteXmlEntry(archive, "xl/_rels/workbook.xml.rels", writer =>
            {
                writer.WriteStartElement("Relationships", PackageRelationshipNamespace);
                WriteRelationship(writer, "rId1", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet", "worksheets/sheet1.xml");
                WriteRelationship(writer, "rId2", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles", "styles.xml");
                writer.WriteEndElement();
            });
        }

        private static void WriteWorksheet(ZipArchive archive, IReadOnlyList<GameGroup> groups)
        {
            var gameCount = groups.Sum(group => group.Games.Count);
            var lastRow = 1 + groups.Count + gameCount;

            WriteXmlEntry(archive, "xl/worksheets/sheet1.xml", writer =>
            {
                writer.WriteStartElement("worksheet", SpreadsheetNamespace);
                writer.WriteStartElement("dimension", SpreadsheetNamespace);
                writer.WriteAttributeString("ref", $"A1:K{lastRow}");
                writer.WriteEndElement();

                writer.WriteStartElement("sheetViews", SpreadsheetNamespace);
                writer.WriteStartElement("sheetView", SpreadsheetNamespace);
                writer.WriteAttributeString("workbookViewId", "0");
                writer.WriteStartElement("pane", SpreadsheetNamespace);
                writer.WriteAttributeString("ySplit", "1");
                writer.WriteAttributeString("topLeftCell", "A2");
                writer.WriteAttributeString("activePane", "bottomLeft");
                writer.WriteAttributeString("state", "frozen");
                writer.WriteEndElement();
                writer.WriteStartElement("selection", SpreadsheetNamespace);
                writer.WriteAttributeString("pane", "bottomLeft");
                writer.WriteAttributeString("activeCell", "A2");
                writer.WriteAttributeString("sqref", "A2");
                writer.WriteEndElement();
                writer.WriteEndElement();
                writer.WriteEndElement();

                WriteColumnWidths(writer);
                writer.WriteStartElement("sheetData", SpreadsheetNamespace);
                WriteRow(writer, 1, Headers, 1);

                var rowNumber = 2;
                foreach (var group in groups)
                {
                    var groupValues = new string?[]
                    {
                        group.PrimaryName,
                        $"Duplicate group ({group.Games.Count} games)",
                        string.Empty,
                        group.Platform ?? string.Empty,
                        group.PrimaryGenre,
                        string.Empty,
                        string.Empty,
                        string.Empty,
                        string.Empty,
                        string.Empty,
                        string.Empty
                    };
                    WriteRow(writer, rowNumber++, groupValues, 2);

                    foreach (var game in group.Games.OrderBy(game => game.Title, StringComparer.OrdinalIgnoreCase))
                    {
                        var gameValues = new string?[]
                        {
                            group.PrimaryName,
                            "Game",
                            game.Title,
                            game.Platform,
                            string.Join("; ", game.Genres),
                            game.ReleaseYear.ToString(),
                            game.Developer,
                            game.Publisher,
                            game.Series,
                            //game.Players,
                            game.Rating
                        };
                        WriteRow(writer, rowNumber++, gameValues);
                    }
                }

                writer.WriteEndElement();
                writer.WriteStartElement("autoFilter", SpreadsheetNamespace);
                writer.WriteAttributeString("ref", $"A1:K{lastRow}");
                writer.WriteEndElement();
                writer.WriteEndElement();
            });
        }

        private static void WriteColumnWidths(XmlWriter writer)
        {
            var widths = new[] { 28, 27, 35, 22, 28, 16, 25, 25, 25, 16, 18 };
            writer.WriteStartElement("cols", SpreadsheetNamespace);
            for (var index = 0; index < widths.Length; index++)
            {
                writer.WriteStartElement("col", SpreadsheetNamespace);
                writer.WriteAttributeString("min", (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture));
                writer.WriteAttributeString("max", (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture));
                writer.WriteAttributeString("width", widths[index].ToString(System.Globalization.CultureInfo.InvariantCulture));
                writer.WriteAttributeString("customWidth", "1");
                writer.WriteEndElement();
            }
            writer.WriteEndElement();
        }

        private static void WriteRow(XmlWriter writer, int rowNumber, IReadOnlyList<string?> values, int styleId = 0)
        {
            writer.WriteStartElement("row", SpreadsheetNamespace);
            writer.WriteAttributeString("r", rowNumber.ToString(System.Globalization.CultureInfo.InvariantCulture));
            for (var column = 0; column < Headers.Length; column++)
            {
                var cellReference = $"{ColumnNames[column]}{rowNumber.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
                writer.WriteStartElement("c", SpreadsheetNamespace);
                writer.WriteAttributeString("r", cellReference);
                writer.WriteAttributeString("t", "inlineStr");
                if (styleId > 0)
                {
                    writer.WriteAttributeString("s", styleId.ToString(System.Globalization.CultureInfo.InvariantCulture));
                }
                writer.WriteStartElement("is", SpreadsheetNamespace);
                writer.WriteStartElement("t", SpreadsheetNamespace);
                writer.WriteAttributeString("xml", "space", "http://www.w3.org/XML/1998/namespace", "preserve");
                writer.WriteString(values[column] ?? string.Empty);
                writer.WriteEndElement();
                writer.WriteEndElement();
                writer.WriteEndElement();
            }
            writer.WriteEndElement();
        }

        private static void WriteStyles(ZipArchive archive)
        {
            WriteXmlEntry(archive, "xl/styles.xml", writer =>
            {
                writer.WriteStartElement("styleSheet", SpreadsheetNamespace);
                writer.WriteStartElement("fonts", SpreadsheetNamespace);
                writer.WriteAttributeString("count", "2");
                WriteFont(writer, bold: false);
                WriteFont(writer, bold: true);
                writer.WriteEndElement();

                writer.WriteStartElement("fills", SpreadsheetNamespace);
                writer.WriteAttributeString("count", "3");
                writer.WriteStartElement("fill", SpreadsheetNamespace);
                writer.WriteStartElement("patternFill", SpreadsheetNamespace);
                writer.WriteAttributeString("patternType", "none");
                writer.WriteEndElement();
                writer.WriteEndElement();
                writer.WriteStartElement("fill", SpreadsheetNamespace);
                writer.WriteStartElement("patternFill", SpreadsheetNamespace);
                writer.WriteAttributeString("patternType", "gray125");
                writer.WriteEndElement();
                writer.WriteEndElement();
                WriteSolidFill(writer, "FFD9EAF7");
                writer.WriteEndElement();

                writer.WriteStartElement("borders", SpreadsheetNamespace);
                writer.WriteAttributeString("count", "1");
                writer.WriteStartElement("border", SpreadsheetNamespace);
                writer.WriteElementString("left", SpreadsheetNamespace, string.Empty);
                writer.WriteElementString("right", SpreadsheetNamespace, string.Empty);
                writer.WriteElementString("top", SpreadsheetNamespace, string.Empty);
                writer.WriteElementString("bottom", SpreadsheetNamespace, string.Empty);
                writer.WriteElementString("diagonal", SpreadsheetNamespace, string.Empty);
                writer.WriteEndElement();
                writer.WriteEndElement();

                writer.WriteStartElement("cellStyleXfs", SpreadsheetNamespace);
                writer.WriteAttributeString("count", "1");
                WriteFormat(writer, fontId: 0, fillId: 0);
                writer.WriteEndElement();

                writer.WriteStartElement("cellXfs", SpreadsheetNamespace);
                writer.WriteAttributeString("count", "3");
                WriteFormat(writer, fontId: 0, fillId: 0);
                WriteFormat(writer, fontId: 1, fillId: 2);
                WriteFormat(writer, fontId: 1, fillId: 2);
                writer.WriteEndElement();

                writer.WriteStartElement("cellStyles", SpreadsheetNamespace);
                writer.WriteAttributeString("count", "1");
                writer.WriteStartElement("cellStyle", SpreadsheetNamespace);
                writer.WriteAttributeString("name", "Normal");
                writer.WriteAttributeString("xfId", "0");
                writer.WriteAttributeString("builtinId", "0");
                writer.WriteEndElement();
                writer.WriteEndElement();
                writer.WriteEndElement();
            });
        }

        private static void WriteFont(XmlWriter writer, bool bold)
        {
            writer.WriteStartElement("font", SpreadsheetNamespace);
            if (bold)
            {
                writer.WriteElementString("b", SpreadsheetNamespace, string.Empty);
            }
            writer.WriteElementString("sz", SpreadsheetNamespace, "11");
            writer.WriteStartElement("color", SpreadsheetNamespace);
            writer.WriteAttributeString("theme", "1");
            writer.WriteEndElement();
            writer.WriteElementString("name", SpreadsheetNamespace, "Calibri");
            writer.WriteElementString("family", SpreadsheetNamespace, "2");
            writer.WriteEndElement();
        }

        private static void WriteSolidFill(XmlWriter writer, string color)
        {
            writer.WriteStartElement("fill", SpreadsheetNamespace);
            writer.WriteStartElement("patternFill", SpreadsheetNamespace);
            writer.WriteAttributeString("patternType", "solid");
            writer.WriteStartElement("fgColor", SpreadsheetNamespace);
            writer.WriteAttributeString("rgb", color);
            writer.WriteEndElement();
            writer.WriteStartElement("bgColor", SpreadsheetNamespace);
            writer.WriteAttributeString("indexed", "64");
            writer.WriteEndElement();
            writer.WriteEndElement();
            writer.WriteEndElement();
        }

        private static void WriteFormat(XmlWriter writer, int fontId, int fillId)
        {
            writer.WriteStartElement("xf", SpreadsheetNamespace);
            writer.WriteAttributeString("numFmtId", "0");
            writer.WriteAttributeString("fontId", fontId.ToString(System.Globalization.CultureInfo.InvariantCulture));
            writer.WriteAttributeString("fillId", fillId.ToString(System.Globalization.CultureInfo.InvariantCulture));
            writer.WriteAttributeString("borderId", "0");
            writer.WriteAttributeString("xfId", "0");
            if (fontId > 0)
            {
                writer.WriteAttributeString("applyFont", "1");
                writer.WriteAttributeString("applyFill", "1");
            }
            writer.WriteEndElement();
        }

        private static void WriteRelationship(XmlWriter writer, string id, string type, string target)
        {
            writer.WriteStartElement("Relationship", PackageRelationshipNamespace);
            writer.WriteAttributeString("Id", id);
            writer.WriteAttributeString("Type", type);
            writer.WriteAttributeString("Target", target);
            writer.WriteEndElement();
        }

        private static void WriteXmlEntry(ZipArchive archive, string entryName, Action<XmlWriter> writeContent)
        {
            var entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
            using var stream = entry.Open();
            using var writer = XmlWriter.Create(stream, new XmlWriterSettings
            {
                Encoding = new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
                Indent = true,
                CloseOutput = false
            });
            writer.WriteStartDocument();
            writeContent(writer);
            writer.WriteEndDocument();
        }
    }
}
