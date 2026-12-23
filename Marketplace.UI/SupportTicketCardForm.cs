using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Data.Entities;
using Marketplace.Services;

namespace Marketplace.UI
{
    /// <summary>Ф27. Карточка обращения: ответ, запрос данных, фиксация решения, закрытие (SupportTicket).</summary>
    public class SupportTicketCardForm : BaseForm
    {
        private readonly int _ticketId;
        private readonly Label _user, _meta, _text, _status;
        private readonly DataGridView _history;
        private readonly TextBox _reply, _resolution;

        public SupportTicketCardForm(int ticketId) : base("Карточка обращения T-" + ticketId, 1060, 640, "Сотрудник: " + AppSession.User.DisplayName)
        {
            _ticketId = ticketId;

            var i = Group(this, "Обращение", 20, 70, 500, 250);
            _user = Lbl(i, "", 14, 28, 470, true);
            _meta = Lbl(i, "", 14, 56, 470);
            _text = Lbl(i, "", 14, 84, 470, false, null, 150);

            Lbl(this, "История", 540, 76, 300, true);
            _history = Grid(this, 540, 104, 500, 216, "Дата", "Событие");

            Lbl(this, "Сообщение пользователю", 20, 338, 300, true);
            _reply = Txt(this, 20, 366, 500, "Текст ответа или запроса дополнительных данных", false, true, 100);
            Btn(this, "Отправить ответ", 20, 476, 200, false, Async(ReplyAsync));
            Btn(this, "Запросить данные", 230, 476, 190, false, Async(RequestInfoAsync));

            _status = Lbl(this, "", 540, 338, 500, true);
            Lbl(this, "Решение", 540, 366, 300, true);
            _resolution = Txt(this, 540, 394, 500, "Зафиксируйте итоговое решение по обращению", false, true, 90);
            Btn(this, "Зафиксировать решение", 540, 494, 230, true, Async(ResolveAsync), 38);
            Btn(this, "Закрыть обращение", 780, 494, 200, false, Async(CloseTicketAsync), 38);

            Btn(this, "Закрыть форму", 20, 580, 150, false, (s, e) => Close());
            LoadOnShown(LoadAsync);
        }

        private int AdminId => AppSession.User.UserId;

        private async Task LoadAsync()
        {
            var row = await AppServices.Support.GetAsync(AdminId, _ticketId);
            var t = row.Ticket;
            _user.Text = $"Пользователь: {row.UserName} ({t.UserType.ToLower()})";
            _meta.Text = $"Тип: {t.Type}     Создано: {Dt(t.CreatedDate)}";
            _text.Text = "Текст: " + t.Text;
            _status.Text = "Статус: " + t.Status;

            _history.Rows.Clear();
            _history.Rows.Add(Dt(t.CreatedDate), "Обращение создано пользователем");
            if (t.AssignedTo.HasValue) _history.Rows.Add("—", "Обращение принято в работу сотрудником");
            if (!string.IsNullOrEmpty(t.Resolution)) _history.Rows.Add("—", "Решение: " + t.Resolution);
            if (t.ClosedDate.HasValue) _history.Rows.Add(Dt(t.ClosedDate), "Обращение закрыто");
            if (!string.IsNullOrEmpty(t.Resolution)) _resolution.Text = t.Resolution;
        }

        private async Task ReplyAsync()
        {
            await AppServices.Support.ReplyAsync(AdminId, _ticketId, _reply.Text);
            Info("Ответ отправлен пользователю.");
            _reply.Clear();
            await LoadAsync();
        }

        private async Task RequestInfoAsync()
        {
            await AppServices.Support.RequestInfoAsync(AdminId, _ticketId, _reply.Text);
            Info("Пользователю отправлен запрос дополнительных данных.");
            _reply.Clear();
            await LoadAsync();
        }

        private async Task ResolveAsync()
        {
            await AppServices.Support.ResolveAsync(AdminId, _ticketId, _resolution.Text);
            Info("Решение зафиксировано, пользователь уведомлён.");
            await LoadAsync();
        }

        private async Task CloseTicketAsync()
        {
            if (!Confirm("Закрыть обращение? После закрытия изменить его будет нельзя.")) return;
            await AppServices.Support.CloseAsync(AdminId, _ticketId);
            await LoadAsync();
        }
    }
}
