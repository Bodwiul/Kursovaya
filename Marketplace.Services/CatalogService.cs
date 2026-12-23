using Marketplace.Data.Entities;
using Marketplace.Data.Repositories;
using Marketplace.Services.Models;

namespace Marketplace.Services;

/// <summary>Каталог: категории, поиск и карточка товара (FE-3).</summary>
public class CatalogService
{
    private readonly IUnitOfWorkFactory _factory;
    private readonly CatalogReplicaReader _replica;

    public CatalogService(
        IUnitOfWorkFactory factory,
        CatalogReplicaReader replica)
    {
        _factory = factory;
        _replica = replica;
    }

    public Task<List<Category>> GetCategoriesAsync()
    {
        return _replica.GetCategoriesAsync();
    }

    public async Task<List<ProductListItem>> SearchAsync(
    ProductSearchCriteria criteria)
    {
        if (criteria.MinPrice.HasValue &&
            criteria.MaxPrice.HasValue &&
            criteria.MinPrice > criteria.MaxPrice)
        {
            throw new BusinessException(
                "Минимальная цена не может быть больше максимальной.");
        }

        return await _replica.SearchAsync(criteria);
    }

    public async Task<ProductDetails> GetDetailsAsync(int productId)
    {
        await using var uow = _factory.Create();
        var product = await uow.Products.GetWithDetailsAsync(productId);
        if (product == null || product.Status != ProductStatus.Published)
            throw new BusinessException("Товар не найден или снят с публикации.");

        var reviews = await uow.Reviews.ListPublishedByProductAsync(productId);
        return new ProductDetails
        {
            Product = product,
            PhotoUrls = product.Photos.OrderBy(p => p.SortOrder).Select(p => p.Url).ToList(),
            Reviews = reviews.Select(r => new ReviewItem
            {
                Author = r.Buyer.FirstName + " " + r.Buyer.LastName.Substring(0, 1) + ".",
                Rating = r.Rating, Text = r.Text, Date = r.CreatedDate, Reply = r.SellerReply
            }).ToList(),
            Rating = reviews.Count == 0 ? null : reviews.Average(r => (double?)r.Rating)
        };
    }
}
