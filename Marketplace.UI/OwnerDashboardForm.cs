using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Services;
using Marketplace.Services.Models;

namespace Marketplace.UI
{
    /// <summary>Ф29. Сводная аналитика платформы для владельца (FE-10): оборот, заказы, активные пользователи, комиссия, возвраты.</summary>
    public class OwnerDashboardForm : BaseForm
    {
        private readonly PeriodControls _period;
        private readonly Panel _cTurnover, _cOrders, _cUsers, _cCommission, _cReturns;
        private readonly BarChartPanel _turnover, _returns;
        private OwnerDashboard _data;

        public OwnerDashboardForm() : base("Владелец платформы — Сводная аналитика", 1060, 680, AppSession.User.DisplayName)
        {
            _period = PeriodBar(this, 20, 74, false, false, LoadAsync, ExportAsync);

            _cTurnover = Card(this, 20, 118, 196, 76, "Оборот", "0", Primary);
            _cOrders = Card(this, 228, 118, 196, 76, "Заказов", "0", Primary);
            _cUsers = Card(this, 436, 118, 196, 76, "Активных пользователей", "0", Success);
            _cCommission = Card(this, 644, 118, 196, 76, "Комиссия платформы", "0", Success);
            _cReturns = Card(this, 852, 118, 188, 76, "Доля возвратов", "0", Danger);

            _turnover = Bars(this, 20, 210, 510, 250);
            _returns = Bars(this, 550, 210, 490, 250, Danger);

            Lbl(this, "Показатели пересчитываются при смене периода. Комиссия рассчитывается по ставке из настроек платформы.", 20, 474, 1020, false, Muted);

            Btn(this, "Финансовые показатели", 20, 520, 220, false, (s, e) => new OwnerFinanceForm().Show());
            Btn(this, "Стратегические решения", 250, 520, 230, false, (s, e) => new StrategicDecisionsForm().Show());
            Btn(this, "Выйти", 940, 520, 100, false, (s, e) => Navigator.Logout());
            LoadOnShown(LoadAsync);
        }

        private async Task LoadAsync()
        {
            _data = await AppServices.Analytics.GetOwnerDashboardAsync(AppSession.User.UserId, _period.PeriodName);
            SetCard(_cTurnover, Money(_data.Turnover));
            SetCard(_cOrders, _data.Orders.ToString());
            SetCard(_cUsers, _data.ActiveUsers.ToString());
            SetCard(_cCommission, Money(_data.Commission));
            SetCard(_cReturns, _data.ReturnsSharePercent.ToString("0.#") + " %");
            _turnover.SetSeries(_data.TurnoverByMonth);
            _returns.SetSeries(_data.ReturnsShareByMonth);
        }

        private Task ExportAsync()
        {
            if (_data == null) throw new BusinessException("Нет данных для выгрузки.");
            SaveCsv("owner_dashboard", new[] { "Показатель", "Значение" }, new[]
            {
                new[] { "Оборот, ₽", _data.Turnover.ToString("N2") }, new[] { "Заказов", _data.Orders.ToString() },
                new[] { "Активных пользователей", _data.ActiveUsers.ToString() }, new[] { "Комиссия платформы, ₽", _data.Commission.ToString("N2") },
                new[] { "Доля возвратов, %", _data.ReturnsSharePercent.ToString("0.#") }
            });
            return Task.CompletedTask;
        }
    }
}
