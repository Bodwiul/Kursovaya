using System.Text;
using Marketplace.Services.Models;

namespace Marketplace.Services;

/// <summary>Выгрузка отчётов в CSV (открывается в Excel): разделитель «;», кодировка UTF-8 с BOM.</summary>
public static class CsvExporter
{
    public static void Save(string path, string[] headers, IEnumerable<string[]> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(";", headers.Select(Escape)));
        foreach (var r in rows) sb.AppendLine(string.Join(";", r.Select(Escape)));
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
    }

    public static void Save(string path, ReportTable report) => Save(path, report.Headers, report.Rows);

    private static string Escape(string value)
    {
        value ??= "";
        return value.IndexOfAny(new[] { ';', '"', '\n', '\r' }) >= 0 ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
    }
}
