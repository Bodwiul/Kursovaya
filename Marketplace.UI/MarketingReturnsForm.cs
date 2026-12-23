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
    /// <summary>Ф34. Анализ возвратов (FE-10): причины, динамика по месяцам, доля по категориям.</summary>
    public class MarketingReturnsForm : BaseForm
    {
        private readonly PeriodControls _period;
        private readonly TextBox _seller;
        private readonly ComboBox _reason;
        private readonly Panel _cTotal, _cShare, _cDefect;
        private readonly BarChartPanel _byReason, _byMonth;
        private readonly DataGridView _grid;
        private List<int> _categoryIds = new List<int>();
        private ReturnsAnalysis _data;

        public MarketingReturnsForm() : base("Маркетолог — Анализ возвратов", 1060, 680, AppSession.User.DisplayName)
        {
            _period = PeriodBar(this, 20, 74, true, false, LoadAsync, ExportAsync);
            Lbl(this, "Продавец", 20, 124, 70);
            _seller = Txt(this, 92, 120, 220, "Все продавцы");
            Lbl(this, "Причина", 340, 124, 70);
            _reason = Combo(this, 412, 120, 280, "Все причины");

            _cTotal = Card(this, 20, 164, 330, 70, "Возвратов за период", "0", Danger);
            _cShare = Card(this, 365, 164, 330, 70, "Доля возвратов от заказов", "0", Danger);
            _cDefect = Card(this, 710, 164, 330, 70, "Из них брак", "0", Muted);

            _byReason = Bars(this, 20, 248, 510, 210, Danger);
            _byMonth = Bars(this, 550, 248, 490, 210, Danger);

            _grid = Grid(this, 20, 472, 1020, 130, "Категория", "Заказов", "Возвратов", "Доля");
            Btn(this, "Закрыть", 20, 620, 120, false, (s, e) => Close());

            LoadOnShown(async () =>
            {
                var categories = await AppServices.Seller.GetCategoriesAsync();
                _categoryIds = categories.Select(c => c.CategoryId).ToList();
                foreach (var c in categories) _period.Category.Items.Add(c.Name);
                foreach (var r in await AppServices.Marketing.GetReasonsAsync(AppSession.User.UserId)) _reason.Items.Add(r);
                await LoadAsync();
            });
        }

        private async Task LoadAsync()
        {
            int? cat = _period.Category.SelectedIndex > 0 ? _categoryIds[_period.Category.SelectedIndex - 1] : (int?)null;
            string reason = _reason.SelectedIndex > 0 ? (string)_reason.SelectedItem : null;
            _data = await AppServices.Marketing.GetReturnsAsync(AppSession.User.UserId, _period.PeriodName, cat, _seller.Text, reason);
            SetCard(_cTotal, _data.TotalReturns.ToString());
            SetCard(_cShare, _data.SharePercent.ToString("0.#") + " %");
            SetCard(_cDefect, _data.DefectSharePercent.ToString("0.#") + " %");
            _byReason.SetSeries(_data.ByReason);
            _byMonth.SetSeries(_data.ByMonth);
            _grid.Rows.Clear();
            foreach (var r in _data.ByCategory) _grid.Rows.Add(r.Category, r.Orders, r.Returns, r.SharePercent.ToString("0.#") + " %");
        }

        private Task ExportAsync()
        {
            if (_data == null) throw new BusinessException("Нет данных для выгрузки.");
            SaveCsv("returns_analysis", new[] { "Категория", "Заказов", "Возвратов", "Доля, %" },
                _data.ByCategory.Select(r => new[] { r.Category, r.Orders.ToString(), r.Returns.ToString(), r.SharePercent.ToString("0.#") }));
            return Task.CompletedTask;
        }
    }
}
