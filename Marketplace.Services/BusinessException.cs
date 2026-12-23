namespace Marketplace.Services;

/// <summary>
/// Нарушение бизнес-правила или некорректные данные. Сообщение предназначено для показа пользователю
/// (NFR-7: понятные сообщения об ошибках с указанием причины и действия).
/// </summary>
public class BusinessException : Exception
{
    public BusinessException(string message) : base(message) { }
}
