using Marketplace.Data.Entities;

namespace Marketplace.Services.Models;

/// <summary>Данные вошедшего пользователя (сессия клиентского приложения).</summary>
public class UserSession
{
    public int UserId { get; set; }
    public string UserType { get; set; }
    /// <summary>Для сотрудников — роль (см. StaffRoles), для остальных пусто.</summary>
    public string Role { get; set; }
    public string DisplayName { get; set; }
    public string Email { get; set; }
    public string DefaultAddress { get; set; }

    public bool IsBuyer => UserType == UserTypes.Buyer;
    public bool IsSeller => UserType == UserTypes.Seller;
    public bool IsStaff => UserType == UserTypes.Staff;
}

public class RegisterBuyerRequest
{
    public string Email { get; set; }
    public string Password { get; set; }
    public string PasswordRepeat { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Phone { get; set; }
    public DateTime BirthDate { get; set; }
    public string DefaultAddress { get; set; }
    public bool AgeConfirmed { get; set; }
    public bool TermsAccepted { get; set; }
}

public class RegisterSellerRequest
{
    public string Email { get; set; }
    public string Password { get; set; }
    public string CompanyName { get; set; }
    public string Inn { get; set; }
    public string Ogrn { get; set; }
    public string Phone { get; set; }
    public string Address { get; set; }
    public string BankAccount { get; set; }
    public string Bik { get; set; }
    public bool TermsAccepted { get; set; }
}

public class ProductDetails
{
    public Product Product { get; set; }
    public List<string> PhotoUrls { get; set; } = new();
    public List<ReviewItem> Reviews { get; set; } = new();
    public double? Rating { get; set; }
}

public class ReviewItem
{
    public string Author { get; set; }
    public int Rating { get; set; }
    public string Text { get; set; }
    public DateTime Date { get; set; }
    public string Reply { get; set; }
}

public class CartItem
{
    public int ProductId { get; set; }
    public string Name { get; set; }
    public int SellerId { get; set; }
    public string SellerName { get; set; }
    public decimal Price { get; set; }
    public int Quantity { get; set; }
    public decimal Sum => Price * Quantity;
}

/// <summary>Корзина покупателя. В модели данных (лр5) сущности «Корзина» нет, поэтому она хранится в памяти клиента до оформления заказа.</summary>
public class Cart
{
    private readonly List<CartItem> _items = new();

    public IReadOnlyList<CartItem> Items => _items;
    public decimal Subtotal => _items.Sum(i => i.Sum);
    public int Count => _items.Sum(i => i.Quantity);
    public bool IsEmpty => _items.Count == 0;

    public void Add(CartItem item)
    {
        var existing = _items.FirstOrDefault(i => i.ProductId == item.ProductId);
        if (existing != null) existing.Quantity += item.Quantity;
        else _items.Add(item);
    }

    public void SetQuantity(int productId, int quantity)
    {
        var item = _items.FirstOrDefault(i => i.ProductId == productId);
        if (item == null) return;
        if (quantity <= 0) _items.Remove(item);
        else item.Quantity = quantity;
    }

    public void Remove(int productId) => _items.RemoveAll(i => i.ProductId == productId);

    public void Clear() => _items.Clear();
}

public class SubOrderPreview
{
    public int SellerId { get; set; }
    public string SellerName { get; set; }
    public int ItemsCount { get; set; }
    public decimal ItemsAmount { get; set; }
    public decimal Discount { get; set; }
    public decimal DeliveryCost { get; set; }
    public decimal Total => ItemsAmount - Discount + DeliveryCost;
}

public class CheckoutPreview
{
    public List<SubOrderPreview> SubOrders { get; set; } = new();
    public decimal ItemsAmount => SubOrders.Sum(s => s.ItemsAmount);
    public decimal Discount => SubOrders.Sum(s => s.Discount);
    public decimal DeliveryCost => SubOrders.Sum(s => s.DeliveryCost);
    public decimal Total => SubOrders.Sum(s => s.Total);
    public string PromoMessage { get; set; }
}

public class PlacedOrders
{
    public List<int> OrderIds { get; set; } = new();
    public decimal Total { get; set; }
}

public class PaymentOutcome
{
    public bool Success { get; set; }
    public string Error { get; set; }
}

public class ReturnLimitInfo
{
    public int Year { get; set; }
    public int Used { get; set; }
    public int Max { get; set; }
    public decimal Fee { get; set; }
    public DateTime ResetDate { get; set; }
    public decimal ReturnBalance { get; set; }
    public int Remaining => Math.Max(0, Max - Used);
    public bool LimitReached => Used >= Max;
}

/// <summary>Позиция доставленного заказа, по которой можно оформить возврат.</summary>
public class ReturnableItem
{
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public DateTime OrderDate { get; set; }
    public DateTime? DeliveredDate { get; set; }
    public string ProductName { get; set; }
    public decimal Price { get; set; }
    public int Quantity { get; set; }
    public int DaysLeft { get; set; }
    public decimal RefundBaseAmount { get; set; }
    public bool LimitApplies { get; set; }
}

public class ProductEditModel
{
    public int ProductId { get; set; }
    public string Name { get; set; }
    public int CategoryId { get; set; }
    public decimal Price { get; set; }
    public int Quantity { get; set; }
    public string Description { get; set; }
    /// <summary>Пары «название — значение».</summary>
    public List<KeyValuePair<string, string>> Characteristics { get; set; } = new();
    public List<string> PhotoUrls { get; set; } = new();
}

public class SellerDashboard
{
    public int Published { get; set; }
    public int OnModeration { get; set; }
    public int ReturnRequests { get; set; }
}

public class ModerationCounters
{
    public int Products { get; set; }
    public int Reviews { get; set; }
    public int Complaints { get; set; }
}

public class TicketRow
{
    public SupportTicket Ticket { get; set; }
    public string UserName { get; set; }
}

public class AppealRow
{
    public Return Return { get; set; }
    public string BuyerName { get; set; }
    public string SellerName { get; set; }
    public DateTime DueDate { get; set; }
}
