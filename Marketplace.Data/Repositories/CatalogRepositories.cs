using Marketplace.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Data.Repositories;

/// <summary>Критерии поиска товаров в каталоге (FE-3).</summary>
public class ProductSearchCriteria
{
    public string Text { get; set; }
    public int? CategoryId { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public double? MinRating { get; set; }
    public string SellerName { get; set; }
    public bool OnlyInStock { get; set; }
    /// <summary>relevance | price_asc | price_desc | rating | date</summary>
    public string SortBy { get; set; } = "relevance";
}

/// <summary>Строка списка товаров (проекция: в запрос попадают только нужные столбцы).</summary>
public class ProductListItem
{
    public int ProductId { get; set; }
    public string Name { get; set; }
    public string SellerName { get; set; }
    public string CategoryName { get; set; }
    public decimal Price { get; set; }
    public int Quantity { get; set; }
    public double? Rating { get; set; }
    public int ReviewCount { get; set; }
}

public class CategoryRepository : Repository<Category>
{
    public CategoryRepository(MarketplaceDbContext db) : base(db) { }

    public override Task<List<Category>> ListAsync() =>
        Set.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
}

public class ProductRepository : Repository<Product>
{
    public ProductRepository(MarketplaceDbContext db) : base(db) { }

    /// <summary>Поиск опубликованных товаров с фильтрами и сортировкой. Условия формируются динамически и выполняются на стороне SQL Server.</summary>
    public async Task<List<ProductListItem>> SearchAsync(ProductSearchCriteria c)
    {
        var q = Set.AsNoTracking().Where(p => p.Status == ProductStatus.Published);

        if (!string.IsNullOrWhiteSpace(c.Text))
        {
            var text = c.Text.Trim();
            q = q.Where(p => p.Name.Contains(text) || p.Description.Contains(text));
        }
        if (c.CategoryId.HasValue) q = q.Where(p => p.CategoryId == c.CategoryId.Value);
        if (c.MinPrice.HasValue) q = q.Where(p => p.Price >= c.MinPrice.Value);
        if (c.MaxPrice.HasValue) q = q.Where(p => p.Price <= c.MaxPrice.Value);
        if (!string.IsNullOrWhiteSpace(c.SellerName))
        {
            var seller = c.SellerName.Trim();
            q = q.Where(p => p.Seller.CompanyName.Contains(seller));
        }
        if (c.OnlyInStock) q = q.Where(p => p.Quantity > 0);

        var projected = q.Select(p => new ProductListItem
        {
            ProductId = p.ProductId,
            Name = p.Name,
            SellerName = p.Seller.CompanyName,
            CategoryName = p.Category.Name,
            Price = p.Price,
            Quantity = p.Quantity,
            Rating = Db.Reviews
                .Where(r => r.ProductId == p.ProductId && r.Status == ReviewStatus.Published)
                .Average(r => (double?)r.Rating),
            ReviewCount = Db.Reviews
                .Count(r => r.ProductId == p.ProductId && r.Status == ReviewStatus.Published)
        });

        if (c.MinRating.HasValue) projected = projected.Where(x => x.Rating >= c.MinRating.Value);

        projected = c.SortBy switch
        {
            "price_asc" => projected.OrderBy(x => x.Price),
            "price_desc" => projected.OrderByDescending(x => x.Price),
            "rating" => projected.OrderByDescending(x => x.Rating).ThenBy(x => x.Name),
            "date" => projected.OrderByDescending(x => x.ProductId),
            _ => projected.OrderBy(x => x.Name)
        };

        return await projected.ToListAsync();
    }

    /// <summary>Товар с фотографиями, продавцом и категорией (отслеживаемый).</summary>
    public Task<Product> GetWithDetailsAsync(int id) =>
        Set.Include(p => p.Photos).Include(p => p.Seller).Include(p => p.Category)
           .FirstOrDefaultAsync(p => p.ProductId == id);

    public Task<List<Product>> GetManyAsync(IEnumerable<int> ids)
    {
        var list = ids.Distinct().ToList();
        return Set.Include(p => p.Seller).Where(p => list.Contains(p.ProductId)).ToListAsync();
    }

    public Task<List<Product>> ListBySellerAsync(int sellerId, string status, string text)
    {
        var q = Set.AsNoTracking().Include(p => p.Category)
                   .Where(p => p.SellerId == sellerId && p.Status != ProductStatus.Archived);
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(p => p.Status == status);
        if (!string.IsNullOrWhiteSpace(text)) q = q.Where(p => p.Name.Contains(text.Trim()));
        return q.OrderByDescending(p => p.ProductId).ToListAsync();
    }

    public Task<List<Product>> ListByStatusAsync(string status) =>
        Set.AsNoTracking().Include(p => p.Seller).Include(p => p.Category)
           .Where(p => p.Status == status).OrderBy(p => p.UpdatedDate).ToListAsync();

    public Task<int> CountBySellerAsync(int sellerId, string status) =>
        Set.CountAsync(p => p.SellerId == sellerId && p.Status == status);

    public Task<int> CountByStatusAsync(string status) =>
        Set.CountAsync(p => p.Status == status);
}

public class ProductPhotoRepository : Repository<ProductPhoto>
{
    public ProductPhotoRepository(MarketplaceDbContext db) : base(db) { }
}

public class ReviewRepository : Repository<Review>
{
    public ReviewRepository(MarketplaceDbContext db) : base(db) { }

    public Task<List<Review>> ListPublishedByProductAsync(int productId) =>
        Set.AsNoTracking().Include(r => r.Buyer)
           .Where(r => r.ProductId == productId && r.Status == ReviewStatus.Published)
           .OrderByDescending(r => r.CreatedDate).ToListAsync();

    public Task<List<Review>> ListByStatusAsync(string status) =>
        Set.AsNoTracking().Include(r => r.Product).Include(r => r.Buyer)
           .Where(r => r.Status == status).OrderBy(r => r.CreatedDate).ToListAsync();

    public Task<bool> ExistsAsync(int buyerId, int productId) =>
        Set.AnyAsync(r => r.BuyerId == buyerId && r.ProductId == productId && r.Status != ReviewStatus.Rejected);

    public Task<Review> GetWithProductAsync(int id) =>
        Set.Include(r => r.Product).FirstOrDefaultAsync(r => r.ReviewId == id);

    public Task<int> CountByStatusAsync(string status) =>
        Set.CountAsync(r => r.Status == status);

    /// <summary>Опубликованные отзывы о товарах продавца (для ответов).</summary>
    public Task<List<Review>> ListBySellerAsync(int sellerId) =>
        Set.AsNoTracking().Include(r => r.Product).Include(r => r.Buyer)
           .Where(r => r.Product.SellerId == sellerId && r.Status == ReviewStatus.Published)
           .OrderByDescending(r => r.CreatedDate).ToListAsync();
}
