using Marketplace.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Data.Common;

namespace Marketplace.Data.Repositories;

/// <summary>Позиция проданного товара (оплаченные и неотменённые заказы).</summary>
public class SaleLine
{
    public int OrderId { get; set; }
    public DateTime OrderDate { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; }
    public int SellerId { get; set; }
    public string SellerName { get; set; }
    public int Quantity { get; set; }
    public decimal Amount { get; set; }
    public decimal OrderTotal { get; set; }
    public int? PromoCodeId { get; set; }
}

public class ReturnLine
{
    public int ReturnId { get; set; }
    public DateTime ReturnDate { get; set; }
    public string Status { get; set; }
    public string ReasonType { get; set; }
    public string Reason { get; set; }
    public decimal Fee { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; }
    public int SellerId { get; set; }
    public string SellerName { get; set; }
    public decimal ItemAmount { get; set; }
}

public class PromoOrderLine
{
    public int PromoCodeId { get; set; }
    public int OrderId { get; set; }
    public DateTime OrderDate { get; set; }
    public decimal OrderTotal { get; set; }
    public decimal ItemsAmount { get; set; }
}

public class BuyerOrderStat
{
    public int BuyerId { get; set; }
    public int OrdersCount { get; set; }
    public decimal Total { get; set; }
}

public class OrderBrief
{
    public int OrderId { get; set; }
    public DateTime OrderDate { get; set; }
    public string Status { get; set; }
    public decimal TotalAmount { get; set; }
}

/// <summary>Агрегирующие запросы для отчётов и аналитики. Выбираются только нужные столбцы, суммирование выполняет сервис.</summary>
public class AnalyticsRepository
{
    private readonly MarketplaceDbContext _db;
    private readonly string _analyticsConnectionString;

    public AnalyticsRepository(MarketplaceDbContext db, string analyticsConnectionString = null)
    {
        _db = db;
        _analyticsConnectionString = analyticsConnectionString;
    }

    // Серверные процедуры: параметры передаются типизированно, результаты преобразуются
    // в прежние DTO. Сигнатуры методов и проверки прав в сервисном слое не меняются.
    public Task<List<SaleLine>> GetSaleLinesAsync(DateTime from, DateTime to, int? sellerId, int? categoryId) =>
        ReadAsync("dbo.usp_GetSaleLines", r => new SaleLine
        {
            OrderId = I(r, "OrderId"), OrderDate = D(r, "OrderDate"),
            ProductId = I(r, "ProductId"), ProductName = S(r, "ProductName"),
            CategoryId = I(r, "CategoryId"), CategoryName = S(r, "CategoryName"),
            SellerId = I(r, "SellerId"), SellerName = S(r, "SellerName"),
            Quantity = I(r, "Quantity"), Amount = M(r, "Amount"),
            OrderTotal = M(r, "OrderTotal"),
            PromoCodeId = r.IsDBNull(r.GetOrdinal("PromoCodeId")) ? (int?)null : I(r, "PromoCodeId")
        }, from, to, true, sellerId, categoryId);

    public Task<List<ReturnLine>> GetReturnLinesAsync(DateTime from, DateTime to, int? sellerId, int? categoryId) =>
        GetReturnLinesCoreAsync(from, to, sellerId, categoryId, true);

    // Свободный текст причины не реплицируется; детальный отчёт читает основную БД.
    public Task<List<ReturnLine>> GetReturnLinesWithReasonAsync(DateTime from, DateTime to, int? sellerId, int? categoryId) =>
        GetReturnLinesCoreAsync(from, to, sellerId, categoryId, false);

    private Task<List<ReturnLine>> GetReturnLinesCoreAsync(DateTime from, DateTime to,
        int? sellerId, int? categoryId, bool useReplica) =>
        ReadAsync("dbo.usp_GetReturnLines", r => new ReturnLine
        {
            ReturnId = I(r, "ReturnId"), ReturnDate = D(r, "ReturnDate"),
            Status = S(r, "Status"), ReasonType = S(r, "ReasonType"), Reason = S(r, "Reason"),
            Fee = M(r, "Fee"), ProductId = I(r, "ProductId"), ProductName = S(r, "ProductName"),
            CategoryId = I(r, "CategoryId"), CategoryName = S(r, "CategoryName"),
            SellerId = I(r, "SellerId"), SellerName = S(r, "SellerName"), ItemAmount = M(r, "ItemAmount")
        }, from, to, true, sellerId, categoryId, useReplica);

    public Task<List<PromoOrderLine>> GetPromoOrdersAsync(DateTime from, DateTime to) =>
        ReadAsync("dbo.usp_GetPromoOrderLines", r => new PromoOrderLine
        {
            PromoCodeId = I(r, "PromoCodeId"), OrderId = I(r, "OrderId"),
            OrderDate = D(r, "OrderDate"), OrderTotal = M(r, "OrderTotal"),
            ItemsAmount = M(r, "ItemsAmount")
        }, from, to);

    public Task<List<OrderBrief>> GetOrdersAsync(DateTime from, DateTime to) =>
        ReadAsync("dbo.usp_GetOrdersReport", r => new OrderBrief
        {
            OrderId = I(r, "OrderId"), OrderDate = D(r, "OrderDate"),
            Status = S(r, "Status"), TotalAmount = M(r, "TotalAmount")
        }, from, to);

