using Marketplace.Data.Auditing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Marketplace.Data.Repositories;

/// <summary>Конфликт при одновременном изменении одних и тех же данных (оптимистичная блокировка).</summary>
public class ConcurrencyConflictException : Exception
{
    public ConcurrencyConflictException(Exception inner)
        : base("Данные были изменены другим пользователем. Обновите экран и повторите действие.", inner) { }
}

/// <summary>Единица работы: один контекст БД, набор репозиториев и управление транзакцией.</summary>
public interface IUnitOfWork : IAsyncDisposable
{
    BuyerRepository Buyers { get; }
    SellerRepository Sellers { get; }
    AdministratorRepository Administrators { get; }
    PartnerRepository Partners { get; }
    CategoryRepository Categories { get; }
    ProductRepository Products { get; }
    ProductPhotoRepository ProductPhotos { get; }
    ReviewRepository Reviews { get; }
    OrderRepository Orders { get; }
    PaymentRepository Payments { get; }
    DeliveryRepository Deliveries { get; }
    PromoCodeRepository PromoCodes { get; }
    ReturnRepository Returns { get; }
    ReturnLimitRepository ReturnLimits { get; }
    ReturnLimitSettingsRepository ReturnSettings { get; }
    SupportTicketRepository Tickets { get; }
    ComplaintRepository Complaints { get; }
    NotificationRepository Notifications { get; }
    AuditLogRepository Audit { get; }
    StaffRoleRepository Roles { get; }
    PasswordResetTokenRepository ResetTokens { get; }
    StrategicDecisionRepository Decisions { get; }
    CustomerSegmentRepository Segments { get; }
    IncidentRepository Incidents { get; }
    SystemSettingRepository Settings { get; }
    SystemRepository SystemInfo { get; }
    AnalyticsRepository Analytics { get; }

    Task<int> SaveChangesAsync();
    Task BeginTransactionAsync();
    Task CommitAsync();
}

public interface IUnitOfWorkFactory
{
    IUnitOfWork Create();
}

public class UnitOfWork : IUnitOfWork
{
    private readonly MarketplaceDbContext _db;
    private IDbContextTransaction _transaction;

    public UnitOfWork(MarketplaceDbContext db, string analyticsConnectionString = null)
    {
        _db = db;
        Buyers = new BuyerRepository(db);
        Sellers = new SellerRepository(db);
        Administrators = new AdministratorRepository(db);
        Partners = new PartnerRepository(db);
        Categories = new CategoryRepository(db);
        Products = new ProductRepository(db);
        ProductPhotos = new ProductPhotoRepository(db);
        Reviews = new ReviewRepository(db);
        Orders = new OrderRepository(db);
        Payments = new PaymentRepository(db);
        Deliveries = new DeliveryRepository(db);
        PromoCodes = new PromoCodeRepository(db);
        Returns = new ReturnRepository(db);
        ReturnLimits = new ReturnLimitRepository(db);
        ReturnSettings = new ReturnLimitSettingsRepository(db);
        Tickets = new SupportTicketRepository(db);
        Complaints = new ComplaintRepository(db);
        Notifications = new NotificationRepository(db);
        Audit = new AuditLogRepository(db);
        Roles = new StaffRoleRepository(db);
        ResetTokens = new PasswordResetTokenRepository(db);
        Decisions = new StrategicDecisionRepository(db);
        Segments = new CustomerSegmentRepository(db);
        Incidents = new IncidentRepository(db);
        Settings = new SystemSettingRepository(db);
        SystemInfo = new SystemRepository(db);
        Analytics = new AnalyticsRepository(db, analyticsConnectionString);
    }

    public BuyerRepository Buyers { get; }
    public SellerRepository Sellers { get; }
    public AdministratorRepository Administrators { get; }
    public PartnerRepository Partners { get; }
    public CategoryRepository Categories { get; }
    public ProductRepository Products { get; }
    public ProductPhotoRepository ProductPhotos { get; }
    public ReviewRepository Reviews { get; }
    public OrderRepository Orders { get; }
    public PaymentRepository Payments { get; }
    public DeliveryRepository Deliveries { get; }
    public PromoCodeRepository PromoCodes { get; }
    public ReturnRepository Returns { get; }
    public ReturnLimitRepository ReturnLimits { get; }
    public ReturnLimitSettingsRepository ReturnSettings { get; }
    public SupportTicketRepository Tickets { get; }
    public ComplaintRepository Complaints { get; }
    public NotificationRepository Notifications { get; }
    public AuditLogRepository Audit { get; }
    public StaffRoleRepository Roles { get; }
    public PasswordResetTokenRepository ResetTokens { get; }
    public StrategicDecisionRepository Decisions { get; }
    public CustomerSegmentRepository Segments { get; }
    public IncidentRepository Incidents { get; }
    public SystemSettingRepository Settings { get; }
    public SystemRepository SystemInfo { get; }
    public AnalyticsRepository Analytics { get; }

    public async Task<int> SaveChangesAsync()
    {
        try
        {
            return await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyConflictException(ex);
        }
    }

    public async Task BeginTransactionAsync() => _transaction = await _db.Database.BeginTransactionAsync();

    public async Task CommitAsync()
    {
        if (_transaction == null) return;
        await _transaction.CommitAsync();
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public async ValueTask DisposeAsync()
    {
        // Незавершённая транзакция откатывается при освобождении (см. IDbContextTransaction.Dispose).
        if (_transaction != null) await _transaction.DisposeAsync();
        await _db.DisposeAsync();
    }
}

public class UnitOfWorkFactory : IUnitOfWorkFactory
{
    private readonly DbContextOptions<MarketplaceDbContext> _options;
    private readonly string _analyticsConnectionString;

    public UnitOfWorkFactory(string connectionString, ICurrentUser currentUser,
        string analyticsConnectionString = null)
    {
        _analyticsConnectionString = analyticsConnectionString;
        _options = new DbContextOptionsBuilder<MarketplaceDbContext>()
            .UseSqlServer(connectionString)
            .AddInterceptors(new AuditSaveChangesInterceptor(currentUser))
            .Options;
    }

    public IUnitOfWork Create() => new UnitOfWork(new MarketplaceDbContext(_options), _analyticsConnectionString);

    /// <summary>Создаёт БД и таблицы по модели, если их ещё нет; возвращает true, если БД была создана сейчас.</summary>
    public async Task<bool> EnsureDatabaseCreatedAsync()
    {
        await using var db = new MarketplaceDbContext(_options);
        var created = await db.Database.EnsureCreatedAsync();
        await AnalyticsProcedures.EnsureInstalledAsync(db);
        await IntegrityTriggers.EnsureInstalledAsync(db);
        return created;
    }
}
