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
    /// <summary>Ф33. Клиентские сегменты (FE-10): критерии — частота и объём покупок за 12 месяцев, регион, категория.</summary>
    public class SegmentsForm : BaseForm
    {
        private readonly DataGridView _grid;
        private readonly TextBox _name, _region;
        private readonly ComboBox _frequency, _category;
        private readonly NumericUpDown _total;
        private readonly Label _count;
        private List<int> _categoryIds = new List<int>();
        private List<SegmentRow> _rows = new List<SegmentRow>();

        public SegmentsForm() : base("Маркетолог — Клиентские сегменты", 1000, 680, AppSession.User.DisplayName)
        {
            _grid = Grid(this, 20, 74, 960, 190, "Сегмент", "Критерии", "Клиентов");
            _grid.SelectionChanged += (s, e) => FillFromSelected();

            var b = Group(this, "Сегмент", 20, 280, 960, 290);
            Lbl(b, "Название *", 14, 28, 300);
            _name = Txt(b, 14, 54, 450, "Например, «Покупатели спорттоваров»");
            Lbl(b, "Частота покупок", 14, 100, 300);
            _frequency = Combo(b, 14, 126, 220, SegmentFrequencies.Any, SegmentFrequencies.OneTwo, SegmentFrequencies.ThreeFive, SegmentFrequencies.MoreThanFive);
            Lbl(b, "Объём покупок за год, ₽ от", 260, 100, 220);
            _total = Num(b, 260, 126, 200, 0, 10000000, 0);
            Lbl(b, "Регион (часть адреса)", 500, 100, 220);
            _region = Txt(b, 500, 126, 220, "Например, Санкт-Петербург");
            Lbl(b, "Покупал в категории", 740, 100, 200);
            _category = Combo(b, 740, 126, 200, "Любой");
            Btn(b, "Рассчитать сегмент", 14, 180, 230, true, Async(PreviewAsync), 36);
            _count = Lbl(b, "", 260, 186, 400, true, Success);
            Btn(b, "Сохранить сегмент", 14, 232, 230, false, Async(SaveAsync), 36);
            Btn(b, "Выгрузить (обезличенно)", 254, 232, 230, false, Async(ExportAsync), 36);
            Lbl(b, "В сегмент попадают покупатели с заказами за последние 12 месяцев. Персональные данные не выгружаются.", 500, 232, 440, false, Muted, 40);

            Btn(this, "Закрыть", 20, 610, 120, false, (s, e) => Close());
            LoadOnShown(async () =>
            {
                var categories = await AppServices.Seller.GetCategoriesAsync();
                _categoryIds = categories.Select(c => c.CategoryId).ToList();
                foreach (var c in categories) _category.Items.Add(c.Name);
                _category.SelectedIndex = 0;
                await LoadAsync();
            });
        }

        private int AdminId => AppSession.User.UserId;

        private SegmentCriteria Read() => new SegmentCriteria
        {
            Name = _name.Text, Frequency = (string)_frequency.SelectedItem, MinTotal = _total.Value, Region = _region.Text,
            CategoryId = _category.SelectedIndex > 0 ? _categoryIds[_category.SelectedIndex - 1] : (int?)null
        };

        private async Task LoadAsync()
        {
            _rows = await AppServices.Marketing.ListSegmentsAsync(AdminId);
            _grid.Rows.Clear();
            foreach (var r in _rows)
            {
                var s = r.Segment;
                var criteria = $"{s.Frequency}; от {Money(s.MinTotal)}" + (string.IsNullOrEmpty(s.Region) ? "" : "; " + s.Region) +
                               (s.Category != null ? "; " + s.Category.Name : "");
                AddRow(_grid, s.SegmentId, s.Name, criteria, r.Count);
            }
        }

        private void FillFromSelected()
        {
            var r = _rows.FirstOrDefault(x => x.Segment.SegmentId == SelectedTag<int>(_grid));
            if (r == null) return;
            var s = r.Segment;
            _name.Text = s.Name;
            _frequency.SelectedItem = s.Frequency;
            _total.Value = Math.Min(_total.Maximum, s.MinTotal);
            _region.Text = s.Region ?? "";
            _category.SelectedIndex = s.CategoryId.HasValue ? Math.Max(0, _categoryIds.IndexOf(s.CategoryId.Value) + 1) : 0;
            _count.Text = $"В сегменте: {r.Count} клиентов";
        }

        private async Task PreviewAsync()
        {
            var n = await AppServices.Marketing.PreviewSegmentAsync(AdminId, Read());
            _count.Text = n == 0 ? "В сегменте нет клиентов. Измените критерии." : $"В сегменте: {n} клиентов";
        }

        private async Task SaveAsync()
        {
            await AppServices.Marketing.SaveSegmentAsync(AdminId, Read());
            Info("Сегмент сохранён.");
            await LoadAsync();
        }

        private async Task ExportAsync()
        {
            var rows = await AppServices.Marketing.ExportSegmentAsync(AdminId, Read());
            if (rows.Count == 0) throw new BusinessException("В сегменте нет клиентов, выгружать нечего.");
            SaveCsv("segment", new[] { "Идентификатор покупателя", "Заказов за год", "Сумма за год, ₽" }, rows);
        }
    }
}
