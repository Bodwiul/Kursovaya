using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Marketplace.Data;

/// <summary>
/// Нужна только инструментам командной строки (dotnet ef migrations ...): создаёт контекст без запуска приложения.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<MarketplaceDbContext>
{
    public MarketplaceDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<MarketplaceDbContext>()
            .UseSqlServer(@"Server=(localdb)\MSSQLLocalDB;Database=MarketplaceDb;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        return new MarketplaceDbContext(options);
    }
}
