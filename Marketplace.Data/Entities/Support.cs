namespace Marketplace.Data.Entities;

public class SupportTicket
{
    public int TicketId { get; set; }
    /// <summary>Идентификатор пользователя: покупателя или продавца (по UserType). Внешнего ключа нет — ссылка полиморфная.</summary>
    public int UserId { get; set; }
    public string UserType { get; set; }
    public string Type { get; set; }
    public string Text { get; set; }
    public string Status { get; set; }
    public string Resolution { get; set; }
    public int? AssignedTo { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime? ClosedDate { get; set; }
    public Administrator AssignedToAdmin { get; set; }
}

public class Complaint
{
    public int ComplaintId { get; set; }
    public int OrderId { get; set; }
    public int BuyerId { get; set; }
    public int SellerId { get; set; }
    public string Text { get; set; }
    public string Status { get; set; }
    public string Decision { get; set; }
    public int? ProcessedBy { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime? ResolvedDate { get; set; }

    public Order Order { get; set; }
    public Buyer Buyer { get; set; }
    public Seller Seller { get; set; }
    public Administrator ProcessedByAdmin { get; set; }
}

public class Notification
{
    public int NotificationId { get; set; }
    /// <summary>Получатель (покупатель или продавец, по UserType); ссылка полиморфная.</summary>
    public int UserId { get; set; }
    /// <summary>Добавлено к лр5, чтобы различать таблицы покупателей и продавцов.</summary>
    public string UserType { get; set; }
    public string Type { get; set; }
    public string Message { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedDate { get; set; }
}

public class AuditLog
{
    public int LogId { get; set; }
    public int UserId { get; set; }
    /// <summary>Добавлено к лр5: действия выполняют пользователи разных типов.</summary>
    public string UserType { get; set; }
    public string Action { get; set; }
    public string EntityType { get; set; }
    public int EntityId { get; set; }
    public string OldValue { get; set; }
    public string NewValue { get; set; }
    public DateTime Timestamp { get; set; }
}
