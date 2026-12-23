using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Data.Entities;
using Marketplace.Services;

namespace Marketplace.UI
{
    /// <summary>
    /// Ф9. Личный кабинет покупателя (FE-6, FE-7, FE-8, NFR-3, BR-25, BR-30): единый экран заказов, возвратов, платежей,
    /// профиля и уведомлений. Данные загружаются сервисами OrderService, ReturnService, NotificationService.
    /// </summary>
    public class BuyerCabinetForm : BaseForm
    {
        private readonly Panel _cardOrders, _cardLimit, _cardPay;
        private readonly TabPage _tabNotifications;
        private readonly DataGridView _orders, _returns, _notes;
        private readonly Label _limitInfo;
        private readonly TextBox _first, _last, _phone, _address;
        private readonly Label _email;

        public BuyerCabinetForm() : base("Личный кабинет покупателя", 1040, 700, AppSession.User.DisplayName)
        {
            _cardOrders = Card(this, 20, 74, 320, 80, "Заказов в работе", "0", Primary);
            _cardLimit = Card(this, 360, 74, 320, 80, "Использовано возвратов", "—", Success);
            _cardPay = Card(this, 700, 74, 320, 80, "Ожидают оплаты", "0", Muted);

            var tabs = new TabControl { Left = 20, Top = 170, Width = 1000, Height = 450 };
            var to = new TabPage("Мои заказы");
            var tr = new TabPage("Мои возвраты");
            var tp = new TabPage("Профиль");
            _tabNotifications = new TabPage("Уведомления");
            tabs.TabPages.Add(to); tabs.TabPages.Add(tr); tabs.TabPages.Add(tp); tabs.TabPages.Add(_tabNotifications);
            Controls.Add(tabs);

            // --- заказы ---
            _orders = Grid(to, 10, 10, 970, 290, "№ заказа", "Дата", "Статус", "Сумма", "Доставка", "Трек-номер");
            int bx = 10;
            Btn(to, "Оплатить", bx, 312, 100, true, Async(PayAsync)); bx += 108;
            Btn(to, "Отменить заказ", bx, 312, 150, false, Async(CancelAsync)); bx += 158;
            Btn(to, "Отследить доставку", bx, 312, 180, false, (s, e) => OpenTracking()); bx += 188;
            Btn(to, "Создать возврат", bx, 312, 160, false, (s, e) => OpenReturn());
            bx = 10;
            Btn(to, "Оставить отзыв", bx, 356, 160, false, Async(ReviewAsync)); bx += 168;
            Btn(to, "Пожаловаться на продавца", bx, 356, 230, false, Async(ComplaintAsync)); bx += 238;
            Btn(to, "Обращение в поддержку", bx, 356, 220, false, (s, e) => OpenSupport());

            // --- возвраты ---
            _limitInfo = Lbl(tr, "", 10, 10, 960, true, Primary);
            _returns = Grid(tr, 10, 44, 970, 260, "№ возврата", "Товар", "Причина", "Статус", "Дата");
            Btn(tr, "Создать возврат", 10, 320, 170, true, (s, e) => OpenReturn());
            Btn(tr, "Обжаловать отказ", 190, 320, 170, false, (s, e) => OpenAppeal());
            Lbl(tr, "Обжаловать можно отклонённую заявку в течение 7 дней.", 10, 368, 700, false, Muted);

            // --- профиль ---
            _email = Lbl(tp, "", 20, 14, 600, false, Muted);
            Lbl(tp, "Имя", 20, 46, 200); _first = Txt(tp, 20, 72, 300, "");
            Lbl(tp, "Фамилия", 340, 46, 200); _last = Txt(tp, 340, 72, 300, "");
            Lbl(tp, "Телефон", 20, 116, 200); _phone = Txt(tp, 20, 142, 300, "");
            Lbl(tp, "Адрес доставки по умолчанию", 340, 116, 300); _address = Txt(tp, 340, 142, 300, "");
            Btn(tp, "Сохранить", 20, 196, 160, true, Async(SaveProfileAsync));

            // --- уведомления ---
            _notes = Grid(_tabNotifications, 10, 10, 970, 340, "Дата", "Тип", "Сообщение");
            Btn(_tabNotifications, "Отметить прочитанными", 10, 362, 220, false, Async(MarkReadAsync));

            Btn(this, "В каталог", 20, 640, 160, false, (s, e) => new CatalogForm().Show());
            Btn(this, "Выйти", 190, 640, 120, false, (s, e) => Navigator.Logout());

            LoadOnShown(LoadAsync);
            Activated += async (s, e) => await SafeAsync(LoadAsync);
        }

        private int BuyerId => AppSession.User.UserId;

