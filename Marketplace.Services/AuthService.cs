using System.Net.Mail;
using Marketplace.Data.Auditing;
using Marketplace.Data.Entities;
using Marketplace.Data.Repositories;
using Marketplace.Services.Models;
using Marketplace.Services.Security;

namespace Marketplace.Services;

/// <summary>Регистрация, вход и профиль пользователей (FE-1, BR-1…BR-6, NFR-27).</summary>
public class AuthService
{
    private readonly IUnitOfWorkFactory _factory;
    private readonly CurrentUserContext _current;

    public AuthService(IUnitOfWorkFactory factory, CurrentUserContext current)
    {
        _factory = factory;
        _current = current;
    }

    /// <param name="accountType">Покупатель, Продавец или Сотрудник (см. UserTypes).</param>
    public async Task<UserSession> LoginAsync(string email, string password, string accountType)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
            throw new BusinessException("Введите email и пароль.");
        email = email.Trim().ToLowerInvariant();
        if (!IsValidEmail(email))
            throw new BusinessException("Email указан неверно. Проверьте адрес и повторите ввод.");

        const string invalid = "Неверный email или пароль.";
        await using var uow = _factory.Create();
        UserSession session;
        int entityId;

        switch (accountType)
        {
            case UserTypes.Buyer:
            {
                var buyer = await uow.Buyers.GetByEmailAsync(email);
                if (buyer == null || !PasswordHasher.Verify(password, buyer.PasswordHash)) throw new BusinessException(invalid);
                if (buyer.Status == AccountStatus.Blocked) throw new BusinessException("Аккаунт заблокирован. Обратитесь в службу поддержки.");
                entityId = buyer.BuyerId;
                session = new UserSession
                {
                    UserId = buyer.BuyerId, UserType = UserTypes.Buyer, Email = buyer.Email,
                    DisplayName = buyer.FullName, DefaultAddress = buyer.DefaultAddress
                };
                break;
            }
            case UserTypes.Seller:
            {
                var seller = await uow.Sellers.GetByEmailAsync(email);
                if (seller == null || !PasswordHasher.Verify(password, seller.PasswordHash)) throw new BusinessException(invalid);
                if (seller.Status == AccountStatus.Blocked) throw new BusinessException("Аккаунт заблокирован. Обратитесь в службу поддержки.");
                entityId = seller.SellerId;
                session = new UserSession
                {
                    UserId = seller.SellerId, UserType = UserTypes.Seller, Email = seller.Email, DisplayName = seller.CompanyName
                };
                break;
            }
            case UserTypes.Staff:
            {
                var admin = await uow.Administrators.GetByEmailAsync(email);
                if (admin == null || !PasswordHasher.Verify(password, admin.PasswordHash)) throw new BusinessException(invalid);
                if (admin.Status == AccountStatus.Blocked) throw new BusinessException("Учётная запись заблокирована. Обратитесь к ИТ-администратору.");
                entityId = admin.AdminId;
                session = new UserSession
                {
                    UserId = admin.AdminId, UserType = UserTypes.Staff, Role = admin.Role, Email = admin.Email, DisplayName = admin.FullName
                };
                break;
            }
            default:
                throw new BusinessException("Выберите тип учётной записи.");
        }

        uow.Audit.Add(new AuditLog
        {
            UserId = entityId, UserType = accountType, Action = "Вход", EntityType = accountType,
            EntityId = entityId, Timestamp = DateTime.Now
        });
        await uow.SaveOrConflictAsync();

