namespace Marketplace.Data.Entities;

// Таблицы, добавленные к модели лр5 при реализации форм администрирования, аналитики и ИТ-сопровождения.

/// <summary>Роль сотрудника платформы (справочник ролей; Administrator.Role хранит название роли).</summary>
public class StaffRole
{
    public int RoleId { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
}

/// <summary>Право доступа роли. Набор допустимых прав задан в классе Permissions.</summary>
public class RolePermission
{
    public int RolePermissionId { get; set; }
    public int RoleId { get; set; }
    public string Permission { get; set; }
    public StaffRole Role { get; set; }
}

/// <summary>Код подтверждения для восстановления пароля (хранится только хеш).</summary>
public class PasswordResetToken
{
    public int TokenId { get; set; }
    public string UserType { get; set; }
    public int UserId { get; set; }
    public string CodeHash { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime ExpiresAt { get; set; }
    public bool IsUsed { get; set; }
}

/// <summary>Стратегическое решение владельца платформы.</summary>
public class StrategicDecision
{
    public int DecisionId { get; set; }
    public string Type { get; set; }
    public string Description { get; set; }
    public DateTime Deadline { get; set; }
    public string Responsible { get; set; }
    public string Status { get; set; }
    public bool HasAnalytics { get; set; }
    public int? CreatedBy { get; set; }
    public DateTime CreatedDate { get; set; }
    public Administrator CreatedByAdmin { get; set; }
}

/// <summary>Клиентский сегмент маркетолога: критерии отбора покупателей.</summary>
public class CustomerSegment
{
    public int SegmentId { get; set; }
    public string Name { get; set; }
    /// <summary>Частота покупок за последние 12 месяцев (см. SegmentFrequencies).</summary>
    public string Frequency { get; set; }
    /// <summary>Минимальная сумма покупок за 12 месяцев.</summary>
    public decimal MinTotal { get; set; }
    /// <summary>Регион (часть адреса доставки); пусто — любой.</summary>
    public string Region { get; set; }
    /// <summary>Категория, из которой покупал клиент; null — любая.</summary>
    public int? CategoryId { get; set; }
    public int? CreatedBy { get; set; }
    public DateTime CreatedDate { get; set; }
    public Category Category { get; set; }
}

/// <summary>Запись о резервной копии базы данных (NFR-10).</summary>
public class BackupRecord
{
    public int BackupId { get; set; }
    public DateTime StartedAt { get; set; }
    public string Objects { get; set; }
    public string FilePath { get; set; }
    public long SizeBytes { get; set; }
    public string Status { get; set; }
    public bool IntegrityChecked { get; set; }
    public string Message { get; set; }
    public int? CreatedBy { get; set; }
}

/// <summary>Инцидент: сбой, ошибка или попытка несанкционированного доступа.</summary>
public class Incident
{
    public int IncidentId { get; set; }
    public string Type { get; set; }
    public string Source { get; set; }
    public string Description { get; set; }
    public string Status { get; set; }
    public string Measures { get; set; }
    public string Cause { get; set; }
    public bool SupportNotified { get; set; }
    public int? CreatedBy { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime? ClosedDate { get; set; }
}

/// <summary>Системная настройка «ключ — значение» (расписание резервного копирования, комиссия и т. п.).</summary>
public class SystemSetting
{
    public string SettingKey { get; set; }
    public string Value { get; set; }
    public int? UpdatedBy { get; set; }
    public DateTime UpdatedDate { get; set; }
}
