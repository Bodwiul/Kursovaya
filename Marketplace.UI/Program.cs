using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Marketplace.UI
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            if (Array.Exists(Environment.GetCommandLineArgs(), a =>
    string.Equals(a, "--it-offline", StringComparison.OrdinalIgnoreCase)))
            {
                Application.Run(new OfflineIncidentLoginForm());
                return;
            }
            Application.ThreadException += (s, e) =>
            {
                AppLogger.Error(e.Exception);
                MessageBox.Show("Произошла непредвиденная ошибка. Подробности записаны в журнал приложения.",
                    "Маркетплейс", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };

            // Подключение к SQL Server: проверяются строка из appsettings.json и типичные адреса сервера.
            // При первом запуске база создаётся (если её нет) и заполняется демонстрационными данными.
            var attempts = new List<string>();
            var connected = false;
            foreach (var (name, connectionString) in AppConfig.Candidates())
            {
                try
                {
                    AppServices.InitializeAsync(connectionString).GetAwaiter().GetResult();
                    connected = true;
                    break;
                }
                catch (Exception ex)
                {
                    AppLogger.Error(ex);
                    var reason = ex.GetBaseException().Message.Replace("\r", " ").Replace("\n", " ");
                    attempts.Add("• " + name + ": " + (reason.Length > 160 ? reason.Substring(0, 160) + "…" : reason));
                }
            }

            if (!connected)
            {
                MessageBox.Show(
                    "Не удалось подключиться к базе данных SQL Server.\n\n" +
                    "Что проверить:\n" +
                    "1. Установлен и запущен SQL Server (подойдёт LocalDB из Visual Studio, Express или Developer).\n" +
                    "2. Строка подключения в файле appsettings.json рядом с программой указывает на ваш сервер.\n" +
                    "3. Учётная запись Windows имеет право создавать базы данных, либо база создана скриптом Database\\01_create_database.sql.\n\n" +
                    "Результаты попыток:\n" + string.Join("\n", attempts) + "\n\n" +
                    "Подробности записаны в logs\\app.log.",
                    "Маркетплейс", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            Application.Run(new LoginForm());
        }
    }
}
