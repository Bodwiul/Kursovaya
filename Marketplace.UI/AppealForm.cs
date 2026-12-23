using System;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Marketplace.UI
{
    /// <summary>Ф11. Обжалование решения по возврату (BR-29, BR-30, BR-43, BR-44).</summary>
    public class AppealForm : BaseForm
    {
        private readonly int _returnId;
        private readonly Label _product, _reason, _decision, _comment, _deadline;
        private readonly TextBox _text;

        public AppealForm(int returnId) : base("Обжалование отказа в возврате", 640, 600)
        {
            _returnId = returnId;
            var g = Group(this, "Заявка на возврат", 24, 70, 590, 150);
            _product = Lbl(g, "", 14, 28, 560);
            _reason = Lbl(g, "", 14, 54, 560);
            _decision = Lbl(g, "", 14, 80, 560, false, Danger);
            _comment = Lbl(g, "", 14, 106, 560, false, Muted, 40);

            Lbl(this, "Обоснование обжалования *", 24, 236, 300);
            _text = Txt(this, 24, 262, 590, "Опишите, почему вы не согласны с решением", false, true, 130);

            _deadline = Lbl(this, "", 24, 406, 590, false, Muted, 60);

            Btn(this, "Отправить обжалование", 24, 500, 280, true, Async(SendAsync), 40);
            Btn(this, "Отмена", 324, 500, 290, false, (s, e) => Close(), 40);

            LoadOnShown(LoadAsync);
        }

        private async Task LoadAsync()
        {
            var ret = await AppServices.Returns.GetBuyerReturnAsync(AppSession.User.UserId, _returnId);
            Text = $"Маркетплейс — Обжалование заявки R-{ret.ReturnId}";
            _product.Text = "Товар: " + ret.Product.Name;
            _reason.Text = "Причина покупателя: " + ret.Reason;
            _decision.Text = "Решение продавца: " + (ret.Status == Marketplace.Data.Entities.ReturnStatus.Rejected ? "отклонено" : ret.Status);
            _comment.Text = "Комментарий продавца: " + (ret.SellerComment ?? "—");

            var left = ret.DecisionDate.HasValue
                ? Math.Max(0, 7 - (int)(DateTime.Now - ret.DecisionDate.Value).TotalDays)
                : 0;
            _deadline.Text = $"Срок обжалования — 7 календарных дней с момента отказа (осталось дней: {left}). " +
                             "Служба поддержки рассматривает обращение в течение 3 рабочих дней; её решение окончательное.";
        }

        private async Task SendAsync()
        {
            await AppServices.Returns.AppealAsync(AppSession.User.UserId, _returnId, _text.Text);
            Info("Обжалование отправлено в службу поддержки.");
            Close();
        }
    }
}
