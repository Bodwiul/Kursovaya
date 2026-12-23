using Marketplace.Data.Entities;
using Marketplace.Data.Repositories;
using Marketplace.Services.Models;

namespace Marketplace.Services;

/// <summary>Аналитика маркетолога: продажи, возвраты, акции и клиентские сегменты (FE-10).</summary>
public class MarketingService
{
    private readonly IUnitOfWorkFactory _factory;

    public MarketingService(IUnitOfWorkFactory factory)
    {
        _factory = factory;
    }

    public async Task<SalesAnalysis> GetSalesAsync(int adminId, string period, int? categoryId)
    {
        var (from, to) = PeriodHelper.Resolve(period);
        var (pFrom, pTo) = PeriodHelper.Previous(from, to);
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ViewReports);

        var lines = await uow.Analytics.GetSaleLinesAsync(from, to, null, categoryId);
        var prev = await uow.Analytics.GetSaleLinesAsync(pFrom, pTo, null, categoryId);
        var months = PeriodHelper.LastMonths(6);
        var monthLines = await uow.Analytics.GetSaleLinesAsync(months.First().Start, months.Last().End, null, categoryId);

        var byCategory = lines.GroupBy(l => l.CategoryName).OrderByDescending(g => g.Sum(x => x.Amount)).ToList();
        return new SalesAnalysis
        {
            Orders = lines.Select(l => l.OrderId).Distinct().Count(),
            Revenue = lines.Sum(l => l.Amount),
            PreviousRevenue = prev.Sum(l => l.Amount),
            ByCategory = new Series
            {
                Title = "Продажи по категориям, тыс. ₽",
                Labels = byCategory.Select(g => g.Key).ToArray(),
                Values = byCategory.Select(g => (double)g.Sum(x => x.Amount) / 1000).ToArray()
            },
            DemandByMonth = new Series
            {
                Title = "Динамика спроса, заказов по месяцам",
                Labels = months.Select(m => m.Label).ToArray(),
                Values = months.Select(m => (double)monthLines.Where(l => l.OrderDate >= m.Start && l.OrderDate < m.End).Select(l => l.OrderId).Distinct().Count()).ToArray()
            },
            Popular = lines.GroupBy(l => new { l.ProductId, l.ProductName, l.CategoryName }).Select(g => new PopularRow
            {
                Name = g.Key.ProductName, Category = g.Key.CategoryName,
                Quantity = g.Select(x => x.OrderId).Distinct().Count(), Revenue = g.Sum(x => x.Amount)
            }).OrderByDescending(r => r.Revenue).Take(10).ToList()
        };
    }

    public async Task<ReturnsAnalysis> GetReturnsAsync(int adminId, string period, int? categoryId, string sellerText, string reasonPrefix)
    {
        var (from, to) = PeriodHelper.Resolve(period);
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ViewReports);

        var lines = await uow.Analytics.GetSaleLinesAsync(from, to, null, categoryId);
        var returns = await uow.Analytics.GetReturnLinesWithReasonAsync(from, to, null, categoryId);
        if (!string.IsNullOrWhiteSpace(sellerText))
        {
            var t = sellerText.Trim();
            lines = lines.Where(l => l.SellerName.Contains(t, StringComparison.OrdinalIgnoreCase)).ToList();
            returns = returns.Where(r => r.SellerName.Contains(t, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        if (!string.IsNullOrWhiteSpace(reasonPrefix))
            returns = returns.Where(r => ReasonOf(r).Equals(reasonPrefix, StringComparison.OrdinalIgnoreCase)).ToList();

        var orders = lines.Select(l => l.OrderId).Distinct().Count();
        var months = PeriodHelper.LastMonths(6);
        var monthReturns = await uow.Analytics.GetReturnLinesAsync(months.First().Start, months.Last().End, null, categoryId);
        var byReason = returns.GroupBy(ReasonOf).OrderByDescending(g => g.Count()).ToList();

        return new ReturnsAnalysis
        {
            TotalReturns = returns.Count,
            SharePercent = orders == 0 ? 0 : Math.Round(returns.Count * 100m / orders, 1),
            DefectSharePercent = returns.Count == 0 ? 0 : Math.Round(returns.Count(r => r.ReasonType == ReasonTypes.Defect) * 100m / returns.Count, 1),
            ByReason = new Series { Title = "Возвраты по причинам, шт.", Labels = byReason.Select(g => g.Key).ToArray(), Values = byReason.Select(g => (double)g.Count()).ToArray() },
            ByMonth = new Series
            {
                Title = "Возвраты по месяцам, шт.", Labels = months.Select(m => m.Label).ToArray(),
                Values = months.Select(m => (double)monthReturns.Count(r => r.ReturnDate >= m.Start && r.ReturnDate < m.End)).ToArray()
            },
            ByCategory = lines.GroupBy(l => l.CategoryName).Select(g => new CategoryReturnRow
            {
                Category = g.Key, Orders = g.Select(x => x.OrderId).Distinct().Count(),
                Returns = returns.Count(r => r.CategoryName == g.Key)
            }).OrderByDescending(r => r.Returns).ToList()
        };
    }

    /// <summary>Причина возврата — текст до двоеточия (дальше идёт комментарий покупателя).</summary>
    private static string ReasonOf(ReturnLine r)
    {
        // Если подробное описание отсутствует, используем тип причины.
        var reason = string.IsNullOrWhiteSpace(r.Reason) ? r.ReasonType ?? "" : r.Reason;
        var idx = reason.IndexOf(':');
        return (idx > 0 ? reason.Substring(0, idx) : reason).Trim();
    }

    public async Task<List<string>> GetReasonsAsync(int adminId)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ViewReports);
        var returns = await uow.Analytics.GetReturnLinesWithReasonAsync(DateTime.Now.AddYears(-1), DateTime.Now.AddDays(1), null, null);
        return returns.Select(ReasonOf).Distinct().OrderBy(x => x).ToList();
    }

    // ---------- акции и промокампании ----------

    /// <param name="filter">Все, Активные, Завершённые.</param>
    public async Task<PromoAnalysis> GetPromosAsync(int adminId, string filter)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ViewReports);

        var promos = await uow.PromoCodes.ListAsync();
        if (filter == "Активные") promos = promos.Where(p => p.Status == PromoStatus.Active).ToList();
        else if (filter == "Завершённые") promos = promos.Where(p => p.Status != PromoStatus.Active).ToList();

        var from = DateTime.Now.AddDays(-180);
        var orders = await uow.Analytics.GetPromoOrdersAsync(from, DateTime.Now.AddMinutes(1));
        var buckets = PeriodHelper.Buckets(from, DateTime.Now.AddMinutes(1), 8);

        var result = new PromoAnalysis();
        foreach (var p in promos)
        {
            var po = orders.Where(o => o.PromoCodeId == p.PromoCodeId).ToList();
            result.Rows.Add(new PromoRow
            {
                PromoCodeId = p.PromoCodeId, Name = p.Code,
                Period = p.ValidFrom.ToString("dd.MM.yyyy") + " – " + p.ValidTo.ToString("dd.MM.yyyy"),
                Status = p.Status, Orders = po.Count, Revenue = po.Sum(o => o.ItemsAmount),
                Discount = Math.Round(po.Sum(o => o.ItemsAmount) * p.DiscountPercent / 100m, 2)
            });
            result.DailyOrders[p.PromoCodeId] = new Series
            {
                Title = $"Заказы по промокоду {p.Code} (последние 180 дней)",
                Labels = buckets.Select(b => b.Label).ToArray(),
                Values = buckets.Select(b => (double)po.Count(o => o.OrderDate >= b.Start && o.OrderDate < b.End)).ToArray()
            };
        }
        return result;
    }

    // ---------- сегменты ----------

    public async Task<List<SegmentRow>> ListSegmentsAsync(int adminId)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ViewReports);
        var segments = await uow.Segments.ListAsync();
        var data = await LoadSegmentDataAsync(uow);
        var rows = new List<SegmentRow>();
        foreach (var s in segments)
        {
            var count = await CountAsync(uow, data, new SegmentCriteria
            {
                Name = s.Name, Frequency = s.Frequency, MinTotal = s.MinTotal, Region = s.Region, CategoryId = s.CategoryId
            });
            rows.Add(new SegmentRow { Segment = s, Count = count.Count });
        }
        return rows;
    }

    public async Task<int> PreviewSegmentAsync(int adminId, SegmentCriteria criteria)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ViewReports);
        var data = await LoadSegmentDataAsync(uow);
        return (await CountAsync(uow, data, criteria)).Count;
    }

    public async Task SaveSegmentAsync(int adminId, SegmentCriteria c)
    {
        if (string.IsNullOrWhiteSpace(c.Name)) throw new BusinessException("Укажите название сегмента.");
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ViewReports);
        uow.Segments.Add(new CustomerSegment
        {
            Name = c.Name.Trim(), Frequency = c.Frequency, MinTotal = c.MinTotal,
            Region = string.IsNullOrWhiteSpace(c.Region) ? null : c.Region.Trim(),
            CategoryId = c.CategoryId, CreatedBy = adminId, CreatedDate = DateTime.Now
        });
        await uow.SaveOrConflictAsync();
    }

    /// <summary>Обезличенная выгрузка сегмента: идентификатор покупателя, число заказов и сумма. Персональные данные не выгружаются (BR-39, BR-41).</summary>
    public async Task<List<string[]>> ExportSegmentAsync(int adminId, SegmentCriteria criteria)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ViewReports);
        var data = await LoadSegmentDataAsync(uow);
        var (_, members) = await CountAsync(uow, data, criteria);
        return members.Select(m => new[] { m.BuyerId.ToString(), m.OrdersCount.ToString(), m.Total.ToString("N2", new System.Globalization.CultureInfo("ru-RU")) }).ToList();
    }

    private class SegmentData
    {
        public List<Buyer> Buyers { get; set; }
        public Dictionary<int, BuyerOrderStat> Stats { get; set; }
    }

    private static async Task<SegmentData> LoadSegmentDataAsync(IUnitOfWork uow)
    {
        var buyers = (await uow.Buyers.ListAsync()).Where(b => b.Status == AccountStatus.Active).ToList();
        var stats = (await uow.Analytics.GetBuyerStatsAsync(DateTime.Now.AddYears(-1))).ToDictionary(s => s.BuyerId);
        return new SegmentData { Buyers = buyers, Stats = stats };
    }

    private static async Task<(int Count, List<BuyerOrderStat> Members)> CountAsync(IUnitOfWork uow, SegmentData data, SegmentCriteria c)
    {
        HashSet<int> categoryBuyers = null;
        if (c.CategoryId.HasValue)
            categoryBuyers = (await uow.Analytics.GetBuyersByCategoryAsync(DateTime.Now.AddYears(-1), c.CategoryId.Value)).ToHashSet();

        var members = new List<BuyerOrderStat>();
        foreach (var b in data.Buyers)
        {
            if (!data.Stats.TryGetValue(b.BuyerId, out var st)) continue;       // в сегмент попадают покупатели с заказами
            if (!string.IsNullOrWhiteSpace(c.Region) &&
                (b.DefaultAddress == null || !b.DefaultAddress.Contains(c.Region.Trim(), StringComparison.OrdinalIgnoreCase))) continue;
            if (st.Total < c.MinTotal) continue;
            if (categoryBuyers != null && !categoryBuyers.Contains(b.BuyerId)) continue;
            var ok = c.Frequency switch
            {
                SegmentFrequencies.OneTwo => st.OrdersCount >= 1 && st.OrdersCount <= 2,
                SegmentFrequencies.ThreeFive => st.OrdersCount >= 3 && st.OrdersCount <= 5,
                SegmentFrequencies.MoreThanFive => st.OrdersCount > 5,
                _ => true
            };
            if (ok) members.Add(st);
        }
        return (members.Count, members);
    }
}

