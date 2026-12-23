using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Services;
using Marketplace.Services.Models;

namespace Marketplace.UI
{
    /// <summary>Ф22. Аналитика продаж продавца (FE-10): показатели считаются по заказам и возвратам из БД.</summary>
    public class SellerAnalyticsForm : BaseForm
    {
        private readonly PeriodControls _period;
        private readonly Panel _cOrders, _cRevenue, _cAvg, _cReturns;
        private readonly BarChartPanel _revenue, _returns;
        private readonly DataGridView _grid;
        private List<int> _categoryIds = new List<int>();
        private SellerAnalytics _data;

        public SellerAnalyticsForm() : base("Кабинет продавца — Аналитика продаж", 1060, 700, "Продавец: " + AppSession.User.DisplayName)
        {
            _period = PeriodBar(this, 20, 74, true, true, LoadAsync, ExportAsync);

            _cOrders = Card(this, 20, 118, 240, 76, "Заказов", "0", Primary);
            _cRevenue = Card(this, 280, 118, 240, 76, "Выручка", "0", Success);
            _cAvg = Card(this, 540, 118, 240, 76, "Средний чек", "0", Muted);
            _cReturns = Card(this, 800, 118, 240, 76, "Возвратов", "0", Danger);

            _revenue = Bars(this, 20, 208, 510, 200);
            _returns = Bars(this, 550, 208, 490, 200, Danger);

            Lbl(this, "Популярные товары", 20, 420, 600, true);
            _grid = Grid(this, 20, 448, 1020, 180, "Товар", "Продано, шт.", "Выручка", "Возвратов");

            Btn(this, "Закрыть", 20, 646, 120, false, (s, e) => Close());
            LoadOnShown(async () =>
            {
                var categories = await AppServices.Seller.GetCategoriesAsync();
                _categoryIds = categories.Select(c => c.CategoryId).ToList();
                foreach (var c in categories) _period.Category.Items.Add(c.Name);
                await LoadAsync();
            });
        }

        private async Task LoadAsync()
        {
            int? cat = _period.Category.SelectedIndex > 0 ? _categoryIds[_period.Category.SelectedIndex - 1] : (int?)null;
            _data = await AppServices.Analytics.GetSellerAnalyticsAsync(AppSession.User.UserId, _period.PeriodName, cat);

            // При включённом сравнении подписи становятся короткими — полностью текст виден в подсказке и в самой карточке.
            bool cmp = _period.Compare.Checked;
            SetCardTitle(_cOrders, cmp ? $"Заказов · было {_data.PreviousOrders} ({PeriodHelper.Change(_data.Orders, _data.PreviousOrders)})" : "Заказов");
            SetCardTitle(_cRevenue, cmp ? $"Выручка · было {Money(_data.PreviousRevenue)}" : "Выручка");
            SetCard(_cOrders, _data.Orders.ToString());
            SetCard(_cRevenue, Money(_data.Revenue));
            SetCard(_cAvg, Money(_data.AverageCheck));
            SetCard(_cReturns, _data.Returns.ToString());
            _revenue.SetSeries(_data.RevenueSeries);
            _returns.SetSeries(_data.ReturnsSeries);

            _grid.Rows.Clear();
            foreach (var r in _data.Popular) _grid.Rows.Add(r.Name, r.Quantity, Money(r.Revenue), r.Returns);
        }

        private Task ExportAsync()
        {
            if (_data == null) throw new BusinessException("Нет данных для выгрузки.");
            SaveCsv("analytics_seller", new[] { "Товар", "Продано, шт.", "Выручка", "Возвратов" },
                _data.Popular.Select(r => new[] { r.Name, r.Quantity.ToString(), r.Revenue.ToString("N2"), r.Returns.ToString() }));
            return Task.CompletedTask;
        }
    }
}
