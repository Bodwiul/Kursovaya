using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Services;
using Marketplace.Services.Models;

namespace Marketplace.UI
{
    /// <summary>Ф25. Отчёты о работе платформы: заказы, возвраты, активные пользователи, жалобы, заблокированные аккаунты.</summary>
    public class AdminReportsForm : BaseForm
    {
        private readonly ListBox _types;
        private readonly DateTimePicker _from, _to;
        private readonly BarChartPanel _chart;
        private readonly DataGridView _grid;
        private readonly Label _title;
        private ReportTable _report;

        public AdminReportsForm() : base("Панель администратора — Отчёты", 1060, 700, AppSession.User.DisplayName)
        {
            Lbl(this, "Тип отчёта", 20, 74, 200, true);
            _types = new ListBox { Left = 20, Top = 102, Width = 250, Height = 200 };
            foreach (var t in AnalyticsService.ReportTypes) _types.Items.Add(t);
            _types.SelectedIndex = 0;
            Controls.Add(_types);

            Lbl(this, "Период с", 290, 76, 70);
            _from = new DateTimePicker { Left = 362, Top = 72, Width = 140, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(-30) };
            Controls.Add(_from);
            Lbl(this, "по", 516, 76, 30);
            _to = new DateTimePicker { Left = 548, Top = 72, Width = 140, Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            Controls.Add(_to);
            Btn(this, "Сформировать", 710, 70, 140, true, Async(BuildAsync), 32);
            Btn(this, "Excel (CSV)", 858, 70, 140, false, Async(ExportAsync), 32);

            _chart = Bars(this, 290, 116, 750, 190);
            _title = Lbl(this, "", 20, 316, 1000, true);
            _grid = Grid(this, 20, 344, 1020, 280, "Показатель", "Значение", "Предыдущий период", "Изменение");

            Lbl(this, "Если данных за период нет, в таблице будут нулевые значения; максимальный период отчёта — один год.", 20, 634, 900, false, Muted);
            Btn(this, "Закрыть", 920, 640, 120, false, (s, e) => Close());
            LoadOnShown(BuildAsync);
        }

        private async Task BuildAsync()
        {
            _report = await AppServices.Analytics.BuildReportAsync(AppSession.User.UserId, (string)_types.SelectedItem, _from.Value, _to.Value);
            _title.Text = _report.Title;
            SetColumns(_grid, _report.Headers);
            foreach (var row in _report.Rows) _grid.Rows.Add(row);
            if (_report.Chart != null) _chart.SetSeries(_report.Chart); else _chart.SetData("", null, null);
        }

        private Task ExportAsync()
        {
            if (_report == null) throw new BusinessException("Сначала сформируйте отчёт.");
            SaveCsv("report_" + DateTime.Now.ToString("yyyyMMdd"), _report.Headers, _report.Rows);
            return Task.CompletedTask;
        }
    }
}
