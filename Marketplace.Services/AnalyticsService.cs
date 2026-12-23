using Marketplace.Data.Entities;
using Marketplace.Data.Repositories;
using Marketplace.Services.Models;

namespace Marketplace.Services;

/// <summary>Аналитика продавца, владельца платформы и отчёты администратора (FE-9, FE-10).</summary>
public class AnalyticsService
{
    private readonly IUnitOfWorkFactory _factory;

    public AnalyticsService(IUnitOfWorkFactory factory)
    {
        _factory = factory;
    }

    // ---------- продавец ----------

    public async Task<SellerAnalytics> GetSellerAnalyticsAsync(int sellerId, string period, int? categoryId)
    {
        var (from, to) = PeriodHelper.Resolve(period);
        var (pFrom, pTo) = PeriodHelper.Previous(from, to);
        await using var uow = _factory.Create();

        var lines = await uow.Analytics.GetSaleLinesAsync(from, to, sellerId, categoryId);
        var prev = await uow.Analytics.GetSaleLinesAsync(pFrom, pTo, sellerId, categoryId);
        var returns = await uow.Analytics.GetReturnLinesAsync(from, to, sellerId, categoryId);

        var orders = lines.Select(l => l.OrderId).Distinct().Count();
        var revenue = lines.Sum(l => l.Amount);
        var buckets = PeriodHelper.Buckets(from, to);

        return new SellerAnalytics
        {
            Orders = orders,
            Revenue = revenue,
            AverageCheck = orders == 0 ? 0 : Math.Round(revenue / orders, 2),
            Returns = returns.Count,
            PreviousOrders = prev.Select(l => l.OrderId).Distinct().Count(),
            PreviousRevenue = prev.Sum(l => l.Amount),
            RevenueSeries = new Series
            {
                Title = "Выручка по интервалам, тыс. ₽",
                Labels = buckets.Select(b => b.Label).ToArray(),
                Values = buckets.Select(b => (double)lines.Where(l => l.OrderDate >= b.Start && l.OrderDate < b.End).Sum(l => l.Amount) / 1000).ToArray()
            },
            ReturnsSeries = new Series
            {
                Title = "Возвраты по интервалам, шт.",
                Labels = buckets.Select(b => b.Label).ToArray(),
                Values = buckets.Select(b => (double)returns.Count(r => r.ReturnDate >= b.Start && r.ReturnDate < b.End)).ToArray()
            },
            Popular = lines.GroupBy(l => new { l.ProductId, l.ProductName }).Select(g => new PopularRow
            {
                Name = g.Key.ProductName, Quantity = g.Sum(x => x.Quantity), Revenue = g.Sum(x => x.Amount),
                Returns = returns.Count(r => r.ProductId == g.Key.ProductId)
            }).OrderByDescending(r => r.Revenue).Take(10).ToList()
        };
    }

    // ---------- владелец ----------

    public async Task<OwnerDashboard> GetOwnerDashboardAsync(int adminId, string period)
    {
        var (from, to) = PeriodHelper.Resolve(period);
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ViewReports);

        var commissionPercent = await GetCommissionPercentAsync(uow);
        var lines = await uow.Analytics.GetSaleLinesAsync(from, to, null, null);
        var returns = await uow.Analytics.GetReturnLinesAsync(from, to, null, null);
        var orders = lines.Select(l => l.OrderId).Distinct().Count();
        var turnover = OrdersTotal(lines);

        var months = PeriodHelper.LastMonths(6);
        var monthLines = await uow.Analytics.GetSaleLinesAsync(months.First().Start, months.Last().End, null, null);
        var monthReturns = await uow.Analytics.GetReturnLinesAsync(months.First().Start, months.Last().End, null, null);

