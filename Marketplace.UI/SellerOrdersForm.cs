using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Data.Entities;
using Marketplace.Services;

namespace Marketplace.UI
{
    /// <summary>Ф20. Заказы продавца (BR-22, BR-23): подтверждение, передача в доставку, отмена.</summary>
    public class SellerOrdersForm : BaseForm
    {
        private static readonly string[] Statuses = { OrderStatus.Paid, OrderStatus.Confirmed, OrderStatus.Shipped, null };

        private readonly ComboBox _filter;
        private readonly DataGridView _grid, _items;
        private readonly Label _title, _address, _payment;
        private readonly TextBox _tracking;
        private List<Order> _orders = new List<Order>();

        public SellerOrdersForm() : base("Кабинет продавца — Заказы", 1060, 690, "Продавец: " + AppSession.User.DisplayName)
        {
            Lbl(this, "Показать", 20, 76, 70);
            _filter = Combo(this, 92, 72, 200, "Новые (оплаченные)", "Подтверждённые", "Отправленные", "Все");
            _filter.SelectedIndexChanged += async (s, e) => await SafeAsync(LoadAsync);

            _grid = Grid(this, 20, 112, 1020, 180, "№ заказа", "Дата", "Покупатель", "Позиций", "Сумма", "Статус", "Подтвердить до");
            _grid.MultiSelect = true;
            _grid.SelectionChanged += (s, e) => ShowDetails();

            var d = Group(this, "Детали заказа", 20, 304, 1020, 320);
            _title = Lbl(d, "Выберите заказ", 14, 28, 540, true);
            _items = Grid(d, 14, 56, 540, 120, "Товар", "Кол-во", "Цена");
            _address = Lbl(d, "", 14, 190, 540);
            _payment = Lbl(d, "", 14, 216, 540, false, Muted);

            Lbl(d, "Передача в доставку", 580, 28, 300, true);
            Lbl(d, "Трек-номер", 580, 58, 200);
            _tracking = Txt(d, 580, 84, 420, "Укажите трек-номер после передачи груза");
            Lbl(d, "Подтвердить заказ нужно в течение 24 часов, передать в доставку — в течение 48 часов.", 580, 124, 420, false, Muted, 50);
            Btn(d, "Передать в доставку", 580, 184, 200, true, Async(ShipAsync));
            Btn(d, "Отменить заказ", 790, 184, 210, false, Async(CancelAsync));

            Btn(d, "Подтвердить заказ", 14, 266, 200, true, Async(ConfirmSelectedAsync));
            Btn(d, "Подтвердить выбранные", 224, 266, 220, false, Async(ConfirmManyAsync));

            Btn(this, "Закрыть", 20, 640, 120, false, (s, e) => Close());
            LoadOnShown(LoadAsync);
        }

        private int SellerId => AppSession.User.UserId;

        private async Task LoadAsync()
        {
            _orders = await AppServices.Orders.ListSellerOrdersAsync(SellerId, Statuses[Math.Max(0, _filter.SelectedIndex)]);
            _grid.Rows.Clear();
            foreach (var o in _orders)
            {
                var due = o.Status == OrderStatus.Paid && o.Payment != null ? Dt(o.Payment.PaymentDate.AddHours(24)) : "—";
                AddRow(_grid, o.OrderId, o.OrderId, D(o.OrderDate), o.Buyer.FullName, o.Items.Count, Money(o.TotalAmount), o.Status, due);
            }
            ShowDetails();
        }

        private Order Current()
        {
            var id = SelectedTag<int>(_grid);
            return _orders.FirstOrDefault(o => o.OrderId == id);
        }

        private void ShowDetails()
        {
            var o = Current();
            _items.Rows.Clear();
            if (o == null) { _title.Text = "Выберите заказ"; _address.Text = ""; _payment.Text = ""; return; }
            _title.Text = $"Заказ № {o.OrderId}";
            foreach (var i in o.Items) _items.Rows.Add(i.Product.Name, i.Quantity, Money(i.Price));
            _address.Text = "Адрес доставки: " + o.DeliveryAddress;
            _payment.Text = "Оплата: " + (o.Payment?.Status ?? "—") + ", средства удерживаются до получения товара покупателем";
            _tracking.Text = o.Delivery?.TrackingNumber ?? "";
        }

        private async Task ConfirmSelectedAsync()
        {
            var o = Current() ?? throw new BusinessException("Выберите заказ.");
            await AppServices.Orders.ConfirmAsync(SellerId, o.OrderId);
            await LoadAsync();
        }

        private async Task ConfirmManyAsync()
        {
            var ids = _grid.SelectedRows.Cast<DataGridViewRow>().Select(r => (int)r.Tag).ToList();
            if (ids.Count == 0) throw new BusinessException("Выберите заказы в таблице.");
            int done = 0;
            foreach (var id in ids)
            {
                var order = _orders.First(o => o.OrderId == id);
                if (order.Status != OrderStatus.Paid) continue;
                await AppServices.Orders.ConfirmAsync(SellerId, id);
                done++;
            }
            Info($"Подтверждено заказов: {done}.");
            await LoadAsync();
        }

        private async Task ShipAsync()
        {
            var o = Current() ?? throw new BusinessException("Выберите заказ.");
            await AppServices.Orders.ShipAsync(SellerId, o.OrderId, _tracking.Text);
            Info("Заказ передан в доставку, покупатель уведомлён.");
            await LoadAsync();
        }

        private async Task CancelAsync()
        {
            var o = Current() ?? throw new BusinessException("Выберите заказ.");
            if (!Confirm($"Отменить заказ № {o.OrderId}? Покупателю будет возвращена оплата.")) return;
            await AppServices.Orders.CancelAsync(UserTypes.Seller, SellerId, o.OrderId);
            await LoadAsync();
        }
    }
}
