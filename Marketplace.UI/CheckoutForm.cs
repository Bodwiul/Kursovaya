using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Services;
using Marketplace.Services.Models;

namespace Marketplace.UI
{
    /// <summary>Ф7. Оформление заказа (FE-4, BR-13, BR-15, BR-18). Создаёт заказы через OrderService.</summary>
    public class CheckoutForm : BaseForm
    {
        private readonly TextBox _address, _comment;
        private readonly RadioButton _card, _installment;
        private readonly DataGridView _grid;
        private readonly Label _items, _delivery, _discount, _total;

        public CheckoutForm() : base("Оформление заказа", 960, 640, "Покупатель: " + AppSession.User.DisplayName)
        {
            var a = Group(this, "1. Адрес доставки", 20, 70, 600, 150);
            Lbl(a, "Адрес *", 14, 28, 250);
            _address = Txt(a, 14, 54, 570, "Город, улица, дом, квартира");
            _address.Text = AppSession.User.DefaultAddress ?? "";
            Lbl(a, "Комментарий курьеру", 14, 92, 250);
            _comment = Txt(a, 14, 114, 570, "Необязательно");

            var p = Group(this, "2. Способ оплаты", 20, 230, 600, 130);
            _card = Rad(p, "Банковская карта (данные вводятся при оплате)", 20, 30, 560, true);
            _installment = Rad(p, "Оплата в рассрочку (решение принимает платёжный партнёр)", 20, 62, 560);
            Lbl(p, "Оплата возможна только онлайн.", 20, 94, 400, false, Muted);

            var s = Group(this, "3. Состав заказа", 20, 370, 600, 200);
            _grid = Grid(s, 12, 26, 574, 160, "Продавец", "Товаров", "Товары", "Доставка", "Итого");

            var t = Group(this, "Итого", 640, 70, 300, 360);
            Lbl(t, "Товары", 14, 34, 150); _items = Lbl(t, "", 164, 34, 120);
            Lbl(t, "Доставка", 14, 64, 150); _delivery = Lbl(t, "", 164, 64, 120);
            Lbl(t, "Скидка", 14, 94, 150); _discount = Lbl(t, "", 164, 94, 120);
            Lbl(t, "К оплате", 14, 140, 150, true); _total = Lbl(t, "", 164, 140, 120, true);
            Lbl(t, "Нажимая кнопку, вы подтверждаете заказ и переходите к оплате.", 14, 190, 270, false, Muted, 50);
            Btn(t, "Подтвердить и оплатить", 14, 260, 270, true, Async(PlaceOrderAsync), 42);
            Btn(t, "Назад в корзину", 14, 312, 270, false, (x, y) => Close(), 36);

            LoadOnShown(LoadPreviewAsync);
        }

        private async Task LoadPreviewAsync()
        {
            var preview = await AppServices.Orders.PreviewAsync(AppSession.Cart, AppSession.PromoCode);
            _grid.Rows.Clear();
            foreach (var so in preview.SubOrders)
                _grid.Rows.Add(so.SellerName, so.ItemsCount, Money(so.ItemsAmount), Money(so.DeliveryCost), Money(so.Total));
            _items.Text = Money(preview.ItemsAmount);
            _delivery.Text = Money(preview.DeliveryCost);
            _discount.Text = "−" + Money(preview.Discount);
            _total.Text = Money(preview.Total);
        }

        private async Task PlaceOrderAsync()
        {
            var placed = await AppServices.Orders.PlaceOrderAsync(
                AppSession.User.UserId, AppSession.Cart, _address.Text,
                _card.Checked ? "Банковская карта" : "Рассрочка", AppSession.PromoCode, _comment.Text);

            AppSession.Cart.Clear();
            AppSession.PromoCode = null;
            new PaymentForm(placed).Show();
            Close();
        }
    }
}
