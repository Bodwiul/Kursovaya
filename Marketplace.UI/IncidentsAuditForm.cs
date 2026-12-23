using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Data.Entities;
using Marketplace.Services;
using Marketplace.Services.Models;

namespace Marketplace.UI
{
    /// <summary>Ф39. Инциденты и журнал аудита (NFR-21): обработка инцидентов и просмотр записей AuditLog.</summary>
    public class IncidentsAuditForm : BaseForm
    {
        private readonly TabControl _tabs;
        private readonly TabPage _tabIncidents;
        private readonly DataGridView _incidents, _audit;
        private readonly ComboBox _classification, _action;
        private readonly TextBox _measures, _cause, _userText;
        private readonly CheckBox _notify;
        private readonly Label _incidentTitle;
        private readonly DateTimePicker _from, _to;
        private List<Incident> _incidentList = new List<Incident>();
        private List<AuditRow> _auditRows = new List<AuditRow>();

        public IncidentsAuditForm() : base("ИТ-администратор — Инциденты и журнал аудита", 1060, 700, AppSession.User.DisplayName)
        {
            _tabs = new TabControl { Left = 20, Top = 70, Width = 1020, Height = 560 };
            _tabIncidents = new TabPage("Инциденты");
            var ta = new TabPage("Журнал аудита");
            _tabs.TabPages.Add(_tabIncidents); _tabs.TabPages.Add(ta);
            Controls.Add(_tabs);

            // --- инциденты ---
            _incidents = Grid(_tabIncidents, 10, 10, 990, 150, "№", "Время", "Тип", "Источник", "Статус");
            _incidents.SelectionChanged += (s, e) => ShowIncident();

            var d = Group(_tabIncidents, "Обработка инцидента", 10, 174, 990, 330);
            _incidentTitle = Lbl(d, "Выберите инцидент", 14, 28, 960, true);
            Lbl(d, "Классификация", 14, 60, 300);
            _classification = Combo(d, 14, 86, 360, IncidentTypes.Failure, IncidentTypes.Error, IncidentTypes.Unauthorized);
            Lbl(d, "Принятые меры *", 400, 60, 300);
            _measures = Txt(d, 400, 86, 570, "Что сделано для устранения", false, true, 60);
            Lbl(d, "Причина и меры по предотвращению *", 14, 156, 400);
            _cause = Txt(d, 14, 182, 956, "Причина инцидента", false, true, 60);
            _notify = Chk(d, "Уведомить службу поддержки", 14, 252, 300);
            Btn(d, "Закрыть инцидент", 14, 284, 200, true, Async(CloseIncidentAsync), 34);
            Btn(d, "Новый инцидент", 224, 284, 180, false, Async(NewIncidentAsync), 34);

            // --- журнал аудита ---
            Lbl(ta, "Пользователь", 10, 14, 100);
            _userText = Txt(ta, 112, 10, 200, "Часть email");
            Lbl(ta, "Операция", 330, 14, 80);
            _action = Combo(ta, 412, 10, 200, "Все", "Вход", "Изменение", "Блокировка", "Разблокировка", "Удаление", "Сброс пароля", "Изменение прав роли");
            Lbl(ta, "С", 630, 14, 20);
            _from = new DateTimePicker { Left = 652, Top = 10, Width = 120, Format = DateTimePickerFormat.Short, ShowCheckBox = true, Checked = false };
            ta.Controls.Add(_from);
            Lbl(ta, "по", 782, 14, 28);
            _to = new DateTimePicker { Left = 812, Top = 10, Width = 120, Format = DateTimePickerFormat.Short, ShowCheckBox = true, Checked = false };
            ta.Controls.Add(_to);
            Btn(ta, "Применить", 10, 50, 110, true, Async(LoadAuditAsync), 30);

            _audit = Grid(ta, 10, 90, 990, 330, "Время", "Пользователь", "Действие", "Сущность", "Старое значение", "Новое значение");
            Btn(ta, "Выгрузить журнал", 10, 436, 200, false, Async(ExportAsync), 34);
            Btn(ta, "Зафиксировать инцидент", 220, 436, 230, false, Async(IncidentFromAuditAsync), 34);
            Lbl(ta, "Показываются последние 200 записей по условиям фильтра.", 470, 442, 500, false, Muted);

            Btn(this, "Закрыть", 20, 646, 120, false, (s, e) => Close());
            LoadOnShown(async () => { await LoadIncidentsAsync(); await LoadAuditAsync(); });
        }

