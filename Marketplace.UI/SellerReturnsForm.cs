using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Data.Entities;
using Marketplace.Services;

namespace Marketplace.UI
{
    /// <summary>Ф14. Заявки на возврат — рассмотрение продавцом (FE-7, BR-29).</summary>
    public class SellerReturnsForm : BaseForm
    {
        private readonly DataGridView _grid;
        private readonly Label _title, _reason;
        private readonly RadioButton _accept, _reject;
        private readonly TextBox _comment;
        private List<Return> _list = new List<Return>();

        public SellerReturnsForm() : base("Заявки на возврат", 1060, 680, "Продавец: " + AppSession.User.DisplayName)
        {
            _grid = Grid(this, 20, 72, 1020, 220, "№ заявки", "Заказ", "Товар", "Покупатель", "Причина", "Тип", "Дата", "Статус");
            _grid.SelectionChanged += (s, e) => ShowDetails();

            var d = Group(this, "Детали заявки", 20, 308, 1020, 300);
            _title = Lbl(d, "Выберите заявку", 14, 28, 980, true);
            _reason = Lbl(d, "", 14, 56, 980, false, null, 50);
            Lbl(d, "Решение", 14, 118, 200, true);
            _accept = Rad(d, "Принять возврат (средства вернутся покупателю)", 14, 146, 420, true);
            _reject = Rad(d, "Отклонить возврат", 14, 174, 420);
            Lbl(d, "Причина отклонения (обязательна при отказе)", 460, 118, 450);
            _comment = Txt(d, 460, 146, 540, "Укажите причину отказа", false, true, 80);
            Lbl(d, "На рассмотрение заявки отводится 24 часа. Покупатель может обжаловать отказ в течение 7 дней.", 14, 254, 980, false, Muted);

            Btn(this, "Подтвердить решение", 20, 626, 220, true, Async(DecideAsync), 38);
            Btn(this, "Закрыть", 260, 626, 120, false, (s, e) => Close(), 38);

            LoadOnShown(LoadAsync);
        }

        private async Task LoadAsync()
        {
            _list = await AppServices.Returns.ListSellerReturnsAsync(AppSession.User.UserId);
            _grid.Rows.Clear();
            foreach (var r in _list)
                AddRow(_grid, r.ReturnId, "R-" + r.ReturnId, r.OrderId, r.Product.Name, r.Buyer.FullName,
                       r.Reason.Length > 30 ? r.Reason.Substring(0, 30) + "…" : r.Reason, r.ReasonType, D(r.ReturnDate), r.Status);
            ShowDetails();
        }

        private Return Current()
        {
            var id = SelectedTag<int>(_grid);
            return _list.FirstOrDefault(r => r.ReturnId == id);
        }

        private void ShowDetails()
        {
            var r = Current();
            if (r == null) { _title.Text = "Выберите заявку"; _reason.Text = ""; return; }
            _title.Text = $"Заявка R-{r.ReturnId}: {r.Product.Name} ({r.ReasonType})";
            _reason.Text = "Причина покупателя: " + r.Reason +
                           (r.PaymentAmount > 0 ? $"\nПокупатель превысил лимит: будет удержана плата {Money(r.PaymentAmount)}." : "");
        }

        private async Task DecideAsync()
        {
            var r = Current() ?? throw new BusinessException("Выберите заявку.");
            await AppServices.Returns.DecideAsync(AppSession.User.UserId, r.ReturnId, _accept.Checked, _comment.Text);
            Info("Решение по заявке сохранено, покупатель уведомлён.");
            _comment.Clear();
            await LoadAsync();
        }
    }
}
