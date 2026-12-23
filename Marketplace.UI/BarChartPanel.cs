using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using Marketplace.Services.Models;

namespace Marketplace.UI
{
    /// <summary>Столбчатая диаграмма (GDI+): рамка, горизонтальная сетка, градиентные столбцы, подписи.</summary>
    public class BarChartPanel : Panel
    {
        private string _title = "";
        private string[] _labels = new string[0];
        private double[] _values = new double[0];

        public Color BarColor { get; set; } = Color.FromArgb(37, 99, 235);
        public Color BarColorTop { get; set; } = Color.FromArgb(147, 197, 253);

        public BarChartPanel()
        {
            DoubleBuffered = true;
            BackColor = Color.White;
            Padding = new Padding(1);
        }

        public void SetData(string title, string[] labels, double[] values)
        {
            _title = title ?? "";
            _labels = labels ?? new string[0];
            _values = values ?? new double[0];
            Invalidate();
        }

        public void SetSeries(Series series) => SetData(series?.Title, series?.Labels, series?.Values);

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (var border = new Pen(Color.FromArgb(226, 232, 240), 1))
                g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);

            using var titleFont = new Font("Segoe UI Semibold", 11F);
            using var small = new Font("Segoe UI", 8.5F);
            using var ink = new SolidBrush(Color.FromArgb(15, 23, 42));
            using var muted = new SolidBrush(Color.FromArgb(100, 116, 139));
            using var gridPen = new Pen(Color.FromArgb(241, 245, 249), 1);
            using var center = new StringFormat { Alignment = StringAlignment.Center };

            g.DrawString(_title, titleFont, ink, 16, 12);

            int n = Math.Min(_values.Length, _labels.Length);
            if (n == 0)
            {
                g.DrawString("Нет данных за выбранный период", small, muted, 16, Height / 2f);
                return;
            }

            double max = 0;
            for (int i = 0; i < n; i++) if (_values[i] > max) max = _values[i];
            if (max <= 0) max = 1;

            int left = 20, top = 52, right = 16, bottom = 34;
            int cw = Width - left - right, ch = Height - top - bottom;
            int slot = Math.Max(1, cw / n);
            int bw = Math.Max(8, (int)(slot * 0.6));

            for (int k = 0; k <= 4; k++)
            {
                int y = top + ch * k / 4;
                g.DrawLine(gridPen, left, y, left + cw, y);
            }

            var ru = new CultureInfo("ru-RU");
            for (int i = 0; i < n; i++)
            {
                int bh = (int)(ch * _values[i] / max);
                int bx = left + i * slot + (slot - bw) / 2;
                int by = top + ch - bh;
                var rect = new Rectangle(bx, by, bw, bh);

                using (var barBrush = new LinearGradientBrush(
                    new Rectangle(rect.X, rect.Y - 1, rect.Width, rect.Height + 2),
                    BarColorTop, BarColor, LinearGradientMode.Vertical))
                {
                    g.FillRectangle(barBrush, rect);
                }

                var valText = _values[i].ToString("0.#", ru);
                g.DrawString(valText, small, ink, new RectangleF(left + i * slot, by - 18, slot, 18), center);
                g.DrawString(_labels[i], small, muted, new RectangleF(left + i * slot, top + ch + 6, slot, 22), center);
            }
        }
    }
}