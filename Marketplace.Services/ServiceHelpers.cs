using Marketplace.Data.Entities;
using Marketplace.Data.Repositories;

namespace Marketplace.Services;

internal static class ServiceHelpers
{
    /// <summary>Сохраняет изменения; конфликт одновременного изменения превращается в понятное пользователю сообщение.</summary>
    public static async Task SaveOrConflictAsync(this IUnitOfWork uow)
    {
        try
        {
            await uow.SaveChangesAsync();
        }
        catch (ConcurrencyConflictException ex)
        {
            throw new BusinessException(ex.Message);
        }
    }

    /// <summary>Добавляет уведомление пользователю (FE-12). Сохранение выполняет вызывающий код вместе с основным изменением.</summary>
    public static void Notify(this IUnitOfWork uow, int userId, string userType, string type, string message)
    {
        uow.Notifications.Add(new Notification
        {
            UserId = userId,
            UserType = userType,
            Type = type,
            Message = message.Length > 500 ? message.Substring(0, 500) : message,
            IsRead = false,
            CreatedDate = DateTime.Now
        });
    }

    /// <summary>Проверяет, что сотрудник существует, активен и имеет одну из допустимых ролей.</summary>
    public static async Task<Administrator> RequireStaffAsync(this IUnitOfWork uow, int adminId, params string[] roles)
    {
        var admin = await uow.Administrators.GetByIdAsync(adminId);
        if (admin == null || admin.Status != AccountStatus.Active)
            throw new BusinessException("Учётная запись сотрудника недоступна.");
        if (roles.Length > 0 && !roles.Contains(admin.Role))
            throw new BusinessException("Недостаточно прав для выполнения этого действия.");
        return admin;
    }

    /// <summary>Проверяет, что сотрудник активен и его роль имеет указанное право (настраивается на форме «Роли и права доступа»).</summary>
    public static async Task<Administrator> RequirePermissionAsync(this IUnitOfWork uow, int adminId, string permission)
    {
        var admin = await uow.Administrators.GetByIdAsync(adminId);
        if (admin == null || admin.Status != AccountStatus.Active)
            throw new BusinessException("Учётная запись сотрудника недоступна.");
        if (!await uow.Roles.HasPermissionAsync(admin.Role, permission))
            throw new BusinessException($"Недостаточно прав: для вашей роли не разрешено «{permission}».");
        return admin;
    }

    public static string Money(decimal value) => value.ToString("N2", new System.Globalization.CultureInfo("ru-RU")) + " ₽";
}
