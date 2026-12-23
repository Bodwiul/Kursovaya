using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Data.Repositories;

namespace Marketplace.UI
{
    /// <summary>Ф3. Каталог и поиск товаров (FE-3, FE-11). Данные запрашиваются у CatalogService.</summary>
    public class CatalogForm : BaseForm
    {
        private static readonly string[] SortKeys = { "relevance", "price_asc", "price_desc", "rating", "date" };
        private static readonly double?[] RatingValues = { null, 3, 4, 4.5 };

        private readonly TextBox _search, _seller;
        private readonly ComboBox _category, _rating, _sort;
        private readonly NumericUpDown _min, _max;
        private readonly CheckBox _inStock;
        private readonly DataGridView _grid;
        private readonly Label _status;
        private readonly Button _cartButton;
        private List<int> _categoryIds = new List<int>();

        public CatalogForm() : base("Каталог товаров", 1100, 690, "Покупатель: " + AppSession.User.DisplayName)
        {
            _search = Txt(this, 20, 72, 500, "Поиск по названию или ключевым словам");
            Btn(this, "Найти", 530, 70, 90, true, Async(SearchAsync));
            _cartButton = Btn(this, "Корзина (0)", 710, 70, 120, false, (s, e) => new CartForm().Show());
            Btn(this, "Кабинет", 840, 70, 110, false, (s, e) => new BuyerCabinetForm().Show());
            Btn(this, "Выход", 960, 70, 100, false, (s, e) => Navigator.Logout());

            var f = Group(this, "Фильтры", 20, 120, 260, 540);
            Lbl(f, "Категория", 14, 30, 200);
            _category = Combo(f, 14, 56, 230, "Все категории");
            Lbl(f, "Цена от (₽, 0 — без лимита)", 14, 100, 230);
            _min = Num(f, 14, 126, 230, 0, 10000000, 0);
            Lbl(f, "Цена до (₽, 0 — без лимита)", 14, 166, 230);
            _max = Num(f, 14, 192, 230, 0, 10000000, 0);
            Lbl(f, "Минимальный рейтинг", 14, 232, 200);
            _rating = Combo(f, 14, 258, 230, "Любой", "от 3", "от 4", "от 4,5");
            Lbl(f, "Продавец", 14, 302, 200);
            _seller = Txt(f, 14, 328, 230, "Название продавца");
            _inStock = Chk(f, "Только в наличии", 14, 372, 200, true);
            Btn(f, "Применить", 14, 420, 230, true, Async(SearchAsync));
            Btn(f, "Сбросить", 14, 462, 230, false, Async(ResetAsync));

            Lbl(this, "Сортировка:", 280, 122, 90);
            _sort = Combo(this, 372, 118, 200, "По релевантности", "По цене (возрастание)", "По цене (убывание)", "По рейтингу", "По дате добавления");
            _sort.SelectedIndexChanged += async (s, e) => await SafeAsync(SearchAsync);

            _grid = Grid(this, 280, 156, 800, 470, "Товар", "Продавец", "Цена", "Рейтинг", "Наличие");
            _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) OpenSelected(); };

            _status = Lbl(this, "", 280, 636, 800, false, Muted);

            Activated += (s, e) => UpdateCartButton();
            LoadOnShown(async () =>
            {
                var categories = await AppServices.Catalog.GetCategoriesAsync();
                _categoryIds = categories.Select(c => c.CategoryId).ToList();
                foreach (var c in categories) _category.Items.Add(c.Name);
                await SearchAsync();
            });
        }

        private void UpdateCartButton() => _cartButton.Text = $"Корзина ({AppSession.Cart.Count})";

        private void OpenSelected()
        {
            var id = SelectedTag<int>(_grid);
            if (id > 0) new ProductForm(id).Show();
        }

        private async Task ResetAsync()
        {
            _search.Clear(); _seller.Clear();
            _category.SelectedIndex = 0; _rating.SelectedIndex = 0; _sort.SelectedIndex = 0;
            _min.Value = 0; _max.Value = 0; _inStock.Checked = true;
            await SearchAsync();
        }

        private async Task SearchAsync()
        {
            var criteria = new ProductSearchCriteria
            {
                Text = _search.Text,
                CategoryId = _category.SelectedIndex > 0 ? _categoryIds[_category.SelectedIndex - 1] : (int?)null,
                MinPrice = _min.Value > 0 ? _min.Value : (decimal?)null,
                MaxPrice = _max.Value > 0 ? _max.Value : (decimal?)null,
                MinRating = RatingValues[_rating.SelectedIndex],
                SellerName = _seller.Text,
                OnlyInStock = _inStock.Checked,
                SortBy = SortKeys[Math.Max(0, _sort.SelectedIndex)]
            };

            var items = await AppServices.Catalog.SearchAsync(criteria);
            _grid.Rows.Clear();
            foreach (var p in items)
            {
                var rating = p.Rating.HasValue ? p.Rating.Value.ToString("0.0", new CultureInfo("ru-RU")) + $" ({p.ReviewCount})" : "—";
                var stock = p.Quantity == 0 ? "Нет в наличии" : p.Quantity <= 3 ? $"Осталось {p.Quantity} шт." : "В наличии";
                AddRow(_grid, p.ProductId, p.Name, p.SellerName, Money(p.Price), rating, stock);
            }
            _status.Text = items.Count == 0
                ? "По вашему запросу ничего не найдено. Измените запрос или фильтры."
                : $"Найдено товаров: {items.Count}. Дважды щёлкните по строке, чтобы открыть карточку товара.";
            UpdateCartButton();
        }
    }
}
