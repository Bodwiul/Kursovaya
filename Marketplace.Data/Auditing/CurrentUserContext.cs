namespace Marketplace.Data.Auditing;

/// <summary>Текущий пользователь системы; используется для заполнения журнала аудита (NFR-21).</summary>
public interface ICurrentUser
{
    int UserId { get; }
    string UserType { get; }
}

/// <summary>Изменяемая реализация: заполняется при входе пользователя и очищается при выходе.</summary>
public class CurrentUserContext : ICurrentUser
{
    public int UserId { get; set; }
    public string UserType { get; set; } = "Система";

    public void Set(int userId, string userType)
    {
        UserId = userId;
        UserType = userType;
    }

    public void Clear()
    {
        UserId = 0;
        UserType = "Система";
    }
}
