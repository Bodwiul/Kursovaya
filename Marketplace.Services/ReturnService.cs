using Marketplace.Data.Entities;
using Marketplace.Data.Repositories;
using Marketplace.Services.Models;
using Marketplace.Services.Gateways;

namespace Marketplace.Services;

/// <summary>Возвраты: лимит, плата за превышение, решение продавца, обжалование (FE-7, BR-25…BR-31, BR-43, BR-44).</summary>
public class ReturnService
{
    public const int ReturnPeriodDays = 14;     // BR-31
    public const int AppealPeriodDays = 7;      // BR-30
    public const int AppealReviewBusinessDays = 3;   // BR-43

    private readonly IUnitOfWorkFactory _factory;
    private readonly IPaymentGateway _gateway;

    public ReturnService(IUnitOfWorkFactory factory, IPaymentGateway gateway)
    {
        _factory = factory;
        _gateway = gateway;
    }

    // ---------- покупатель ----------

    public async Task<ReturnLimitInfo> GetLimitInfoAsync(int buyerId)
    {
        await using var uow = _factory.Create();
        var buyer = await uow.Buyers.GetByIdAsync(buyerId) ?? throw new BusinessException("Покупатель не найден.");
        await ReleaseExpiredReservationsAsync(uow, buyer);
        var today = DateTime.Today;
        var settings = await GetSettingsAsync(uow);
        var limit = await uow.ReturnLimits.GetAsync(buyerId, today.Year);
        return new ReturnLimitInfo
        {
            Year = today.Year,
            Used = limit?.UsedCount ?? 0,
            Max = settings.MaxCountPerYear,
            Fee = settings.PaymentAmount,
            ResetDate = BusinessCalendar.NextReturnReset(today),
            ReturnBalance = buyer.ReturnBalance
        };
    }

    /// <summary>Позиции доставленных заказов, по которым ещё нет заявки на возврат.</summary>
    public async Task<List<ReturnableItem>> ListReturnableAsync(int buyerId)
    {
        await using var uow = _factory.Create();
        var settings = await GetSettingsAsync(uow);
        var orders = await uow.Orders.ListDeliveredByBuyerAsync(buyerId);
        var existing = (await uow.Returns.ListByBuyerAsync(buyerId)).Select(r => (r.OrderId, r.ProductId)).ToHashSet();

        var list = new List<ReturnableItem>();
        foreach (var order in orders)
        {
            if (order.Payment?.Status != PaymentStatus.Success) continue;
            var delivered = order.Delivery?.DeliveryDate ?? order.OrderDate;
            var daysLeft = Math.Max(0, ReturnPeriodDays - (int)(DateTime.Now - delivered).TotalDays);
            foreach (var item in order.Items)
            {
                if (existing.Contains((order.OrderId, item.ProductId))) continue;
                list.Add(new ReturnableItem
                {
                    OrderId = order.OrderId, ProductId = item.ProductId, OrderDate = order.OrderDate,
                    DeliveredDate = order.Delivery?.DeliveryDate, ProductName = item.Product.Name,
                    Price = item.Price, Quantity = item.Quantity, DaysLeft = daysLeft,
                    RefundBaseAmount = RefundBase(order, item),
                    LimitApplies = LimitApplies(settings, item.Product.CategoryId)
                });
            }
        }
        return list;
    }

    public async Task<List<Return>> ListBuyerReturnsAsync(int buyerId)
    {
        await using var uow = _factory.Create();
        return await uow.Returns.ListByBuyerAsync(buyerId);
    }

    public async Task<Return> GetBuyerReturnAsync(int buyerId, int returnId)
    {
        await using var uow = _factory.Create();
        var ret = await uow.Returns.GetWithDetailsAsync(returnId);
        if (ret == null || ret.BuyerId != buyerId) throw new BusinessException("Заявка на возврат не найдена.");
        return ret;
    }

    /// <summary>Создаёт заявку на возврат; при превышении лимита фиксирует плату за возврат (BR-26).</summary>
    public async Task<Return> CreateAsync(int buyerId, int orderId, int productId, string reasonType, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) throw new BusinessException("Укажите причину возврата.");
        if (reasonType != ReasonTypes.GoodQuality && reasonType != ReasonTypes.Defect)
            throw new BusinessException("Выберите тип возврата.");

        await using var uow = _factory.Create();
        await uow.BeginTransactionAsync();

