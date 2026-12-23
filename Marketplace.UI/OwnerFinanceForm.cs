using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Services;
using Marketplace.Services.Models;

namespace Marketplace.UI
{
    /// <summary>
    /// Ф30. Финансовые показатели платформы (FE-10, BR-33). Расходы платформы в модели данных не хранятся, поэтому показаны
    /// доходы (комиссия и платы за возвраты), выплаты продавцам и возвраты покупателям.
    /// </summary>
    public class OwnerFinanceForm : BaseForm
    {
        private readonly PeriodControls _period;
        private readonly Panel _cIncome, _cPayouts, _cRefunds, _cMargin;
        private readonly BarChartPanel _income, _refunds;
        private readonly DataGridView _grid;
        private readonly Label _note;
        private FinanceData _data;

        public OwnerFinanceForm() : base("Владелец платформы — Финансовые показатели", 1060, 680, AppSession.User.DisplayName)
        {
            _period = PeriodBar(this, 20, 74, false, false, LoadAsync, ExportAsync);

            _cIncome = Card(this, 20, 118, 240, 76, "Доходы платформы", "0", Success);
            _cPayouts = Card(this, 280, 118, 240, 76, "Выплаты продавцам", "0", Primary);
            _cRefunds = Card(this, 540, 118, 240, 76, "Возвраты покупателям", "0", Danger);
            _cMargin = Card(this, 800, 118, 240, 76, "Маржинальность", "0", Muted);

            _income = Bars(this, 20, 210, 500, 230, Success);
            _refunds = Bars(this, 540, 210, 500, 230, Danger);

            _grid = Grid(this, 20, 456, 1020, 130, "Месяц", "Доходы", "Выплаты продавцам", "Возвраты", "Маржа");
            _note = Lbl(this, "", 20, 592, 1020, false, Muted);
            Btn(this, "Закрыть", 20, 620, 120, false, (s, e) => Close());
            LoadOnShown(LoadAsync);
        }

        private async Task LoadAsync()
        {
            _data = await AppServices.Analytics.GetFinanceAsync(AppSession.User.UserId, _period.PeriodName);
            SetCard(_cIncome, Money(_data.Income));
            SetCard(_cPayouts, Money(_data.Payouts));
            SetCard(_cRefunds, Money(_data.Refunds));
            SetCard(_cMargin, _data.MarginPercent.ToString("0.#") + " %");
            _income.SetSeries(_data.IncomeByMonth);
            _refunds.SetSeries(_data.RefundsByMonth);

            _grid.Rows.Clear();
            foreach (var r in _data.Rows)
                _grid.Rows.Add(r.Month, Money(r.Income), Money(r.Payouts), Money(r.Refunds), r.MarginPercent.ToString("0.#") + " %");
            _note.Text = $"Доходы = комиссия {_data.CommissionPercent:0.##} % от оборота + платы за возвраты сверх лимита. Расходы платформы в системе не учитываются.";
        }

        private Task ExportAsync()
        {
            if (_data == null) throw new BusinessException("Нет данных для выгрузки.");
            SaveCsv("finance", new[] { "Месяц", "Доходы", "Выплаты продавцам", "Возвраты", "Маржа, %" },
                _data.Rows.Select(r => new[] { r.Month, r.Income.ToString("N2"), r.Payouts.ToString("N2"), r.Refunds.ToString("N2"), r.MarginPercent.ToString("0.#") }));
            return Task.CompletedTask;
        }
    }
}
