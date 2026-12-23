using Marketplace.Data.Entities;
using Marketplace.Data.Repositories;
using Marketplace.Services.Models;

namespace Marketplace.Services;

/// <summary>Кабинет продавца: товары и сводка (FE-2, FE-8, BR-7…BR-10).</summary>
public class SellerService
{
    private const int MaxPhotos = 10;
    private readonly IUnitOfWorkFactory _factory;

    public SellerService(IUnitOfWorkFactory factory)
    {
        _factory = factory;
    }

    public async Task<SellerDashboard> GetDashboardAsync(int sellerId)
    {
        await using var uow = _factory.Create();
        return new SellerDashboard
        {
            Published = await uow.Products.CountBySellerAsync(sellerId, ProductStatus.Published),
            OnModeration = await uow.Products.CountBySellerAsync(sellerId, ProductStatus.OnModeration),
            ReturnRequests = await uow.Returns.CountNewBySellerAsync(sellerId)
        };
    }

    public async Task<List<Product>> ListProductsAsync(int sellerId, string status, string text)
    {
        await using var uow = _factory.Create();
        return await uow.Products.ListBySellerAsync(sellerId, status, text);
    }

    public async Task<ProductEditModel> GetForEditAsync(int sellerId, int productId)
    {
        await using var uow = _factory.Create();
        var p = await uow.Products.GetWithDetailsAsync(productId);
        if (p == null || p.SellerId != sellerId) throw new BusinessException("Товар не найден.");
        return new ProductEditModel
        {
            ProductId = p.ProductId, Name = p.Name, CategoryId = p.CategoryId, Price = p.Price,
            Quantity = p.Quantity, Description = p.Description,
            Characteristics = ParseCharacteristics(p.Characteristics),
            PhotoUrls = p.Photos.OrderBy(x => x.SortOrder).Select(x => x.Url).ToList()
        };
    }

    public async Task<string> GetStatusAsync(int sellerId, int productId)
    {
        await using var uow = _factory.Create();
        var p = await uow.Products.GetByIdAsync(productId);
        if (p == null || p.SellerId != sellerId) throw new BusinessException("Товар не найден.");
        return p.Status;
    }

    /// <summary>Сохраняет товар как черновик (новый или изменённый) и возвращает его идентификатор.</summary>
    public async Task<int> SaveAsync(int sellerId, ProductEditModel m)
    {
        Validate(m);
        await using var uow = _factory.Create();
        var seller = await uow.Sellers.GetByIdAsync(sellerId);
        if (seller == null || seller.Status == AccountStatus.Blocked)
            throw new BusinessException("Аккаунт продавца недоступен.");

        Product product;
        if (m.ProductId == 0)
        {
            product = new Product { SellerId = sellerId, CreatedDate = DateTime.Now };
            uow.Products.Add(product);
        }
        else
        {
            product = await uow.Products.GetWithDetailsAsync(m.ProductId);
            if (product == null || product.SellerId != sellerId) throw new BusinessException("Товар не найден.");
            if (product.Status == ProductStatus.Archived) throw new BusinessException("Товар находится в архиве.");
        }

        product.Name = m.Name.Trim();
        product.CategoryId = m.CategoryId;
        product.Price = m.Price;
        product.Quantity = m.Quantity;
        product.Description = m.Description.Trim();
        product.Characteristics = string.Join("\n", m.Characteristics
            .Where(c => !string.IsNullOrWhiteSpace(c.Key)).Select(c => c.Key.Trim() + ": " + (c.Value ?? "").Trim()));
        product.Status = ProductStatus.Draft;     // после любого изменения товар снова проходит модерацию (BR-9)
        product.UpdatedDate = DateTime.Now;
        if (product.ProductId != 0)
        {
            var before = product.Photos.OrderBy(p => p.SortOrder).Select(p => p.Url).ToList();
            var after = m.PhotoUrls.ToList();
            for (int i = 0; i < Math.Max(before.Count, after.Count); i++)
            {
                var oldUrl = i < before.Count ? before[i] : "";
                var newUrl = i < after.Count ? after[i] : "";
                if (string.Equals(oldUrl, newUrl, StringComparison.Ordinal)) continue;
                var field = $"Photo[{i + 1}]: ";
                uow.Audit.Add(new AuditLog
                {
                    UserId = sellerId,
                    UserType = UserTypes.Seller,
                    Action = "Изменение",
                    EntityType = "Product",
                    EntityId = product.ProductId,
                    OldValue = field + oldUrl,
                    NewValue = field + newUrl,
                    Timestamp = DateTime.Now
                });
            }
        }


        product.Photos.Clear();
        int order = 0;
        foreach (var url in m.PhotoUrls) product.Photos.Add(new ProductPhoto { Url = url, SortOrder = order++ });

        await uow.SaveOrConflictAsync();
        return product.ProductId;
    }

