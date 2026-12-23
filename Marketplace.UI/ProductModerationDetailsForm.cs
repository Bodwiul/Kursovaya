using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Marketplace.Data.Entities;

namespace Marketplace.UI
{
    /// <summary>Просмотр карточки и аудита изменений ожидающего модерации товара.</summary>
    public sealed class ProductModerationDetailsForm : BaseForm
    {
        public ProductModerationDetailsForm(Product product, List<AuditLog> changes)
            : base("Карточка товара и изменения", 1000, 680, AppSession.User.DisplayName)
        {
            Lbl(this, product.Name + " (ID " + product.ProductId + ")", 20, 72, 960, true);
            Lbl(this, "Статус: " + product.Status, 20, 102, 960, false, Muted);

            var tabs = new TabControl { Left = 20, Top = 134, Width = 960, Height = 482 };
            Controls.Add(tabs);
            var current = new TabPage("Текущая карточка");
            var history = new TabPage("Изменения продавца");
            tabs.TabPages.Add(current);
            tabs.TabPages.Add(history);

            var card = Txt(current, 12, 12, 920, multiline: true, h: 420);
            card.ReadOnly = true;
            card.Text = string.Join(Environment.NewLine, new[]
            {
                "Название: " + product.Name,
                "Продавец: " + product.Seller?.CompanyName,
                "Категория: " + product.Category?.Name,
                "Цена: " + Money(product.Price),
                "Количество: " + product.Quantity,
                "Дата обновления: " + Dt(product.UpdatedDate),
                "",
                "Описание:",
                product.Description ?? "—",
                "",
                "Характеристики:",
                product.Characteristics ?? "—",
                "",
                "Фотографии (пути или URL):",
                string.Join(Environment.NewLine, product.Photos
                    .OrderBy(p => p.SortOrder).Select(p => p.Url))
            });

            Lbl(history, changes.Count == 0
                ? "Нет записей аудита продавца после последнего решения модератора."
                : "Изменения после последнего зарегистрированного решения модератора: " + changes.Count,
                12, 10, 920, false, Muted);

            var grid = Grid(history, 12, 42, 920, 210, "Дата", "Поле", "Было", "Стало");
            var oldBox = Txt(history, 12, 285, 450, multiline: true, h: 145);
            var newBox = Txt(history, 482, 285, 450, multiline: true, h: 145);
            oldBox.ReadOnly = true;
            newBox.ReadOnly = true;
            Lbl(history, "Было (выбранная запись)", 12, 258, 450, true);
            Lbl(history, "Стало (выбранная запись)", 482, 258, 450, true);

            foreach (var a in changes)
            {
                var old = Parse(a.OldValue);
                var next = Parse(a.NewValue);
                AddRow(grid, a, Dt(a.Timestamp), FieldLabel(next.Field.Length > 0 ? next.Field : old.Field),
                    old.Value, next.Value);
            }

            void ShowSelected()
            {
                var a = grid.CurrentRow?.Tag as AuditLog;
                oldBox.Text = a == null ? "" : Parse(a.OldValue).Value;
                newBox.Text = a == null ? "" : Parse(a.NewValue).Value;
            }
            grid.SelectionChanged += (s, e) => ShowSelected();
            ShowSelected();

            Btn(this, "Закрыть", 860, 630, 120, false, (s, e) => Close());
            tabs.SelectedTab = history;
        }

        private static (string Field, string Value) Parse(string text)
        {
            text ??= "";
            int index = text.IndexOf(": ", StringComparison.Ordinal);
            return index < 0 ? ("", text) : (text.Substring(0, index), text.Substring(index + 2));
        }

        private static string FieldLabel(string name)
        {
            if (name.StartsWith("Photo[", StringComparison.Ordinal)) return "Фото " + name.Substring(6).TrimEnd(']');
            return name switch
            {
                "Name" => "Название",
                "Description" => "Описание",
                "Characteristics" => "Характеристики",
                "Price" => "Цена",
                "Quantity" => "Количество",
                "CategoryId" => "ID категории",
                "Status" => "Статус",
                _ => name
            };
        }
    }
}
