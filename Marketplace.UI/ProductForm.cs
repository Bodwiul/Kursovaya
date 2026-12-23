using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Services;
using Marketplace.Services.Models;

namespace Marketplace.UI
{
    /// <summary>Ф4. Карточка товара (FE-3, FE-4, FE-11): данные, характеристики, отзывы, добавление в корзину.</summary>
    public class ProductForm : BaseForm
    {
        private readonly int _productId;
        private readonly Label _name, _rating, _price, _seller, _stock, _desc, _photoCaption;
        private readonly NumericUpDown _qty;
        private readonly DataGridView _chars, _reviews;
        private ProductDetails _details;

        public ProductForm() : this(0)
        {
        }
        public ProductForm(int productId) : base("Карточка товара", 920, 690, "Покупатель: " + AppSession.User.DisplayName)
        {
            _productId = productId;

            var photo = Placeholder(this, 20, 76, 380, 280, "Фотография товара");
            _photoCaption = (Label)photo.Controls[0];
            for (int i = 0; i < 4; i++) Placeholder(this, 20 + i * 96, 366, 86, 66, "Фото " + (i + 1));

            _name = Lbl(this, "", 430, 76, 470, true, null, 30);
            _name.Font = new Font("Segoe UI Semibold", 15F);
            _rating = Lbl(this, "", 430, 112, 300, false, Muted);
            _price = Lbl(this, "", 430, 142, 470, true, null, 48);
            _price.Font = new Font("Segoe UI Semibold", 22F);
            _seller = Lbl(this, "", 430, 192, 470);
            _stock = Lbl(this, "", 430, 220, 470, false, Success);
            Lbl(this, "Доставка: расчёт стоимости при оформлении заказа", 430, 248, 470, false, Muted);

            Lbl(this, "Количество", 430, 288, 100);
            _qty = Num(this, 530, 286, 80, 1, 1, 1);
            Btn(this, "Добавить в корзину", 430, 330, 220, true, Async(AddToCartAsync), 40);
            Btn(this, "Перейти в корзину", 430, 380, 220, false, (s, e) => new CartForm().Show(), 36);

            var tabs = new TabControl { Left = 20, Top = 446, Width = 880, Height = 224 };
            var d = new TabPage("Описание");
            var c = new TabPage("Характеристики");
            var r = new TabPage("Отзывы");
            tabs.TabPages.Add(d); tabs.TabPages.Add(c); tabs.TabPages.Add(r);
            Controls.Add(tabs);

            _desc = Lbl(d, "", 14, 14, 840, false, null, 120);
            _chars = Grid(c, 10, 10, 850, 150, "Характеристика", "Значение");
            _reviews = Grid(r, 10, 10, 850, 110, "Автор", "Оценка", "Отзыв", "Дата", "Ответ продавца");
            Btn(r, "Оставить отзыв", 10, 128, 160, true, (s, e) => OpenReview(), 32);

            LoadOnShown(LoadAsync);
        }

        private async Task LoadAsync()
        {
            _details = await AppServices.Catalog.GetDetailsAsync(_productId);
            var p = _details.Product;
            _name.Text = p.Name;
            _price.Text = Money(p.Price);
            _seller.Text = "Продавец: " + p.Seller.CompanyName;
            _rating.Text = _details.Rating.HasValue
                ? $"Рейтинг {_details.Rating.Value.ToString("0.0", new CultureInfo("ru-RU"))} ({_details.Reviews.Count} отзывов)"
                : "Отзывов пока нет";
            _stock.Text = p.Quantity > 0 ? $"Наличие: в наличии, {p.Quantity} шт." : "Нет в наличии";
            _stock.ForeColor = p.Quantity > 0 ? Success : Danger;
            _qty.Maximum = Math.Max(1, p.Quantity);
            _qty.Enabled = p.Quantity > 0;
            _desc.Text = p.Description;
            _photoCaption.Text = _details.PhotoUrls.Count > 0 ? "Фото: " + _details.PhotoUrls[0] : "Нет фотографий";

            _chars.Rows.Clear();
            foreach (var kv in SellerService.ParseCharacteristics(p.Characteristics)) _chars.Rows.Add(kv.Key, kv.Value);
            _reviews.Rows.Clear();
            foreach (var rv in _details.Reviews) _reviews.Rows.Add(rv.Author, rv.Rating, rv.Text, D(rv.Date), rv.Reply ?? "");
        }

        private Task AddToCartAsync()
        {
            var p = _details.Product;
            var inCart = AppSession.Cart.Items.FirstOrDefault(i => i.ProductId == p.ProductId)?.Quantity ?? 0;
            var qty = (int)_qty.Value;
            if (p.Quantity <= 0) throw new BusinessException("Товара нет в наличии.");
            if (inCart + qty > p.Quantity)
                throw new BusinessException($"В наличии только {p.Quantity} шт., из них в корзине уже {inCart}.");

            AppSession.Cart.Add(new CartItem
            {
                ProductId = p.ProductId, Name = p.Name, SellerId = p.SellerId,
                SellerName = p.Seller.CompanyName, Price = p.Price, Quantity = qty
            });
            Info("Товар добавлен в корзину.");
            return Task.CompletedTask;
        }

        private void OpenReview()
        {
            if (_details != null) new ReviewForm(_productId, _details.Product.Name).Show();
        }
    }
}
