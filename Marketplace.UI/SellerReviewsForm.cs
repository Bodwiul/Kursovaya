using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Data.Entities;
using Marketplace.Services;

namespace Marketplace.UI
{
    /// <summary>Ф21. Отзывы покупателей и ответы продавца (ВИ «Ответ на отзыв», BR-24).</summary>
    public class SellerReviewsForm : BaseForm
    {
        private readonly ComboBox _filter, _template;
        private readonly DataGridView _grid;
        private readonly Label _selected;
        private readonly TextBox _reply;
        private List<Review> _all = new List<Review>();
        private List<Review> _shown = new List<Review>();

        public SellerReviewsForm() : base("Кабинет продавца — Отзывы", 1060, 670, "Продавец: " + AppSession.User.DisplayName)
        {
            Lbl(this, "Показать", 20, 76, 70);
            _filter = Combo(this, 92, 72, 220, "Все отзывы", "Без ответа", "Положительные (4–5)", "Отрицательные (1–2)");
            _filter.SelectedIndexChanged += (s, e) => ApplyFilter();

            _grid = Grid(this, 20, 112, 1020, 210, "Товар", "Автор", "Оценка", "Отзыв", "Дата", "Ответ");
            _grid.SelectionChanged += (s, e) => ShowSelected();

            var d = Group(this, "Ответ на отзыв", 20, 336, 1020, 250);
            _selected = Lbl(d, "Выберите отзыв", 14, 28, 980, true);
            Lbl(d, "Шаблон ответа", 14, 64, 200);
            _template = Combo(d, 14, 90, 420, "Без шаблона", "Благодарность за отзыв", "Уточнение деталей", "Предложение оформить возврат через систему");
            _template.SelectedIndexChanged += (s, e) =>
            {
                _reply.Text = _template.SelectedIndex switch
                {
                    1 => "Спасибо за ваш отзыв! Нам важно ваше мнение.",
                    2 => "Благодарим за обратную связь. Уточните, пожалуйста, детали, чтобы мы могли разобраться.",
                    3 => "Сожалеем, что товар не оправдал ожиданий. Вы можете оформить возврат в личном кабинете.",
                    _ => _reply.Text
                };
            };
            Lbl(d, "Текст ответа *", 14, 130, 200);
            _reply = Txt(d, 14, 154, 980, "Ответ будет опубликован в карточке товара под отзывом", false, true, 60);
            Lbl(d, "Отвечать на отзывы нужно в течение 48 часов после публикации.", 14, 220, 700, false, Muted);
            Btn(d, "Отправить ответ", 840, 212, 160, true, Async(ReplyAsync), 32);

            Btn(this, "Закрыть", 20, 610, 120, false, (s, e) => Close());
            LoadOnShown(LoadAsync);
        }

        private async Task LoadAsync()
        {
            _all = await AppServices.Seller.ListReviewsAsync(AppSession.User.UserId);
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            IEnumerable<Review> q = _all;
            switch (_filter.SelectedIndex)
            {
                case 1: q = q.Where(r => string.IsNullOrEmpty(r.SellerReply)); break;
                case 2: q = q.Where(r => r.Rating >= 4); break;
                case 3: q = q.Where(r => r.Rating <= 2); break;
            }
            _shown = q.ToList();
            _grid.Rows.Clear();
            foreach (var r in _shown)
                AddRow(_grid, r.ReviewId, r.Product.Name, r.Buyer.FirstName + " " + r.Buyer.LastName.Substring(0, 1) + ".",
                       r.Rating, r.Text, D(r.CreatedDate), string.IsNullOrEmpty(r.SellerReply) ? "Нет" : "Отвечено");
            ShowSelected();
        }

        private Review Current() => _shown.FirstOrDefault(r => r.ReviewId == SelectedTag<int>(_grid));

        private void ShowSelected()
        {
            var r = Current();
            _selected.Text = r == null ? "Выберите отзыв" : $"{r.Buyer.FirstName}, оценка {r.Rating}. «{r.Text}»";
            if (r != null && !string.IsNullOrEmpty(r.SellerReply)) _reply.Text = r.SellerReply;
        }

        private async Task ReplyAsync()
        {
            var r = Current() ?? throw new BusinessException("Выберите отзыв.");
            await AppServices.Seller.ReplyToReviewAsync(AppSession.User.UserId, r.ReviewId, _reply.Text);
            Info("Ответ опубликован, покупатель уведомлён.");
            _reply.Clear();
            await LoadAsync();
        }
    }
}
