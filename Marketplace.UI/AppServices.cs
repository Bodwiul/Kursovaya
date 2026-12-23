using Marketplace.Data.Auditing;
using Marketplace.Data.Repositories;
using Marketplace.Services;
using Marketplace.Services.Gateways;

namespace Marketplace.UI;

/// <summary>Корневой компонент композиции: создаёт слой данных и сервисы и предоставляет их формам.</summary>
public static class AppServices
{
    public static CurrentUserContext CurrentUser { get; private set; }
    public static AuthService Auth { get; private set; }
    public static CatalogService Catalog { get; private set; }
    public static OrderService Orders { get; private set; }
    public static ReturnService Returns { get; private set; }
    public static ReviewService Reviews { get; private set; }
    public static SellerService Seller { get; private set; }
    public static ModerationService Moderation { get; private set; }
    public static SupportService Support { get; private set; }
    public static NotificationService Notifications { get; private set; }
    public static AnalyticsService Analytics { get; private set; }
    public static MarketingService Marketing { get; private set; }
    public static StrategyService Strategy { get; private set; }
    public static AdminService Admin { get; private set; }
    public static ItService It { get; private set; }
    public static PasswordResetService PasswordReset { get; private set; }
    public static OutboxEmailSender Email { get; private set; }

    /// <summary>Создаёт БД (при первом запуске), загружает демонстрационные данные и собирает сервисы.</summary>
    public static async Task InitializeAsync(string connectionString)
    {
        CurrentUser = new CurrentUserContext();
        var factory = new UnitOfWorkFactory(connectionString,CurrentUser, AppConfig.GetConnectionString("Analytics"));
        IPaymentGateway gateway = new FakePaymentGateway();

        Auth = new AuthService(factory, CurrentUser);
        var catalogReplica = new CatalogReplicaReader(AppConfig.GetConnectionString("Catalog"), connectionString);
        Catalog = new CatalogService(factory, catalogReplica);
        Orders = new OrderService(factory, gateway);
        Returns = new ReturnService(factory, gateway);
        Reviews = new ReviewService(factory);
        Seller = new SellerService(factory);
        Moderation = new ModerationService(factory);
        Support = new SupportService(factory);
        Notifications = new NotificationService(factory);
        Analytics = new AnalyticsService(factory);
        Marketing = new MarketingService(factory);
        Strategy = new StrategyService(factory);
        Admin = new AdminService(factory);
        It = new ItService(factory);
        Email = new OutboxEmailSender(System.IO.Path.Combine(AppContext.BaseDirectory, "outbox"));
        PasswordReset = new PasswordResetService(factory, Email);

        await DatabaseInitializer.InitializeAsync(factory);       
    }
}
