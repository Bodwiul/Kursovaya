using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Services;
using Marketplace.Services.Models;

namespace Marketplace.UI
{
    /// <summary>Ф24. Обработка жалоб покупателей на продавцов (Complaint).</summary>
    public class AdminComplaintsForm : BaseForm
    {
        private readonly DataGridView _grid;
        private readonly Label _title, _text, _state;
        private readonly RadioButton _forBuyer, _forSeller, _info, _toSupport;
        private readonly TextBox _comment;
        private List<ComplaintRow> _rows = new List<ComplaintRow>();

        public AdminComplaintsForm() : base("Панель администратора — Жалобы", 1060, 700, AppSession.User.DisplayName)
        {
            _grid = Grid(this, 20, 74, 1020, 170, "№", "Заказ", "Покупатель", "Продавец", "Статус", "Дата");
            _grid.SelectionChanged += (s, e) => ShowDetails();

            var d = Group(this, "Жалоба", 20, 258, 1020, 380);
            _title = Lbl(d, "Выберите жалобу", 14, 28, 990, true);
            _text = Lbl(d, "", 14, 54, 990, false, null, 50);
            _state = Lbl(d, "", 14, 106, 990, false, Muted);

            Lbl(d, "Решение", 14, 138, 300, true);
            _forBuyer = Rad(d, "В пользу покупателя (возврат средств или компенсация)", 14, 166, 560, true);
            _forSeller = Rad(d, "В пользу продавца (отказать в удовлетворении)", 14, 194, 560);
            _info = Rad(d, "Запросить дополнительные материалы у сторон", 14, 222, 560);
            _toSupport = Rad(d, "Передать в службу поддержки", 14, 250, 560);

            Lbl(d, "Комментарий к решению *", 600, 138, 400);
            _comment = Txt(d, 600, 166, 400, "Обоснование для сторон", false, true, 100);
            Lbl(d, "Обе стороны будут уведомлены о решении.", 14, 296, 560, false, Muted);
            Btn(d, "Сохранить решение", 600, 280, 200, true, Async(DecideAsync), 38);

            Btn(this, "Закрыть", 20, 650, 120, false, (s, e) => Close());
            LoadOnShown(LoadAsync);
        }

        private async Task LoadAsync()
        {
            _rows = await AppServices.Admin.ListComplaintsAsync(AppSession.User.UserId);
            _grid.Rows.Clear();
            foreach (var r in _rows)
                AddRow(_grid, r.Complaint.ComplaintId, "C-" + r.Complaint.ComplaintId, r.Complaint.OrderId, r.BuyerName, r.SellerName,
                       r.Complaint.Status, D(r.Complaint.CreatedDate));
            ShowDetails();
        }

        private ComplaintRow Current() => _rows.FirstOrDefault(r => r.Complaint.ComplaintId == SelectedTag<int>(_grid));

        private void ShowDetails()
        {
            var r = Current();
            if (r == null) { _title.Text = "Выберите жалобу"; _text.Text = ""; _state.Text = ""; return; }
            _title.Text = $"Жалоба C-{r.Complaint.ComplaintId}: {r.BuyerName} на {r.SellerName}, заказ № {r.Complaint.OrderId}";
            _text.Text = r.Complaint.Text;
            _state.Text = string.IsNullOrEmpty(r.Complaint.Decision) ? "Решение ещё не принято" : "Решение: " + r.Complaint.Decision;
        }

        private async Task DecideAsync()
        {
            var r = Current() ?? throw new BusinessException("Выберите жалобу.");
            string decision = _forBuyer.Checked ? AdminService.DecisionForBuyer
                : _forSeller.Checked ? AdminService.DecisionForSeller
                : _info.Checked ? AdminService.DecisionRequestInfo : AdminService.DecisionToSupport;
            await AppServices.Admin.DecideComplaintAsync(AppSession.User.UserId, r.Complaint.ComplaintId, decision, _comment.Text);
            Info("Решение сохранено, стороны уведомлены.");
            _comment.Clear();
            await LoadAsync();
        }
    }
}
