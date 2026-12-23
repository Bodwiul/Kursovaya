using System.Security.Cryptography;
using Marketplace.Data.Entities;
using Marketplace.Data.Repositories;
using Marketplace.Services.Security;

namespace Marketplace.Services;

/// <summary>Отправка электронных писем. В прототипе письма сохраняются в файл (см. OutboxEmailSender).</summary>
public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body);
}

/// <summary>Заглушка почтового сервиса: дописывает письмо в файл outbox/emails.txt рядом с приложением.</summary>
public class OutboxEmailSender : IEmailSender
{
    private readonly string _folder;

    public OutboxEmailSender(string folder)
    {
        _folder = folder;
    }

    public string FilePath => Path.Combine(_folder, "emails.txt");

    public async Task SendAsync(string to, string subject, string body)
    {
        Directory.CreateDirectory(_folder);
        var text = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Кому: {to}\nТема: {subject}\n{body}\n----------------------------------------\n";
        await File.AppendAllTextAsync(FilePath, text);
    }
}

/// <summary>Восстановление пароля по одноразовому коду (FE-1, BR-4).</summary>
public class PasswordResetService
{
    private const int CodeLifetimeMinutes = 15;
    private readonly IUnitOfWorkFactory _factory;
    private readonly IEmailSender _email;

    public PasswordResetService(IUnitOfWorkFactory factory, IEmailSender email)
    {
        _factory = factory;
        _email = email;
    }

    /// <summary>Создаёт код и отправляет его на email. Ответ одинаков для существующих и несуществующих адресов.</summary>
    public async Task RequestAsync(string email, string userType)
    {
        email = (email ?? "").Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email)) throw new BusinessException("Введите email.");

        await using var uow = _factory.Create();
        int? userId = await FindUserAsync(uow, email, userType);
        if (userId == null) return;

        var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        uow.ResetTokens.Add(new PasswordResetToken
        {
            UserType = userType, UserId = userId.Value, CodeHash = PasswordHasher.Hash(code),
            CreatedDate = DateTime.Now, ExpiresAt = DateTime.Now.AddMinutes(CodeLifetimeMinutes), IsUsed = false
        });
        await uow.SaveOrConflictAsync();
        await _email.SendAsync(email, "Восстановление пароля",
            $"Код для восстановления пароля: {code}. Он действует {CodeLifetimeMinutes} минут. Если вы не запрашивали восстановление, проигнорируйте письмо.");
    }

    public async Task ConfirmAsync(string email, string userType, string code, string newPassword, string repeat)
    {
        if (!PasswordHasher.MeetsPolicy(newPassword))
            throw new BusinessException("Пароль должен содержать не менее 8 символов, включая заглавные и строчные буквы и цифры.");
        if (newPassword != repeat) throw new BusinessException("Пароли не совпадают.");
        if (string.IsNullOrWhiteSpace(code)) throw new BusinessException("Введите код из письма.");

        email = (email ?? "").Trim().ToLowerInvariant();
        const string wrong = "Код неверный или срок его действия истёк. Запросите новый код.";
        await using var uow = _factory.Create();
        var userId = await FindUserAsync(uow, email, userType);
        if (userId == null) throw new BusinessException(wrong);

        var tokens = await uow.ResetTokens.ListActiveAsync(userType, userId.Value);
        var token = tokens.FirstOrDefault(t => PasswordHasher.Verify(code.Trim(), t.CodeHash));
        if (token == null) throw new BusinessException(wrong);

        var hash = PasswordHasher.Hash(newPassword);
        if (userType == UserTypes.Buyer) (await uow.Buyers.GetByIdAsync(userId.Value)).PasswordHash = hash;
        else if (userType == UserTypes.Seller) (await uow.Sellers.GetByIdAsync(userId.Value)).PasswordHash = hash;
        else (await uow.Administrators.GetByIdAsync(userId.Value)).PasswordHash = hash;

        token.IsUsed = true;
        await uow.SaveOrConflictAsync();
    }

    private static async Task<int?> FindUserAsync(IUnitOfWork uow, string email, string userType)
    {
        if (userType == UserTypes.Buyer) return (await uow.Buyers.GetByEmailAsync(email))?.BuyerId;
        if (userType == UserTypes.Seller) return (await uow.Sellers.GetByEmailAsync(email))?.SellerId;
        if (userType == UserTypes.Staff) return (await uow.Administrators.GetByEmailAsync(email))?.AdminId;
        throw new BusinessException("Выберите тип учётной записи.");
    }
}
