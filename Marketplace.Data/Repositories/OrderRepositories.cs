using Marketplace.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Data.Repositories;

public class OrderRepository : Repository<Order>
{
    public OrderRepository(MarketplaceDbContext db) : base(db) { }

    /// <summary>Заказ со всеми связанными данными (отслеживаемый — для изменения статуса).</summary>
    public Task<Order> GetWithDetailsAsync(int id) =>
        Set.Include(o => o.Items).ThenInclude(i => i.Product).ThenInclude(p => p.Seller)
           .Include(o => o.Payment).Include(o => o.Delivery).Include(o => o.Buyer).Include(o => o.PromoCode)
           .FirstOrDefaultAsync(o => o.OrderId == id);

    public Task<List<Order>> ListByBuyerAsync(int buyerId) =>
        Set.AsNoTracking()
           .Include(o => o.Items).ThenInclude(i => i.Product)
           .Include(o => o.Payment).Include(o => o.Delivery)
           .Where(o => o.BuyerId == buyerId)
           .OrderByDescending(o => o.OrderDate).ToListAsync();

    /// <summary>Заказы, содержащие товары продавца (оформление делит заказ по продавцам, поэтому подзаказ принадлежит одному продавцу).</summary>
    public Task<List<Order>> ListBySellerAsync(int sellerId, string status)
    {
        var q = Set.AsNoTracking()
                   .Include(o => o.Items).ThenInclude(i => i.Product)
                   .Include(o => o.Buyer).Include(o => o.Payment).Include(o => o.Delivery)
                   .Where(o => o.Items.Any(i => i.Product.SellerId == sellerId)
                               && o.Status != OrderStatus.AwaitingPayment);
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(o => o.Status == status);
        return q.OrderByDescending(o => o.OrderDate).ToListAsync();
    }

    public Task<List<Order>> ListByIdsAsync(IEnumerable<int> ids)
    {
        var list = ids.ToList();
        return Set.Include(o => o.Items).ThenInclude(i => i.Product).ThenInclude(p => p.Seller)
                  .Include(o => o.Payment).Include(o => o.Delivery)
                  .Where(o => list.Contains(o.OrderId)).ToListAsync();
    }

    /// <summary>Доставленные заказы покупателя (для оформления возвратов).</summary>
    public Task<List<Order>> ListDeliveredByBuyerAsync(int buyerId) =>
        Set.AsNoTracking()
           .Include(o => o.Items).ThenInclude(i => i.Product)
           .Include(o => o.Delivery).Include(o => o.Payment)
           .Where(o => o.BuyerId == buyerId && o.Status == OrderStatus.Delivered)
           .OrderByDescending(o => o.OrderDate).ToListAsync();

    public Task<bool> HasDeliveredAsync(int buyerId, int productId) =>
        Db.OrderItems.AnyAsync(i => i.ProductId == productId
                                    && i.Order.BuyerId == buyerId
                                    && i.Order.Status == OrderStatus.Delivered);

    public Task<int> CountActiveByBuyerAsync(int buyerId) =>
        Set.CountAsync(o => o.BuyerId == buyerId
                            && o.Status != OrderStatus.Delivered && o.Status != OrderStatus.Cancelled);

    public Task<int> CountAwaitingPaymentByBuyerAsync(int buyerId) =>
        Set.CountAsync(o => o.BuyerId == buyerId && o.Status == OrderStatus.AwaitingPayment);
}

public class PaymentRepository : Repository<Payment>
{
    public PaymentRepository(MarketplaceDbContext db) : base(db) { }
}

public class DeliveryRepository : Repository<Delivery>
{
    public DeliveryRepository(MarketplaceDbContext db) : base(db) { }

    public Task<Delivery> GetByOrderAsync(int orderId) =>
        Set.FirstOrDefaultAsync(d => d.OrderId == orderId);
}

public class PromoCodeRepository : Repository<PromoCode>
{
    public PromoCodeRepository(MarketplaceDbContext db) : base(db) { }

    public Task<PromoCode> GetByCodeAsync(string code) =>
        Set.FirstOrDefaultAsync(p => p.Code == code);
}
