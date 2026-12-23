using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Data.Entities;
using Marketplace.Services;

namespace Marketplace.UI
{
    /// <summary>Ф37. Мониторинг системы (NFR-6, NFR-8, NFR-22): доступность и скорость отклика БД, операции по часам, инциденты.</summary>
    public class MonitoringForm : BaseForm
    {
        private readonly Panel _cOnline, _cPing, _cEvents, _cIncidents;
        private readonly BarChartPanel _load;
        private readonly DataGridView _grid;
        private readonly Label _info;
        private readonly System.Windows.Forms.Timer _timer;

        public MonitoringForm() : base("ИТ-администратор — Мониторинг системы", 1000, 680, AppSession.User.DisplayName)
        {
            _cOnline = Card(this, 20, 74, 225, 76, "База данных", "—", Success);
            _cPing = Card(this, 260, 74, 225, 76, "Время отклика БД", "—", Primary);
            _cEvents = Card(this, 500, 74, 225, 76, "Операций за час", "0", Primary);
            _cIncidents = Card(this, 740, 74, 240, 76, "Открытых инцидентов", "0", Danger);

            _load = Bars(this, 20, 166, 960, 200);

            Lbl(this, "Последние события", 20, 380, 300, true);
            _grid = Grid(this, 20, 408, 960, 150, "Время", "Источник", "Событие", "Уровень");
            _info = Lbl(this, "", 20, 566, 960, false, Muted, 40);

            Btn(this, "Обновить", 20, 620, 120, false, Async(LoadAsync));
            Btn(this, "Зафиксировать инцидент", 150, 620, 230, true, Async(CreateIncidentAsync));
            Btn(this, "Закрыть", 860, 620, 120, false, (s, e) => Close());

            _timer = new System.Windows.Forms.Timer { Interval = 30000 };
            _timer.Tick += async (s, e) => await SafeAsync(LoadAsync);
            FormClosed += (s, e) => _timer.Dispose();
            LoadOnShown(async () => { await LoadAsync(); _timer.Start(); });
        }

        private async Task LoadAsync()
        {
            var m = await AppServices.It.GetMonitoringAsync(AppSession.User.UserId);
            SetCard(_cOnline, m.DatabaseOnline ? "Доступна" : "Недоступна");
            SetCard(_cPing, m.DatabaseOnline ? m.PingMs.ToString("0.#") + " мс" : "—");
            SetCard(_cEvents, m.EventsLastHour.ToString());
            SetCard(_cIncidents, m.OpenIncidents.ToString());
            if (m.Load != null) _load.SetSeries(m.Load); else _load.SetData("", null, null);

            _grid.Rows.Clear();
            foreach (var e in m.Events) _grid.Rows.Add(e);
            _info.Text = m.DatabaseOnline
                ? $"Размер базы данных: {m.DatabaseSizeMb} МБ. Память приложения: {m.AppMemoryMb} МБ. Входов за последний час: {m.LoginsLastHour}. Ошибок за сутки: {m.ErrorsLastDay}. Данные обновляются каждые 30 секунд."
                : "База данных недоступна. Проверьте службу SQL Server и зафиксируйте инцидент.";
        }

        private async Task CreateIncidentAsync()
        {
            var text = Prompt("Новый инцидент", "Опишите инцидент:");
            if (string.IsNullOrWhiteSpace(text)) return;
            var id = await AppServices.It.CreateIncidentAsync(AppSession.User.UserId, IncidentTypes.Error, "Мониторинг", text);
            Info($"Инцидент INC-{id} зарегистрирован.");
            await LoadAsync();
        }
    }
}