        private async Task LoadAsync()
        {
            var orders = await AppServices.Orders.ListBuyerOrdersAsync(BuyerId);
            _orders.Rows.Clear();
            foreach (var o in orders)
                AddRow(_orders, o.OrderId, o.OrderId, D(o.OrderDate), o.Status, Money(o.TotalAmount),
                       o.Delivery?.Status ?? "—", o.Delivery?.TrackingNumber ?? "—");

            SetCard(_cardOrders, (await AppServices.Orders.CountActiveAsync(BuyerId)).ToString());
            SetCard(_cardPay, (await AppServices.Orders.CountAwaitingPaymentAsync(BuyerId)).ToString());

            var limit = await AppServices.Returns.GetLimitInfoAsync(BuyerId);
            SetCard(_cardLimit, $"{limit.Used} из {limit.Max}");
            _limitInfo.Text = $"Лимит возвратов на {limit.Year} год: использовано {limit.Used} из {limit.Max}, осталось {limit.Remaining}. " +
                              $"Сброс лимита — {D(limit.ResetDate)}. Плата за возврат сверх лимита — {Money(limit.Fee)}.";

            var returns = await AppServices.Returns.ListBuyerReturnsAsync(BuyerId);
            _returns.Rows.Clear();
            foreach (var r in returns)
                AddRow(_returns, r.ReturnId, "R-" + r.ReturnId, r.Product.Name, r.Reason, r.Status, D(r.ReturnDate));

            var buyer = await AppServices.Auth.GetBuyerAsync(BuyerId);
            _email.Text = "Email: " + buyer.Email;
            if (!_first.Focused && !_last.Focused && !_phone.Focused && !_address.Focused)
            {
                _first.Text = buyer.FirstName; _last.Text = buyer.LastName;
                _phone.Text = buyer.Phone; _address.Text = buyer.DefaultAddress ?? "";
            }

            var notes = await AppServices.Notifications.ListAsync(BuyerId, UserTypes.Buyer);
            _notes.Rows.Clear();
            foreach (var n in notes) _notes.Rows.Add(Dt(n.CreatedDate), n.Type, (n.IsRead ? "" : "● ") + n.Message);
            _tabNotifications.Text = "Уведомления" + (notes.Any(n => !n.IsRead) ? $" ({notes.Count(n => !n.IsRead)})" : "");
        }

        private int SelectedOrderId()
        {
            var id = SelectedTag<int>(_orders);
            if (id == 0) throw new BusinessException("Выберите заказ в списке.");
            return id;
        }

        private async Task PayAsync()
        {
            var order = await AppServices.Orders.GetBuyerOrderAsync(BuyerId, SelectedOrderId());
            if (order.Status != OrderStatus.AwaitingPayment) throw new BusinessException("Этот заказ не требует оплаты.");
            new PaymentForm(new Marketplace.Services.Models.PlacedOrders { OrderIds = new List<int> { order.OrderId }, Total = order.TotalAmount }).Show();
        }

        private async Task CancelAsync()
        {
            var id = SelectedOrderId();
            if (!Confirm($"Отменить заказ № {id}? Если он оплачен, средства будут возвращены.")) return;
            await AppServices.Orders.CancelAsync(UserTypes.Buyer, BuyerId, id);
            Info("Заказ отменён.");
            await LoadAsync();
        }

        private void OpenTracking()
        {
            var id = SelectedTag<int>(_orders);
            new TrackingForm(id == 0 ? (int?)null : id).Show();
        }

        private void OpenReturn() => new CreateReturnForm().Show();

        private void OpenAppeal()
        {
            var id = SelectedTag<int>(_returns);
            if (id == 0) { Warn("Выберите заявку на возврат в списке."); return; }
            new AppealForm(id).Show();
        }

        private void OpenSupport() => new SupportTicketForm().Show();

        private async Task ReviewAsync()
        {
            var order = await AppServices.Orders.GetBuyerOrderAsync(BuyerId, SelectedOrderId());
            if (order.Status != OrderStatus.Delivered) throw new BusinessException("Оставить отзыв можно только о полученном товаре.");
            var items = order.Items.ToList();
            var index = items.Count == 1 ? 0 : Pick("Выберите товар", items.Select(i => i.Product.Name).ToList());
            if (index < 0) return;
            new ReviewForm(items[index].ProductId, items[index].Product.Name).Show();
        }

        private async Task ComplaintAsync()
        {
            var id = SelectedOrderId();
            var text = Prompt("Жалоба на продавца", $"Опишите жалобу по заказу № {id}:");
            if (string.IsNullOrWhiteSpace(text)) return;
            var number = await AppServices.Support.CreateComplaintAsync(BuyerId, id, text);
            Info($"Жалоба C-{number} принята. Администратор рассмотрит её, вы получите уведомление о решении.");
        }

        private async Task SaveProfileAsync()
        {
            AppSession.User = await AppServices.Auth.UpdateBuyerProfileAsync(BuyerId, _first.Text, _last.Text, _phone.Text, _address.Text);
            Info("Профиль сохранён.");
        }

        private async Task MarkReadAsync()
        {
            await AppServices.Notifications.MarkAllReadAsync(BuyerId, UserTypes.Buyer);
            await LoadAsync();
        }
    }
}