    /// <summary>Отправляет черновик на модерацию. Требуется от 1 до 10 фотографий (BR-8).</summary>
    public async Task SubmitForModerationAsync(int sellerId, int productId)
    {
        await using var uow = _factory.Create();
        var p = await uow.Products.GetWithDetailsAsync(productId);
        if (p == null || p.SellerId != sellerId) throw new BusinessException("Товар не найден.");
        if (p.Status != ProductStatus.Draft && p.Status != ProductStatus.Rejected)
            throw new BusinessException("На модерацию можно отправить только черновик или отклонённый товар.");
        if (p.Photos.Count < 1) throw new BusinessException("Добавьте хотя бы одну фотографию товара.");

        p.Status = ProductStatus.OnModeration;
        p.UpdatedDate = DateTime.Now;
        await uow.SaveOrConflictAsync();
    }

    /// <summary>«Удаление» товара: перевод в архив; история заказов сохраняется.</summary>
    public async Task ArchiveAsync(int sellerId, int productId)
    {
        await using var uow = _factory.Create();
        var p = await uow.Products.GetByIdAsync(productId);
        if (p == null || p.SellerId != sellerId) throw new BusinessException("Товар не найден.");
        p.Status = ProductStatus.Archived;
        p.UpdatedDate = DateTime.Now;
        await uow.SaveOrConflictAsync();
    }

    // ---------- отзывы ----------

    public async Task<List<Review>> ListReviewsAsync(int sellerId)
    {
        await using var uow = _factory.Create();
        return await uow.Reviews.ListBySellerAsync(sellerId);
    }

    /// <summary>Ответ продавца на опубликованный отзыв (BR-24: в течение 48 часов).</summary>
    public async Task ReplyToReviewAsync(int sellerId, int reviewId, string text)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new BusinessException("Введите текст ответа.");
        if (text.Length > 2000) throw new BusinessException("Ответ не должен превышать 2000 символов.");
        await using var uow = _factory.Create();
        var review = await uow.Reviews.GetWithProductAsync(reviewId) ?? throw new BusinessException("Отзыв не найден.");
        if (review.Product.SellerId != sellerId) throw new BusinessException("Отзыв не найден.");
        if (review.Status != ReviewStatus.Published) throw new BusinessException("Отвечать можно только на опубликованные отзывы.");
        if (!string.IsNullOrEmpty(review.SellerReply)) throw new BusinessException("Вы уже ответили на этот отзыв.");

        review.SellerReply = text.Trim();
        review.ReplyDate = DateTime.Now;
        uow.Notify(review.BuyerId, UserTypes.Buyer, NotificationTypes.Order,
            $"Продавец ответил на ваш отзыв о товаре «{review.Product.Name}».");
        await uow.SaveOrConflictAsync();
    }

    public async Task<List<Category>> GetCategoriesAsync()
    {
        await using var uow = _factory.Create();
        return await uow.Categories.ListAsync();
    }

    private static void Validate(ProductEditModel m)
    {
        if (string.IsNullOrWhiteSpace(m.Name)) throw new BusinessException("Укажите название товара.");
        if (m.Name.Trim().Length > 200) throw new BusinessException("Название товара не должно превышать 200 символов.");
        if (m.CategoryId <= 0) throw new BusinessException("Выберите категорию товара.");           // BR-7
        if (m.Price <= 0) throw new BusinessException("Цена должна быть больше нуля.");
        if (m.Quantity < 0) throw new BusinessException("Остаток не может быть отрицательным.");
        if (string.IsNullOrWhiteSpace(m.Description)) throw new BusinessException("Заполните описание товара.");
        if (m.PhotoUrls.Count > MaxPhotos) throw new BusinessException($"Можно загрузить не более {MaxPhotos} фотографий.");
    }

    /// <summary>Разбор строки характеристик «название: значение».</summary>
    public static List<KeyValuePair<string, string>> ParseCharacteristics(string text)
    {
        var list = new List<KeyValuePair<string, string>>();
        if (string.IsNullOrWhiteSpace(text)) return list;
        foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var idx = line.IndexOf(':');
            if (idx < 0) list.Add(new KeyValuePair<string, string>(line.Trim(), ""));
            else list.Add(new KeyValuePair<string, string>(line.Substring(0, idx).Trim(), line.Substring(idx + 1).Trim()));
        }
        return list;
    }
}
