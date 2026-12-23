using Marketplace.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Marketplace.Data.Auditing;

/// <summary>
/// Перехватчик сохранения: записывает в журнал аудита изменения значимых полей критичных сущностей
/// (статусы заказов, возвратов, товаров, настройки лимитов и т. д.) — требование NFR-21.
/// Запись выполняется в той же транзакции, что и само изменение.
/// </summary>
public class AuditSaveChangesInterceptor : SaveChangesInterceptor
{
    private static readonly HashSet<Type> AuditedTypes = new()
    {
        typeof(Order), typeof(Return), typeof(Product), typeof(Payment),
        typeof(ReturnLimitSettings), typeof(Buyer), typeof(Seller), typeof(Review)
    };

    private static readonly HashSet<string> ExcludedProperties = new() { "RowVersion", "UpdatedDate", "PasswordHash" };

    private readonly ICurrentUser _user;

    public AuditSaveChangesInterceptor(ICurrentUser user)
    {
        _user = user;
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        WriteAudit(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        WriteAudit(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void WriteAudit(DbContext context)
    {
        if (context == null) return;

        var modified = context.ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Modified && AuditedTypes.Contains(e.Entity.GetType()))
            .ToList();

        foreach (var entry in modified)
        {
            var key = entry.Metadata.FindPrimaryKey().Properties[0].Name;
            var entityId = Convert.ToInt32(entry.Property(key).CurrentValue);

            foreach (var prop in entry.Properties)
            {
                if (!prop.IsModified || ExcludedProperties.Contains(prop.Metadata.Name)) continue;
                var oldValue = Convert.ToString(prop.OriginalValue);
                var newValue = Convert.ToString(prop.CurrentValue);
                if (oldValue == newValue) continue;

                context.Set<AuditLog>().Add(new AuditLog
                {
                    UserId = _user.UserId,
                    UserType = _user.UserType,
                    Action = "Изменение",
                    EntityType = entry.Metadata.ClrType.Name,
                    EntityId = entityId,
                    OldValue = Truncate(prop.Metadata.Name + ": " + oldValue),
                    NewValue = Truncate(prop.Metadata.Name + ": " + newValue),
                    Timestamp = DateTime.Now
                });
            }
        }
    }

    private static string Truncate(string s) => s != null && s.Length > 2000 ? s.Substring(0, 2000) : s;
}
