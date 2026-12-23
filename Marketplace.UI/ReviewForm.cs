using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Marketplace.UI
{
    /// <summary>Ф5. Оставление отзыва (FE-11, BR-36, BR-37). Отзыв сохраняется со статусом «На модерации».</summary>
    public class ReviewForm : BaseForm
    {
        private readonly int _productId;
        private readonly NumericUpDown _rating;
        private readonly TextBox _text;
        private readonly Label _photosLabel;
        private readonly List<string> _photos = new List<string>();

        public ReviewForm(int productId, string productName) : base("Оставление отзыва", 560, 520)
        {
            _productId = productId;
            Lbl(this, "Товар: " + productName, 24, 74, 500, true);
            Lbl(this, "Отзыв может оставить покупатель, получивший товар", 24, 100, 500, false, Muted);

            Lbl(this, "Оценка товара (1–5)", 24, 140, 200);
            _rating = Num(this, 24, 166, 80, 1, 5, 5);

            Lbl(this, "Текст отзыва *", 24, 210, 200);
            _text = Txt(this, 24, 236, 510, "Расскажите о ваших впечатлениях", false, true, 120);

            Lbl(this, "Фотографии (необязательно)", 24, 372, 300);
            Btn(this, "Прикрепить фото", 24, 398, 160, false, (s, e) =>
            {
                _photos.AddRange(PickImages());
                _photosLabel.Text = "Выбрано файлов: " + _photos.Count;
            });
            _photosLabel = Lbl(this, "Выбрано файлов: 0", 200, 404, 300, false, Muted);
            Lbl(this, "Отзыв проходит модерацию в течение 24 часов. Запрещены нецензурная лексика, оскорбления, реклама.", 24, 440, 510, false, Muted, 40);

            Btn(this, "Отправить на модерацию", 24, 476, 250, true, Async(SubmitAsync));
            Btn(this, "Отмена", 290, 476, 244, false, (s, e) => Close());
        }

        private async Task SubmitAsync()
        {
            await AppServices.Reviews.AddAsync(AppSession.User.UserId, _productId, (int)_rating.Value, _text.Text, _photos.ToList());
            Info("Отзыв отправлен на модерацию.");
            Close();
        }
    }
}