        var now = DateTime.Now;
        var order = await uow.Orders.GetWithDetailsAsync(orderId);
        if (order == null || order.BuyerId != buyerId) throw new BusinessException("Заказ не найден.");
        if (order.Status != OrderStatus.Delivered)
            throw new BusinessException("Возврат возможен только для доставленных заказов.");
        if (order.Payment?.Status != PaymentStatus.Success)
            throw new BusinessException("Возврат возможен только по успешно оплаченному заказу.");
        var buyer = order.Buyer ?? throw new BusinessException("Покупатель не найден.");
        var item = order.Items.FirstOrDefault(i => i.ProductId == productId)
                   ?? throw new BusinessException("Товар не найден в заказе.");
        if (await uow.Returns.ExistsAsync(orderId, productId))
            throw new BusinessException("По этой позиции заказа заявка на возврат уже создана.");

        var delivered = order.Delivery?.DeliveryDate ?? order.OrderDate;
        if (reasonType == ReasonTypes.GoodQuality && (now - delivered).TotalDays > ReturnPeriodDays)
            throw new BusinessException($"Срок возврата товара надлежащего качества — {ReturnPeriodDays} дней с момента доставки. Он истёк.");

        var settings = await GetSettingsAsync(uow);
        decimal fee = 0;
        if (reasonType == ReasonTypes.GoodQuality && LimitApplies(settings, item.Product.CategoryId))
        {
            var year = now.Year;
            var limit = await uow.ReturnLimits.GetAsync(buyerId, year);
            if (limit == null)
            {
                limit = new ReturnLimit { BuyerId = buyerId, Year = year, UsedCount = 0 };
                uow.ReturnLimits.Add(limit);
            }
            limit.MaxCount = settings.MaxCountPerYear;           // действующие настройки применяются к новым заявкам
            limit.PaymentAmount = settings.PaymentAmount;
            if (limit.UsedCount >= limit.MaxCount) fee = settings.PaymentAmount;   // BR-26
            limit.UsedCount++;                                    // BR-25: учитываются только возвраты надлежащего качества (BR-28)
        }

        var refundable = RefundBase(order, item);
        var shortfall = Math.Max(0m, fee - refundable);
        if (buyer.ReturnBalance < shortfall)
            throw new BusinessException($"Недостаточно средств для обратной логистики. Не хватает {ServiceHelpers.Money(shortfall - buyer.ReturnBalance)}. Пополните учебный баланс и повторите подачу заявки.");
        // Резервируем только недостающую часть. При ошибке транзакция откатит и счётчик, и резерв.
        buyer.ReturnBalance -= shortfall;

        var ret = new Return
        {
            OrderId = orderId, ProductId = productId, BuyerId = buyerId,
            Reason = reason.Trim(), ReasonType = reasonType,
            Status = ReturnStatus.Created, ReturnDate = now, PaymentAmount = fee,
            RefundBaseAmount = refundable, ReservedFee = shortfall
        };
        uow.Returns.Add(ret);
        await uow.SaveOrConflictAsync();

