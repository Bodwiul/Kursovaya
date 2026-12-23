using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Services;
using Marketplace.Services.Models;

namespace Marketplace.UI
{
    /// <summary>Ф6. Корзина (FE-4, BR-12, BR-14, BR-15). Итоги рассчитывает OrderService.</summary>
    public class CartForm : BaseForm
    {
        private readonly DataGridView _grid;
        private readonly NumericUpDown _qty;
        private readonly TextBox _promo;
        private readonly Label _items, _delivery, _discount, _total, _promoInfo;

        public CartForm() : base("Корзина", 960, 580, "Покупатель: " + AppSession.User.DisplayName)
        {
            _grid = Grid(this, 20, 76, 620, 380, "Товар", "Продавец", "Цена", "Кол-во", "Сумма");
            _grid.SelectionChanged += (s, e) =>
            {
                var item = CurrentItem();
                if (item != null) _qty.Value = Math.Min(_qty.Maximum, Math.Max(1, item.Quantity));
            };

            Lbl(this, "Количество:", 20, 474, 85);
            _qty = Num(this, 108, 470, 70, 1, 999, 1);
            Btn(this, "Изменить", 188, 470, 100, false, Async(ChangeQuantityAsync));
            Btn(this, "Удалить", 298, 470, 100, false, Async(RemoveAsync));
            Btn(this, "Очистить", 408, 470, 110, false, Async(ClearAsync));
            Btn(this, "Продолжить покупки", 20, 520, 200, false, (s, e) => Close());

            var sum = Group(this, "Итого по заказу", 660, 76, 280, 380);
            Lbl(sum, "Товары", 14, 34, 90); _items = Lbl(sum, "", 104, 34, 160);
            _items.TextAlign = ContentAlignment.MiddleRight;
            Lbl(sum, "Доставка", 14, 64, 90); _delivery = Lbl(sum, "", 104, 64, 160);
            _delivery.TextAlign = ContentAlignment.MiddleRight;
            Lbl(sum, "Скидка", 14, 94, 90); _discount = Lbl(sum, "", 104, 94, 160);
            _discount.TextAlign = ContentAlignment.MiddleRight;
            Lbl(sum, "К оплате", 14, 140, 90, true); _total = Lbl(sum, "", 104, 140, 160, true);
            _total.TextAlign = ContentAlignment.MiddleRight;
            Lbl(sum, "Промокод (необязательно)", 14, 190, 240);
            _promo = Txt(sum, 14, 216, 160, "Введите код");
            Btn(sum, "OK", 182, 214, 80, false, Async(ApplyPromoAsync), 30);
            _promoInfo = Lbl(sum, "", 14, 252, 250, false, Success, 22);
            Lbl(sum, "Минимальная сумма заказа — 500 ₽. Заказ делится на подзаказы по продавцам.", 14, 280, 250, false, Muted, 44);
            Btn(sum, "Оформить заказ", 14, 330, 250, true, (s, e) => Checkout(), 40);

            Activated += async (s, e) => await SafeAsync(RefreshAsync);
            LoadOnShown(RefreshAsync);
        }

        private CartItem CurrentItem()
        {
            var id = SelectedTag<int>(_grid);
            return AppSession.Cart.Items.FirstOrDefault(i => i.ProductId == id);
        }

        private async Task RefreshAsync()
        {
            _grid.Rows.Clear();
            foreach (var i in AppSession.Cart.Items)
                AddRow(_grid, i.ProductId, i.Name, i.SellerName, Money(i.Price), i.Quantity, Money(i.Sum));

            if (AppSession.Cart.IsEmpty)
            {
                _items.Text = _delivery.Text = _discount.Text = _total.Text = Money(0);
                _promoInfo.Text = "";
                return;
            }
            CheckoutPreview preview;
            try
            {
                preview = await AppServices.Orders.PreviewAsync(AppSession.Cart, AppSession.PromoCode);
            }
            catch (BusinessException) when (AppSession.PromoCode != null)
            {
                AppSession.PromoCode = null;
                Warn("Промокод больше недействителен и снят.");
                preview = await AppServices.Orders.PreviewAsync(AppSession.Cart, null);
            }
            _items.Text = Money(preview.ItemsAmount);
            _delivery.Text = Money(preview.DeliveryCost);
            _discount.Text = "−" + Money(preview.Discount);
            _total.Text = Money(preview.Total);
            _promoInfo.Text = preview.PromoMessage ?? "";
        }

        private async Task ChangeQuantityAsync()
        {
            var item = CurrentItem();
            if (item == null) throw new BusinessException("Выберите позицию в корзине.");
            AppSession.Cart.SetQuantity(item.ProductId, (int)_qty.Value);
            await RefreshAsync();
        }

        private async Task RemoveAsync()
        {
            var item = CurrentItem();
            if (item == null) throw new BusinessException("Выберите позицию в корзине.");
            AppSession.Cart.Remove(item.ProductId);
            await RefreshAsync();
        }

        private async Task ClearAsync()
        {
            AppSession.Cart.Clear();
            AppSession.PromoCode = null;
            await RefreshAsync();
        }

        private async Task ApplyPromoAsync()
        {
            if (AppSession.Cart.IsEmpty) throw new BusinessException("Корзина пуста.");
            var code = _promo.Text.Trim();
            // Код проверяется до сохранения: недействительный код вызовет BusinessException.
            await AppServices.Orders.PreviewAsync(AppSession.Cart, code);
            AppSession.PromoCode = string.IsNullOrEmpty(code) ? null : code;
            await RefreshAsync();
        }

        private void Checkout()
        {
            if (AppSession.Cart.IsEmpty) { Warn("Корзина пуста. Добавьте товары перед оформлением заказа."); return; }
            if (AppSession.Cart.Subtotal < OrderService.MinOrderAmount)
            {
                Warn($"Минимальная сумма заказа — {OrderService.MinOrderAmount:N0} ₽ без учёта доставки.");
                return;
            }
            new CheckoutForm().Show();
        }
    }
}
