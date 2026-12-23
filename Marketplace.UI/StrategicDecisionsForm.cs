using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Data.Entities;
using Marketplace.Services;

namespace Marketplace.UI
{
    /// <summary>Ф31. Стратегические решения владельца платформы (таблица StrategicDecisions).</summary>
    public class StrategicDecisionsForm : BaseForm
    {
        private readonly DataGridView _grid;
        private readonly ComboBox _type, _status;
        private readonly DateTimePicker _deadline;
        private readonly TextBox _responsible, _description;
        private readonly CheckBox _analytics;
        private List<StrategicDecision> _list = new List<StrategicDecision>();

        public StrategicDecisionsForm() : base("Владелец платформы — Стратегические решения", 1060, 700, AppSession.User.DisplayName)
        {
            _grid = Grid(this, 20, 74, 1020, 200, "Тип", "Описание", "Срок", "Ответственные", "Статус");
            _grid.SelectionChanged += (s, e) => Fill();

            var d = Group(this, "Решение", 20, 290, 1020, 330);
            Lbl(d, "Тип решения *", 14, 28, 300);
            _type = Combo(d, 14, 54, 320, DecisionTypes.Platform, DecisionTypes.Commission, DecisionTypes.Features);
            Lbl(d, "Срок *", 360, 28, 200);
            _deadline = new DateTimePicker { Left = 360, Top = 54, Width = 180, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddMonths(1) };
            d.Controls.Add(_deadline);
            Lbl(d, "Статус", 570, 28, 200);
            _status = Combo(d, 570, 54, 200, DecisionStatus.Planned, DecisionStatus.InProgress, DecisionStatus.Done);
            Lbl(d, "Ответственные *", 14, 94, 300);
            _responsible = Txt(d, 14, 120, 756, "Подразделения или сотрудники");
            Lbl(d, "Описание *", 14, 160, 300);
            _description = Txt(d, 14, 186, 986, "Суть решения, ожидаемый эффект", false, true, 70);
            _analytics = Chk(d, "Решение подкреплено отчётом или аналитикой", 14, 266, 420);
            Btn(d, "Создать решение", 14, 290, 200, true, Async(CreateAsync), 32);
            Btn(d, "Сохранить изменения", 224, 290, 220, false, Async(UpdateAsync), 32);

            Btn(this, "Закрыть", 20, 636, 120, false, (s, e) => Close());
            LoadOnShown(LoadAsync);
        }

        private int AdminId => AppSession.User.UserId;

        private async Task LoadAsync()
        {
            _list = await AppServices.Strategy.ListAsync(AdminId);
            _grid.Rows.Clear();
            foreach (var x in _list) AddRow(_grid, x.DecisionId, x.Type, x.Description, D(x.Deadline), x.Responsible, x.Status);
        }

        private StrategicDecision Current() => _list.FirstOrDefault(x => x.DecisionId == SelectedTag<int>(_grid));

        private void Fill()
        {
            var x = Current();
            if (x == null) return;
            _type.SelectedItem = x.Type;
            _status.SelectedItem = x.Status;
            _deadline.Value = x.Deadline < _deadline.MinDate ? DateTime.Today : x.Deadline;
            _responsible.Text = x.Responsible;
            _description.Text = x.Description;
            _analytics.Checked = x.HasAnalytics;
        }

        private async Task CreateAsync()
        {
            await AppServices.Strategy.CreateAsync(AdminId, (string)_type.SelectedItem, _description.Text, _deadline.Value, _responsible.Text, _analytics.Checked);
            Info("Решение зафиксировано.");
            await LoadAsync();
        }

        private async Task UpdateAsync()
        {
            var x = Current() ?? throw new BusinessException("Выберите решение в списке.");
            await AppServices.Strategy.UpdateAsync(AdminId, x.DecisionId, (string)_type.SelectedItem, _description.Text, _deadline.Value,
                _responsible.Text, (string)_status.SelectedItem, _analytics.Checked);
            Info("Изменения сохранены.");
            await LoadAsync();
        }
    }
}
