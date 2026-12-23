using Marketplace.Data.Entities;
using Marketplace.Data.Repositories;
using Marketplace.Services.Models;
using Marketplace.Services.Gateways;

namespace Marketplace.Services;

/// <summary>Оформление, оплата и выполнение заказов (FE-4, FE-5, FE-6, BR-12…BR-23).</summary>
public class OrderService
{
    public const decimal MinOrderAmount = 500m;            // BR-12
    public const decimal DeliveryCostPerOrder = 300m;      // заглушка расчёта: фиксированная стоимость доставки подзаказа

    private readonly IUnitOfWorkFactory _factory;
    private readonly IPaymentGateway _gateway;

    public OrderService(IUnitOfWorkFactory factory, IPaymentGateway gateway)
    {
        _factory = factory;
        _gateway = gateway;
    }

    // ---------- оформление ----------

    /// <summary>Расчёт итогов корзины с учётом промокода; заказ делится на подзаказы по продавцам (BR-15).</summary>
    public async Task<CheckoutPreview> PreviewAsync(Cart cart, string promoCode)
    {
        if (cart.IsEmpty) throw new BusinessException("Корзина пуста. Добавьте товары перед оформлением заказа.");   // BR-14
        await using var uow = _factory.Create();
        var promo = await FindValidPromoAsync(uow, promoCode);

        var preview = new CheckoutPreview();
        foreach (var group in cart.Items.GroupBy(i => i.SellerId))
        {
            var amount = group.Sum(i => i.Sum);
            preview.SubOrders.Add(new SubOrderPreview
            {
                SellerId = group.Key,
                SellerName = group.First().SellerName,
                ItemsCount = group.Sum(i => i.Quantity),
                ItemsAmount = amount,
                Discount = promo == null ? 0 : Math.Round(amount * promo.DiscountPercent / 100m, 2),
                DeliveryCost = DeliveryCostPerOrder
            });
        }
        if (promo != null) preview.PromoMessage = $"Применён промокод {promo.Code}: скидка {promo.DiscountPercent:0.##} %";
        return preview;
    }

    /// <summary>Создаёт заказы (по одному на продавца) в одной транзакции и резервирует остатки (NFR-9, NFR-11).</summary>
    public async Task<PlacedOrders> PlaceOrderAsync(int buyerId, Cart cart, string address, string paymentMethod,
                                                    string promoCode, string comment)
    {
        if (cart.IsEmpty) throw new BusinessException("Корзина пуста. Добавьте товары перед оформлением заказа.");
        if (string.IsNullOrWhiteSpace(address)) throw new BusinessException("Укажите адрес доставки.");
        if (string.IsNullOrWhiteSpace(paymentMethod)) throw new BusinessException("Выберите способ оплаты.");
        if (cart.Subtotal < MinOrderAmount)
            throw new BusinessException($"Минимальная сумма заказа — {MinOrderAmount:N0} ₽ без учёта доставки.");   // BR-12

        await using var uow = _factory.Create();
        await uow.BeginTransactionAsync();

        var buyer = await uow.Buyers.GetByIdAsync(buyerId);
        if (buyer == null || buyer.Status != AccountStatus.Active)
            throw new BusinessException("Оформить заказ может только авторизованный покупатель.");   // BR-13

        var promo = await FindValidPromoAsync(uow, promoCode);
        var products = await uow.Products.GetManyAsync(cart.Items.Select(i => i.ProductId));

        // Проверка наличия по актуальным данным БД, а не по данным корзины.
        foreach (var item in cart.Items)
        {
            var p = products.FirstOrDefault(x => x.ProductId == item.ProductId);
            if (p == null || p.Status != ProductStatus.Published)
                throw new BusinessException($"Товар «{item.Name}» больше недоступен для заказа. Удалите его из корзины.");
            if (p.Quantity < item.Quantity)
                throw new BusinessException($"Товара «{p.Name}» осталось {p.Quantity} шт. Уменьшите количество в корзине.");
        }

        var created = new List<Order>();
        foreach (var group in cart.Items.GroupBy(i => products.First(p => p.ProductId == i.ProductId).SellerId))
        {
            var order = new Order
            {
                BuyerId = buyerId,
                OrderDate = DateTime.Now,
                Status = OrderStatus.AwaitingPayment,
                DeliveryAddress = address.Trim(),
                PaymentMethod = paymentMethod,
                PromoCodeId = promo?.PromoCodeId,
                Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim()
            };

            decimal itemsAmount = 0;
            foreach (var item in group)
            {
                var p = products.First(x => x.ProductId == item.ProductId);
                order.Items.Add(new OrderItem { ProductId = p.ProductId, Quantity = item.Quantity, Price = p.Price });
                p.Quantity -= item.Quantity;               // резервирование остатка
                itemsAmount += p.Price * item.Quantity;
            }

            var discount = promo == null ? 0 : Math.Round(itemsAmount * promo.DiscountPercent / 100m, 2);
            order.TotalAmount = itemsAmount - discount + DeliveryCostPerOrder;
            uow.Orders.Add(order);
            created.Add(order);
        }

        if (promo != null)
        {
            promo.CurrentUsages++;
            if (promo.CurrentUsages >= promo.MaxUsages) promo.Status = PromoStatus.Used;
        }

        await uow.SaveOrConflictAsync();   // здесь получаем идентификаторы заказов

        foreach (var order in created)
            uow.Notify(buyerId, UserTypes.Buyer, NotificationTypes.Order, $"Заказ № {order.OrderId} оформлен и ожидает оплаты.");
        await uow.SaveOrConflictAsync();
        await uow.CommitAsync();

        return new PlacedOrders { OrderIds = created.Select(o => o.OrderId).ToList(), Total = created.Sum(o => o.TotalAmount) };
    }

