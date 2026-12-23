using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Data.Entities;
using Marketplace.Services;
using Marketplace.Services.Models;

namespace Marketplace.UI
{
    /// <summary>Ф10. Создание заявки на возврат (FE-7, BR-25…BR-28, BR-31). Логику лимита выполняет ReturnService.</summary>
    public class CreateReturnForm : BaseForm
    {
        private readonly ComboBox _order, _product, _reason;
        private readonly RadioButton _good, _defect;
        private readonly TextBox _comment;
        private readonly Label _limit, _period, _fee, _balance;
        private List<ReturnableItem> _items = new List<ReturnableItem>();
        private List<int> _orderIds = new List<int>();
        private List<ReturnableItem> _orderItems = new List<ReturnableItem>();
        private ReturnLimitInfo _limitInfo;

        public CreateReturnForm() : base("Создание возврата", 640, 790)
        {
            Lbl(this, "Заказ", 24, 74, 200);
            _order = Combo(this, 24, 100, 590);
            Lbl(this, "Товар", 24, 142, 200);
            _product = Combo(this, 24, 168, 590);

            Lbl(this, "Тип возврата", 24, 212, 200);
            _good = Rad(this, "Товар надлежащего качества", 24, 238, 280, true);
            _defect = Rad(this, "Товар с браком", 320, 238, 280);

            Lbl(this, "Причина", 24, 282, 200);
            _reason = Combo(this, 24, 308, 590, "Не подошёл размер", "Не соответствует описанию", "Передумал", "Обнаружен брак", "Повреждён при доставке");

            Lbl(this, "Комментарий *", 24, 352, 200);
            _comment = Txt(this, 24, 378, 590, "Опишите причину возврата подробнее", false, true, 100);

            _limit = Lbl(this, "", 24, 494, 590, true, Success);
            _period = Lbl(this, "", 24, 520, 590, false, Muted);
            _fee = Lbl(this, "", 24, 546, 590, false, Muted, 52);
            _balance = Lbl(this, "", 24, 606, 590, true, Primary);
            Btn(this, "Пополнить учебный баланс на 500 ₽", 24, 638, 590, false, Async(TopUpAsync), 36);

            Btn(this, "Создать возврат", 24, 704, 280, true, Async(CreateAsync), 40);
            Btn(this, "Отмена", 324, 704, 290, false, (s, e) => Close(), 40);

            _order.SelectedIndexChanged += (s, e) => FillProducts();
            _product.SelectedIndexChanged += (s, e) => UpdateInfo();
            _good.CheckedChanged += (s, e) => UpdateInfo();
            _defect.CheckedChanged += (s, e) => UpdateInfo();

            LoadOnShown(LoadAsync);
        }

        private async Task LoadAsync()
        {
            _items = await AppServices.Returns.ListReturnableAsync(AppSession.User.UserId);
            _limitInfo = await AppServices.Returns.GetLimitInfoAsync(AppSession.User.UserId);
            UpdateInfo();

            _orderIds = _items.Select(i => i.OrderId).Distinct().ToList();
            _order.Items.Clear();
            foreach (var id in _orderIds)
            {
                var first = _items.First(i => i.OrderId == id);
                _order.Items.Add($"№ {id} от {D(first.OrderDate)} (доставлен)");
            }
            if (_orderIds.Count == 0)
            {
                _limit.Text = "Нет доставленных товаров, по которым можно оформить возврат.";
                _limit.ForeColor = Muted;
                return;
            }
            _order.SelectedIndex = 0;
        }

        private void FillProducts()
        {
            _product.Items.Clear();
            if (_order.SelectedIndex < 0) return;
            var orderId = _orderIds[_order.SelectedIndex];
            _orderItems = _items.Where(i => i.OrderId == orderId).ToList();
            foreach (var i in _orderItems) _product.Items.Add($"{i.ProductName} — {Money(i.Price)} × {i.Quantity}");
            if (_orderItems.Count > 0) _product.SelectedIndex = 0;
        }

        private void UpdateInfo()
        {
            if (_limitInfo == null) return;
            var item = _product.SelectedIndex >= 0 && _product.SelectedIndex < _orderItems.Count ? _orderItems[_product.SelectedIndex] : null;

            _balance.Text = $"Учебный баланс: {Money(_limitInfo.ReturnBalance)} (не реальные деньги)";
            _fee.ForeColor = Muted;
            if (_defect.Checked || (item != null && !item.LimitApplies))
            {
                _limit.Text = _defect.Checked ? "Возврат бракованного товара не учитывается в лимите." : "Категория не учитывается в лимите.";
                _limit.ForeColor = Success;
                _fee.Text = "";
            }
            else
            {
                _limit.Text = $"Использовано {_limitInfo.Used} из {_limitInfo.Max} возвратов в этом году. Осталось {_limitInfo.Remaining}.";
                _limit.ForeColor = _limitInfo.LimitReached ? Danger : Success;
                var fee = _limitInfo.LimitReached ? _limitInfo.Fee : 0m;
                if (item != null)
                {
                    var shortfall = Math.Max(0m, fee - item.RefundBaseAmount);
                    var refund = Math.Max(0m, item.RefundBaseAmount - fee);
                    _fee.Text = $"К возврату после одобрения: {Money(refund)}. Плата: {Money(fee)}. Доплата из баланса: {Money(shortfall)}.";
                    if (shortfall > _limitInfo.ReturnBalance)
                    {
                        _fee.Text += $" Не хватает {Money(shortfall - _limitInfo.ReturnBalance)}.";
                        _fee.ForeColor = Danger;
                    }
                }
                else _fee.Text = "";
            }
            _period.Text = item == null ? "" :
                _good.Checked
                    ? (item.DaysLeft > 0 ? $"Срок подачи заявки на возврат надлежащего качества: осталось дней — {item.DaysLeft}." : "Срок возврата товара надлежащего качества (14 дней) истёк.")
                    : "Для товара с браком срок подачи не ограничен 14 днями.";
        }

        private async Task TopUpAsync()
        {
            await AppServices.Returns.TopUpDemoBalanceAsync(AppSession.User.UserId);
            _limitInfo = await AppServices.Returns.GetLimitInfoAsync(AppSession.User.UserId);
            UpdateInfo();
        }

        private async Task CreateAsync()
        {
            if (_order.SelectedIndex < 0 || _product.SelectedIndex < 0) throw new BusinessException("Выберите заказ и товар.");
            var item = _orderItems[_product.SelectedIndex];
            var reason = _reason.SelectedItem + (string.IsNullOrWhiteSpace(_comment.Text) ? "" : ": " + _comment.Text.Trim());
            if (string.IsNullOrWhiteSpace(_comment.Text)) throw new BusinessException("Опишите причину возврата в комментарии.");

            var ret = await AppServices.Returns.CreateAsync(
                AppSession.User.UserId, item.OrderId, item.ProductId,
                _defect.Checked ? ReasonTypes.Defect : ReasonTypes.GoodQuality, reason);

            Info(ret.PaymentAmount > 0
                ? $"Заявка № {ret.ReturnId} создана. Плата: {Money(ret.PaymentAmount)}. Из учебного баланса зарезервировано: {Money(ret.ReservedFee)}."
                : $"Заявка № {ret.ReturnId} создана и передана продавцу на рассмотрение.");
            Close();
        }
    }
}