/// <summary>Стратегические решения владельца платформы.</summary>
public class StrategyService
{
    private readonly IUnitOfWorkFactory _factory;

    public StrategyService(IUnitOfWorkFactory factory)
    {
        _factory = factory;
    }

    public async Task<List<StrategicDecision>> ListAsync(int adminId)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.MakeDecisions);
        return await uow.Decisions.ListAsync();
    }

    public async Task<int> CreateAsync(int adminId, string type, string description, DateTime deadline, string responsible, bool hasAnalytics)
    {
        Validate(type, description, responsible);
        if (deadline.Date < DateTime.Today) throw new BusinessException("Срок выполнения не может быть в прошлом.");
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.MakeDecisions);
        var d = new StrategicDecision
        {
            Type = type, Description = description.Trim(), Deadline = deadline.Date, Responsible = responsible.Trim(),
            Status = DecisionStatus.Planned, HasAnalytics = hasAnalytics, CreatedBy = adminId, CreatedDate = DateTime.Now
        };
        uow.Decisions.Add(d);
        await uow.SaveOrConflictAsync();
        return d.DecisionId;
    }

    public async Task UpdateAsync(int adminId, int id, string type, string description, DateTime deadline, string responsible, string status, bool hasAnalytics)
    {
        Validate(type, description, responsible);
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.MakeDecisions);
        var d = await uow.Decisions.GetByIdAsync(id) ?? throw new BusinessException("Решение не найдено.");
        d.Type = type; d.Description = description.Trim(); d.Deadline = deadline.Date;
        d.Responsible = responsible.Trim(); d.Status = status; d.HasAnalytics = hasAnalytics;
        await uow.SaveOrConflictAsync();
    }

    private static void Validate(string type, string description, string responsible)
    {
        if (string.IsNullOrWhiteSpace(type)) throw new BusinessException("Выберите тип решения.");
        if (string.IsNullOrWhiteSpace(description)) throw new BusinessException("Опишите суть решения.");
        if (string.IsNullOrWhiteSpace(responsible)) throw new BusinessException("Укажите ответственных.");
    }
}
