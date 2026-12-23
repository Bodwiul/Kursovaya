using Marketplace.Data.Entities;
using Marketplace.Data.Repositories;
using Marketplace.Services.Models;

namespace Marketplace.Services;

/// <summary>Работа администратора: модерация товаров и отзывов, настройки лимитов возвратов (FE-9, BR-9, BR-25, BR-26, BR-36).</summary>
public class ModerationService
{
    private readonly IUnitOfWorkFactory _factory;

    public ModerationService(IUnitOfWorkFactory factory)
    {
        _factory = factory;
    }

    public async Task<ModerationCounters> GetCountersAsync(int adminId)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ModerateContent);
        return new ModerationCounters
        {
            Products = await uow.Products.CountByStatusAsync(ProductStatus.OnModeration),
            Reviews = await uow.Reviews.CountByStatusAsync(ReviewStatus.OnModeration),
            Complaints = await uow.Complaints.CountOpenAsync()
        };
    }

    public async Task<List<Product>> ListPendingProductsAsync(int adminId)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ModerateContent);
        return await uow.Products.ListByStatusAsync(ProductStatus.OnModeration);
    }

    public async Task<List<Review>> ListPendingReviewsAsync(int adminId)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ModerateContent);
        return await uow.Reviews.ListByStatusAsync(ReviewStatus.OnModeration);
    }

    public async Task ReviewProductAsync(int adminId, int productId, bool approve, string reason)
    {
        if (!approve && string.IsNullOrWhiteSpace(reason)) throw new BusinessException("Укажите причину отклонения.");
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ModerateContent);
        var product = await uow.Products.GetByIdAsync(productId) ?? throw new BusinessException("Товар не найден.");
        if (product.Status != ProductStatus.OnModeration) throw new BusinessException("Товар уже обработан.");

        product.Status = approve ? ProductStatus.Published : ProductStatus.Rejected;
        product.UpdatedDate = DateTime.Now;
        uow.Notify(product.SellerId, UserTypes.Seller, NotificationTypes.Order,
            approve ? $"Товар «{product.Name}» прошёл модерацию и опубликован."
                    : $"Товар «{product.Name}» отклонён модератором. Причина: {reason.Trim()}");
        await uow.SaveOrConflictAsync();
    }

    public async Task ReviewReviewAsync(int adminId, int reviewId, bool approve, string reason)
    {
        if (!approve && string.IsNullOrWhiteSpace(reason)) throw new BusinessException("Укажите причину отклонения.");
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ModerateContent);
        var review = await uow.Reviews.GetWithProductAsync(reviewId) ?? throw new BusinessException("Отзыв не найден.");
        if (review.Status != ReviewStatus.OnModeration) throw new BusinessException("Отзыв уже обработан.");

        review.Status = approve ? ReviewStatus.Published : ReviewStatus.Rejected;
        uow.Notify(review.BuyerId, UserTypes.Buyer, NotificationTypes.Order,
            approve ? $"Ваш отзыв о товаре «{review.Product.Name}» опубликован."
                    : $"Ваш отзыв о товаре «{review.Product.Name}» отклонён. Причина: {reason.Trim()}");
        await uow.SaveOrConflictAsync();
    }

    // ---------- настройки лимитов возвратов ----------

    public async Task<ReturnLimitSettings> GetReturnSettingsAsync(int adminId)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.EditSettings);
        var settings = await uow.ReturnSettings.GetCurrentAsync()
               ?? new ReturnLimitSettings
               {
                   MaxCountPerYear = 5, PaymentAmount = 300m, ApplicableCategories = "",
                   UpdatedDate = DateTime.Now
               };
        settings.ResetDate = BusinessCalendar.NextReturnReset(DateTime.Today);
        return settings;
    }
    public async Task<(Product Product, List<AuditLog> Changes)>
    GetProductModerationDetailsAsync(int adminId, int productId)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ModerateContent);
        var product = await uow.Products.GetWithDetailsAsync(productId)
            ?? throw new BusinessException("Товар не найден.");
        if (product.Status != ProductStatus.OnModeration)
            throw new BusinessException("Товар уже не находится на модерации. Обновите список.");

        var changes = await uow.Audit.ListProductModerationChangesAsync(
            productId, product.SellerId);
        return (product, changes);
    }

    public async Task SaveReturnSettingsAsync(int adminId, int maxPerYear, decimal fee, IEnumerable<int> categoryIds)
    {
        if (maxPerYear < 1 || maxPerYear > 50) throw new BusinessException("Число возвратов в год должно быть от 1 до 50.");
        if (fee < 0) throw new BusinessException("Плата за возврат не может быть отрицательной.");

        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.EditSettings);
        var settings = await uow.ReturnSettings.GetCurrentAsync();
        if (settings == null)
        {
            settings = new ReturnLimitSettings();
            uow.ReturnSettings.Add(settings);
        }
        settings.MaxCountPerYear = maxPerYear;
        settings.PaymentAmount = fee;
        settings.ResetDate = BusinessCalendar.NextReturnReset(DateTime.Today);
        settings.ApplicableCategories = string.Join(",", categoryIds ?? Enumerable.Empty<int>());
        settings.UpdatedBy = adminId;
        settings.UpdatedDate = DateTime.Now;
        await uow.SaveOrConflictAsync();    // изменение фиксируется в журнале аудита перехватчиком (NFR-21)
    }

    public async Task<List<Category>> GetCategoriesAsync()
    {
        await using var uow = _factory.Create();
        return await uow.Categories.ListAsync();
    }
}
