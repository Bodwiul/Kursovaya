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
    /// <summary>Ф17. Отслеживание доставки (FE-6, Delivery). Статусы берутся из БД; события истории выводятся из дат заказа, платежа и доставки.</summary>
    public class TrackingForm : BaseForm
    {
        private readonly int? _initialOrderId;
        private readonly ComboBox _orders;
        private readonly Label _chain, _partner, _tracking, _address, _expected;
        private readonly DataGridView _history;
        private readonly Button _confirm;
        private List<Order> _list = new List<Order>();

        public TrackingForm(int? orderId = null) : base("Отслеживание доставки", 900, 650, "Покупатель: " + AppSession.User.DisplayName)
        {
            _initialOrderId = orderId;
            Lbl(this, "Заказ", 24, 76, 60);
            _orders = Combo(this, 90, 72, 440);
            _orders.SelectedIndexChanged += (s, e) => ShowSelected();
            Btn(this, "Обновить", 544, 70, 110, true, Async(LoadAsync), 32);

            var g = Group(this, "Текущий статус", 24, 120, 850, 150);
            _chain = Lbl(g, "", 14, 30, 820, true, Primary);
            _partner = Lbl(g, "", 14, 64, 400);
            Lbl(g, "Трек-номер:", 14, 94, 90);
            _tracking = Lbl(g, "—", 108, 94, 300);
            _expected = Lbl(g, "", 440, 64, 390);
            _address = Lbl(g, "", 14, 120, 820, false, Muted);

            Lbl(this, "История заказа", 24, 286, 300, true);
            _history = Grid(this, 24, 314, 850, 170, "Дата и время", "Событие");

            Lbl(this, "Если логистический партнёр недоступен, показывается последний известный статус; данные могут быть неактуальны.", 24, 492, 850, false, Muted, 24);

            _confirm = Btn(this, "Подтвердить получение", 24, 540, 230, true, Async(ConfirmAsync), 38);
            Btn(this, "Закрыть", 774, 540, 100, false, (s, e) => Close(), 38);

            LoadOnShown(LoadAsync);
        }

        private async Task LoadAsync()
        {
            var all = await AppServices.Orders.ListBuyerOrdersAsync(AppSession.User.UserId);
            _list = all.Where(o => o.Status != OrderStatus.AwaitingPayment).ToList();
            var selectedId = _orders.SelectedIndex >= 0 && _orders.SelectedIndex < _list.Count ? _list[_orders.SelectedIndex].OrderId : _initialOrderId;

            _orders.Items.Clear();
            foreach (var o in _list) _orders.Items.Add($"№ {o.OrderId} от {D(o.OrderDate)} — {o.Status}");
            if (_list.Count == 0) { _chain.Text = "Оплаченных заказов пока нет."; _confirm.Enabled = false; return; }

            var index = _list.FindIndex(o => o.OrderId == selectedId);
            _orders.SelectedIndex = index >= 0 ? index : 0;
        }

        private void ShowSelected()
        {
            if (_orders.SelectedIndex < 0 || _orders.SelectedIndex >= _list.Count) return;
            var o = _list[_orders.SelectedIndex];
            var d = o.Delivery;

            _chain.Text = o.Status == OrderStatus.Cancelled ? "Заказ отменён"
                : o.Status == OrderStatus.Delivered ? "Принят  →  Передан в доставку  →  В пути  →  [ Доставлен ]"
                : d != null ? "Принят  →  Передан в доставку  →  [ " + d.Status + " ]  →  Доставлен"
                : "[ Ожидает отправки продавцом ]";
            _partner.Text = d != null ? "Номер доставки: " + d.DeliveryId : "Доставка ещё не создана";
            _tracking.Text = d?.TrackingNumber ?? "—";
            _expected.Text = d?.DeliveryDate != null ? "Доставлен: " + Dt(d.DeliveryDate) : "Ожидаемая дата уточняется у партнёра";
            _address.Text = "Адрес: " + o.DeliveryAddress;

            _history.Rows.Clear();
            _history.Rows.Add(Dt(o.OrderDate), "Заказ оформлен");
            if (o.Payment != null && o.Payment.Status == PaymentStatus.Success) _history.Rows.Add(Dt(o.Payment.PaymentDate), "Заказ оплачен");
            if (d != null) _history.Rows.Add("—", "Передан в доставку, статус: " + d.Status);
            if (d?.DeliveryDate != null) _history.Rows.Add(Dt(d.DeliveryDate), "Доставлен получателю");

            _confirm.Enabled = o.Status == OrderStatus.Shipped;
        }

        private async Task ConfirmAsync()
        {
            if (_orders.SelectedIndex < 0) throw new BusinessException("Выберите заказ.");
            var id = _list[_orders.SelectedIndex].OrderId;
            await AppServices.Orders.ConfirmReceiptAsync(AppSession.User.UserId, id);
            Info("Получение подтверждено. Теперь вы можете оставить отзыв или оформить возврат.");
            await LoadAsync();
        }
    }
}
