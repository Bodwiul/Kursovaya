using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Services.Models;

namespace Marketplace.UI
{
    /// <summary>Ф28. Рассмотрение обжалований возвратов службой поддержки (BR-29, BR-43, BR-44).</summary>
    public class AppealReviewForm : BaseForm
    {
        private readonly DataGridView _grid;
        private readonly Label _buyerText, _sellerText;
        private readonly RadioButton _satisfy, _decline;
        private readonly TextBox _comment;
        private List<AppealRow> _rows = new List<AppealRow>();

        public AppealReviewForm() : base("Рассмотрение обжалований возвратов", 1060, 700, "Сотрудник: " + AppSession.User.DisplayName)
        {
            _grid = Grid(this, 20, 74, 1020, 150, "№ заявки", "Покупатель", "Продавец", "Товар", "Подано", "Рассмотреть до");
            _grid.SelectionChanged += (s, e) => ShowDetails();

            var b = Group(this, "Позиция покупателя", 20, 238, 500, 220);
            _buyerText = Lbl(b, "Выберите обжалование", 14, 28, 470, false, null, 180);

            var s2 = Group(this, "Позиция продавца", 540, 238, 500, 220);
            _sellerText = Lbl(s2, "", 14, 28, 470, false, null, 180);

            var d = Group(this, "Решение службы поддержки", 20, 472, 1020, 160);
            _satisfy = Rad(d, "Удовлетворить обжалование (возврат будет выполнен)", 14, 30, 480, true);
            _decline = Rad(d, "Отклонить обжалование", 14, 60, 480);
            Lbl(d, "Обоснование решения *", 520, 28, 300);
            _comment = Txt(d, 520, 54, 480, "Обоснование для сторон", false, true, 60);
            Lbl(d, "Срок рассмотрения — 3 рабочих дня. Решение окончательное.", 14, 100, 490, false, Muted);
            Btn(d, "Принять решение", 820, 118, 180, true, Async(DecideAsync), 32);

            Btn(this, "Закрыть", 20, 646, 120, false, (s, e) => Close());
            LoadOnShown(LoadAsync);
        }

        private async Task LoadAsync()
        {
            _rows = await AppServices.Returns.ListAppealsAsync(AppSession.User.UserId);
            _grid.Rows.Clear();
            foreach (var r in _rows)
                AddRow(_grid, r.Return.ReturnId, "R-" + r.Return.ReturnId, r.BuyerName, r.SellerName,
                       r.Return.Product.Name, D(r.Return.AppealDate), D(r.DueDate));
            ShowDetails();
        }

        private AppealRow Current()
        {
            var id = SelectedTag<int>(_grid);
            return _rows.FirstOrDefault(r => r.Return.ReturnId == id);
        }

        private void ShowDetails()
        {
            var r = Current();
            if (r == null)
            {
                _buyerText.Text = _rows.Count == 0 ? "Обжалований, ожидающих рассмотрения, нет." : "Выберите обжалование";
                _sellerText.Text = "";
                return;
            }
            _buyerText.Text = $"Причина возврата: {r.Return.Reason}\n\nОбоснование обжалования: {r.Return.AppealText}";
            _sellerText.Text = $"Решение: возврат отклонён\n\nПричина отказа: {r.Return.SellerComment ?? "—"}";
        }

        private async Task DecideAsync()
        {
            var r = Current() ?? throw new Marketplace.Services.BusinessException("Выберите обжалование.");
            await AppServices.Returns.DecideAppealAsync(AppSession.User.UserId, r.Return.ReturnId, _satisfy.Checked, _comment.Text);
            Info("Решение принято, стороны уведомлены.");
            _comment.Clear();
            await LoadAsync();
        }
    }
}
