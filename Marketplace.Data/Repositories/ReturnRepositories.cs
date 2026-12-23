using Marketplace.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Data.SqlClient;
using System.Data;

namespace Marketplace.Data.Repositories;

public class ReturnRepository : Repository<Return>
{
    public ReturnRepository(MarketplaceDbContext db) : base(db) { }

    /// <summary>Заявка со связанными данными (отслеживаемая).</summary>
    public Task<Return> GetWithDetailsAsync(int id) =>
        Set.Include(r => r.Product).ThenInclude(p => p.Seller)
           .Include(r => r.Buyer)
           .Include(r => r.Order).ThenInclude(o => o.Payment)
           .Include(r => r.Order).ThenInclude(o => o.Items)
           .Include(r => r.Order).ThenInclude(o => o.Delivery)
           .FirstOrDefaultAsync(r => r.ReturnId == id);

    public Task<List<Return>> ListByBuyerAsync(int buyerId) =>
        Set.AsNoTracking().Include(r => r.Product)
           .Where(r => r.BuyerId == buyerId).OrderByDescending(r => r.ReturnDate).ToListAsync();

    public Task<List<Return>> ListBySellerAsync(int sellerId) =>
        Set.AsNoTracking().Include(r => r.Product).Include(r => r.Buyer)
           .Where(r => r.Product.SellerId == sellerId).OrderByDescending(r => r.ReturnDate).ToListAsync();

    public Task<List<Return>> ListByStatusAsync(string status) =>
        Set.AsNoTracking().Include(r => r.Product).ThenInclude(p => p.Seller).Include(r => r.Buyer)
           .Where(r => r.Status == status).OrderBy(r => r.AppealDate ?? r.ReturnDate).ToListAsync();

    /// <summary>По позиции заказа допускается только одна заявка на возврат.</summary>
    public Task<bool> ExistsAsync(int orderId, int productId) =>
        Set.AnyAsync(r => r.OrderId == orderId && r.ProductId == productId);

    /// <summary>Резервы по окончательно отклонённым заявкам либо после истечения срока обжалования.</summary>
    public Task<List<Return>> ListReleasableReservationsAsync(int buyerId, DateTime cutoff) =>
        Set.Where(r => r.BuyerId == buyerId && r.ReservedFee > 0 && r.Status == ReturnStatus.Rejected &&
              (r.SupportDecision != null || (r.DecisionDate.HasValue && r.DecisionDate.Value < cutoff)))
           .ToListAsync();

    public Task<int> CountNewBySellerAsync(int sellerId) =>
        Set.CountAsync(r => r.Product.SellerId == sellerId
                            && (r.Status == ReturnStatus.Created || r.Status == ReturnStatus.UnderReview));
}

public class BuyerReturnLimitSnapshot
{
    public int Year { get; set; }
    public int UsedCount { get; set; }
    public int MaxCount { get; set; }
    public decimal Fee { get; set; }
    public DateTime ResetDate { get; set; }
    public decimal ReturnBalance { get; set; }
}

public class ReturnLimitRepository : Repository<ReturnLimit>
{
    public ReturnLimitRepository(MarketplaceDbContext db) : base(db) { }

    /// <summary>Сводка для покупателя из серверной процедуры; изменения счётчика остаются в CreateAsync.</summary>
    public async Task<BuyerReturnLimitSnapshot> GetSnapshotAsync(int buyerId, DateTime today)
    {
        var connection = Db.Database.GetDbConnection();
        var openedHere = connection.State != ConnectionState.Open;
        if (openedHere) await Db.Database.OpenConnectionAsync();
        try
        {
            await using var cmd = connection.CreateCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "dbo.usp_GetBuyerReturnLimit";
            cmd.Transaction = Db.Database.CurrentTransaction?.GetDbTransaction();
            cmd.Parameters.Add(new SqlParameter("@BuyerId", SqlDbType.Int) { Value = buyerId });
            cmd.Parameters.Add(new SqlParameter("@AsOf", SqlDbType.Date) { Value = today.Date });
            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync()) return null;
            return new BuyerReturnLimitSnapshot
            {
                Year = reader.GetInt32(reader.GetOrdinal("Year")),
                UsedCount = reader.GetInt32(reader.GetOrdinal("UsedCount")),
                MaxCount = reader.GetInt32(reader.GetOrdinal("MaxCount")),
                Fee = reader.GetDecimal(reader.GetOrdinal("Fee")),
                ResetDate = reader.GetDateTime(reader.GetOrdinal("ResetDate")),
                ReturnBalance = reader.GetDecimal(reader.GetOrdinal("ReturnBalance"))
            };
        }
        finally
        {
            if (openedHere) await Db.Database.CloseConnectionAsync();
        }
    }

    public Task<ReturnLimit> GetAsync(int buyerId, int year) =>
        Set.FirstOrDefaultAsync(l => l.BuyerId == buyerId && l.Year == year);
}

public class ReturnLimitSettingsRepository : Repository<ReturnLimitSettings>
{
    public ReturnLimitSettingsRepository(MarketplaceDbContext db) : base(db) { }

    /// <summary>Запись и аудит выполняются одной серверной процедурой; EF SaveChanges не вызывается.</summary>
    public async Task SaveSettingsAsync(int adminId, int maxCount, decimal fee, string categories)
    {
        await Db.Database.ExecuteSqlRawAsync(
            "EXEC dbo.usp_UpdateReturnLimitSettings @AdminId, @MaxCountPerYear, @Fee, @ApplicableCategories",
            new SqlParameter("@AdminId", SqlDbType.Int) { Value = adminId },
            new SqlParameter("@MaxCountPerYear", SqlDbType.Int) { Value = maxCount },
            new SqlParameter("@Fee", SqlDbType.Decimal) { Precision = 18, Scale = 2, Value = fee },
            new SqlParameter("@ApplicableCategories", SqlDbType.NVarChar, -1) { Value = categories ?? "" });
    }

    /// <summary>Действующие настройки: запись одна, при отсутствии возвращается null.</summary>
    public Task<ReturnLimitSettings> GetCurrentAsync() =>
        Set.Include(s => s.UpdatedByAdmin).OrderByDescending(s => s.SettingsId).FirstOrDefaultAsync();
}