    // ---------- оплата ----------

    public async Task<PaymentOutcome> PayAsync(int buyerId, IEnumerable<int> orderIds, CardData card)
    {
        await using var uow = _factory.Create();
        await uow.BeginTransactionAsync();

        var orders = await uow.Orders.ListByIdsAsync(orderIds);
        if (orders.Count == 0 || orders.Any(o => o.BuyerId != buyerId))
            throw new BusinessException("Заказ не найден.");
        if (orders.Any(o => o.Status != OrderStatus.AwaitingPayment))
            throw new BusinessException("Заказ уже оплачен или отменён.");

        var partner = await uow.Partners.GetActivePaymentPartnerAsync()
                      ?? throw new BusinessException("Платёжный сервис временно недоступен. Повторите попытку позже.");

        var result = await _gateway.ChargeAsync(orders.Sum(o => o.TotalAmount), card);

        foreach (var order in orders)
        {
            var payment = order.Payment ?? new Payment { OrderId = order.OrderId };
            if (order.Payment == null) order.Payment = payment;
            payment.PartnerId = partner.PartnerId;
            payment.Amount = order.TotalAmount;
            payment.PaymentMethod = order.PaymentMethod;
            payment.PaymentDate = DateTime.Now;

            if (result.Success)
            {
                payment.Status = PaymentStatus.Success;
                payment.TransactionId = result.TransactionId;
                order.Status = OrderStatus.Paid;
                uow.Notify(buyerId, UserTypes.Buyer, NotificationTypes.Payment,
                    $"Заказ № {order.OrderId} оплачен: {ServiceHelpers.Money(order.TotalAmount)}.");
                var sellerId = order.Items.First().Product.SellerId;
                uow.Notify(sellerId, UserTypes.Seller, NotificationTypes.Order,
                    $"Новый оплаченный заказ № {order.OrderId}. Подтвердите его в течение 24 часов.");   // BR-22
            }
            else
            {
                payment.Status = PaymentStatus.Declined;
                payment.TransactionId = null;
            }
        }

        await uow.SaveOrConflictAsync();
        await uow.CommitAsync();
        return new PaymentOutcome { Success = result.Success, Error = result.Error };
    }

    // ---------- покупатель ----------

    public async Task<List<Order>> ListBuyerOrdersAsync(int buyerId)
    {
        await using var uow = _factory.Create();
        return await uow.Orders.ListByBuyerAsync(buyerId);
    }

    public async Task<int> CountActiveAsync(int buyerId)
    {
        await using var uow = _factory.Create();
        return await uow.Orders.CountActiveByBuyerAsync(buyerId);
    }

    public async Task<int> CountAwaitingPaymentAsync(int buyerId)
    {
        await using var uow = _factory.Create();
        return await uow.Orders.CountAwaitingPaymentByBuyerAsync(buyerId);
    }

    /// <summary>Заказ покупателя со статусом доставки и платежом.</summary>
    public async Task<Order> GetBuyerOrderAsync(int buyerId, int orderId)
    {
        await using var uow = _factory.Create();
        var order = await uow.Orders.GetWithDetailsAsync(orderId);
        if (order == null || order.BuyerId != buyerId) throw new BusinessException("Заказ не найден.");
        return order;
    }

    /// <summary>Подтверждение получения: заказ и доставка переходят в статус «Доставлен».</summary>
    public async Task ConfirmReceiptAsync(int buyerId, int orderId)
    {
        await using var uow = _factory.Create();
        var order = await uow.Orders.GetWithDetailsAsync(orderId);
        if (order == null || order.BuyerId != buyerId) throw new BusinessException("Заказ не найден.");
        if (order.Status != OrderStatus.Shipped)
            throw new BusinessException("Подтвердить получение можно только для отправленного заказа.");

        order.Status = OrderStatus.Delivered;
        if (order.Delivery != null)
        {
            order.Delivery.Status = DeliveryStatus.Delivered;
            order.Delivery.DeliveryDate = DateTime.Now;
        }
        var sellerId = order.Items.First().Product.SellerId;
        uow.Notify(sellerId, UserTypes.Seller, NotificationTypes.Order,
            $"Покупатель подтвердил получение заказа № {order.OrderId}.");
        await uow.SaveOrConflictAsync();
    }

    // ---------- продавец ----------

