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
    /// <summary>Ф35. Акции и промокампании (FE-10): использование промокодов, выручка, скидки и отдача от скидки.</summary>
    public class PromoCampaignsForm : BaseForm
    {
        private readonly ComboBox _filter;
        private readonly DataGridView _grid;
        private readonly Panel _cOrders, _cRevenue, _cDiscount, _cEfficiency;
        private readonly BarChartPanel _chart;
        private PromoAnalysis _data;

        public PromoCampaignsForm() : base("Маркетолог — Акции и промокампании", 1000, 680, AppSession.User.DisplayName)
        {
            Lbl(this, "Показать", 20, 76, 70);
            _filter = Combo(this, 92, 72, 200, "Все акции", "Активные", "Завершённые");
            _filter.SelectedIndexChanged += async (s, e) => await SafeAsync(LoadAsync);
            Btn(this, "Выгрузить отчёт", 810, 70, 170, false, Async(ExportAsync), 32);

            _grid = Grid(this, 20, 112, 960, 170, "Промокод", "Период действия", "Статус", "Заказов", "Выручка", "Скидки", "Отдача");
            _grid.SelectionChanged += (s, e) => ShowSelected();

            Lbl(this, "Показатели выбранной акции за 180 дней", 20, 296, 600, true);
            _cOrders = Card(this, 20, 326, 225, 76, "Заказов", "0", Primary);
            _cRevenue = Card(this, 260, 326, 225, 76, "Выручка", "0", Success);
            _cDiscount = Card(this, 500, 326, 225, 76, "Скидки", "0", Danger);
            _cEfficiency = Card(this, 740, 326, 240, 76, "Отдача от скидки", "—", Success);

            _chart = Bars(this, 20, 418, 960, 180, Primary);
            Lbl(this, "Отдача = выручка по акции, делённая на сумму предоставленных скидок.", 20, 606, 800, false, Muted);
            Btn(this, "Закрыть", 860, 620, 120, false, (s, e) => Close());
            LoadOnShown(LoadAsync);
        }

        private async Task LoadAsync()
        {
            _data = await AppServices.Marketing.GetPromosAsync(AppSession.User.UserId, (string)_filter.SelectedItem);
            _grid.Rows.Clear();
            foreach (var r in _data.Rows)
                AddRow(_grid, r.PromoCodeId, r.Name, r.Period, r.Status, r.Orders, Money(r.Revenue), Money(r.Discount), r.Efficiency);
            ShowSelected();
        }

        private void ShowSelected()
        {
            if (_data == null) return;
            var id = SelectedTag<int>(_grid);
            var row = _data.Rows.FirstOrDefault(r => r.PromoCodeId == id);
            if (row == null) { _chart.SetData("", null, null); return; }
            SetCard(_cOrders, row.Orders.ToString());
            SetCard(_cRevenue, Money(row.Revenue));
            SetCard(_cDiscount, Money(row.Discount));
            SetCard(_cEfficiency, row.Efficiency);
            _chart.SetSeries(_data.DailyOrders[id]);
        }

        private Task ExportAsync()
        {
            if (_data == null) throw new BusinessException("Нет данных для выгрузки.");
            SaveCsv("promo_campaigns", new[] { "Промокод", "Период", "Статус", "Заказов", "Выручка", "Скидки" },
                _data.Rows.Select(r => new[] { r.Name, r.Period, r.Status, r.Orders.ToString(), r.Revenue.ToString("N2"), r.Discount.ToString("N2") }));
            return Task.CompletedTask;
        }
    }
}
