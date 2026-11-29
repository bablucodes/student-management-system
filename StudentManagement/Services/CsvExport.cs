using System.Text;

namespace StudentManagement.Services;

public static class CsvExport
{
    public static byte[] ToUtf8Bytes(IEnumerable<IEnumerable<string?>> rows)
    {
        var content = string.Join("\r\n", rows.Select(row =>
            string.Join(",", row.Select(FormatCell))));
        var contentBytes = Encoding.UTF8.GetBytes(content);
        var preamble = Encoding.UTF8.GetPreamble();
        var result = new byte[preamble.Length + contentBytes.Length];

        Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
        Buffer.BlockCopy(contentBytes, 0, result, preamble.Length, contentBytes.Length);
        return result;
    }

    private static string FormatCell(string? value)
    {
        value ??= string.Empty;
        var firstNonWhitespace = 0;
        while (firstNonWhitespace < value.Length && char.IsWhiteSpace(value[firstNonWhitespace]))
        {
            firstNonWhitespace++;
        }

        if (firstNonWhitespace < value.Length &&
            value[firstNonWhitespace] is '=' or '+' or '-' or '@')
        {
            value = $"'{value}";
        }

        return $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }
}
