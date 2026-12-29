using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Microsoft.VisualBasic.FileIO;

namespace Civix.Application.Features.Registry;

public static class RegistryFile
{
    private const int MaxColumns = 60;
    private const int MaxRows = 1000;
    private static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    public static Sheet Read(byte[] data, string extension)
    {
        try
        {
            if (data.Length > 2097152) throw new InvalidDataException();
            var rows = extension.ToLowerInvariant() switch
            {
                ".csv" => ReadCsv(data),
                ".xlsx" => ReadExcel(data),
                _ => throw new InvalidDataException()
            };
            if (rows.Count < 2 || rows[0].Any(string.IsNullOrWhiteSpace) || rows.Any(r =>
                r.Length > rows[0].Length || r.Any(cell => cell.Length > 1000))) throw new InvalidDataException();
            return new(rows[0], rows.Skip(1).ToArray(), extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase));
        }
        catch (Exception ex) when (ex is XmlException or MalformedLineException or FormatException or ArgumentException
            or OverflowException or IOException)
        {
            throw new InvalidDataException("Invalid sheet.", ex);
        }
    }

    private static List<string[]> ReadCsv(byte[] data)
    {
        var text = new UTF8Encoding(false, true).GetString(data).TrimStart('\uFEFF');
        using var parser = new TextFieldParser(new StringReader(text));
        var first = text.Split('\n', 2)[0];
        parser.SetDelimiters(first.Count(c => c == ';') > first.Count(c => c == ',') ? ";" : ",");
        var rows = new List<string[]>();
        while (parser.ReadFields() is { } row)
        {
            if (rows.Count > MaxRows || row.Length > MaxColumns) throw new InvalidDataException();
            rows.Add(row.Select(v => v is ['\'', ('=' or '+' or '-' or '@'), ..] ? v[1..] : v).ToArray());
        }
        return rows;
    }

    private static List<string[]> ReadExcel(byte[] data)
    {
        using var zip = new ZipArchive(new MemoryStream(data));
        XDocument Load(string path)
        {
            var entry = zip.GetEntry(path) ?? throw new InvalidDataException();
            if (entry.Length > 8388608) throw new InvalidDataException();
            using var stream = entry.Open();
            using var reader = XmlReader.Create(stream, new() { MaxCharactersInDocument = 8388608, DtdProcessing = DtdProcessing.Prohibit });
            return XDocument.Load(reader);
        }
        static string Text(XElement cell) => string.Concat(cell.Descendants(Main + "t").Select(t => t.Value));
        var shared = zip.GetEntry("xl/sharedStrings.xml") == null ? [] :
            Load("xl/sharedStrings.xml").Descendants(Main + "si").Select(Text).ToArray();
        var rows = new List<string[]>();
        var budget = 4000000;
        foreach (var row in Load("xl/worksheets/sheet1.xml").Descendants(Main + "row"))
        {
            if (rows.Count > MaxRows) throw new InvalidDataException();
            var values = new List<string>();
            foreach (var cell in row.Elements(Main + "c"))
            {
                if (cell.Element(Main + "f") != null) throw new InvalidDataException();
                var column = 0;
                foreach (var letter in ((string?)cell.Attribute("r") ?? "").TakeWhile(char.IsAsciiLetterUpper))
                {
                    column = column * 26 + letter - 'A' + 1;
                    if (column > MaxColumns) throw new InvalidDataException();
                }
                while (values.Count < column - 1) values.Add("");
                var raw = cell.Element(Main + "v")?.Value ?? "";
                string value = (string?)cell.Attribute("t") switch
                {
                    "s" => int.TryParse(raw, out var i) && i >= 0 && i < shared.Length ? shared[i] : throw new InvalidDataException(),
                    "inlineStr" => Text(cell),
                    "b" => raw == "1" ? "Sì" : "No",
                    "e" => throw new InvalidDataException(),
                    _ => raw
                };
                if (values.Count >= MaxColumns || (budget -= value.Length) < 0) throw new InvalidDataException();
                values.Add(value);
            }
            if (values.Any(v => v.Length > 0)) rows.Add(values.ToArray());
        }
        return rows;
    }

    public static byte[] Csv(Sheet sheet)
    {
        static string Quote(string value)
        {
            if (value.TrimStart() is [('=' or '+' or '-' or '@'), ..]) value = "'" + value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        var lines = sheet.Rows.Prepend(sheet.Headers).Select(row => string.Join(';', row.Select(Quote)));
        return Encoding.UTF8.GetBytes("\uFEFF" + string.Join("\r\n", lines) + "\r\n");
    }

    public static byte[] Excel(Sheet sheet)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, true))
        {
            void Write(string path, string xml)
            {
                using var writer = new StreamWriter(zip.CreateEntry(path).Open(), new UTF8Encoding(false));
                writer.Write(xml);
            }
            Write("[Content_Types].xml", """
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
                  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
                  <Default Extension="xml" ContentType="application/xml"/>
                  <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
                  <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
                </Types>
                """);
            Write("_rels/.rels", """
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
                </Relationships>
                """);
            Write("xl/workbook.xml", """
                <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
                  <sheets><sheet name="Volontari" sheetId="1" r:id="rId1"/></sheets>
                </workbook>
                """);
            Write("xl/_rels/workbook.xml.rels", """
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
                </Relationships>
                """);
            var rows = sheet.Rows.Prepend(sheet.Headers).Select(row => new XElement(Main + "row",
                row.Select(value => new XElement(Main + "c", new XAttribute("t", "inlineStr"),
                    new XElement(Main + "is", new XElement(Main + "t", value))))));
            using var stream = zip.CreateEntry("xl/worksheets/sheet1.xml").Open();
            new XElement(Main + "worksheet", new XElement(Main + "sheetData", rows)).Save(stream, SaveOptions.DisableFormatting);
        }
        return buffer.ToArray();
    }
}