        uow.Notify(item.Product.SellerId, UserTypes.Seller, NotificationTypes.Return,
            $"Новая заявка на возврат № {ret.ReturnId} по товару «{item.Product.Name}». Рассмотрите её в течение 24 часов.");
        await uow.SaveOrConflictAsync();
        await uow.CommitAsync();
        return ret;
    }

    /// <summary>Обжалование отказа продавца в службу поддержки (BR-30).</summary>
    public async Task AppealAsync(int buyerId, int returnId, string text)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new BusinessException("Опишите, почему вы не согласны с решением.");
        await using var uow = _factory.Create();
        var ret = await uow.Returns.GetWithDetailsAsync(returnId);
        if (ret == null || ret.BuyerId != buyerId) throw new BusinessException("Заявка на возврат не найдена.");
        if (ret.Status != ReturnStatus.Rejected || ret.SupportDecision != null)
            throw new BusinessException("Обжаловать можно только отклонённую заявку, по которой ещё нет решения службы поддержки.");
        if (ret.DecisionDate == null || (DateTime.Now - ret.DecisionDate.Value).TotalDays > AppealPeriodDays)
            throw new BusinessException($"Срок обжалования — {AppealPeriodDays} календарных дней с момента отказа. Он истёк.");

        ret.Status = ReturnStatus.Appealed;
        ret.AppealText = text.Trim();
        ret.AppealDate = DateTime.Now;
        await uow.SaveOrConflictAsync();
    }

    // ---------- продавец ----------

    public async Task<List<Return>> ListSellerReturnsAsync(int sellerId)
    {
        await using var uow = _factory.Create();
        return await uow.Returns.ListBySellerAsync(sellerId);
    }

    /// <summary>Решение продавца по заявке. При отклонении обязательна причина (BR-29).</summary>
    public async Task DecideAsync(int sellerId, int returnId, bool accept, string comment)
    {
        await using var uow = _factory.Create();
        await uow.BeginTransactionAsync();
        var ret = await uow.Returns.GetWithDetailsAsync(returnId);
        if (ret == null || ret.Product.SellerId != sellerId) throw new BusinessException("Заявка на возврат не найдена.");
        if (ret.Status != ReturnStatus.Created && ret.Status != ReturnStatus.UnderReview)
            throw new BusinessException("Заявка уже обработана.");
        if (!accept && string.IsNullOrWhiteSpace(comment))
            throw new BusinessException("При отклонении возврата укажите причину.");

        ret.SellerComment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        ret.DecisionDate = DateTime.Now;

        if (accept)
        {
            await CompleteRefundAsync(uow, ret);
        }
        else
        {
            ret.Status = ReturnStatus.Rejected;
            uow.Notify(ret.BuyerId, UserTypes.Buyer, NotificationTypes.Return,
                $"Заявка на возврат № {ret.ReturnId} отклонена продавцом. Вы можете обжаловать решение в течение {AppealPeriodDays} дней.");
        }
        await uow.SaveOrConflictAsync();
        await uow.CommitAsync();
    }

    // ---------- служба поддержки ----------

    public async Task<List<AppealRow>> ListAppealsAsync(int adminId)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ReviewAppeals);
        var list = await uow.Returns.ListByStatusAsync(ReturnStatus.Appealed);
        return list.Select(r => new AppealRow
        {
            Return = r,
            BuyerName = r.Buyer.FullName,
            SellerName = r.Product.Seller.CompanyName,
            DueDate = BusinessCalendar.AddBusinessDays(r.AppealDate ?? r.ReturnDate, AppealReviewBusinessDays)
        }).ToList();
    }

    /// <summary>Решение службы поддержки по обжалованию; оно окончательное (BR-44).</summary>
    public async Task DecideAppealAsync(int adminId, int returnId, bool satisfy, string comment)
    {
        if (string.IsNullOrWhiteSpace(comment)) throw new BusinessException("Укажите обоснование решения.");
        await using var uow = _factory.Create();
        await uow.BeginTransactionAsync();
        await uow.RequirePermissionAsync(adminId, Permissions.ReviewAppeals);

        var ret = await uow.Returns.GetWithDetailsAsync(returnId);
        if (ret == null || ret.Status != ReturnStatus.Appealed)
            throw new BusinessException("Обжалование не найдено или уже рассмотрено.");

        if (satisfy)
        {
            ret.SupportDecision = "Обжалование удовлетворено: " + comment.Trim();
            await CompleteRefundAsync(uow, ret);
        }
        else
        {
            ret.SupportDecision = "Обжалование отклонено: " + comment.Trim();
            ret.Status = ReturnStatus.Rejected;     // решение окончательное: повторное обжалование блокируется полем SupportDecision
            ReleaseReservation(ret, ret.Buyer);
            uow.Notify(ret.BuyerId, UserTypes.Buyer, NotificationTypes.Return,
                $"По заявке № {ret.ReturnId} обжалование отклонено. Решение окончательное.");
        }
        await uow.SaveOrConflictAsync();
        await uow.CommitAsync();
    }

    // ---------- внутренние методы ----------

    /// <summary>Пополнение только в демонстрационном режиме. Реальными деньгами не является.</summary>
    public async Task TopUpDemoBalanceAsync(int buyerId)
    {
        await using var uow = _factory.Create();
        var buyer = await uow.Buyers.GetByIdAsync(buyerId) ?? throw new BusinessException("Покупатель не найден.");
        if (buyer.Status != AccountStatus.Active) throw new BusinessException("Учётная запись недоступна.");
        buyer.ReturnBalance += 500m;
        await uow.SaveOrConflictAsync();
    }

    private static void ReleaseReservation(Return ret, Buyer buyer)
    {
        if (ret.ReservedFee <= 0m) return;
        buyer.ReturnBalance += ret.ReservedFee;
        ret.ReservedFee = 0m;
    }

    private static async Task ReleaseExpiredReservationsAsync(IUnitOfWork uow, Buyer buyer)
    {
        var items = await uow.Returns.ListReleasableReservationsAsync(buyer.BuyerId, DateTime.Now.AddDays(-AppealPeriodDays));
        foreach (var ret in items) ReleaseReservation(ret, buyer);
        if (items.Count > 0) await uow.SaveOrConflictAsync();
    }

    /// <summary>Распределение фактически оплаченной стоимости товаров (без доставки) по позициям.
    /// Округление накопительной суммы исключает расхождение на копейку. Цена промокода не перечитывается.</summary>
    private static decimal RefundBase(Order order, OrderItem target)
    {
        var gross = order.Items.Sum(i => i.Price * i.Quantity);
        if (gross <= 0m) return 0m;
        var paid = Math.Min(order.TotalAmount, order.Payment?.Amount ?? 0m);
        var goodsPaid = Math.Max(0m, Math.Min(gross, paid - (order.Delivery?.Cost ?? OrderService.DeliveryCostPerOrder)));
        decimal previous = 0m, cumulative = 0m;
        foreach (var item in order.Items.OrderBy(i => i.OrderItemId))
        {
            cumulative += item.Price * item.Quantity;
            var allocated = Math.Round(goodsPaid * cumulative / gross, 2, MidpointRounding.AwayFromZero);
            if (item.OrderItemId == target.OrderItemId) return allocated - previous;
            previous = allocated;
        }
        throw new BusinessException("Позиция заказа не найдена.");
    }

    /// <summary>Удерживает плату из суммы возврата и засчитывает заранее зарезервированную доплату.</summary>
    private async Task CompleteRefundAsync(IUnitOfWork uow, Return ret)
    {
        var item = ret.Order.Items.FirstOrDefault(i => i.ProductId == ret.ProductId)
                   ?? throw new BusinessException("Товар не найден в заказе.");
        var refundable = ret.RefundBaseAmount ?? RefundBase(ret.Order, item);
        var shortfall = Math.Max(0m, ret.PaymentAmount - refundable);
        if (ret.ReservedFee != shortfall)
            throw new BusinessException("Для этой заявки не подтверждён резерв доплаты. Обратитесь в поддержку.");
        var refundAmount = Math.Max(0m, refundable - ret.PaymentAmount);
        var payment = ret.Order.Payment;
        if (payment == null || payment.Status != PaymentStatus.Success)
            throw new BusinessException("Не найден успешно проведённый платёж.");

        if (refundAmount > 0m)
        {
            var result = await _gateway.RefundAsync(payment.TransactionId, refundAmount);
            if (!result.Success) throw new BusinessException("Не удалось вернуть средства. Повторите попытку позже.");
            if (refundAmount >= payment.Amount) payment.Status = PaymentStatus.Refunded;
        }

        ret.RefundBaseAmount = refundable;
        ret.ReservedFee = 0m; // резерв окончательно засчитан в плату, не списываем его второй раз
        ret.Status = ReturnStatus.Completed;
        var feeNote = ret.PaymentAmount > 0 ? $" (плата за превышение лимита: {ServiceHelpers.Money(ret.PaymentAmount)})" : "";
        uow.Notify(ret.BuyerId, UserTypes.Buyer, NotificationTypes.Return,
            $"Возврат по заявке № {ret.ReturnId} выполнен. Сумма возврата: {ServiceHelpers.Money(refundAmount)}{feeNote}.");
    }

    private static async Task<ReturnLimitSettings> GetSettingsAsync(IUnitOfWork uow)
    {
        var settings = await uow.ReturnSettings.GetCurrentAsync();
        return settings ?? new ReturnLimitSettings
        {
            MaxCountPerYear = 5, PaymentAmount = 300m, ApplicableCategories = "",
            ResetDate = BusinessCalendar.NextReturnReset(DateTime.Today)
        };
    }

    /// <summary>Если список категорий в настройках пуст, лимит действует на все категории.</summary>
    private static bool LimitApplies(ReturnLimitSettings settings, int categoryId)
    {
        if (string.IsNullOrWhiteSpace(settings.ApplicableCategories)) return true;
        var ids = settings.ApplicableCategories.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return ids.Contains(categoryId.ToString());
    }
}
