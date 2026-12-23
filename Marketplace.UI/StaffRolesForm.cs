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
    /// <summary>Ф36. Учётные записи сотрудников, роли и права доступа (NFR-27). Права реально проверяются в сервисах.</summary>
    public class StaffRolesForm : BaseForm
    {
        private readonly DataGridView _staff;
        private readonly TextBox _email, _fullName, _password;
        private readonly ComboBox _role, _blockReason;
        private readonly ListBox _roles;
        private readonly CheckedListBox _rights;
        private List<Administrator> _list = new List<Administrator>();
        private List<RoleInfo> _roleInfo = new List<RoleInfo>();

        public StaffRolesForm() : base("ИТ-администратор — Сотрудники и роли", 1060, 700, AppSession.User.DisplayName)
        {
            var tabs = new TabControl { Left = 20, Top = 70, Width = 1020, Height = 520 };
            var ta = new TabPage("Учётные записи");
            var tr = new TabPage("Роли и права доступа");
            tabs.TabPages.Add(ta); tabs.TabPages.Add(tr);
            Controls.Add(tabs);

            // --- учётные записи ---
            _staff = Grid(ta, 10, 10, 990, 190, "Email", "Сотрудник", "Роль", "Статус", "Создан");

            var n = Group(ta, "Новая учётная запись", 10, 214, 600, 270);
            Lbl(n, "Email *", 14, 28, 250); _email = Txt(n, 14, 54, 280, "employee@market.local");
            Lbl(n, "ФИО *", 310, 28, 250); _fullName = Txt(n, 310, 54, 270, "Иванов Иван");
            Lbl(n, "Роль *", 14, 100, 250); _role = Combo(n, 14, 126, 280);
            Lbl(n, "Временный пароль *", 310, 100, 250); _password = Txt(n, 310, 126, 270, "Не менее 8 символов", pwd: true);
            Lbl(n, "Пароль: заглавные и строчные буквы, цифры.", 14, 164, 450, false, Muted);
            Btn(n, "Создать учётную запись", 14, 200, 240, true, Async(CreateAsync), 36);

            var a = Group(ta, "Действия с выбранной записью", 626, 214, 374, 270);
            Lbl(a, "Причина блокировки", 14, 28, 340);
            _blockReason = Combo(a, 14, 54, 340, "Увольнение сотрудника", "Подозрительная активность", "Другое");
            Btn(a, "Заблокировать", 14, 96, 160, false, Async(BlockAsync));
            Btn(a, "Разблокировать", 184, 96, 170, false, Async(UnblockAsync));
            Btn(a, "Сбросить пароль", 14, 146, 200, false, Async(ResetPasswordAsync));
            Btn(a, "Удалить", 224, 146, 130, false, Async(DeleteAsync));
            Lbl(a, "Удалить можно только сотрудника, не участвовавшего в обработке данных; иначе заблокируйте запись.", 14, 196, 345, false, Muted, 60);

            // --- роли и права ---
            Lbl(tr, "Роли", 14, 14, 300, true);
            _roles = new ListBox { Left = 14, Top = 42, Width = 300, Height = 260 };
            _roles.SelectedIndexChanged += (s, e) => ShowRights();
            tr.Controls.Add(_roles);
            Lbl(tr, "Права выбранной роли", 340, 14, 400, true);
            _rights = new CheckedListBox { Left = 340, Top = 42, Width = 520, Height = 260, CheckOnClick = true };
            foreach (var p in Permissions.All) _rights.Items.Add(p);
            tr.Controls.Add(_rights);
            Btn(tr, "Создать роль", 14, 320, 180, false, Async(CreateRoleAsync));
            Btn(tr, "Сохранить права", 340, 320, 200, true, Async(SaveRightsAsync));
            Lbl(tr, "Изменение прав применяется ко всем сотрудникам роли сразу: сервисы проверяют право при каждом действии.", 14, 372, 960, false, Muted);

            Btn(this, "Мониторинг", 20, 610, 140, false, (s, e) => new MonitoringForm().Show());
            Btn(this, "Резервное копирование", 170, 610, 220, false, (s, e) => new BackupForm().Show());
            Btn(this, "Инциденты и журнал аудита", 400, 610, 260, false, (s, e) => new IncidentsAuditForm().Show());
            Btn(this, "Выйти", 940, 610, 100, false, (s, e) => Navigator.Logout());

            LoadOnShown(LoadAsync);
        }

        private int AdminId => AppSession.User.UserId;

        private async Task LoadAsync()
        {
            _list = await AppServices.It.ListStaffAsync(AdminId);
            _staff.Rows.Clear();
            foreach (var a in _list) AddRow(_staff, a.AdminId, a.Email, a.FullName, a.Role, a.Status, D(a.CreatedDate));

            _roleInfo = await AppServices.It.ListRolesAsync(AdminId);
            int selected = Math.Max(0, _roles.SelectedIndex);
            _roles.Items.Clear();
            _role.Items.Clear();
            foreach (var r in _roleInfo)
            {
                _roles.Items.Add($"{r.Role.Name} ({r.StaffCount})");
                _role.Items.Add(r.Role.Name);
            }
            if (_roleInfo.Count > 0) { _roles.SelectedIndex = Math.Min(selected, _roleInfo.Count - 1); _role.SelectedIndex = 0; }
        }

        private Administrator Current() => _list.FirstOrDefault(a => a.AdminId == SelectedTag<int>(_staff));

        private void ShowRights()
        {
            if (_roles.SelectedIndex < 0 || _roles.SelectedIndex >= _roleInfo.Count) return;
            var r = _roleInfo[_roles.SelectedIndex];
            for (int i = 0; i < _rights.Items.Count; i++) _rights.SetItemChecked(i, r.Permissions.Contains((string)_rights.Items[i]));
        }

        private async Task CreateAsync()
        {
            await AppServices.It.CreateStaffAsync(AdminId, _email.Text, _fullName.Text, (string)_role.SelectedItem, _password.Text);
            Info("Учётная запись создана. Передайте сотруднику временный пароль.");
            _email.Clear(); _fullName.Clear(); _password.Clear();
            await LoadAsync();
        }

        private async Task BlockAsync()
        {
            var a = Current() ?? throw new BusinessException("Выберите сотрудника.");
            await AppServices.It.SetStaffBlockedAsync(AdminId, a.AdminId, true, (string)_blockReason.SelectedItem);
            await LoadAsync();
        }

        private async Task UnblockAsync()
        {
            var a = Current() ?? throw new BusinessException("Выберите сотрудника.");
            await AppServices.It.SetStaffBlockedAsync(AdminId, a.AdminId, false, null);
            await LoadAsync();
        }

        private async Task ResetPasswordAsync()
        {
            var a = Current() ?? throw new BusinessException("Выберите сотрудника.");
            if (!Confirm($"Сбросить пароль сотрудника {a.FullName}?")) return;
            var temp = await AppServices.It.ResetStaffPasswordAsync(AdminId, a.AdminId);
            Info($"Временный пароль: {temp}\nПередайте его сотруднику и попросите сменить пароль.");
        }

        private async Task DeleteAsync()
        {
            var a = Current() ?? throw new BusinessException("Выберите сотрудника.");
            if (!Confirm($"Удалить учётную запись «{a.FullName}»? Действие нельзя отменить.")) return;
            await AppServices.It.DeleteStaffAsync(AdminId, a.AdminId);
            await LoadAsync();
        }

        private async Task CreateRoleAsync()
        {
            var name = Prompt("Новая роль", "Название роли:");
            if (string.IsNullOrWhiteSpace(name)) return;
            await AppServices.It.CreateRoleAsync(AdminId, name.Trim(), null);
            await LoadAsync();
        }

        private async Task SaveRightsAsync()
        {
            if (_roles.SelectedIndex < 0) throw new BusinessException("Выберите роль.");
            var checkedRights = _rights.CheckedItems.Cast<string>().ToList();
            await AppServices.It.SaveRolePermissionsAsync(AdminId, _roleInfo[_roles.SelectedIndex].Role.RoleId, checkedRights);
            Info("Права роли сохранены.");
            await LoadAsync();
        }
    }
}
