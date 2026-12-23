using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Services;

namespace Marketplace.UI
{
    /// <summary>Ф16. Настройка лимитов возвратов (ReturnLimitSettings, BR-25, BR-26, BR-28, NFR-21).</summary>
    public class ReturnLimitSettingsForm : BaseForm
    {
        private readonly NumericUpDown _count, _fee;
        private readonly Label _reset;
        private readonly CheckedListBox _categories;
        private readonly Label _updated;
        private List<int> _categoryIds = new List<int>();

        public ReturnLimitSettingsForm() : base("Настройка лимитов возвратов", 620, 600, AppSession.User.DisplayName)
        {
            Lbl(this, "Максимальное число возвратов в год", 24, 74, 400);
            _count = Num(this, 24, 100, 120, 1, 50, 5);

            Lbl(this, "Плата за возврат сверх лимита, ₽", 24, 146, 400);
            _fee = Num(this, 24, 172, 120, 0, 100000, 300, 2);

            Lbl(this, "Дата сброса лимита", 24, 218, 300);
            _reset = Lbl(this, "", 24, 244, 560, true, Muted);
            Lbl(this, "Ежегодно 1 января (BR-25). Изменение даты недоступно.", 24, 268, 560, false, Muted);

            Lbl(this, "Категории, на которые распространяется лимит (ничего не выбрано — все)", 24, 290, 570);
            _categories = new CheckedListBox { Left = 24, Top = 316, Width = 560, Height = 120, CheckOnClick = true };
            Controls.Add(_categories);

            _updated = Lbl(this, "", 24, 448, 560, false, Muted);
            Lbl(this, "Изменения применяются к новым заявкам. Возвраты бракованных товаров в лимите не учитываются.", 24, 472, 560, false, Muted, 44);

            Btn(this, "Сохранить", 24, 530, 170, true, Async(SaveAsync), 40);
            Btn(this, "Сбросить по умолчанию", 210, 530, 210, false, (s, e) => { _count.Value = 5; _fee.Value = 300; }, 40);
            Btn(this, "Отмена", 436, 530, 148, false, (s, e) => Close(), 40);

            LoadOnShown(LoadAsync);
        }

        private async Task LoadAsync()
        {
            var settings = await AppServices.Moderation.GetReturnSettingsAsync(AppSession.User.UserId);
            var categories = await AppServices.Moderation.GetCategoriesAsync();
            _categoryIds = categories.Select(c => c.CategoryId).ToList();
            var selected = (settings.ApplicableCategories ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet();

            _categories.Items.Clear();
            foreach (var c in categories)
                _categories.Items.Add(c.Name, selected.Contains(c.CategoryId.ToString()));

            _count.Value = Math.Min(_count.Maximum, Math.Max(_count.Minimum, settings.MaxCountPerYear));
            _fee.Value = settings.PaymentAmount;
            _reset.Text = D(settings.ResetDate);
            _updated.Text = settings.UpdatedByAdmin != null
                ? $"Последнее изменение: {Dt(settings.UpdatedDate)}, {settings.UpdatedByAdmin.FullName}"
                : "Настройки ещё не изменялись";
        }

        private async Task SaveAsync()
        {
            var ids = new List<int>();
            for (int i = 0; i < _categories.Items.Count; i++)
                if (_categories.GetItemChecked(i)) ids.Add(_categoryIds[i]);

            await AppServices.Moderation.SaveReturnSettingsAsync(AppSession.User.UserId, (int)_count.Value, _fee.Value, ids);
            Info("Настройки сохранены. Изменение записано в журнал аудита.");
            Close();
        }
    }
}
