namespace Marketplace.Data.Entities;

public class Order
{
    public int OrderId { get; set; }
    public int BuyerId { get; set; }
    public DateTime OrderDate { get; set; }
    public string Status { get; set; }
    public decimal TotalAmount { get; set; }
    public string DeliveryAddress { get; set; }
    public string PaymentMethod { get; set; }
    /// <summary>Применённый промокод (в лр5 — необязательный атрибут; связь PromoCode — Order 1:*).</summary>
    public int? PromoCodeId { get; set; }
    public string Comment { get; set; }

    public Buyer Buyer { get; set; }
    public PromoCode PromoCode { get; set; }
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public Payment Payment { get; set; }
    public Delivery Delivery { get; set; }
}

public class OrderItem
{
    public int OrderItemId { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    /// <summary>Цена на момент заказа.</summary>
    public decimal Price { get; set; }

    public Order Order { get; set; }
    public Product Product { get; set; }
}

public class Payment
{
    public int PaymentId { get; set; }
    public int OrderId { get; set; }
    /// <summary>Платёжный партнёр (связь Payment — PaymentPartner * : 1 из лр5).</summary>
    public int PartnerId { get; set; }
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; }
    public string Status { get; set; }
    public string TransactionId { get; set; }
    public DateTime PaymentDate { get; set; }

    public Order Order { get; set; }
    public PaymentPartner Partner { get; set; }
}

public class PromoCode
{
    public int PromoCodeId { get; set; }
    public string Code { get; set; }
    public decimal DiscountPercent { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }
    public string Status { get; set; }
    public int MaxUsages { get; set; }
    public int CurrentUsages { get; set; }
}

public class Delivery
{
    public int DeliveryId { get; set; }
    public int OrderId { get; set; }
    /// <summary>Логистический партнёр (связь Delivery — LogisticsPartner * : 1 из лр5).</summary>
    public int PartnerId { get; set; }
    public string TrackingNumber { get; set; }
    public string DeliveryAddress { get; set; }
    public string Status { get; set; }
    public DateTime? DeliveryDate { get; set; }
    public decimal Cost { get; set; }

    public Order Order { get; set; }
    public LogisticsPartner Partner { get; set; }
}