        private int AdminId => AppSession.User.UserId;

        private async Task LoadIncidentsAsync()
        {
            _incidentList = await AppServices.It.ListIncidentsAsync(AdminId);
            _incidents.Rows.Clear();
            foreach (var i in _incidentList) AddRow(_incidents, i.IncidentId, "INC-" + i.IncidentId, Dt(i.CreatedDate), i.Type, i.Source, i.Status);
            ShowIncident();
        }

        private Incident CurrentIncident() => _incidentList.FirstOrDefault(i => i.IncidentId == SelectedTag<int>(_incidents));

        private void ShowIncident()
        {
            var i = CurrentIncident();
            if (i == null) { _incidentTitle.Text = "Выберите инцидент"; return; }
            _incidentTitle.Text = $"INC-{i.IncidentId}: {i.Description}";
            _classification.SelectedItem = i.Type;
            _measures.Text = i.Measures ?? "";
            _cause.Text = i.Cause ?? "";
            _notify.Checked = i.SupportNotified;
        }

        private async Task CloseIncidentAsync()
        {
            var i = CurrentIncident() ?? throw new BusinessException("Выберите инцидент.");
            await AppServices.It.CloseIncidentAsync(AdminId, i.IncidentId, (string)_classification.SelectedItem, _measures.Text, _cause.Text, _notify.Checked);
            Info("Причина и меры зафиксированы, инцидент закрыт.");
            await LoadIncidentsAsync();
        }

        private async Task NewIncidentAsync()
        {
            var text = Prompt("Новый инцидент", "Опишите инцидент:");
            if (string.IsNullOrWhiteSpace(text)) return;
            await AppServices.It.CreateIncidentAsync(AdminId, (string)_classification.SelectedItem, "Вручную", text);
            await LoadIncidentsAsync();
        }

        private async Task LoadAuditAsync()
        {
            string action = _action.SelectedIndex > 0 ? (string)_action.SelectedItem : null;
            DateTime? from = _from.Checked ? _from.Value : (DateTime?)null;
            DateTime? to = _to.Checked ? _to.Value : (DateTime?)null;
            _auditRows = await AppServices.It.QueryAuditAsync(AdminId, _userText.Text, action, from, to);
            _audit.Rows.Clear();
            foreach (var r in _auditRows)
                AddRow(_audit, r.Entry.LogId, Dt(r.Entry.Timestamp), r.UserLabel, r.Entry.Action, r.Entry.EntityType + " №" + r.Entry.EntityId,
                       r.Entry.OldValue ?? "", r.Entry.NewValue ?? "");
        }

        private Task ExportAsync()
        {
            SaveCsv("audit_log", new[] { "Время", "Пользователь", "Действие", "Сущность", "Старое значение", "Новое значение" },
                _auditRows.Select(r => new[] { Dt(r.Entry.Timestamp), r.UserLabel, r.Entry.Action, r.Entry.EntityType + " " + r.Entry.EntityId, r.Entry.OldValue ?? "", r.Entry.NewValue ?? "" }));
            return Task.CompletedTask;
        }

        private async Task IncidentFromAuditAsync()
        {
            var id = SelectedTag<int>(_audit);
            var row = _auditRows.FirstOrDefault(r => r.Entry.LogId == id) ?? throw new BusinessException("Выберите запись журнала.");
            var text = Prompt("Инцидент по записи журнала", "Опишите инцидент:",
                $"Нетипичное событие: {row.Entry.Action} ({row.Entry.EntityType} №{row.Entry.EntityId}), пользователь {row.UserLabel}, {Dt(row.Entry.Timestamp)}");
            if (string.IsNullOrWhiteSpace(text)) return;
            await AppServices.It.CreateIncidentAsync(AdminId, IncidentTypes.Unauthorized, "Журнал аудита", text);
            _tabs.SelectedTab = _tabIncidents;
            await LoadIncidentsAsync();
        }
    }
}
