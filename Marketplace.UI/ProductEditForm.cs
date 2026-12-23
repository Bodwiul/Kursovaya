using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Services;
using Marketplace.Services.Models;

namespace Marketplace.UI
{
    /// <summary>Ф13. Добавление / редактирование товара (FE-2, BR-7…BR-10). Проверки и сохранение — SellerService.</summary>
    public class ProductEditForm : BaseForm
    {
        private int _productId;
        private readonly TextBox _name, _description;
        private readonly ComboBox _category;
        private readonly NumericUpDown _price, _quantity;
        private readonly DataGridView _chars;
        private readonly ListBox _photos;
        private readonly Label _status;
        private List<int> _categoryIds = new List<int>();

        public ProductEditForm(int productId) : base(productId == 0 ? "Новый товар" : "Карточка товара продавца", 800, 700)
        {
            _productId = productId;

            Lbl(this, "Название *", 24, 72, 300);
            _name = Txt(this, 24, 98, 750, "Не более 200 символов");

            Lbl(this, "Категория *", 24, 140, 300);
            _category = Combo(this, 24, 166, 360);
            Lbl(this, "Цена, ₽ *", 410, 140, 150);
            _price = Num(this, 410, 166, 170, 0, 10000000, 1000, 2);
            Lbl(this, "Остаток, шт. *", 600, 140, 150);
            _quantity = Num(this, 600, 166, 174, 0, 100000, 10);

            Lbl(this, "Описание *", 24, 210, 300);
            _description = Txt(this, 24, 236, 750, "Подробное описание товара", false, true, 90);

            Lbl(this, "Характеристики", 24, 340, 300);
            _chars = Grid(this, 24, 366, 480, 130, "Характеристика", "Значение");
            _chars.ReadOnly = false;
            _chars.AllowUserToAddRows = true;
            Btn(this, "Удалить строку", 520, 366, 150, false, (s, e) =>
            {
                if (_chars.CurrentRow != null && !_chars.CurrentRow.IsNewRow) _chars.Rows.Remove(_chars.CurrentRow);
            }, 32);

            Lbl(this, "Фотографии (от 1 до 10)", 24, 512, 300);
            _photos = new ListBox { Left = 24, Top = 538, Width = 480, Height = 56 };
            Controls.Add(_photos);
            Btn(this, "Добавить фото", 520, 538, 150, false, (s, e) =>
            {
                foreach (var f in PickImages()) if (!_photos.Items.Contains(f)) _photos.Items.Add(f);
            }, 28);
            Btn(this, "Убрать фото", 520, 568, 150, false, (s, e) =>
            {
                if (_photos.SelectedIndex >= 0) _photos.Items.RemoveAt(_photos.SelectedIndex);
            }, 28);
            _status = Lbl(this, "Статус: новый товар", 600, 512, 174, true, Muted);

            Btn(this, "Сохранить черновик", 24, 624, 220, false, Async(SaveDraftAsync), 40);
            Btn(this, "Отправить на модерацию", 260, 624, 260, true, Async(SubmitAsync), 40);
            Btn(this, "Отмена", 540, 624, 234, false, (s, e) => Close(), 40);

            LoadOnShown(LoadAsync);
        }

        private async Task LoadAsync()
        {
            var categories = await AppServices.Seller.GetCategoriesAsync();
            _categoryIds = categories.Select(c => c.CategoryId).ToList();
            foreach (var c in categories) _category.Items.Add(c.Name);
            if (_category.Items.Count > 0) _category.SelectedIndex = 0;

            if (_productId == 0) return;
            var m = await AppServices.Seller.GetForEditAsync(AppSession.User.UserId, _productId);
            _name.Text = m.Name;
            _category.SelectedIndex = Math.Max(0, _categoryIds.IndexOf(m.CategoryId));
            _price.Value = Math.Min(_price.Maximum, Math.Max(_price.Minimum, m.Price));
            _quantity.Value = Math.Min(_quantity.Maximum, m.Quantity);
            _description.Text = m.Description;
            _chars.Rows.Clear();
            foreach (var kv in m.Characteristics) _chars.Rows.Add(kv.Key, kv.Value);
            _photos.Items.Clear();
            foreach (var u in m.PhotoUrls) _photos.Items.Add(u);
            _status.Text = "Статус: " + await AppServices.Seller.GetStatusAsync(AppSession.User.UserId, _productId);
        }

        private ProductEditModel ReadModel()
        {
            var m = new ProductEditModel
            {
                ProductId = _productId,
                Name = _name.Text,
                CategoryId = _category.SelectedIndex >= 0 ? _categoryIds[_category.SelectedIndex] : 0,
                Price = _price.Value,
                Quantity = (int)_quantity.Value,
                Description = _description.Text,
                PhotoUrls = _photos.Items.Cast<string>().ToList()
            };
            foreach (DataGridViewRow row in _chars.Rows)
            {
                if (row.IsNewRow) continue;
                var key = Convert.ToString(row.Cells[0].Value);
                if (!string.IsNullOrWhiteSpace(key))
                    m.Characteristics.Add(new KeyValuePair<string, string>(key, Convert.ToString(row.Cells[1].Value) ?? ""));
            }
            return m;
        }

        private async Task SaveDraftAsync()
        {
            _productId = await AppServices.Seller.SaveAsync(AppSession.User.UserId, ReadModel());
            _status.Text = "Статус: Черновик";
            Info("Черновик сохранён.");
        }

        private async Task SubmitAsync()
        {
            _productId = await AppServices.Seller.SaveAsync(AppSession.User.UserId, ReadModel());
            await AppServices.Seller.SubmitForModerationAsync(AppSession.User.UserId, _productId);
            Info("Товар отправлен на модерацию. Срок рассмотрения — до 24 часов.");
            Close();
        }
    }
}
