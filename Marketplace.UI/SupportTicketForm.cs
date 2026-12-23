using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Data.Entities;
using Marketplace.Services;

namespace Marketplace.UI
{
    /// <summary>Ф18. Обращение в службу поддержки (покупатель и продавец, SupportTicket, BR-42).</summary>
    public class SupportTicketForm : BaseForm
    {
        private readonly ComboBox _type, _order;
        private readonly TextBox _text;
        private readonly DataGridView _grid;
        private List<int> _orderIds = new List<int>();

        public SupportTicketForm() : base("Обращение в поддержку", 980, 640, AppSession.User.DisplayName)
        {
            var n = Group(this, "Новое обращение", 20, 70, 470, 540);
            Lbl(n, "Тип проблемы *", 14, 30, 300);
            _type = Combo(n, 14, 56, 440, TicketTypes.Order, TicketTypes.Payment, TicketTypes.Delivery, TicketTypes.Return, TicketTypes.Other);
            Lbl(n, "Связанный заказ (необязательно)", 14, 100, 300);
            _order = Combo(n, 14, 126, 440, "Не выбран");
            Lbl(n, "Описание проблемы *", 14, 170, 300);
            _text = Txt(n, 14, 196, 440, "Опишите ситуацию как можно подробнее", false, true, 220);
            Btn(n, "Отправить обращение", 14, 440, 440, true, Async(SendAsync), 40);

            Lbl(this, "Мои обращения", 510, 76, 300, true);
            _grid = Grid(this, 510, 104, 450, 300, "№", "Тип", "Статус", "Дата");
            Lbl(this, "Служба поддержки уведомит вас о решении. Ответ даётся в течение 24 часов.", 510, 416, 450, false, Muted, 40);
            Btn(this, "Закрыть", 860, 580, 100, false, (s, e) => Close());

            LoadOnShown(LoadAsync);
        }

        private async Task LoadAsync()
        {
            var user = AppSession.User;
            if (user.IsBuyer)
            {
                var orders = await AppServices.Orders.ListBuyerOrdersAsync(user.UserId);
                _orderIds = orders.Select(o => o.OrderId).ToList();
                foreach (var o in orders) _order.Items.Add($"№ {o.OrderId} от {D(o.OrderDate)}");
            }
            else
            {
                _order.Enabled = false;
            }
            await RefreshListAsync();
        }

        private async Task RefreshListAsync()
        {
            var user = AppSession.User;
            var tickets = await AppServices.Support.ListMyTicketsAsync(user.UserId, user.UserType);
            _grid.Rows.Clear();
            foreach (var t in tickets) AddRow(_grid, t.TicketId, "T-" + t.TicketId, t.Type, t.Status, D(t.CreatedDate));
        }

        private async Task SendAsync()
        {
            var user = AppSession.User;
            var text = _text.Text.Trim();
            if (_order.SelectedIndex > 0 && text.Length > 0)
                text = $"[Заказ № {_orderIds[_order.SelectedIndex - 1]}] " + text;

            var id = await AppServices.Support.CreateTicketAsync(user.UserId, user.UserType, (string)_type.SelectedItem, text);
            Info($"Обращение T-{id} зарегистрировано. Вы получите уведомление о решении.");
            _text.Clear();
            await RefreshListAsync();
        }
    }
}
