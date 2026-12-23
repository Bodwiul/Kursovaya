using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Data.Entities;
using Marketplace.Services;

namespace Marketplace.UI
{
    /// <summary>Ф38. Резервное копирование базы данных (NFR-10): запуск BACKUP DATABASE, история, проверка копий, расписание.</summary>
    public class BackupForm : BaseForm
    {
        private readonly ComboBox _frequency;
        private readonly DateTimePicker _time;
        private readonly TextBox _folder;
        private readonly DataGridView _grid;
        private List<BackupRecord> _list = new List<BackupRecord>();

        public BackupForm() : base("ИТ-администратор — Резервное копирование", 1000, 680, AppSession.User.DisplayName)
        {
            var o = Group(this, "Что копируется", 20, 70, 300, 150);
            Lbl(o, "Полная резервная копия базы данных, включая журнал аудита.", 14, 30, 270, false, null, 50);
            Lbl(o, "Папка для копий", 14, 84, 270);
            _folder = Txt(o, 14, 108, 270, "");
            _folder.Text = ItService.DefaultBackupFolder;

            var s = Group(this, "Расписание", 340, 70, 640, 150);
            Lbl(s, "Периодичность", 14, 30, 200);
            _frequency = Combo(s, 14, 56, 240, "Ежедневно", "Еженедельно", "Только вручную");
            Lbl(s, "Время запуска", 280, 30, 200);
            _time = new DateTimePicker { Left = 280, Top = 56, Width = 140, Format = DateTimePickerFormat.Time, ShowUpDown = true };
            s.Controls.Add(_time);
            Btn(s, "Сохранить расписание", 14, 100, 220, false, Async(SaveScheduleAsync), 34);
            Lbl(s, "Автоматическое копирование выполняет SQL Server Agent.\nЕженедельное — по понедельникам.", 250, 100, 380, false, Muted, 44);

            Lbl(this, "История резервных копий", 20, 236, 400, true);
            _grid = Grid(this, 20, 264, 960, 220, "Дата и время", "Объекты", "Размер", "Статус", "Целостность", "Сообщение");

            Btn(this, "Запустить копирование", 20, 504, 230, true, Async(RunAsync), 38);
            Btn(this, "Проверить целостность", 260, 504, 230, false, Async(() => VerifyAsync(false)), 38);
            Btn(this, "Проверить восстановление", 500, 504, 250, false, Async(() => VerifyAsync(true)), 38);
            Btn(this, "Закрыть", 860, 610, 120, false, (x, y) => Close());
            LoadOnShown(LoadAsync);
        }

        private int AdminId => AppSession.User.UserId;

        private async Task LoadAsync()
        {
            var settings = await AppServices.It.GetBackupSettingsAsync(AdminId);
            if (settings.TryGetValue(SettingKeys.BackupFrequency, out var f)) _frequency.SelectedItem = f;
            if (settings.TryGetValue(SettingKeys.BackupTime, out var t) && TimeSpan.TryParse(t, out var ts))
                _time.Value = DateTime.Today.Add(ts);

            _list = await AppServices.It.ListBackupsAsync(AdminId);
            _grid.Rows.Clear();
            foreach (var b in _list)
                AddRow(_grid, b.BackupId, Dt(b.StartedAt), b.Objects, b.SizeBytes > 0 ? (b.SizeBytes / 1024.0 / 1024.0).ToString("0.0") + " МБ" : "—",
                       b.Status, b.IntegrityChecked ? "Проверена" : "Не проверена", b.Message);
        }

        private async Task SaveScheduleAsync()
        {
            await AppServices.It.SaveBackupSettingsAsync(AdminId, (string)_frequency.SelectedItem, _time.Value.ToString("HH:mm"));
            Info("Расписание резервного копирования сохранено.");
        }

        private async Task RunAsync()
        {
            Cursor = Cursors.WaitCursor;
            try
            {
                var record = await AppServices.It.RunBackupAsync(AdminId, _folder.Text);
                if (record.Status == BackupStatus.Success) Info("Резервная копия создана:\n" + record.FilePath);
                else Warn(record.Message + "\n\nПроверьте, что у службы SQL Server есть право записи в выбранную папку.");
            }
            finally { Cursor = Cursors.Default; }
            await LoadAsync();
        }

        private async Task VerifyAsync(bool headerOnly)
        {
            var id = SelectedTag<int>(_grid);
            if (id == 0) throw new BusinessException("Выберите резервную копию в списке.");
            Info(await AppServices.It.VerifyBackupAsync(AdminId, id, headerOnly));
            await LoadAsync();
        }
    }
}