    private async Task<List<T>> ReadAsync<T>(string procedure, Func<DbDataReader, T> map,
        DateTime from, DateTime to, bool filters = false, int? sellerId = null,
        int? categoryId = null, bool useReplica = true)
    {
        // Отчётные процедуры используют отдельное соединение с репликой.
        // Основной контекст сохраняет прежнюю транзакцию и аудит.
        await using var replica = useReplica && !string.IsNullOrWhiteSpace(_analyticsConnectionString)
            ? new SqlConnection(_analyticsConnectionString)
            : null;

        DbConnection connection = replica != null ? replica : _db.Database.GetDbConnection();
        var openedHere = connection.State != ConnectionState.Open;
        if (openedHere)
        {
            if (replica != null) await replica.OpenAsync();
            else await _db.Database.OpenConnectionAsync();
        }
        try
        {
            await using var command = connection.CreateCommand();
            command.CommandType = CommandType.StoredProcedure;
            command.CommandText = procedure;
            command.Transaction = replica == null ? _db.Database.CurrentTransaction?.GetDbTransaction() : null;
            command.Parameters.Add(new SqlParameter("@From", SqlDbType.DateTime2) { Scale = 7, Value = from });
            command.Parameters.Add(new SqlParameter("@To", SqlDbType.DateTime2) { Scale = 7, Value = to });
            if (filters)
            {
                command.Parameters.Add(new SqlParameter("@SellerId", SqlDbType.Int) { Value = (object)sellerId ?? DBNull.Value });
                command.Parameters.Add(new SqlParameter("@CategoryId", SqlDbType.Int) { Value = (object)categoryId ?? DBNull.Value });
            }

            var result = new List<T>();
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync()) result.Add(map(reader));
            return result;
        }
        finally
        {
            if (openedHere && replica == null) await _db.Database.CloseConnectionAsync();
            // Соединение реплики освобождается await using.
        }
    }

    private static int I(DbDataReader r, string name) => r.GetInt32(r.GetOrdinal(name));
    private static DateTime D(DbDataReader r, string name) => r.GetDateTime(r.GetOrdinal(name));
    private static decimal M(DbDataReader r, string name) => r.GetDecimal(r.GetOrdinal(name));
    private static string S(DbDataReader r, string name) =>
        r.IsDBNull(r.GetOrdinal(name)) ? null : r.GetString(r.GetOrdinal(name));

    /// <summary>Статистика заказов покупателей за период (для сегментации).</summary>
    public Task<List<BuyerOrderStat>> GetBuyerStatsAsync(DateTime from) =>
        _db.Orders.AsNoTracking()
            .Where(o => o.OrderDate >= from && o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.AwaitingPayment)
            .GroupBy(o => o.BuyerId)
            .Select(g => new BuyerOrderStat { BuyerId = g.Key, OrdersCount = g.Count(), Total = g.Sum(o => o.TotalAmount) })
            .ToListAsync();

    public Task<List<int>> GetBuyersByCategoryAsync(DateTime from, int categoryId) =>
        _db.OrderItems.AsNoTracking()
            .Where(i => i.Order.OrderDate >= from && i.Product.CategoryId == categoryId
                        && i.Order.Status != OrderStatus.Cancelled && i.Order.Status != OrderStatus.AwaitingPayment)
            .Select(i => i.Order.BuyerId).Distinct().ToListAsync();

    public Task<int> CountDistinctLoginsAsync(DateTime from, DateTime to) =>
        _db.AuditLogs.Where(a => a.Action == "Вход" && a.Timestamp >= from && a.Timestamp < to)
            .Select(a => new { a.UserType, a.UserId }).Distinct().CountAsync();

    public Task<List<DateTime>> GetLoginTimesAsync(DateTime from, DateTime to) =>
        _db.AuditLogs.AsNoTracking().Where(a => a.Action == "Вход" && a.Timestamp >= from && a.Timestamp < to)
            .Select(a => a.Timestamp).ToListAsync();

    public async Task<int> CountRegistrationsAsync(DateTime from, DateTime to) =>
        await _db.Buyers.CountAsync(b => b.RegistrationDate >= from && b.RegistrationDate < to)
        + await _db.Sellers.CountAsync(s => s.RegistrationDate >= from && s.RegistrationDate < to);

    /// <summary>Текущее число заблокированных аккаунтов: покупатели, продавцы, сотрудники.</summary>
    public async Task<(int Buyers, int Sellers, int Staff)> CountBlockedAsync() =>
        (await _db.Buyers.CountAsync(b => b.Status == AccountStatus.Blocked),
         await _db.Sellers.CountAsync(s => s.Status == AccountStatus.Blocked),
         await _db.Administrators.CountAsync(a => a.Status == AccountStatus.Blocked));

    public Task<List<Complaint>> GetComplaintsAsync(DateTime from, DateTime to) =>
        _db.Complaints.AsNoTracking().Where(c => c.CreatedDate >= from && c.CreatedDate < to).ToListAsync();
}
