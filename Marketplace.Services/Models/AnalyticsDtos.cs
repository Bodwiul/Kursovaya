using Marketplace.Data.Entities;

namespace Marketplace.Services.Models;

/// <summary>Диапазон дат отчёта: начало включительно, конец исключительно.</summary>
public static class PeriodHelper
{
    public static (DateTime From, DateTime To) Resolve(string name)
    {
        var to = DateTime.Now;
        int days = name switch { "День" => 1, "Неделя" => 7, "Месяц" => 30, "Квартал" => 90, "Год" => 365, _ => 30 };
        return (to.AddDays(-days), to.AddMinutes(1));
    }

    public static (DateTime From, DateTime To) Previous(DateTime from, DateTime to) => (from - (to - from), from);

    /// <summary>Разбивает период на интервалы (не более max) для столбчатых диаграмм.</summary>
    public static List<(DateTime Start, DateTime End, string Label)> Buckets(DateTime from, DateTime to, int max = 8)
    {
        var days = Math.Max(1, (int)Math.Ceiling((to - from).TotalDays));
        var step = Math.Max(1, (int)Math.Ceiling(days / (double)max));
        var list = new List<(DateTime, DateTime, string)>();
        for (var start = from.Date; start < to; start = start.AddDays(step))
            list.Add((start, start.AddDays(step), start.ToString("dd.MM")));
        return list;
    }

    /// <summary>Последние n календарных месяцев, включая текущий.</summary>
    public static List<(DateTime Start, DateTime End, string Label)> LastMonths(int n)
    {
        var first = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1).AddMonths(-(n - 1));
        var ru = new System.Globalization.CultureInfo("ru-RU");
        return Enumerable.Range(0, n).Select(i =>
        {
            var s = first.AddMonths(i);
            return (s, s.AddMonths(1), s.ToString("MMM", ru));
        }).ToList();
    }

    public static string Change(decimal current, decimal previous)
    {
        if (previous == 0) return current == 0 ? "0 %" : "новое";
        var pct = (current - previous) / previous * 100m;
        return (pct > 0 ? "+" : "") + pct.ToString("0.#", new System.Globalization.CultureInfo("ru-RU")) + " %";
    }
}

public class Series
{
    public string Title { get; set; }
    public string[] Labels { get; set; } = new string[0];
    public double[] Values { get; set; } = new double[0];
}

public class PopularRow
{
    public string Name { get; set; }
    public string Category { get; set; }
    public int Quantity { get; set; }
    public decimal Revenue { get; set; }
    public int Returns { get; set; }
}

public class SellerAnalytics
{
    public int Orders { get; set; }
    public decimal Revenue { get; set; }
    public decimal AverageCheck { get; set; }
    public int Returns { get; set; }
    public int PreviousOrders { get; set; }
    public decimal PreviousRevenue { get; set; }
    public Series RevenueSeries { get; set; }
    public Series ReturnsSeries { get; set; }
    public List<PopularRow> Popular { get; set; } = new();
}

public class OwnerDashboard
{
    public decimal Turnover { get; set; }
    public int Orders { get; set; }
    public int ActiveUsers { get; set; }
    public decimal Commission { get; set; }
    public decimal ReturnsSharePercent { get; set; }
    public Series TurnoverByMonth { get; set; }
    public Series ReturnsShareByMonth { get; set; }
}

public class FinanceRow
{
    public string Month { get; set; }
    public decimal Income { get; set; }
    public decimal Payouts { get; set; }
    public decimal Refunds { get; set; }
    public decimal MarginPercent { get; set; }
}

public class FinanceData
{
    public decimal Income { get; set; }
    public decimal Payouts { get; set; }
    public decimal Refunds { get; set; }
    public decimal MarginPercent { get; set; }
    public decimal CommissionPercent { get; set; }
    public Series IncomeByMonth { get; set; }
    public Series RefundsByMonth { get; set; }
    public List<FinanceRow> Rows { get; set; } = new();
}

/// <summary>Табличный отчёт: заголовки, строки и необязательный график; выгружается в CSV.</summary>
public class ReportTable
{
    public string Title { get; set; }
    public string[] Headers { get; set; } = new string[0];
    public List<string[]> Rows { get; set; } = new();
    public Series Chart { get; set; }
}

public class SalesAnalysis
{
    public int Orders { get; set; }
    public decimal Revenue { get; set; }
    public decimal PreviousRevenue { get; set; }
    public Series ByCategory { get; set; }
    public Series DemandByMonth { get; set; }
    public List<PopularRow> Popular { get; set; } = new();
}

public class CategoryReturnRow
{
    public string Category { get; set; }
    public int Orders { get; set; }
    public int Returns { get; set; }
    public decimal SharePercent => Orders == 0 ? 0 : Math.Round(Returns * 100m / Orders, 1);
}

public class ReturnsAnalysis
{
    public int TotalReturns { get; set; }
    public decimal SharePercent { get; set; }
    public decimal DefectSharePercent { get; set; }
    public Series ByReason { get; set; }
    public Series ByMonth { get; set; }
    public List<CategoryReturnRow> ByCategory { get; set; } = new();
}

public class PromoRow
{
    public int PromoCodeId { get; set; }
    public string Name { get; set; }
    public string Period { get; set; }
    public string Status { get; set; }
    public int Orders { get; set; }
    public decimal Revenue { get; set; }
    public decimal Discount { get; set; }
    public string Efficiency => Discount <= 0 ? "—" : (Revenue / Discount).ToString("0.#", new System.Globalization.CultureInfo("ru-RU")) + " ₽ на 1 ₽ скидки";
}

public class PromoAnalysis
{
    public List<PromoRow> Rows { get; set; } = new();
    public Dictionary<int, Series> DailyOrders { get; set; } = new();
}

public class SegmentCriteria
{
    public string Name { get; set; }
    public string Frequency { get; set; } = SegmentFrequencies.Any;
    public decimal MinTotal { get; set; }
    public string Region { get; set; }
    public int? CategoryId { get; set; }
}

public class SegmentRow
{
    public CustomerSegment Segment { get; set; }
    public int Count { get; set; }
}

public class UserRow
{
    public int Id { get; set; }
    public string Type { get; set; }
    public string Name { get; set; }
    public string Email { get; set; }
    public string Role { get; set; }
    public string Status { get; set; }
    public DateTime Registered { get; set; }
    public DateTime? LastActivity { get; set; }
}

public class ComplaintRow
{
    public Complaint Complaint { get; set; }
    public string BuyerName { get; set; }
    public string SellerName { get; set; }
}

public class RoleInfo
{
    public StaffRole Role { get; set; }
    public HashSet<string> Permissions { get; set; } = new();
    public int StaffCount { get; set; }
}

public class MonitoringSnapshot
{
    public bool DatabaseOnline { get; set; }
    public double PingMs { get; set; }
    public double DatabaseSizeMb { get; set; }
    public int LoginsLastHour { get; set; }
    public int EventsLastHour { get; set; }
    public int ErrorsLastDay { get; set; }
    public int OpenIncidents { get; set; }
    public double AppMemoryMb { get; set; }
    public Series Load { get; set; }
    public List<string[]> Events { get; set; } = new();
}

public class AuditRow
{
    public AuditLog Entry { get; set; }
    public string UserLabel { get; set; }
}
