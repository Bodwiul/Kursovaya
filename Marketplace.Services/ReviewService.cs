using Marketplace.Data.Entities;
using Marketplace.Data.Repositories;

namespace Marketplace.Services;

/// <summary>Отзывы покупателей (FE-11, BR-36, BR-37).</summary>
public class ReviewService
{
    private readonly IUnitOfWorkFactory _factory;

    public ReviewService(IUnitOfWorkFactory factory)
    {
        _factory = factory;
    }

    /// <summary>Отзыв может оставить покупатель, получивший товар; отзыв уходит на модерацию.</summary>
    public async Task AddAsync(int buyerId, int productId, int rating, string text, IEnumerable<string> photoUrls)
    {
        if (rating < 1 || rating > 5) throw new BusinessException("Оценка должна быть от 1 до 5.");
        if (string.IsNullOrWhiteSpace(text)) throw new BusinessException("Напишите текст отзыва.");
        if (text.Length > 2000) throw new BusinessException("Текст отзыва не должен превышать 2000 символов.");

        await using var uow = _factory.Create();
        if (!await uow.Orders.HasDeliveredAsync(buyerId, productId))
            throw new BusinessException("Оставить отзыв можно только о товаре, который вы получили.");
        if (await uow.Reviews.ExistsAsync(buyerId, productId))
            throw new BusinessException("Вы уже оставляли отзыв об этом товаре.");

        var review = new Review
        {
            BuyerId = buyerId, ProductId = productId, Rating = rating, Text = text.Trim(),
            Status = ReviewStatus.OnModeration, CreatedDate = DateTime.Now
        };
        foreach (var url in (photoUrls ?? Enumerable.Empty<string>()).Take(5))
            review.Photos.Add(new ReviewPhoto { Url = url });

        uow.Reviews.Add(review);
        await uow.SaveOrConflictAsync();
    }
}
