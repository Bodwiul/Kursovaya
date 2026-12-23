using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Data.Entities;
using Marketplace.Services;

namespace Marketplace.UI
{
    /// <summary>Ф26. Очередь обращений службы поддержки (NFR-33, BR-42). Данные — SupportService.</summary>
    public class SupportQueueForm : BaseForm
    {
        private readonly Panel _cardNew, _cardWork, _cardWait;
        private readonly ComboBox _source, _type, _status;
        private readonly DataGridView _grid;

        public SupportQueueForm() : base("Служба поддержки — Обращения", 1060, 680, "Сотрудник: " + AppSession.User.DisplayName)
        {
            _cardNew = Card(this, 20, 70, 320, 76, "Новых обращений", "0", Primary);
            _cardWork = Card(this, 360, 70, 320, 76, "В обработке", "0", Success);
            _cardWait = Card(this, 700, 70, 340, 76, "Ожидают ответа пользователя", "0", Muted);

            Lbl(this, "Источник", 20, 166, 70);
            _source = Combo(this, 92, 162, 160, "Все", "Покупатели", "Продавцы");
            Lbl(this, "Тип", 270, 166, 40);
            _type = Combo(this, 312, 162, 160, "Все", TicketTypes.Order, TicketTypes.Payment, TicketTypes.Delivery, TicketTypes.Return, TicketTypes.Other);
            Lbl(this, "Статус", 490, 166, 60);
            _status = Combo(this, 552, 162, 190, "Все", TicketStatus.New, TicketStatus.InProgress, TicketStatus.WaitingForUser, TicketStatus.Resolved, TicketStatus.Closed);
            _status.SelectedIndex = 1;
            Btn(this, "Применить", 760, 160, 110, true, Async(LoadAsync), 32);

            _grid = Grid(this, 20, 202, 1020, 340, "№", "Пользователь", "Роль", "Тип проблемы", "Статус", "Создано");
            _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) OpenSelected(); };

            Btn(this, "Открыть обращение", 20, 570, 200, true, (s, e) => OpenSelected());
            Btn(this, "Обжалования возвратов", 230, 570, 230, false, (s, e) => new AppealReviewForm().Show());
            Btn(this, "Выйти", 940, 570, 100, false, (s, e) => Navigator.Logout());

            LoadOnShown(LoadAsync);
            Activated += async (s, e) => await SafeAsync(LoadAsync);
        }

        private async Task LoadAsync()
        {
            var adminId = AppSession.User.UserId;
            var counters = await AppServices.Support.GetCountersAsync(adminId);
            SetCard(_cardNew, counters[TicketStatus.New].ToString());
            SetCard(_cardWork, counters[TicketStatus.InProgress].ToString());
            SetCard(_cardWait, counters[TicketStatus.WaitingForUser].ToString());

            string userType = _source.SelectedIndex == 1 ? UserTypes.Buyer : _source.SelectedIndex == 2 ? UserTypes.Seller : null;
            string type = _type.SelectedIndex > 0 ? (string)_type.SelectedItem : null;
            string status = _status.SelectedIndex > 0 ? (string)_status.SelectedItem : null;

            var rows = await AppServices.Support.QueueAsync(adminId, userType, type, status);
            _grid.Rows.Clear();
            foreach (var r in rows)
                AddRow(_grid, r.Ticket.TicketId, "T-" + r.Ticket.TicketId, r.UserName, r.Ticket.UserType, r.Ticket.Type, r.Ticket.Status, Dt(r.Ticket.CreatedDate));
        }

        private void OpenSelected()
        {
            var id = SelectedTag<int>(_grid);
            if (id == 0) { Warn("Выберите обращение в списке."); return; }
            new SupportTicketCardForm(id).Show();
        }
    }
}