    public async Task<List<Order>> ListSellerOrdersAsync(int sellerId, string status)
    {
        await using var uow = _factory.Create();
        return await uow.Orders.ListBySellerAsync(sellerId, status);
    }

    public async Task ConfirmAsync(int sellerId, int orderId)
    {
        await using var uow = _factory.Create();
        var order = await LoadSellerOrderAsync(uow, sellerId, orderId);
        if (order.Status != OrderStatus.Paid)
            throw new BusinessException("Подтвердить можно только оплаченный заказ.");
        order.Status = OrderStatus.Confirmed;
        uow.Notify(order.BuyerId, UserTypes.Buyer, NotificationTypes.Order, $"Продавец подтвердил заказ № {order.OrderId}.");
        await uow.SaveOrConflictAsync();
    }

    /// <summary>Передача заказа в доставку: создаётся запись о доставке с трек-номером (BR-23).</summary>
    public async Task ShipAsync(int sellerId, int orderId, string trackingNumber)
    {
        if (string.IsNullOrWhiteSpace(trackingNumber)) throw new BusinessException("Укажите трек-номер.");
        await using var uow = _factory.Create();
        var order = await LoadSellerOrderAsync(uow, sellerId, orderId);
        if (order.Status != OrderStatus.Confirmed)
            throw new BusinessException("Передать в доставку можно только подтверждённый заказ.");

        var partner = await uow.Partners.GetActiveLogisticsPartnerAsync()
                      ?? throw new BusinessException("Логистический сервис временно недоступен. Повторите попытку позже.");

        order.Delivery = new Delivery
        {
            PartnerId = partner.PartnerId,
            TrackingNumber = trackingNumber.Trim(),
            DeliveryAddress = order.DeliveryAddress,
            Status = DeliveryStatus.InTransit,
            Cost = DeliveryCostPerOrder
        };
        order.Status = OrderStatus.Shipped;
        uow.Notify(order.BuyerId, UserTypes.Buyer, NotificationTypes.Order,
            $"Заказ № {order.OrderId} передан в доставку. Трек-номер: {trackingNumber.Trim()}.");
        await uow.SaveOrConflictAsync();
    }

    // ---------- отмена ----------

    /// <summary>Отмена заказа покупателем (до подтверждения продавцом, BR-16) или продавцом. Возвращает остатки и деньги.</summary>
    public async Task CancelAsync(string actorType, int actorId, int orderId)
    {
        await using var uow = _factory.Create();
        await uow.BeginTransactionAsync();
        var order = await uow.Orders.GetWithDetailsAsync(orderId) ?? throw new BusinessException("Заказ не найден.");

        if (actorType == UserTypes.Buyer)
        {
            if (order.BuyerId != actorId) throw new BusinessException("Заказ не найден.");
            if (order.Status != OrderStatus.AwaitingPayment && order.Status != OrderStatus.Paid)
                throw new BusinessException("Заказ можно отменить только до подтверждения продавцом.");
        }
        else if (actorType == UserTypes.Seller)
        {
            if (order.Items.Any(i => i.Product.SellerId != actorId)) throw new BusinessException("Заказ не найден.");
            if (order.Status != OrderStatus.Paid && order.Status != OrderStatus.Confirmed)
                throw new BusinessException("Отменить можно оплаченный или подтверждённый заказ, который ещё не передан в доставку.");
        }
        else throw new BusinessException("Недостаточно прав для отмены заказа.");

        foreach (var item in order.Items) item.Product.Quantity += item.Quantity;   // возврат остатков

        if (order.Payment != null && order.Payment.Status == PaymentStatus.Success)
        {
            var refund = await _gateway.RefundAsync(order.Payment.TransactionId, order.Payment.Amount);
            if (!refund.Success) throw new BusinessException("Не удалось вернуть средства. Повторите попытку позже.");
            order.Payment.Status = PaymentStatus.Refunded;
        }

        order.Status = OrderStatus.Cancelled;
        uow.Notify(order.BuyerId, UserTypes.Buyer, NotificationTypes.Order, $"Заказ № {order.OrderId} отменён.");
        await uow.SaveOrConflictAsync();
        await uow.CommitAsync();
    }

    // ---------- внутренние методы ----------

    private static async Task<Order> LoadSellerOrderAsync(IUnitOfWork uow, int sellerId, int orderId)
    {
        var order = await uow.Orders.GetWithDetailsAsync(orderId);
        if (order == null || order.Items.Count == 0 || order.Items.Any(i => i.Product.SellerId != sellerId))
            throw new BusinessException("Заказ не найден.");
        return order;
    }

    private static async Task<PromoCode> FindValidPromoAsync(IUnitOfWork uow, string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var promo = await uow.PromoCodes.GetByCodeAsync(code.Trim())
                    ?? throw new BusinessException("Промокод не найден. Проверьте написание.");
        var now = DateTime.Now;
        if (promo.Status != PromoStatus.Active || now < promo.ValidFrom || now > promo.ValidTo
            || promo.CurrentUsages >= promo.MaxUsages)
            throw new BusinessException("Промокод недействителен или срок его действия истёк.");
        return promo;
    }
}
