using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Services;

namespace Marketplace.UI
{
    /// <summary>
    /// Базовая форма: единый визуальный стиль (NFR-7, NFR-2).
    /// Вспомогательные методы Card/Lbl/Grid/Btn автоматически подгоняют шрифт и показывают подсказки,
    /// чтобы длинные значения (в т.ч. суммы) не обрезались.
    /// </summary>
    public class BaseForm : Form
    {
        // ---------- палитра ----------
        protected static readonly Color Primary = Color.FromArgb(37, 99, 235);
        protected static readonly Color PrimaryDark = Color.FromArgb(29, 78, 216);
        protected static readonly Color PrimaryLight = Color.FromArgb(219, 234, 254);
        protected static readonly Color Danger = Color.FromArgb(220, 38, 38);
        protected static readonly Color DangerLight = Color.FromArgb(254, 226, 226);
        protected static readonly Color Success = Color.FromArgb(22, 163, 74);
        protected static readonly Color SuccessLight = Color.FromArgb(220, 252, 231);
        protected static readonly Color Muted = Color.FromArgb(100, 116, 139);
        protected static readonly Color Ink = Color.FromArgb(15, 23, 42);
        protected static readonly Color Subtle = Color.FromArgb(148, 163, 184);
        protected static readonly Color Surface = Color.FromArgb(248, 250, 252);
        protected static readonly Color Border = Color.FromArgb(226, 232, 240);

        protected Panel HeaderPanel;
        protected readonly ToolTip Tooltip = new ToolTip { InitialDelay = 350, ReshowDelay = 200 };

        public BaseForm() : this("Форма", 960, 640, null)
        {
        }

        public BaseForm(string title, int width = 960, int height = 640, string userInfo = null)
        {
            Text = "Маркетплейс — " + title;
            ClientSize = new Size(width, height);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 10F);
            BackColor = Surface;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            DoubleBuffered = true;

            HeaderPanel = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Primary };

