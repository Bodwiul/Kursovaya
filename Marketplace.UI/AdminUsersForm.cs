using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Data.Entities;
using Marketplace.Services;
using Marketplace.Services.Models;

namespace Marketplace.UI
{
    /// <summary>Ф23. Управление пользователями (BR-6, BR-11, BR-38): список, история активности, блокировка и проверка продавцов.</summary>
    public class AdminUsersForm : BaseForm
    {
        private readonly ComboBox _role, _status, _reason;
        private readonly TextBox _search;
        private readonly DataGridView _grid, _history;
        private readonly Label _profile, _state;
        private List<UserRow> _rows = new List<UserRow>();

        public AdminUsersForm() : base("Панель администратора — Пользователи", 1060, 700, AppSession.User.DisplayName)
        {
            Lbl(this, "Тип", 20, 76, 40);
            _role = Combo(this, 62, 72, 150, "Все", UserTypes.Buyer, UserTypes.Seller, UserTypes.Staff);
            Lbl(this, "Статус", 230, 76, 55);
            _status = Combo(this, 288, 72, 170, "Все", AccountStatus.Active, AccountStatus.Blocked, AccountStatus.OnModeration);
            _search = Txt(this, 470, 72, 390, "Поиск по имени, email или названию компании");
            Btn(this, "Найти", 870, 70, 100, true, Async(LoadAsync), 32);

            _grid = Grid(this, 20, 112, 1020, 200, "Тип", "Имя / компания", "Email", "Статус", "Регистрация", "Последний вход");
            _grid.SelectionChanged += async (s, e) => await SafeAsync(ShowHistoryAsync);

            var p = Group(this, "Профиль и история активности", 20, 326, 600, 300);
            _profile = Lbl(p, "Выберите пользователя", 14, 28, 570, true);
            _state = Lbl(p, "", 14, 54, 570);
            _history = Grid(p, 14, 88, 570, 190, "Дата", "Действие");

            var a = Group(this, "Действия", 636, 326, 404, 300);
            Lbl(a, "Причина блокировки *", 14, 28, 360);
            _reason = Combo(a, 14, 54, 370, "Нарушение правил площадки", "Недостоверные отзывы", "Повторные жалобы", "Другое");
            Btn(a, "Заблокировать", 14, 96, 170, true, Async(BlockAsync));
            Btn(a, "Разблокировать", 200, 96, 184, false, Async(UnblockAsync));
            Lbl(a, "Проверка продавца", 14, 160, 360, true);
            Lbl(a, "Новый аккаунт продавца активируется после проверки (BR-6).", 14, 184, 370, false, Muted, 40);
            Btn(a, "Одобрить продавца", 14, 232, 220, false, Async(ApproveAsync));

            Btn(this, "Закрыть", 20, 646, 120, false, (s, e) => Close());
            _role.SelectedIndexChanged += async (s, e) => await SafeAsync(LoadAsync);
            _status.SelectedIndexChanged += async (s, e) => await SafeAsync(LoadAsync);
            LoadOnShown(LoadAsync);
        }

        private int AdminId => AppSession.User.UserId;

        private UserRow Current()
        {
            var tag = _grid.CurrentRow?.Tag as UserRow;
            return tag;
        }

        private async Task LoadAsync()
        {
            string type = _role.SelectedIndex > 0 ? (string)_role.SelectedItem : null;
            string status = _status.SelectedIndex > 0 ? (string)_status.SelectedItem : null;
            _rows = await AppServices.Admin.ListUsersAsync(AdminId, type, status, _search.Text);
            _grid.Rows.Clear();
            foreach (var r in _rows)
                AddRow(_grid, r, r.Role == r.Type ? r.Type : r.Role, r.Name, r.Email, r.Status, D(r.Registered), Dt(r.LastActivity));
            await ShowHistoryAsync();
        }

        private async Task ShowHistoryAsync()
        {
            var u = Current();
            _history.Rows.Clear();
            if (u == null) { _profile.Text = "Выберите пользователя"; _state.Text = ""; return; }
            _profile.Text = $"{u.Name} ({u.Role})";
            _state.Text = "Статус: " + u.Status + "     Email: " + u.Email;
            _state.ForeColor = u.Status == AccountStatus.Blocked ? Danger : Ink;
            var log = await AppServices.Admin.GetHistoryAsync(AdminId, u.Type, u.Id);
            foreach (var e in log)
                _history.Rows.Add(Dt(e.Timestamp), e.Action + (e.NewValue != null ? ": " + e.NewValue : ""));
        }

        private async Task BlockAsync()
        {
            var u = Current() ?? throw new BusinessException("Выберите пользователя.");
            if (!Confirm($"Заблокировать «{u.Name}»? Пользователь потеряет доступ к системе.")) return;
            await AppServices.Admin.SetBlockedAsync(AdminId, u.Type, u.Id, true, (string)_reason.SelectedItem);
            Info("Пользователь заблокирован и уведомлён.");
            await LoadAsync();
        }

        private async Task UnblockAsync()
        {
            var u = Current() ?? throw new BusinessException("Выберите пользователя.");
            await AppServices.Admin.SetBlockedAsync(AdminId, u.Type, u.Id, false, null);
            Info("Доступ пользователя восстановлен.");
            await LoadAsync();
        }

        private async Task ApproveAsync()
        {
            var u = Current() ?? throw new BusinessException("Выберите пользователя.");
            if (u.Type != UserTypes.Seller) throw new BusinessException("Проверка нужна только для продавцов.");
            await AppServices.Admin.ApproveSellerAsync(AdminId, u.Id);
            Info("Аккаунт продавца активирован.");
            await LoadAsync();
        }
    }
}