        _current.Set(session.UserId, session.UserType);
        return session;
    }

    public void Logout() => _current.Clear();

    public async Task RegisterBuyerAsync(RegisterBuyerRequest r)
    {
        var email = (r.Email ?? "").Trim().ToLowerInvariant();
        if (!IsValidEmail(email)) throw new BusinessException("Email указан неверно. Проверьте адрес и повторите ввод.");
        if (string.IsNullOrWhiteSpace(r.FirstName) || string.IsNullOrWhiteSpace(r.LastName))
            throw new BusinessException("Укажите имя и фамилию.");
        if (!IsValidPhone(r.Phone)) throw new BusinessException("Телефон указан неверно. Введите не менее 10 цифр.");
        if (!r.AgeConfirmed || AgeOn(r.BirthDate) < 18)
            throw new BusinessException("Регистрация доступна только пользователям, достигшим 18 лет.");   // BR-1
        if (!PasswordHasher.MeetsPolicy(r.Password))
            throw new BusinessException("Пароль должен содержать не менее 8 символов, включая заглавные и строчные буквы и цифры.");   // BR-4
        if (r.Password != r.PasswordRepeat) throw new BusinessException("Пароли не совпадают.");
        if (!r.TermsAccepted) throw new BusinessException("Необходимо принять пользовательское соглашение.");   // NFR-42

        await using var uow = _factory.Create();
        if (await uow.Buyers.EmailExistsAsync(email))
            throw new BusinessException("Пользователь с таким email уже зарегистрирован. Выполните вход или восстановите пароль.");

        uow.Buyers.Add(new Buyer
        {
            Email = email,
            PasswordHash = PasswordHasher.Hash(r.Password),
            FirstName = r.FirstName.Trim(),
            LastName = r.LastName.Trim(),
            Phone = r.Phone.Trim(),
            BirthDate = r.BirthDate.Date,
            DefaultAddress = string.IsNullOrWhiteSpace(r.DefaultAddress) ? null : r.DefaultAddress.Trim(),
            RegistrationDate = DateTime.Now,
            Status = AccountStatus.Active
        });
        await uow.SaveOrConflictAsync();
    }

    public async Task RegisterSellerAsync(RegisterSellerRequest r)
    {
        var email = (r.Email ?? "").Trim().ToLowerInvariant();
        if (!IsValidEmail(email)) throw new BusinessException("Email указан неверно. Проверьте адрес и повторите ввод.");
        if (string.IsNullOrWhiteSpace(r.CompanyName)) throw new BusinessException("Укажите название компании или ИП.");
        if (!IsDigits(r.Inn, 10, 12) || (r.Inn.Length != 10 && r.Inn.Length != 12))
            throw new BusinessException("ИНН должен содержать 10 или 12 цифр.");
        if (!IsDigits(r.Ogrn, 13, 15) || (r.Ogrn.Length != 13 && r.Ogrn.Length != 15))
            throw new BusinessException("ОГРН должен содержать 13 или 15 цифр.");
        if (!IsValidPhone(r.Phone)) throw new BusinessException("Телефон указан неверно. Введите не менее 10 цифр.");
        if (string.IsNullOrWhiteSpace(r.Address)) throw new BusinessException("Укажите юридический адрес.");
        if (!IsDigits(r.BankAccount, 20, 20)) throw new BusinessException("Расчётный счёт должен содержать 20 цифр.");
        if (!IsDigits(r.Bik, 9, 9)) throw new BusinessException("БИК должен содержать 9 цифр.");
        if (!PasswordHasher.MeetsPolicy(r.Password))
            throw new BusinessException("Пароль должен содержать не менее 8 символов, включая заглавные и строчные буквы и цифры.");
        if (!r.TermsAccepted) throw new BusinessException("Необходимо принять пользовательское соглашение.");

        await using var uow = _factory.Create();
        if (await uow.Sellers.EmailExistsAsync(email))
            throw new BusinessException("Продавец с таким email уже зарегистрирован.");

        uow.Sellers.Add(new Seller
        {
            Email = email,
            PasswordHash = PasswordHasher.Hash(r.Password),
            CompanyName = r.CompanyName.Trim(),
            Inn = r.Inn, Ogrn = r.Ogrn,
            Phone = r.Phone.Trim(), Address = r.Address.Trim(),
            BankAccount = r.BankAccount, Bik = r.Bik,
            RegistrationDate = DateTime.Now,
            Status = AccountStatus.OnModeration   // BR-6: аккаунт проверяется администратором
        });
        await uow.SaveOrConflictAsync();
    }

    public async Task<UserSession> UpdateBuyerProfileAsync(int buyerId, string firstName, string lastName, string phone, string address)
    {
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
            throw new BusinessException("Укажите имя и фамилию.");
        if (!IsValidPhone(phone)) throw new BusinessException("Телефон указан неверно. Введите не менее 10 цифр.");

        await using var uow = _factory.Create();
        var buyer = await uow.Buyers.GetByIdAsync(buyerId) ?? throw new BusinessException("Профиль не найден.");
        buyer.FirstName = firstName.Trim();
        buyer.LastName = lastName.Trim();
        buyer.Phone = phone.Trim();
        buyer.DefaultAddress = string.IsNullOrWhiteSpace(address) ? null : address.Trim();
        await uow.SaveOrConflictAsync();

        return new UserSession
        {
            UserId = buyer.BuyerId, UserType = UserTypes.Buyer, Email = buyer.Email,
            DisplayName = buyer.FullName, DefaultAddress = buyer.DefaultAddress
        };
    }

    public async Task<Buyer> GetBuyerAsync(int buyerId)
    {
        await using var uow = _factory.Create();
        return await uow.Buyers.GetByIdAsync(buyerId) ?? throw new BusinessException("Профиль не найден.");
    }

    private static bool IsValidEmail(string email) =>
        !string.IsNullOrWhiteSpace(email) && email.Length <= 256 && MailAddress.TryCreate(email, out var m) && m.Address == email;

    private static bool IsValidPhone(string phone) =>
        !string.IsNullOrWhiteSpace(phone) && phone.Count(char.IsDigit) >= 10;

    private static bool IsDigits(string s, int min, int max) =>
        !string.IsNullOrEmpty(s) && s.All(char.IsDigit) && s.Length >= min && s.Length <= max;

    private static int AgeOn(DateTime birth)
    {
        var today = DateTime.Today;
        var age = today.Year - birth.Year;
        if (birth.Date > today.AddYears(-age)) age--;
        return age;
    }
}