        return new OwnerDashboard
        {
            Turnover = turnover,
            Orders = orders,
            ActiveUsers = await uow.Analytics.CountDistinctLoginsAsync(from, to),
            Commission = Math.Round(turnover * commissionPercent / 100m, 2),
            ReturnsSharePercent = orders == 0 ? 0 : Math.Round(returns.Count * 100m / orders, 1),
            TurnoverByMonth = new Series
            {
                Title = "Оборот по месяцам, тыс. ₽",
                Labels = months.Select(m => m.Label).ToArray(),
                Values = months.Select(m => (double)OrdersTotal(monthLines.Where(l => l.OrderDate >= m.Start && l.OrderDate < m.End)) / 1000).ToArray()
            },
            ReturnsShareByMonth = new Series
            {
                Title = "Доля возвратов по месяцам, %",
                Labels = months.Select(m => m.Label).ToArray(),
                Values = months.Select(m =>
                {
                    var o = monthLines.Where(l => l.OrderDate >= m.Start && l.OrderDate < m.End).Select(l => l.OrderId).Distinct().Count();
                    var r = monthReturns.Count(x => x.ReturnDate >= m.Start && x.ReturnDate < m.End);
                    return o == 0 ? 0.0 : Math.Round(r * 100.0 / o, 1);
                }).ToArray()
            }
        };
    }

    /// <summary>Финансовые показатели платформы. Расходы в модели данных не учитываются, поэтому показаны доходы (комиссия и платы за возвраты), выплаты продавцам и возвраты покупателям.</summary>
    public async Task<FinanceData> GetFinanceAsync(int adminId, string period)
    {
        var (from, to) = PeriodHelper.Resolve(period);
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ViewReports);
        var percent = await GetCommissionPercentAsync(uow);

        FinanceRow Calc(string label, IEnumerable<SaleLine> lines, IEnumerable<ReturnLine> returns)
        {
            var turnover = OrdersTotal(lines);
            var commission = Math.Round(turnover * percent / 100m, 2);
            var completed = returns.Where(r => r.Status == ReturnStatus.Completed).ToList();
            var fees = completed.Sum(r => r.Fee);
            var refunds = completed.Sum(r => Math.Max(0, r.ItemAmount - r.Fee));
            var income = commission + fees;
            return new FinanceRow
            {
                Month = label, Income = income, Payouts = turnover - commission, Refunds = refunds,
                MarginPercent = turnover == 0 ? 0 : Math.Round(income * 100m / turnover, 1)
            };
        }

        var lns = await uow.Analytics.GetSaleLinesAsync(from, to, null, null);
        var rets = await uow.Analytics.GetReturnLinesAsync(from, to, null, null);
        var total = Calc("Период", lns, rets);

        var months = PeriodHelper.LastMonths(6);
        var mLines = await uow.Analytics.GetSaleLinesAsync(months.First().Start, months.Last().End, null, null);
        var mRets = await uow.Analytics.GetReturnLinesAsync(months.First().Start, months.Last().End, null, null);
        var rows = months.Select(m => Calc(m.Label,
            mLines.Where(l => l.OrderDate >= m.Start && l.OrderDate < m.End),
            mRets.Where(r => r.ReturnDate >= m.Start && r.ReturnDate < m.End))).ToList();

        return new FinanceData
        {
            Income = total.Income, Payouts = total.Payouts, Refunds = total.Refunds, MarginPercent = total.MarginPercent,
            CommissionPercent = percent, Rows = rows,
            IncomeByMonth = new Series { Title = "Доходы платформы по месяцам, тыс. ₽", Labels = rows.Select(r => r.Month).ToArray(), Values = rows.Select(r => (double)r.Income / 1000).ToArray() },
            RefundsByMonth = new Series { Title = "Возвраты покупателям по месяцам, тыс. ₽", Labels = rows.Select(r => r.Month).ToArray(), Values = rows.Select(r => (double)r.Refunds / 1000).ToArray() }
        };
    }

    // ---------- отчёты администратора ----------

    public static readonly string[] ReportTypes = { "Заказы", "Возвраты", "Активные пользователи", "Жалобы", "Заблокированные аккаунты" };

    public async Task<ReportTable> BuildReportAsync(int adminId, string type, DateTime from, DateTime to)
    {
        if (to <= from) throw new BusinessException("Конец периода должен быть позже начала.");
        if ((to - from).TotalDays > 366) throw new BusinessException("Период отчёта не должен превышать года. Сократите период.");
        var end = to.Date.AddDays(1);
        var (pFrom, pTo) = PeriodHelper.Previous(from.Date, end);
        var buckets = PeriodHelper.Buckets(from.Date, end);
        string[] labels = buckets.Select(b => b.Label).ToArray();

        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ViewReports);
        var report = new ReportTable { Title = type + " за " + from.ToString("dd.MM.yyyy") + " – " + to.ToString("dd.MM.yyyy"), Headers = new[] { "Показатель", "Значение", "Предыдущий период", "Изменение" } };

        void Row(string name, decimal cur, decimal prev, string fmt = "N0")
        {
            var ru = new System.Globalization.CultureInfo("ru-RU");
            report.Rows.Add(new[] { name, cur.ToString(fmt, ru), prev.ToString(fmt, ru), PeriodHelper.Change(cur, prev) });
        }

        switch (type)
        {
            case "Заказы":
            {
                var cur = await uow.Analytics.GetOrdersAsync(from.Date, end);
                var prev = await uow.Analytics.GetOrdersAsync(pFrom, pTo);
                bool Ok(OrderBrief o) => o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.AwaitingPayment;
                Row("Оформлено заказов", cur.Count, prev.Count);
                Row("Оплачено и выполняется", cur.Count(Ok), prev.Count(Ok));
                Row("Отменено заказов", cur.Count(o => o.Status == OrderStatus.Cancelled), prev.Count(o => o.Status == OrderStatus.Cancelled));
                Row("Средний чек, ₽", cur.Where(Ok).DefaultIfEmpty().Average(o => o?.TotalAmount ?? 0), prev.Where(Ok).DefaultIfEmpty().Average(o => o?.TotalAmount ?? 0), "N2");
                report.Chart = new Series { Title = "Заказы по интервалам, шт.", Labels = labels, Values = buckets.Select(b => (double)cur.Count(o => o.OrderDate >= b.Start && o.OrderDate < b.End)).ToArray() };
                break;
            }
            case "Возвраты":
            {
                var cur = await uow.Analytics.GetReturnLinesAsync(from.Date, end, null, null);
                var prev = await uow.Analytics.GetReturnLinesAsync(pFrom, pTo, null, null);
                Row("Оформлено возвратов", cur.Count, prev.Count);
                Row("Завершено", cur.Count(r => r.Status == ReturnStatus.Completed), prev.Count(r => r.Status == ReturnStatus.Completed));
                Row("Отклонено продавцом или поддержкой", cur.Count(r => r.Status == ReturnStatus.Rejected), prev.Count(r => r.Status == ReturnStatus.Rejected));
                Row("Обжаловано (на рассмотрении)", cur.Count(r => r.Status == ReturnStatus.Appealed), prev.Count(r => r.Status == ReturnStatus.Appealed));
                Row("Возвраты бракованных товаров", cur.Count(r => r.ReasonType == ReasonTypes.Defect), prev.Count(r => r.ReasonType == ReasonTypes.Defect));
                report.Chart = new Series { Title = "Возвраты по интервалам, шт.", Labels = labels, Values = buckets.Select(b => (double)cur.Count(r => r.ReturnDate >= b.Start && r.ReturnDate < b.End)).ToArray() };
                break;
            }
            case "Активные пользователи":
            {
                var logins = await uow.Analytics.GetLoginTimesAsync(from.Date, end);
                Row("Уникальных пользователей (входы)", await uow.Analytics.CountDistinctLoginsAsync(from.Date, end), await uow.Analytics.CountDistinctLoginsAsync(pFrom, pTo));
                Row("Всего входов", logins.Count, (await uow.Analytics.GetLoginTimesAsync(pFrom, pTo)).Count);
                Row("Новых регистраций", await uow.Analytics.CountRegistrationsAsync(from.Date, end), await uow.Analytics.CountRegistrationsAsync(pFrom, pTo));
                report.Chart = new Series { Title = "Входы по интервалам, шт.", Labels = labels, Values = buckets.Select(b => (double)logins.Count(t => t >= b.Start && t < b.End)).ToArray() };
                break;
            }
            case "Жалобы":
            {
                var cur = await uow.Analytics.GetComplaintsAsync(from.Date, end);
                var prev = await uow.Analytics.GetComplaintsAsync(pFrom, pTo);
                Row("Подано жалоб", cur.Count, prev.Count);
                Row("Решено", cur.Count(c => c.Status == ComplaintStatus.Resolved), prev.Count(c => c.Status == ComplaintStatus.Resolved));
                Row("В работе или новые", cur.Count(c => c.Status != ComplaintStatus.Resolved), prev.Count(c => c.Status != ComplaintStatus.Resolved));
                report.Chart = new Series { Title = "Жалобы по интервалам, шт.", Labels = labels, Values = buckets.Select(b => (double)cur.Count(c => c.CreatedDate >= b.Start && c.CreatedDate < b.End)).ToArray() };
                break;
            }
            case "Заблокированные аккаунты":
            {
                var blocked = await uow.Analytics.CountBlockedAsync();
                report.Headers = new[] { "Показатель", "Значение" };
                report.Rows.Add(new[] { "Покупателей заблокировано", blocked.Buyers.ToString() });
                report.Rows.Add(new[] { "Продавцов заблокировано", blocked.Sellers.ToString() });
                report.Rows.Add(new[] { "Сотрудников заблокировано", blocked.Staff.ToString() });
                report.Chart = new Series { Title = "Заблокированные аккаунты, шт.", Labels = new[] { "Покупатели", "Продавцы", "Сотрудники" }, Values = new[] { (double)blocked.Buyers, blocked.Sellers, blocked.Staff } };
                break;
            }
            default:
                throw new BusinessException("Выберите тип отчёта.");
        }
        return report;
    }

    // ---------- внутренние методы ----------

    /// <summary>Сумма заказов: у позиций одного заказа сумма заказа одинакова, учитывается один раз.</summary>
    internal static decimal OrdersTotal(IEnumerable<SaleLine> lines) =>
        lines.GroupBy(l => l.OrderId).Sum(g => g.First().OrderTotal);

    internal static async Task<decimal> GetCommissionPercentAsync(IUnitOfWork uow)
    {
        var setting = await uow.Settings.GetAsync(SettingKeys.CommissionPercent);
        return setting != null && decimal.TryParse(setting.Value, System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture, out var p) ? p : 10m;   // BR-33
    }
}
