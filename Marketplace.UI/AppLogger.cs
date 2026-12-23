namespace Marketplace.UI;

/// <summary>Журнал технических ошибок: подробности пишутся в файл, пользователю показывается понятное сообщение.</summary>
public static class AppLogger
{
    private static readonly object Sync = new();
    private static readonly string LogPath = Path.Combine(AppContext.BaseDirectory, "logs", "app.log");

    public static void Error(Exception ex)
    {
        try
        {
            lock (Sync)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
                File.AppendAllText(LogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}\n\n");
            }
        }
        catch (Exception)
        {
            // Ошибка записи в журнал не должна приводить к падению приложения.
        }
    }
}
