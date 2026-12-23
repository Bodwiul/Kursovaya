using Marketplace.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Data;

/// <summary>Контекст данных маркетплейса: отображение модели данных (лр5) на базу Microsoft SQL Server.</summary>
public class MarketplaceDbContext : DbContext
{
    public MarketplaceDbContext(DbContextOptions<MarketplaceDbContext> options) : base(options)
    {
    }

    public DbSet<Buyer> Buyers => Set<Buyer>();
    public DbSet<Seller> Sellers => Set<Seller>();
    public DbSet<Administrator> Administrators => Set<Administrator>();
    public DbSet<PaymentPartner> PaymentPartners => Set<PaymentPartner>();
    public DbSet<LogisticsPartner> LogisticsPartners => Set<LogisticsPartner>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductPhoto> ProductPhotos => Set<ProductPhoto>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PromoCode> PromoCodes => Set<PromoCode>();
    public DbSet<Delivery> Deliveries => Set<Delivery>();
    public DbSet<Return> Returns => Set<Return>();
    public DbSet<ReturnLimit> ReturnLimits => Set<ReturnLimit>();
    public DbSet<ReturnLimitSettings> ReturnLimitSettings => Set<ReturnLimitSettings>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<ReviewPhoto> ReviewPhotos => Set<ReviewPhoto>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<Complaint> Complaints => Set<Complaint>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<StaffRole> Roles => Set<StaffRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<StrategicDecision> StrategicDecisions => Set<StrategicDecision>();
    public DbSet<CustomerSegment> CustomerSegments => Set<CustomerSegment>();
    public DbSet<BackupRecord> BackupRecords => Set<BackupRecord>();
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Все классы IEntityTypeConfiguration<T> из этой сборки (папка Configurations).
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MarketplaceDbContext).Assembly);

        // Дополнительные поля BR-27. Не заменяем конфигурации с CHECK-ограничениями этапа 4.1.
        modelBuilder.Entity<Buyer>().Property(b => b.ReturnBalance).HasColumnType("decimal(18,2)").HasDefaultValue(0m).IsConcurrencyToken();
        modelBuilder.Entity<Buyer>().ToTable("Buyers", t =>
            t.HasCheckConstraint("CK_Buyers_ReturnBalance", "[ReturnBalance] >= 0"));
        modelBuilder.Entity<Return>().Property(r => r.ReservedFee).HasColumnType("decimal(18,2)").HasDefaultValue(0m).IsConcurrencyToken();
        modelBuilder.Entity<Return>().Property(r => r.RefundBaseAmount).HasColumnType("decimal(18,2)");
        modelBuilder.Entity<Return>().Property(r => r.Status).IsConcurrencyToken();
        modelBuilder.Entity<Return>().ToTable("Returns", t =>
        {
            t.HasCheckConstraint("CK_Returns_ReservedFee", "[ReservedFee] >= 0 AND [ReservedFee] <= [PaymentAmount]");
            t.HasCheckConstraint("CK_Returns_RefundBaseAmount", "[RefundBaseAmount] IS NULL OR [RefundBaseAmount] >= 0");
        });
        modelBuilder.Entity<ReturnLimit>().Property(r => r.UsedCount).IsConcurrencyToken();

        // EF Core 8: SQL Server не поддерживает прямой OUTPUT для таблиц с активными триггерами.
        modelBuilder.Entity<Return>().ToTable(t => t.UseSqlOutputClause(false));
        modelBuilder.Entity<OrderItem>().ToTable(t => t.UseSqlOutputClause(false));
        modelBuilder.Entity<ReturnLimit>().ToTable(t => t.UseSqlOutputClause(false));

        // По умолчанию каскадное удаление запрещено: это исключает «циклы каскадов» SQL Server
        foreach (var fk in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
        {
            fk.DeleteBehavior = DeleteBehavior.Restrict;
        }

        // Каскад разрешён только для «частей целого»: фотографии и позиции заказа удаляются вместе с владельцем.
        modelBuilder.Entity<ProductPhoto>().HasOne(p => p.Product).WithMany(p => p.Photos)
            .HasForeignKey(p => p.ProductId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<ReviewPhoto>().HasOne(p => p.Review).WithMany(r => r.Photos)
            .HasForeignKey(p => p.ReviewId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<OrderItem>().HasOne(i => i.Order).WithMany(o => o.Items)
            .HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<RolePermission>().HasOne(r => r.Role).WithMany()
            .HasForeignKey(r => r.RoleId).OnDelete(DeleteBehavior.Cascade);
    }
}
