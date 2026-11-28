using System.Text;

namespace OnlineShop.Shared.Seedwork.Export;

/// <summary>
/// Builds CSV files that are safe to open in a spreadsheet (§10). A cell whose text begins with
/// <c>= + - @</c>, a tab or a carriage return is prefixed with an apostrophe so a spreadsheet treats
/// it as text instead of a formula; this is the OWASP CSV-injection mitigation. Values are quoted
/// when they contain a comma, a quote or a line break, and the file is written with a UTF-8 BOM so
/// Excel reads Persian headers correctly.
/// </summary>
public static class CsvWriter
{
    private static readonly char[] FormulaStarters = ['=', '+', '-', '@', '\t', '\r'];

    /// <summary>Quotes the field if it needs quoting and neutralises a leading formula character.</summary>
    public static string Escape(string? value)
    {
        var text = value ?? string.Empty;
        if (text.Length > 0 && Array.IndexOf(FormulaStarters, text[0]) >= 0)
            text = "'" + text;
        if (text.IndexOfAny([',', '"', '\n', '\r']) < 0) return text;
        return "\"" + text.Replace("\"", "\"\"") + "\"";
    }

    /// <summary>One CSV line, using a comma separator and CRLF line endings as RFC 4180 expects.</summary>
    public static string Row(params string?[] cells) =>
        string.Join(',', cells.Select(Escape));

    /// <summary>A complete CSV document: a header row followed by the data rows.</summary>
    public static string Document(IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string?>> rows)
    {
        var builder = new StringBuilder();
        builder.Append(Row(headers.ToArray())).Append("\r\n");
        foreach (var row in rows) builder.Append(Row(row.ToArray())).Append("\r\n");
        return builder.ToString();
    }

    /// <summary>The bytes to hand to the response, BOM included so a spreadsheet detects UTF-8.</summary>
    public static byte[] ToUtf8WithBom(string document)
    {
        var preamble = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(document);
        var buffer = new byte[preamble.Length + body.Length];
        preamble.CopyTo(buffer, 0);
        body.CopyTo(buffer, preamble.Length);
        return buffer;
    }
}
