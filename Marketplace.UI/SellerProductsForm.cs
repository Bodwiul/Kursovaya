using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Data.Entities;
using Marketplace.Services;

namespace Marketplace.UI
{
    /// <summary>Ф12. Кабинет продавца: мои товары (FE-2, FE-8, BR-9). Данные — SellerService.</summary>
    public class SellerProductsForm : BaseForm
    {
        private readonly Panel _cardPublished, _cardModeration, _cardReturns;
        private readonly TextBox _search;
        private readonly ComboBox _status;
        private readonly DataGridView _grid;

        private static readonly string[] Statuses =
        {
            null, ProductStatus.Draft, ProductStatus.OnModeration, ProductStatus.Published, ProductStatus.Rejected
        };

        public SellerProductsForm() : base("Кабинет продавца — Мои товары", 1060, 640, "Продавец: " + AppSession.User.DisplayName)
        {
            _cardPublished = Card(this, 20, 70, 320, 76, "Опубликовано товаров", "0", Success);
            _cardModeration = Card(this, 360, 70, 320, 76, "На модерации", "0", Primary);
            _cardReturns = Card(this, 700, 70, 340, 76, "Заявок на возврат", "0", Danger);

            _search = Txt(this, 20, 164, 400, "Поиск по названию");
            _status = Combo(this, 430, 162, 180, "Все статусы", "Черновик", "На модерации", "Опубликован", "Отклонён");
            Btn(this, "Найти", 560 + 60, 160, 70, false, Async(LoadAsync));
            Btn(this, "Добавить товар", 700, 160, 140, true, (s, e) => OpenEditor(0));
            Btn(this, "Редактировать", 848, 160, 122, false, (s, e) => EditSelected());
            Btn(this, "Удалить", 978, 160, 62, false, Async(ArchiveAsync));

            _grid = Grid(this, 20, 206, 1020, 340, "ID", "Название", "Категория", "Цена", "Остаток", "Статус");
            _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) EditSelected(); };

            Btn(this, "Заказы", 20, 580, 100, false, (s, e) => new SellerOrdersForm().Show());
            Btn(this, "Отзывы", 130, 580, 100, false, (s, e) => new SellerReviewsForm().Show());
            Btn(this, "Аналитика", 240, 580, 110, false, (s, e) => new SellerAnalyticsForm().Show());
            Btn(this, "Заявки на возврат", 360, 580, 180, false, (s, e) => new SellerReturnsForm().Show());
            Btn(this, "Поддержка", 550, 580, 110, false, (s, e) => new SupportTicketForm().Show());
            Btn(this, "Выйти", 940, 580, 100, false, (s, e) => Navigator.Logout());

            _status.SelectedIndexChanged += async (s, e) => await SafeAsync(LoadAsync);
            LoadOnShown(LoadAsync);
            Activated += async (s, e) => await SafeAsync(LoadAsync);
        }

        private int SellerId => AppSession.User.UserId;

        private async Task LoadAsync()
        {
            var dash = await AppServices.Seller.GetDashboardAsync(SellerId);
            SetCard(_cardPublished, dash.Published.ToString());
            SetCard(_cardModeration, dash.OnModeration.ToString());
            SetCard(_cardReturns, dash.ReturnRequests.ToString());

            var products = await AppServices.Seller.ListProductsAsync(SellerId, Statuses[Math.Max(0, _status.SelectedIndex)], _search.Text);
            _grid.Rows.Clear();
            foreach (var p in products)
                AddRow(_grid, p.ProductId, p.ProductId, p.Name, p.Category.Name, Money(p.Price), p.Quantity, p.Status);
        }

        private void OpenEditor(int productId) => new ProductEditForm(productId).Show();

        private void EditSelected()
        {
            var id = SelectedTag<int>(_grid);
            if (id == 0) { Warn("Выберите товар в списке."); return; }
            OpenEditor(id);
        }

        private async Task ArchiveAsync()
        {
            var id = SelectedTag<int>(_grid);
            if (id == 0) throw new BusinessException("Выберите товар в списке.");
            if (!Confirm("Удалить выбранный товар? Он будет перенесён в архив и перестанет отображаться в каталоге.")) return;
            await AppServices.Seller.ArchiveAsync(SellerId, id);
            await LoadAsync();
        }
    }
}
