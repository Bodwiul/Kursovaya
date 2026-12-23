using Marketplace.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Data.Repositories;

public class BuyerRepository : Repository<Buyer>
{
    public BuyerRepository(MarketplaceDbContext db) : base(db) { }

    public Task<Buyer> GetByEmailAsync(string email) =>
        Set.FirstOrDefaultAsync(b => b.Email == email);

    public Task<bool> EmailExistsAsync(string email) =>
        Set.AnyAsync(b => b.Email == email);

    /// <summary>Имена покупателей по идентификаторам (для списков обращений и возвратов).</summary>
    public async Task<Dictionary<int, string>> GetNamesAsync(IEnumerable<int> ids)
    {
        var list = ids.Distinct().ToList();
        var rows = await Set.AsNoTracking().Where(b => list.Contains(b.BuyerId))
            .Select(b => new { b.BuyerId, b.LastName, b.FirstName }).ToListAsync();
        return rows.ToDictionary(r => r.BuyerId, r => r.LastName + " " + r.FirstName);
    }
}

public class SellerRepository : Repository<Seller>
{
    public SellerRepository(MarketplaceDbContext db) : base(db) { }

    public Task<Seller> GetByEmailAsync(string email) =>
        Set.FirstOrDefaultAsync(s => s.Email == email);

    public Task<bool> EmailExistsAsync(string email) =>
        Set.AnyAsync(s => s.Email == email);

    public async Task<Dictionary<int, string>> GetNamesAsync(IEnumerable<int> ids)
    {
        var list = ids.Distinct().ToList();
        var rows = await Set.AsNoTracking().Where(s => list.Contains(s.SellerId))
            .Select(s => new { s.SellerId, s.CompanyName }).ToListAsync();
        return rows.ToDictionary(r => r.SellerId, r => r.CompanyName);
    }
}

public class AdministratorRepository : Repository<Administrator>
{
    public AdministratorRepository(MarketplaceDbContext db) : base(db) { }

    public Task<Administrator> GetByEmailAsync(string email) =>
        Set.FirstOrDefaultAsync(a => a.Email == email);

    public Task<bool> EmailExistsAsync(string email) => Set.AnyAsync(a => a.Email == email);

    public override Task<List<Administrator>> ListAsync() => Set.AsNoTracking().OrderBy(a => a.FullName).ToListAsync();

    /// <summary>Есть ли записи, ссылающиеся на сотрудника (обращения, жалобы, решения, настройки): такого сотрудника нельзя удалить.</summary>
    public async Task<bool> HasReferencesAsync(int adminId) =>
        await Db.SupportTickets.AnyAsync(t => t.AssignedTo == adminId)
        || await Db.Complaints.AnyAsync(c => c.ProcessedBy == adminId)
        || await Db.ReturnLimitSettings.AnyAsync(s => s.UpdatedBy == adminId)
        || await Db.StrategicDecisions.AnyAsync(d => d.CreatedBy == adminId);

    public async Task<Dictionary<int, string>> GetNamesAsync(IEnumerable<int> ids)
    {
        var list = ids.Distinct().ToList();
        var rows = await Set.AsNoTracking().Where(a => list.Contains(a.AdminId)).Select(a => new { a.AdminId, a.FullName }).ToListAsync();
        return rows.ToDictionary(r => r.AdminId, r => r.FullName);
    }
}

public class PartnerRepository
{
    private readonly MarketplaceDbContext _db;

    public PartnerRepository(MarketplaceDbContext db)
    {
        _db = db;
    }

    public Task<PaymentPartner> GetActivePaymentPartnerAsync() =>
        _db.PaymentPartners.FirstOrDefaultAsync(p => p.Status == PartnerStatus.Active);

    public Task<LogisticsPartner> GetActiveLogisticsPartnerAsync() =>
        _db.LogisticsPartners.FirstOrDefaultAsync(p => p.Status == PartnerStatus.Active);

    /// <summary>Добавление партнёров (используется при начальном наполнении базы).</summary>
    public void AddPartners(PaymentPartner payment, LogisticsPartner logistics)
    {
        _db.PaymentPartners.Add(payment);
        _db.LogisticsPartners.Add(logistics);
    }
}