            HeaderPanel.Controls.Add(new Label
            {
                Text = title,
                ForeColor = Color.White,
                BackColor = Primary,
                Font = new Font("Segoe UI Semibold", 15F),
                Left = 24,
                Top = 0,
                Width = width - 280,
                Height = 64,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
            });
            if (userInfo != null)
            {
                HeaderPanel.Controls.Add(new Label
                {
                    Text = userInfo,
                    ForeColor = PrimaryLight,
                    BackColor = Primary,
                    Font = new Font("Segoe UI", 9.5F),
                    Left = width - 260,
                    Top = 0,
                    Width = 236,
                    Height = 64,
                    TextAlign = ContentAlignment.MiddleRight,
                    AutoEllipsis = true,
                });
            }
            Controls.Add(HeaderPanel);
        }

        // ---------- фабричные методы ----------

        protected Label Lbl(Control p, string text, int x, int y, int w = 160, bool bold = false, Color? color = null, int h = 24)
        {
            var l = new Label
            {
                Text = text,
                Left = x,
                Top = y,
                Width = w,
                Height = h,
                AutoSize = false,
                AutoEllipsis = true,
                ForeColor = color ?? Ink,
            };
            if (bold) l.Font = new Font(Font, FontStyle.Bold);
            AttachTooltipWhenClipped(l);
            p.Controls.Add(l);
            return l;
        }

        protected TextBox Txt(Control p, int x, int y, int w, string placeholder = null,
                              bool pwd = false, bool multiline = false, int h = 28)
        {
            var t = new TextBox
            {
                Left = x,
                Top = y,
                Width = w,
                PlaceholderText = placeholder ?? "",
                UseSystemPasswordChar = pwd,
                Multiline = multiline,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10F),
            };
            if (multiline) { t.Height = h; t.ScrollBars = ScrollBars.Vertical; }
            p.Controls.Add(t);
            return t;
        }

        protected ComboBox Combo(Control p, int x, int y, int w, params string[] items)
        {
            var c = new ComboBox
            {
                Left = x,
                Top = y,
                Width = w,
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10F),
                IntegralHeight = false,
                DropDownHeight = Math.Min(280, Math.Max(60, items.Length * 26 + 8)),
            };
            c.Items.AddRange(items);
            if (items.Length > 0) c.SelectedIndex = 0;
            p.Controls.Add(c);
            return c;
        }

        protected NumericUpDown Num(Control p, int x, int y, int w, decimal min, decimal max, decimal value, int decimals = 0)
        {
            var n = new NumericUpDown
            {
                Left = x,
                Top = y,
                Width = w,
                Minimum = min,
                Maximum = max,
                Value = value,
                DecimalPlaces = decimals,
                Font = new Font("Segoe UI", 10F),
            };
            p.Controls.Add(n);
            return n;
        }

        protected CheckBox Chk(Control p, string text, int x, int y, int w = 400, bool isChecked = false)
        {
            var c = new CheckBox { Text = text, Left = x, Top = y, Width = w, Checked = isChecked, ForeColor = Ink };
            p.Controls.Add(c);
            return c;
        }

        protected RadioButton Rad(Control p, string text, int x, int y, int w = 300, bool isChecked = false)
        {
            var r = new RadioButton { Text = text, Left = x, Top = y, Width = w, Checked = isChecked, ForeColor = Ink };
            p.Controls.Add(r);
            return r;
        }

        protected Button Btn(Control p, string text, int x, int y, int w, bool primary = true,
                             EventHandler onClick = null, int h = 36)
        {
            var b = new Button
            {
                Text = text,
                Left = x,
                Top = y,
                Width = w,
                Height = h,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Semibold", 10F),
                UseVisualStyleBackColor = false,
            };
            if (primary)
            {
                b.BackColor = Primary;
                b.ForeColor = Color.White;
                b.FlatAppearance.BorderSize = 0;
                b.MouseEnter += (s, e) => b.BackColor = PrimaryDark;
                b.MouseLeave += (s, e) => b.BackColor = Primary;
            }
            else
            {
                b.BackColor = Color.White;
                b.ForeColor = Ink;
                b.FlatAppearance.BorderColor = Border;
                b.FlatAppearance.BorderSize = 1;
                b.MouseEnter += (s, e) => { b.BackColor = Surface; b.FlatAppearance.BorderColor = Subtle; };
                b.MouseLeave += (s, e) => { b.BackColor = Color.White; b.FlatAppearance.BorderColor = Border; };
            }
            if (onClick != null) b.Click += onClick;
            p.Controls.Add(b);
            return b;
        }

        protected DataGridView Grid(Control p, int x, int y, int w, int h, params string[] cols)
        {
            var g = new DataGridView
            {
                Left = x,
                Top = y,
                Width = w,
                Height = h,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                RowHeadersVisible = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = 36,
                RowTemplate = { Height = 32 },
                GridColor = Border,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
                AllowUserToResizeRows = false,
                AutoGenerateColumns = false,
                ShowCellToolTips = true,
                Font = new Font("Segoe UI", 9.5F),
            };
            g.ColumnHeadersDefaultCellStyle.BackColor = Surface;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Ink;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9.5F);
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Surface;
            g.ColumnHeadersDefaultCellStyle.SelectionForeColor = Ink;
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
            g.DefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
            g.DefaultCellStyle.SelectionBackColor = PrimaryLight;
            g.DefaultCellStyle.SelectionForeColor = Ink;
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 251, 253);

            foreach (var c in cols)
            {
                var col = new DataGridViewTextBoxColumn
                {
                    Name = c,
                    HeaderText = c,
                    SortMode = DataGridViewColumnSortMode.NotSortable,
                    MinimumWidth = 60,
                    FillWeight = WeightFor(c),
                };
                if (IsNumberColumn(c))
                {
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    col.DefaultCellStyle.Padding = new Padding(8, 0, 12, 0);
                }
                else
                {
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
                }
                g.Columns.Add(col);
            }

            // Подсказка при наведении на обрезанную ячейку (актуально для названий товаров, компаний и т.п.)
            g.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.Value == null) return;
                var cell = g.Rows[e.RowIndex].Cells[e.ColumnIndex];
                var text = e.Value.ToString();
                var needed = TextRenderer.MeasureText(text, cell.InheritedStyle.Font).Width + 4;
                cell.ToolTipText = needed > cell.Size.Width ? text : "";
            };

            p.Controls.Add(g);
            return g;
        }

        /// <summary>Относительные ширины колонок: текстовые шире, числовые уже, цены — средние.</summary>
        private static int WeightFor(string header)
        {
            var h = (header ?? "").ToLowerInvariant();
            if (h.Contains("название") || h.Contains("товар") || h.Contains("имя") || h.Contains("описание") ||
                h.Contains("компания") || h.Contains("покупатель") || h.Contains("продавец") ||
                h.Contains("сообщение") || h.Contains("текст") || h.Contains("email") || h.Contains("адрес") ||
                h.Contains("критерии") || h.Contains("ответ") || h.Contains("причина"))
                return 240;
            if (h == "id" || h == "№" || h.StartsWith("id ") || h.Contains("№ "))
                return 60;
            if (h.Contains("дата") || h.Contains("время") || h.Contains("статус") || h.Contains("тип") || h.Contains("роль"))
                return 110;
            if (h.Contains("цена") || h.Contains("сумма") || h.Contains("стоимость") ||
                h.Contains("выручка") || h.Contains("доход") || h.Contains("к оплате"))
                return 130;
            return 100;
        }

        private static bool IsNumberColumn(string header)
        {
            var h = (header ?? "").ToLowerInvariant();
            return h.Contains("цена") || h.Contains("сумма") || h.Contains("стоимость") ||
                   h.Contains("выручка") || h.Contains("доход") || h.Contains("оценка") ||
                   h.Contains("всего") || h.Contains("кол-во") || h.Contains("количество") ||
                   h.Contains("остаток") || h.Contains("заказов") || h.Contains("возвратов");
        }

        protected GroupBox Group(Control p, string title, int x, int y, int w, int h)
        {
            var g = new GroupBox
            {
                Text = title,
                Left = x,
                Top = y,
                Width = w,
                Height = h,
                ForeColor = Ink,
                BackColor = Color.White,
            };
            p.Controls.Add(g);
            return g;
        }

        /// <summary>
        /// Карточка метрики: узкая цветная полоса слева, заголовок и значение.
        /// Значение автоматически уменьшает шрифт, чтобы целиком уместиться в карточке —
        /// это и решает проблему «обрезанных цен» на дашбордах.
        /// </summary>
        protected Panel Card(Control p, int x, int y, int w, int h, string title, string value, Color accent)
        {
            var card = new Panel { Left = x, Top = y, Width = w, Height = h, BackColor = Color.White };
            card.Paint += (s, e) =>
            {
                using var border = new Pen(Border, 1);
                e.Graphics.DrawRectangle(border, 0, 0, card.Width - 1, card.Height - 1);
            };

            card.Controls.Add(new Panel { Left = 0, Top = 0, Width = 5, Height = h, BackColor = accent });

            var titleLbl = new Label
            {
                Name = "CardTitle",
                Text = title,
                Left = 16,
                Top = 8,
                Width = w - 24,
                Height = 22,
                ForeColor = Muted,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 9.5F),
                AutoEllipsis = true,
            };
            AttachTooltipWhenClipped(titleLbl);

            var valueLbl = new Label
            {
                Name = "CardValue",
                Text = value,
                Left = 16,
                Top = 32,
                Width = w - 24,
                Height = h - 40,
                ForeColor = Ink,
                BackColor = Color.White,
                TextAlign = ContentAlignment.TopLeft,
                AutoSize = false,
            };
            AutoFitFont(valueLbl);

            card.Controls.Add(titleLbl);
            card.Controls.Add(valueLbl);
            p.Controls.Add(card);
            return card;
        }

        protected Panel Placeholder(Control p, int x, int y, int w, int h, string caption)
        {
            var c = new Panel { Left = x, Top = y, Width = w, Height = h, BackColor = Color.FromArgb(226, 232, 240) };
            c.Controls.Add(new Label
            {
                Text = caption,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Muted
            });
            p.Controls.Add(c);
            return c;
        }

        // ---------- периоды / диаграммы / выгрузка ----------

        protected class PeriodControls
        {
            public ComboBox Period;
            public ComboBox Category;
            public CheckBox Compare;
            public string PeriodName => (string)Period.SelectedItem;
        }

        protected PeriodControls PeriodBar(Control p, int x, int y, bool category, bool compare, Func<Task> onApply, Func<Task> onExport)
        {
            var c = new PeriodControls();
            Lbl(p, "Период", x, y + 4, 60);
            c.Period = Combo(p, x + 62, y, 130, "День", "Неделя", "Месяц", "Квартал", "Год");
            c.Period.SelectedIndex = 2;
            x += 210;
            if (category)
            {
                Lbl(p, "Категория", x, y + 4, 80);
                c.Category = Combo(p, x + 82, y, 170, "Все категории");
                x += 270;
            }
            if (compare)
            {
                c.Compare = Chk(p, "Сравнить периоды", x, y + 2, 170);
                x += 180;
            }
            Btn(p, "Применить", x, y - 2, 100, true, Async(onApply), 32);
            if (onExport != null) Btn(p, "Excel (CSV)", x + 108, y - 2, 110, false, Async(onExport), 32);
            return c;
        }

        protected BarChartPanel Bars(Control p, int x, int y, int w, int h, Color? color = null)
        {
            var chart = new BarChartPanel { Left = x, Top = y, Width = w, Height = h };
            if (color.HasValue) chart.BarColor = color.Value;
            p.Controls.Add(chart);
            return chart;
        }

        protected void SaveCsv(string defaultName, string[] headers, IEnumerable<string[]> rows)
        {
            using var dlg = new SaveFileDialog { Filter = "CSV для Excel (*.csv)|*.csv", FileName = defaultName + ".csv" };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            CsvExporter.Save(dlg.FileName, headers, rows);
            Info("Файл сохранён: " + dlg.FileName);
        }

        // ---------- диалоги ----------

        protected string Prompt(string title, string label, string initial = "")
        {
            using var dlg = new Form
            {
                Text = title,
                ClientSize = new Size(480, 170),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                Font = Font
            };
            dlg.Controls.Add(new Label { Text = label, Left = 12, Top = 12, Width = 456, Height = 22 });
            var box = new TextBox { Left = 12, Top = 38, Width = 456, Height = 70, Multiline = true, Text = initial, ScrollBars = ScrollBars.Vertical };
            var ok = new Button { Text = "OK", Left = 280, Top = 124, Width = 90, DialogResult = DialogResult.OK };
            var cancel = new Button { Text = "Отмена", Left = 378, Top = 124, Width = 90, DialogResult = DialogResult.Cancel };
            dlg.Controls.Add(box); dlg.Controls.Add(ok); dlg.Controls.Add(cancel);
            dlg.AcceptButton = ok; dlg.CancelButton = cancel;
            return dlg.ShowDialog(this) == DialogResult.OK ? box.Text : null;
        }

        protected int Pick(string title, IList<string> items)
        {
            using var dlg = new Form
            {
                Text = title,
                ClientSize = new Size(440, 260),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                Font = Font
            };
            var list = new ListBox { Left = 12, Top = 12, Width = 416, Height = 190 };
            foreach (var item in items) list.Items.Add(item);
            if (items.Count > 0) list.SelectedIndex = 0;
            var ok = new Button { Text = "Выбрать", Left = 228, Top = 214, Width = 96, DialogResult = DialogResult.OK };
            var cancel = new Button { Text = "Отмена", Left = 332, Top = 214, Width = 96, DialogResult = DialogResult.Cancel };
            dlg.Controls.Add(list); dlg.Controls.Add(ok); dlg.Controls.Add(cancel);
            dlg.AcceptButton = ok; dlg.CancelButton = cancel;
            return dlg.ShowDialog(this) == DialogResult.OK ? list.SelectedIndex : -1;
        }

        protected string[] PickImages()
        {
            using var dlg = new OpenFileDialog
            {
                Title = "Выберите изображения",
                Multiselect = true,
                Filter = "Изображения (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png"
            };
            return dlg.ShowDialog(this) == DialogResult.OK ? dlg.FileNames : new string[0];
        }

        protected bool Confirm(string message) =>
            MessageBox.Show(message, "Маркетплейс", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

        protected void Info(string message) =>
            MessageBox.Show(message, "Маркетплейс", MessageBoxButtons.OK, MessageBoxIcon.Information);

        protected void Warn(string message) =>
            MessageBox.Show(message, "Маркетплейс", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        // ---------- помощники ----------

        private static readonly CultureInfo Ru = new CultureInfo("ru-RU");

        protected static string Money(decimal value) =>
            value == decimal.Truncate(value) ? value.ToString("N0", Ru) + " ₽" : value.ToString("N2", Ru) + " ₽";

        protected static string Dt(DateTime? value) => value.HasValue ? value.Value.ToString("dd.MM.yyyy HH:mm") : "—";

        protected static string D(DateTime? value) => value.HasValue ? value.Value.ToString("dd.MM.yyyy") : "—";

        protected async Task SafeAsync(Func<Task> action)
        {
            try
            {
                await action();
            }
            catch (BusinessException ex)
            {
                Warn(ex.Message);
            }
            catch (Exception ex)
            {
                AppLogger.Error(ex);
                MessageBox.Show(
                    "Не удалось выполнить операцию. Проверьте подключение к базе данных и повторите попытку. " +
                    "Подробности записаны в журнал приложения.",
                    "Маркетплейс", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        protected EventHandler Async(Func<Task> action) => async (s, e) => await SafeAsync(action);

        protected void LoadOnShown(Func<Task> load) => Shown += async (s, e) => await SafeAsync(load);

        protected static int AddRow(DataGridView grid, object tag, params object[] values)
        {
            int index = grid.Rows.Add(values);
            grid.Rows[index].Tag = tag;
            return index;
        }

        protected static T SelectedTag<T>(DataGridView grid)
        {
            if (grid.CurrentRow != null && grid.CurrentRow.Tag is T value) return value;
            return default;
        }

        /// <summary>Устанавливает значение карточки и заново подгоняет шрифт под ширину.</summary>
        protected static void SetCard(Panel card, string value)
        {
            var lbl = card.Controls.Find("CardValue", false).FirstOrDefault() as Label;
            if (lbl == null) return;
            lbl.Text = value;
            AutoFitFont(lbl);
        }
        protected static void SetCardTitle(Panel card, string title)
        {
            var lbl = card.Controls.Find("CardTitle", false).FirstOrDefault() as Label;
            if (lbl == null) return;
            lbl.Text = title;
            lbl.Tag = null; // сбросим кеш подсказки
        }

        protected static void SetColumns(DataGridView grid, params string[] headers)
        {
            grid.Columns.Clear();
            grid.Rows.Clear();
            foreach (var h in headers)
                grid.Columns.Add(new DataGridViewTextBoxColumn { Name = h, HeaderText = h, FillWeight = 100 });
        }

        // ---------- приватное ----------

        /// <summary>Подбирает максимальный размер шрифта, при котором текст полностью помещается в Label.</summary>
        private static void AutoFitFont(Label lbl)
        {
            if (lbl == null) return;
            const float maxSize = 18F, minSize = 9F, step = 0.5F;
            float size = maxSize;
            Font font = new Font("Segoe UI Semibold", size);
            var flags = TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
            while (size > minSize &&
                   TextRenderer.MeasureText(lbl.Text ?? "", font, new Size(int.MaxValue, int.MaxValue), flags).Width > lbl.Width - 2)
            {
                size -= step;
                font.Dispose();
                font = new Font("Segoe UI Semibold", size);
            }
            lbl.Font = font;
        }

        /// <summary>На MouseEnter проверяет, обрезан ли текст, и при необходимости показывает подсказку.</summary>
        private void AttachTooltipWhenClipped(Label l)
        {
            l.MouseEnter += (s, e) =>
            {
                if (string.IsNullOrEmpty(l.Text)) return;
                var need = TextRenderer.MeasureText(l.Text, l.Font).Width;
                if (need > l.Width) Tooltip.SetToolTip(l, l.Text);
                else Tooltip.SetToolTip(l, "");
            };
        }
    }
}