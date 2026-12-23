using System.Text.Json;

namespace Marketplace.UI;

/// <summary>Чтение настроек из appsettings.json и список вариантов подключения к SQL Server.</summary>
public static class AppConfig
{
    /// <summary>Строка подключения из appsettings.json.</summary>
    public static string ConnectionString
    {
        get
        {
            var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            return doc.RootElement.GetProperty("ConnectionStrings").GetProperty("Default").GetString();
        }
    }

    /// <summary>
    /// Варианты подключения в порядке проверки: строка из appsettings.json, затем типичные адреса
    /// SQL Server на компьютере разработчика. Это позволяет запуститься «из коробки», если установлен не LocalDB, а Express.
    /// </summary>
    public static IEnumerable<(string Name, string ConnectionString)> Candidates()
    {
        yield return ("appsettings.json", ConnectionString);
    }

    public static string GetConnectionString(string name)
    {
        var path = Path.Combine(
            AppContext.BaseDirectory, "appsettings.json");

        using var doc = JsonDocument.Parse(File.ReadAllText(path));

        return doc.RootElement
            .GetProperty("ConnectionStrings")
            .GetProperty(name)
            .GetString()
            ?? throw new InvalidOperationException(
                $"Не задана строка подключения {name}");
    }
}
