using Marketplace.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Data.Repositories;

public class SupportTicketRepository : Repository<SupportTicket>
{
    public SupportTicketRepository(MarketplaceDbContext db) : base(db) { }

    public Task<List<SupportTicket>> ListByUserAsync(int userId, string userType) =>
        Set.AsNoTracking().Where(t => t.UserId == userId && t.UserType == userType)
           .OrderByDescending(t => t.CreatedDate).ToListAsync();

    /// <summary>Очередь обращений службы поддержки; пустые параметры фильтра игнорируются.</summary>
    public Task<List<SupportTicket>> QueueAsync(string userType, string type, string status)
    {
        var q = Set.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(userType)) q = q.Where(t => t.UserType == userType);
        if (!string.IsNullOrWhiteSpace(type)) q = q.Where(t => t.Type == type);
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(t => t.Status == status);
        return q.OrderBy(t => t.CreatedDate).ToListAsync();
    }

    public Task<int> CountByStatusAsync(string status) =>
        Set.CountAsync(t => t.Status == status);
}

public class ComplaintRepository : Repository<Complaint>
{
    public ComplaintRepository(MarketplaceDbContext db) : base(db) { }

    public Task<int> CountOpenAsync() =>
        Set.CountAsync(c => c.Status != ComplaintStatus.Resolved);

    public Task<List<Complaint>> ListWithPartiesAsync() =>
        Set.AsNoTracking().Include(c => c.Buyer).Include(c => c.Seller)
           .OrderByDescending(c => c.CreatedDate).ToListAsync();

    public Task<Complaint> GetWithPartiesAsync(int id) =>
        Set.Include(c => c.Buyer).Include(c => c.Seller).Include(c => c.Order)
           .FirstOrDefaultAsync(c => c.ComplaintId == id);

    public Task<bool> ExistsAsync(int orderId, int buyerId) =>
        Set.AnyAsync(c => c.OrderId == orderId && c.BuyerId == buyerId && c.Status != ComplaintStatus.Resolved);
}

public class NotificationRepository : Repository<Notification>
{
    public NotificationRepository(MarketplaceDbContext db) : base(db) { }

    public Task<List<Notification>> ListByUserAsync(int userId, string userType) =>
        Set.AsNoTracking().Where(n => n.UserId == userId && n.UserType == userType)
           .OrderByDescending(n => n.CreatedDate).Take(100).ToListAsync();

    public Task<List<Notification>> ListUnreadTrackedAsync(int userId, string userType) =>
        Set.Where(n => n.UserId == userId && n.UserType == userType && !n.IsRead).ToListAsync();
}

public class AuditLogRepository : Repository<AuditLog>
{
    public AuditLogRepository(MarketplaceDbContext db) : base(db) { }

    /// <summary>Журнал аудита с фильтрами по пользователям, операции и датам (NFR-21).</summary>
    public Task<List<AuditLog>> QueryAsync(IEnumerable<(string Type, int Id)> users, string action, DateTime? from, DateTime? to, int take)
    {
        var q = Set.AsNoTracking().AsQueryable();
        if (users != null)
        {
            var buyers = users.Where(u => u.Type == UserTypes.Buyer).Select(u => u.Id).ToList();
            var sellers = users.Where(u => u.Type == UserTypes.Seller).Select(u => u.Id).ToList();
            var staff = users.Where(u => u.Type == UserTypes.Staff).Select(u => u.Id).ToList();
            q = q.Where(a => (a.UserType == UserTypes.Buyer && buyers.Contains(a.UserId))
                             || (a.UserType == UserTypes.Seller && sellers.Contains(a.UserId))
                             || (a.UserType == UserTypes.Staff && staff.Contains(a.UserId)));
        }
        if (!string.IsNullOrWhiteSpace(action)) q = q.Where(a => a.Action == action);
        if (from.HasValue) q = q.Where(a => a.Timestamp >= from.Value);
        if (to.HasValue) q = q.Where(a => a.Timestamp < to.Value);
        return q.OrderByDescending(a => a.LogId).Take(take).ToListAsync();
    }

    /// <summary>События, связанные с пользователем: его действия и изменения его записи.</summary>
    public Task<List<AuditLog>> ListForUserAsync(string userType, int userId, string entityName, int take) =>
        Set.AsNoTracking()
           .Where(a => (a.UserType == userType && a.UserId == userId)
                       || (a.EntityId == userId && (a.EntityType == entityName || a.EntityType == userType)))
           .OrderByDescending(a => a.LogId).Take(take).ToListAsync();

    public async Task<Dictionary<(string, int), DateTime>> GetLastLoginsAsync()
    {
        var rows = await Set.AsNoTracking().Where(a => a.Action == "Вход")
            .GroupBy(a => new { a.UserType, a.UserId })
            .Select(g => new { g.Key.UserType, g.Key.UserId, Last = g.Max(a => a.Timestamp) }).ToListAsync();
        return rows.ToDictionary(r => (r.UserType, r.UserId), r => r.Last);
    }
    public async Task<List<AuditLog>> ListProductModerationChangesAsync(int productId, int sellerId)
    {
        var q = Set.AsNoTracking().Where(a => a.EntityType == "Product" &&
                                             a.EntityId == productId &&
                                             a.Action == "Изменение");

        var published = "Status: " + ProductStatus.Published;
        var rejected = "Status: " + ProductStatus.Rejected;

        var lastDecision = await q
            .Where(a => a.UserType == UserTypes.Staff &&
                        (a.NewValue == published || a.NewValue == rejected))
            .Select(a => (int?)a.LogId)
            .MaxAsync() ?? 0;

        return await q.Where(a => a.LogId > lastDecision &&
                                   a.UserType == UserTypes.Seller && a.UserId == sellerId)
            .OrderBy(a => a.LogId)
            .ToListAsync();
    }

}
