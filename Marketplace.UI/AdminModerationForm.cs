using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Services;

namespace Marketplace.UI
{
    /// <summary>Ф15. Панель администратора: модерация товаров и отзывов (FE-9, BR-9, BR-36, BR-37). Данные — ModerationService.</summary>
    public class AdminModerationForm : BaseForm
    {
        private readonly Panel _cardProducts, _cardReviews, _cardComplaints;
        private readonly TabControl _tabs;
        private readonly DataGridView _products, _reviews;
        private readonly RadioButton _approve, _rejectOption;
        private readonly ComboBox _reason;
        private readonly TextBox _comment;

        public AdminModerationForm() : base("Панель администратора — Модерация", 1060, 700, AppSession.User.DisplayName)
        {
            _cardProducts = Card(this, 20, 70, 320, 76, "Товаров на модерации", "0", Primary);
            _cardReviews = Card(this, 360, 70, 320, 76, "Отзывов на модерации", "0", Primary);
            _cardComplaints = Card(this, 700, 70, 340, 76, "Жалоб на рассмотрении", "0", Danger);

            _tabs = new TabControl { Left = 20, Top = 162, Width = 1020, Height = 330 };
            var tp = new TabPage("Товары");
            var tr = new TabPage("Отзывы");
            _tabs.TabPages.Add(tp); _tabs.TabPages.Add(tr);
            Controls.Add(_tabs);

            _products = Grid(tp, 10, 10, 990, 230, "ID", "Название", "Продавец", "Категория", "Подан", "Срок модерации");
            Btn(tp, "Карточка и изменения", 10, 248, 220, false, Async(OpenProductDetailsAsync));
            _products.CellDoubleClick += async (s, e) =>
            {
                if (e.RowIndex >= 0) await SafeAsync(OpenProductDetailsAsync);
            };
            _reviews = Grid(tr, 10, 10, 990, 280, "ID", "Товар", "Автор", "Оценка", "Текст", "Подан");

            var d = Group(this, "Решение модератора", 20, 506, 1020, 130);
            _approve = Rad(d, "Одобрить", 14, 28, 160, true);
            _rejectOption = Rad(d, "Отклонить", 14, 58, 160);
            Lbl(d, "Причина отклонения", 200, 28, 300);
            _reason = Combo(d, 200, 54, 400, "Нарушение правил площадки", "Некорректное описание", "Запрещённый товар", "Нецензурная лексика", "Другое");
            _comment = Txt(d, 620, 54, 380, "Комментарий");
            Btn(d, "Применить", 880, 88, 120, true, Async(ApplyAsync), 32);

            Btn(this, "Пользователи", 20, 650, 130, false, (s, e) => new AdminUsersForm().Show());
            Btn(this, "Жалобы", 160, 650, 100, false, (s, e) => new AdminComplaintsForm().Show());
            Btn(this, "Отчёты", 270, 650, 100, false, (s, e) => new AdminReportsForm().Show());
            Btn(this, "Настройки возвратов", 380, 650, 200, false, (s, e) => new ReturnLimitSettingsForm().Show());
            Btn(this, "Выйти", 940, 650, 100, false, (s, e) => Navigator.Logout());

            LoadOnShown(LoadAsync);
        }

        private int AdminId => AppSession.User.UserId;

        private async Task LoadAsync()
        {
            var counters = await AppServices.Moderation.GetCountersAsync(AdminId);
            SetCard(_cardProducts, counters.Products.ToString());
            SetCard(_cardReviews, counters.Reviews.ToString());
            SetCard(_cardComplaints, counters.Complaints.ToString());

            var products = await AppServices.Moderation.ListPendingProductsAsync(AdminId);
            _products.Rows.Clear();
            foreach (var p in products)
            {
                var due = p.UpdatedDate.AddHours(24);
                AddRow(_products, p.ProductId, p.ProductId, p.Name, p.Seller.CompanyName, p.Category.Name,
                       Dt(p.UpdatedDate), due < DateTime.Now ? "просрочен" : "до " + Dt(due));
            }

            var reviews = await AppServices.Moderation.ListPendingReviewsAsync(AdminId);
            _reviews.Rows.Clear();
            foreach (var r in reviews)
                AddRow(_reviews, r.ReviewId, r.ReviewId, r.Product.Name, r.Buyer.FullName, r.Rating, r.Text, D(r.CreatedDate));
        }

        private async Task OpenProductDetailsAsync()
        {
            var id = SelectedTag<int>(_products);
            if (id == 0) throw new BusinessException("Выберите товар в списке.");
            var details = await AppServices.Moderation.GetProductModerationDetailsAsync(AdminId, id);
            using var dialog = new ProductModerationDetailsForm(details.Product, details.Changes);
            dialog.ShowDialog(this);
        }

        private async Task ApplyAsync()
        {
            var reason = _rejectOption.Checked
                ? _reason.SelectedItem + (string.IsNullOrWhiteSpace(_comment.Text) ? "" : ": " + _comment.Text.Trim())
                : null;

            if (_tabs.SelectedIndex == 0)
            {
                var id = SelectedTag<int>(_products);
                if (id == 0) throw new BusinessException("Выберите товар в списке.");
                await AppServices.Moderation.ReviewProductAsync(AdminId, id, _approve.Checked, reason);
            }
            else
            {
                var id = SelectedTag<int>(_reviews);
                if (id == 0) throw new BusinessException("Выберите отзыв в списке.");
                await AppServices.Moderation.ReviewReviewAsync(AdminId, id, _approve.Checked, reason);
            }
            Info("Решение сохранено, автор уведомлён.");
            _comment.Clear();
            await LoadAsync();
        }
    }
}
