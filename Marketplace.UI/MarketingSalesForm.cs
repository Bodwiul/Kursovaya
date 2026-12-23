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
    /// <summary>Ф32. Анализ продаж (FE-10): продажи по категориям, динамика спроса, популярные товары.</summary>
    public class MarketingSalesForm : BaseForm
    {
        private readonly PeriodControls _period;
        private readonly Panel _cOrders, _cRevenue, _cGrowth;
        private readonly BarChartPanel _byCategory, _demand;
        private readonly DataGridView _grid;
        private List<int> _categoryIds = new List<int>();
        private SalesAnalysis _data;

        public MarketingSalesForm() : base("Маркетолог — Анализ продаж", 1060, 700, AppSession.User.DisplayName)
        {
            _period = PeriodBar(this, 20, 74, true, false, LoadAsync, ExportAsync);

            _cOrders = Card(this, 20, 118, 330, 76, "Заказов", "0", Primary);
            _cRevenue = Card(this, 365, 118, 330, 76, "Выручка", "0", Success);
            _cGrowth = Card(this, 710, 118, 330, 76, "Рост к прошлому периоду", "0", Muted);

            _byCategory = Bars(this, 20, 210, 510, 210);
            _demand = Bars(this, 550, 210, 490, 210, Success);

            Lbl(this, "Популярные товары", 20, 430, 300, true);
            _grid = Grid(this, 20, 458, 1020, 130, "Товар", "Категория", "Заказов", "Выручка");

            Btn(this, "Клиентские сегменты", 20, 606, 210, false, (s, e) => new SegmentsForm().Show());
            Btn(this, "Анализ возвратов", 240, 606, 190, false, (s, e) => new MarketingReturnsForm().Show());
            Btn(this, "Акции и промокампании", 440, 606, 230, false, (s, e) => new PromoCampaignsForm().Show());
            Btn(this, "Выйти", 940, 606, 100, false, (s, e) => Navigator.Logout());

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
            _data = await AppServices.Marketing.GetSalesAsync(AppSession.User.UserId, _period.PeriodName, cat);
            SetCard(_cOrders, _data.Orders.ToString());
            SetCard(_cRevenue, Money(_data.Revenue));
            SetCard(_cGrowth, PeriodHelper.Change(_data.Revenue, _data.PreviousRevenue));
            _byCategory.SetSeries(_data.ByCategory);
            _demand.SetSeries(_data.DemandByMonth);
            _grid.Rows.Clear();
            foreach (var r in _data.Popular) _grid.Rows.Add(r.Name, r.Category, r.Quantity, Money(r.Revenue));
        }

        private Task ExportAsync()
        {
            if (_data == null) throw new BusinessException("Нет данных для выгрузки.");
            SaveCsv("sales_analysis", new[] { "Товар", "Категория", "Заказов", "Выручка" },
                _data.Popular.Select(r => new[] { r.Name, r.Category, r.Quantity.ToString(), r.Revenue.ToString("N2") }));
            return Task.CompletedTask;
        }
    }
}
