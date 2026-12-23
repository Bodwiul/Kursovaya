using Marketplace.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Data.Repositories;

public class CatalogReplicaReader
{
    private readonly DbContextOptions<MarketplaceDbContext> _catalogOptions;
    private readonly DbContextOptions<MarketplaceDbContext> _primaryOptions;

    public CatalogReplicaReader(
        string catalogConnectionString,
        string primaryConnectionString)
    {
        _catalogOptions =
            new DbContextOptionsBuilder<MarketplaceDbContext>()
                .UseSqlServer(catalogConnectionString)
                .Options;

        _primaryOptions =
            new DbContextOptionsBuilder<MarketplaceDbContext>()
                .UseSqlServer(primaryConnectionString)
                .Options;
    }

    public async Task<List<Category>> GetCategoriesAsync()
    {
        await using var db = new MarketplaceDbContext(_catalogOptions);

        return await db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    public async Task<List<ProductListItem>> SearchAsync(
        ProductSearchCriteria c)
    {
        await using var db = new MarketplaceDbContext(_catalogOptions);

        var q = db.Products.AsNoTracking()
            .Where(p => p.Status == ProductStatus.Published);

        if (!string.IsNullOrWhiteSpace(c.Text))
        {
            var text = c.Text.Trim();

            q = q.Where(p =>
                p.Name.Contains(text) ||
                p.Description.Contains(text));
        }

        if (c.CategoryId.HasValue)
            q = q.Where(p => p.CategoryId == c.CategoryId.Value);

        if (c.MinPrice.HasValue)
            q = q.Where(p => p.Price >= c.MinPrice.Value);

        if (c.MaxPrice.HasValue)
            q = q.Where(p => p.Price <= c.MaxPrice.Value);

        if (!string.IsNullOrWhiteSpace(c.SellerName))
        {
            var seller = c.SellerName.Trim();

            q = q.Where(p =>
                p.Seller.CompanyName.Contains(seller));
        }

        if (c.OnlyInStock)
            q = q.Where(p => p.Quantity > 0);

        var projected = q.Select(p => new ProductListItem
        {
            ProductId = p.ProductId,
            Name = p.Name,
            SellerName = p.Seller.CompanyName,
            CategoryName = p.Category.Name,
            Price = p.Price,
            Quantity = p.Quantity
        });

        projected = c.SortBy switch
        {
            "price_asc" => projected.OrderBy(x => x.Price),
            "price_desc" => projected.OrderByDescending(x => x.Price),
            "date" => projected.OrderByDescending(x => x.ProductId),
            _ => projected.OrderBy(x => x.Name)
        };

        var items = await projected.ToListAsync();

        if (items.Count == 0)
            return items;

        var ids = items.Select(x => x.ProductId).ToList();

        // Рейтинги получаем из основной базы.
        await using var primary =
            new MarketplaceDbContext(_primaryOptions);

        var ratings = await primary.Reviews
            .AsNoTracking()
            .Where(r =>
                ids.Contains(r.ProductId) &&
                r.Status == ReviewStatus.Published)
            .GroupBy(r => r.ProductId)
            .Select(g => new
            {
                ProductId = g.Key,
                Rating = g.Average(r => (double?)r.Rating),
                ReviewCount = g.Count()
            })
            .ToDictionaryAsync(x => x.ProductId);

        foreach (var item in items)
        {
            if (ratings.TryGetValue(item.ProductId, out var rating))
            {
                item.Rating = rating.Rating;
                item.ReviewCount = rating.ReviewCount;
            }
        }

        if (c.MinRating.HasValue)
            items = items
                .Where(x => x.Rating >= c.MinRating.Value)
                .ToList();

        if (c.SortBy == "rating")
            items = items
                .OrderByDescending(x => x.Rating)
                .ThenBy(x => x.Name)
                .ToList();

        return items;
    }
}