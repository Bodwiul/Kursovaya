namespace Marketplace.Data.Entities;

public class Return
{
    public int ReturnId { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public int BuyerId { get; set; }
    public string Reason { get; set; }
    public string ReasonType { get; set; }
    public string Status { get; set; }
    public DateTime ReturnDate { get; set; }
    /// <summary>Сумма удержания при превышении лимита.</summary>
    public decimal PaymentAmount { get; set; }
    /// <summary>Часть платы, зарезервированная из учебного баланса до окончательного решения.</summary>
    public decimal ReservedFee { get; set; }
    /// <summary>Стоимость возвращаемой позиции с учётом скидки, зафиксированная при создании заявки.</summary>
    public decimal? RefundBaseAmount { get; set; }
    public string SellerComment { get; set; }
    public string SupportDecision { get; set; }

    // Уточнения модели, выявленные при проектировании интерфейса (BR-30, BR-43):
    /// <summary>Дата решения продавца — от неё отсчитывается 7-дневный срок обжалования.</summary>
    public DateTime? DecisionDate { get; set; }
    public string AppealText { get; set; }
    public DateTime? AppealDate { get; set; }

    public Order Order { get; set; }
    public Product Product { get; set; }
    public Buyer Buyer { get; set; }
}

/// <summary>Лимит возвратов покупателя на календарный год.</summary>
public class ReturnLimit
{
    public int LimitId { get; set; }
    public int BuyerId { get; set; }
    public int Year { get; set; }
    public int UsedCount { get; set; }
    public int MaxCount { get; set; }
    public decimal PaymentAmount { get; set; }
    public Buyer Buyer { get; set; }
}

/// <summary>Глобальные настройки лимитов возвратов (редактирует администратор).</summary>
public class ReturnLimitSettings
{
    public int SettingsId { get; set; }
    public int MaxCountPerYear { get; set; }
    public decimal PaymentAmount { get; set; }
    /// <summary>Идентификаторы категорий через запятую; пусто — лимит действует на все категории.</summary>
    public string ApplicableCategories { get; set; }
    /// <summary>Справочное значение; актуальная дата вычисляется как 1 января следующего года.</summary>
    public DateTime ResetDate { get; set; }
    public int? UpdatedBy { get; set; }
    public DateTime UpdatedDate { get; set; }
    public Administrator UpdatedByAdmin { get; set; }
}
