namespace Marketplace.Data.Entities;

/// <summary>Покупатель (Buyer).</summary>
public class Buyer
{
    public int BuyerId { get; set; }
    public string Email { get; set; }
    public string PasswordHash { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Phone { get; set; }
    public DateTime BirthDate { get; set; }
    /// <summary>
    /// Адрес доставки по умолчанию. В лр5 это внешний ключ DefaultAddressID, но сущность «Адрес»
    /// в модели отсутствует, поэтому адрес хранится строкой.
    /// </summary>
    public string DefaultAddress { get; set; }
    public DateTime RegistrationDate { get; set; }
    public string Status { get; set; }

    /// <summary>Доступный учебный баланс для доплаты за возврат (не реальные деньги).</summary>
    public decimal ReturnBalance { get; set; }
    public string FullName => LastName + " " + FirstName;
}

/// <summary>Продавец (Seller).</summary>
public class Seller
{
    public int SellerId { get; set; }
    public string Email { get; set; }
    public string PasswordHash { get; set; }
    public string CompanyName { get; set; }
    public string Inn { get; set; }
    public string Ogrn { get; set; }
    public string Phone { get; set; }
    public string Address { get; set; }
    public string BankAccount { get; set; }
    public string Bik { get; set; }
    public DateTime RegistrationDate { get; set; }
    public string Status { get; set; }
}

/// <summary>Сотрудник платформы (Administrator); роль задаётся полем Role (см. StaffRoles).</summary>
public class Administrator
{
    public int AdminId { get; set; }
    public string Email { get; set; }
    public string PasswordHash { get; set; }
    public string FullName { get; set; }
    public string Role { get; set; }
    public string Status { get; set; }
    public DateTime CreatedDate { get; set; }
}

/// <summary>Платёжный партнёр (PaymentPartner) — внешняя система.</summary>
public class PaymentPartner
{
    public int PartnerId { get; set; }
    public string Name { get; set; }
    public string ApiKey { get; set; }
    public string Status { get; set; }
    public string ContactInfo { get; set; }
}

/// <summary>Логистический партнёр (LogisticsPartner) — внешняя система.</summary>
public class LogisticsPartner
{
    public int PartnerId { get; set; }
    public string Name { get; set; }
    public string ApiKey { get; set; }
    public string Status { get; set; }
    public string ContactInfo { get; set; }
}
