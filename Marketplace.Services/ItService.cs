using System.Diagnostics;
using System.Security.Cryptography;
using Marketplace.Data.Entities;
using Marketplace.Data.Repositories;
using Marketplace.Services.Models;
using Marketplace.Services.Security;

namespace Marketplace.Services;

/// <summary>ИТ-администратор: учётные записи сотрудников, роли и права, мониторинг, резервное копирование, инциденты, журнал аудита (NFR-10, NFR-21, NFR-22, NFR-27).</summary>
public class ItService
{
    private readonly IUnitOfWorkFactory _factory;

    public ItService(IUnitOfWorkFactory factory)
    {
        _factory = factory;
    }

    // ---------- учётные записи сотрудников ----------

    public async Task<List<Administrator>> ListStaffAsync(int adminId)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ManageStaff);
        return await uow.Administrators.ListAsync();
    }

    public async Task<int> CreateStaffAsync(int adminId, string email, string fullName, string role, string password)
    {
        email = (email ?? "").Trim().ToLowerInvariant();
        if (!email.Contains('@') || email.Length > 256) throw new BusinessException("Email указан неверно.");
        if (string.IsNullOrWhiteSpace(fullName)) throw new BusinessException("Укажите ФИО сотрудника.");
        if (!PasswordHasher.MeetsPolicy(password))
            throw new BusinessException("Временный пароль должен содержать не менее 8 символов, включая заглавные и строчные буквы и цифры.");

        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ManageStaff);
        if (!await uow.Roles.ExistsAsync(role)) throw new BusinessException("Выберите существующую роль.");
        if (await uow.Administrators.EmailExistsAsync(email)) throw new BusinessException("Сотрудник с таким email уже существует.");

        var admin = new Administrator
        {
            Email = email, FullName = fullName.Trim(), Role = role, PasswordHash = PasswordHasher.Hash(password),
            Status = AccountStatus.Active, CreatedDate = DateTime.Now
        };
        uow.Administrators.Add(admin);
        await uow.SaveOrConflictAsync();
        return admin.AdminId;
    }

    public async Task SetStaffBlockedAsync(int adminId, int staffId, bool blocked, string reason)
    {
        if (blocked && string.IsNullOrWhiteSpace(reason)) throw new BusinessException("Укажите причину блокировки.");
        if (blocked && adminId == staffId) throw new BusinessException("Нельзя заблокировать свою учётную запись.");
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ManageStaff);
        var staff = await uow.Administrators.GetByIdAsync(staffId) ?? throw new BusinessException("Сотрудник не найден.");
        staff.Status = blocked ? AccountStatus.Blocked : AccountStatus.Active;
        uow.Audit.Add(new AuditLog
        {
            UserId = adminId, UserType = UserTypes.Staff, Action = blocked ? "Блокировка" : "Разблокировка",
            EntityType = "Administrator", EntityId = staffId,
            NewValue = blocked ? "Причина: " + reason.Trim() : "Доступ восстановлен", Timestamp = DateTime.Now
        });
        await uow.SaveOrConflictAsync();
    }

    public async Task DeleteStaffAsync(int adminId, int staffId)
    {
        if (adminId == staffId) throw new BusinessException("Нельзя удалить свою учётную запись.");
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ManageStaff);
        var staff = await uow.Administrators.GetByIdAsync(staffId) ?? throw new BusinessException("Сотрудник не найден.");
        if (await uow.Administrators.HasReferencesAsync(staffId))
            throw new BusinessException("Сотрудник участвовал в обработке обращений, жалоб или решений, поэтому его нельзя удалить. Заблокируйте учётную запись.");
        uow.Audit.Add(new AuditLog
        {
            UserId = adminId, UserType = UserTypes.Staff, Action = "Удаление", EntityType = "Administrator",
            EntityId = staffId, OldValue = staff.Email, Timestamp = DateTime.Now
        });
        uow.Administrators.Remove(staff);
        await uow.SaveOrConflictAsync();
    }

    /// <summary>Сброс пароля сотрудника: возвращает временный пароль, который нужно передать сотруднику.</summary>
    public async Task<string> ResetStaffPasswordAsync(int adminId, int staffId)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ManageStaff);
        var staff = await uow.Administrators.GetByIdAsync(staffId) ?? throw new BusinessException("Сотрудник не найден.");
        var temp = "Tmp" + RandomNumberGenerator.GetInt32(100000, 999999) + "a";
        staff.PasswordHash = PasswordHasher.Hash(temp);
        uow.Audit.Add(new AuditLog
        {
            UserId = adminId, UserType = UserTypes.Staff, Action = "Сброс пароля", EntityType = "Administrator",
            EntityId = staffId, Timestamp = DateTime.Now
        });
        await uow.SaveOrConflictAsync();
        return temp;
    }

    // ---------- роли и права ----------

    public async Task<List<RoleInfo>> ListRolesAsync(int adminId)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ManageStaff);
        var roles = await uow.Roles.ListAsync();
        var result = new List<RoleInfo>();
        foreach (var r in roles)
        {
            var perms = await uow.Roles.ListPermissionsAsync(r.RoleId);
            result.Add(new RoleInfo { Role = r, Permissions = perms.Select(p => p.Permission).ToHashSet(), StaffCount = await uow.Roles.CountStaffAsync(r.Name) });
        }
        return result;
    }

    public async Task CreateRoleAsync(int adminId, string name, string description)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new BusinessException("Укажите название роли.");
        if (name.Trim().Length > 50) throw new BusinessException("Название роли не должно превышать 50 символов.");
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ManageStaff);
        if (await uow.Roles.ExistsAsync(name.Trim())) throw new BusinessException("Роль с таким названием уже существует.");
        uow.Roles.Add(new StaffRole { Name = name.Trim(), Description = description });
        await uow.SaveOrConflictAsync();
    }

    /// <summary>Заменяет набор прав роли; изменение применяется ко всем сотрудникам роли немедленно.</summary>
    public async Task SaveRolePermissionsAsync(int adminId, int roleId, IEnumerable<string> permissions)
    {
        var wanted = permissions.Where(p => Permissions.All.Contains(p)).ToHashSet();
        await using var uow = _factory.Create();
        var admin = await uow.RequirePermissionAsync(adminId, Permissions.ManageStaff);
        var role = await uow.Roles.GetByIdAsync(roleId) ?? throw new BusinessException("Роль не найдена.");
        if (role.Name == admin.Role && !wanted.Contains(Permissions.ManageStaff))
            throw new BusinessException("Нельзя лишить собственную роль права управления сотрудниками: вы потеряете доступ к этому разделу.");

        var current = await uow.Roles.ListPermissionsAsync(roleId);
        foreach (var p in current.Where(p => !wanted.Contains(p.Permission))) uow.Roles.RemovePermission(p);
        foreach (var name in wanted.Where(w => current.All(c => c.Permission != w)))
            uow.Roles.AddPermission(new RolePermission { RoleId = roleId, Permission = name });

        uow.Audit.Add(new AuditLog
        {
            UserId = adminId, UserType = UserTypes.Staff, Action = "Изменение прав роли", EntityType = "StaffRole",
            EntityId = roleId, OldValue = string.Join("; ", current.Select(c => c.Permission)),
            NewValue = string.Join("; ", wanted), Timestamp = DateTime.Now
        });
        await uow.SaveOrConflictAsync();
    }

    // ---------- мониторинг ----------

    public async Task<MonitoringSnapshot> GetMonitoringAsync(int adminId)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ManageSystem);

        var ping = await uow.SystemInfo.PingAsync();
        var snap = new MonitoringSnapshot
        {
            DatabaseOnline = ping.HasValue, PingMs = ping ?? 0,
            AppMemoryMb = Math.Round(Process.GetCurrentProcess().WorkingSet64 / 1024.0 / 1024.0, 1)
        };
        if (!ping.HasValue) return snap;

        snap.DatabaseSizeMb = Math.Round(await uow.SystemInfo.GetDatabaseSizeMbAsync(), 1);
        var now = DateTime.Now;
        var times = await uow.SystemInfo.GetAuditTimesSinceAsync(now.AddHours(-8));
        snap.EventsLastHour = times.Count(t => t >= now.AddHours(-1));
        snap.LoginsLastHour = await uow.Analytics.CountDistinctLoginsAsync(now.AddHours(-1), now.AddMinutes(1));

        var labels = new List<string>(); var values = new List<double>();
        for (int i = 7; i >= 0; i--)
        {
            var start = new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0).AddHours(-i);
            labels.Add(start.ToString("HH"));
            values.Add(times.Count(t => t >= start && t < start.AddHours(1)));
        }
        snap.Load = new Series { Title = "Операции в системе по часам (записи журнала аудита)", Labels = labels.ToArray(), Values = values.ToArray() };

        var incidents = await uow.Incidents.ListAsync();
        snap.OpenIncidents = incidents.Count(i => i.Status != IncidentStatus.Closed);
        snap.ErrorsLastDay = incidents.Count(i => i.CreatedDate >= now.AddDays(-1) && i.Type != IncidentTypes.Unauthorized);

        var recent = await uow.Audit.QueryAsync(null, null, null, null, 12);
        foreach (var i in incidents.Take(5))
            snap.Events.Add(new[] { i.CreatedDate.ToString("dd.MM HH:mm"), i.Source, i.Type + ": " + i.Description, i.Status == IncidentStatus.Closed ? "Информация" : "Ошибка" });
        foreach (var a in recent)
            snap.Events.Add(new[] { a.Timestamp.ToString("dd.MM HH:mm"), a.EntityType, a.Action + (a.NewValue != null ? ": " + a.NewValue : ""), "Информация" });
        return snap;
    }

    // ---------- резервное копирование ----------

    public static string DefaultBackupFolder => Path.Combine(AppContext.BaseDirectory, "backups");

    public async Task<Dictionary<string, string>> GetBackupSettingsAsync(int adminId)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ManageSystem);
        return await uow.Settings.GetAllAsync();
    }

    public async Task SaveBackupSettingsAsync(int adminId, string frequency, string time)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ManageSystem);
        await SetAsync(uow, SettingKeys.BackupFrequency, frequency, adminId);
        await SetAsync(uow, SettingKeys.BackupTime, time, adminId);
        await uow.SaveOrConflictAsync();
    }

    public async Task<List<BackupRecord>> ListBackupsAsync(int adminId)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ManageSystem);
        return await uow.SystemInfo.ListBackupsAsync();
    }

    /// <summary>Создаёт полную резервную копию базы данных (BACKUP DATABASE) и записывает результат в историю.</summary>
    public async Task<BackupRecord> RunBackupAsync(int? adminId, string folder)
    {
        await using var uow = _factory.Create();
        if (adminId.HasValue) await uow.RequirePermissionAsync(adminId.Value, Permissions.ManageSystem);

        folder = string.IsNullOrWhiteSpace(folder) ? DefaultBackupFolder : folder.Trim();
        var record = new BackupRecord
        {
            StartedAt = DateTime.Now, Objects = "База данных " + uow.SystemInfo.DatabaseName + " (включая журнал аудита)",
            CreatedBy = adminId, FilePath = Path.Combine(folder, $"{uow.SystemInfo.DatabaseName}_{DateTime.Now:yyyyMMdd_HHmmss}.bak")
        };
        try
        {
            Directory.CreateDirectory(folder);
            await uow.SystemInfo.BackupAsync(record.FilePath);
            record.Status = BackupStatus.Success;
            record.SizeBytes = File.Exists(record.FilePath) ? new FileInfo(record.FilePath).Length : 0;
            record.Message = "Копия создана";
        }
        catch (Exception ex)
        {
            record.Status = BackupStatus.Failed;
            record.Message = "Не удалось создать копию: " + ex.Message;
            if (record.Message.Length > 1000) record.Message = record.Message.Substring(0, 1000);
        }
        uow.SystemInfo.AddBackup(record);
        await uow.SaveOrConflictAsync();
        return record;
    }

    /// <param name="headerOnly">true — проверка возможности восстановления (чтение заголовка), false — проверка целостности (RESTORE VERIFYONLY).</param>
    public async Task<string> VerifyBackupAsync(int adminId, int backupId, bool headerOnly)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ManageSystem);
        var record = await uow.SystemInfo.GetBackupAsync(backupId) ?? throw new BusinessException("Резервная копия не найдена.");
        if (record.Status != BackupStatus.Success) throw new BusinessException("Проверять можно только успешно созданные копии.");
        try
        {
            if (headerOnly) await uow.SystemInfo.ReadBackupHeaderAsync(record.FilePath);
            else await uow.SystemInfo.VerifyBackupAsync(record.FilePath);
        }
        catch (Exception ex)
        {
            throw new BusinessException("Проверка не пройдена: " + ex.Message);
        }
        if (!headerOnly) record.IntegrityChecked = true;
        await uow.SaveOrConflictAsync();
        return headerOnly ? "Заголовок копии прочитан: копию можно использовать для восстановления."
                          : "Целостность копии подтверждена.";
    }

    /// <summary>Автоматическое копирование: если по расписанию («Ежедневно» или «Еженедельно») наступил срок, создаётся новая копия (NFR-10).</summary>
    public async Task<bool> RunScheduledBackupIfDueAsync()
    {
        await using var uow = _factory.Create();
        var settings = await uow.Settings.GetAllAsync();
        if (!settings.TryGetValue(SettingKeys.BackupFrequency, out var freq)) return false;
        var interval = freq == "Ежедневно" ? TimeSpan.FromHours(24) : freq == "Еженедельно" ? TimeSpan.FromDays(7) : (TimeSpan?)null;
        if (interval == null) return false;

        var last = (await uow.SystemInfo.ListBackupsAsync()).FirstOrDefault(b => b.Status == BackupStatus.Success);
        if (last != null && last.StartedAt > DateTime.Now - interval.Value) return false;
        await RunBackupAsync(null, null);
        return true;
    }

    // ---------- инциденты ----------

    public async Task<List<Incident>> ListIncidentsAsync(int adminId)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ManageSystem);
        return await uow.Incidents.ListAsync();
    }

    public async Task<int> CreateIncidentAsync(int adminId, string type, string source, string description)
    {
        if (string.IsNullOrWhiteSpace(description)) throw new BusinessException("Опишите инцидент.");
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ManageSystem);
        var inc = new Incident
        {
            Type = type, Source = string.IsNullOrWhiteSpace(source) ? "Не указан" : source.Trim(), Description = description.Trim(),
            Status = IncidentStatus.Active, CreatedBy = adminId, CreatedDate = DateTime.Now
        };
        uow.Incidents.Add(inc);
        await uow.SaveOrConflictAsync();
        return inc.IncidentId;
    }

    public async Task CloseIncidentAsync(int adminId, int incidentId, string classification, string measures, string cause, bool notifySupport)
    {
        if (string.IsNullOrWhiteSpace(measures) || string.IsNullOrWhiteSpace(cause))
            throw new BusinessException("Заполните принятые меры и причину инцидента.");
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ManageSystem);
        var inc = await uow.Incidents.GetByIdAsync(incidentId) ?? throw new BusinessException("Инцидент не найден.");
        if (inc.Status == IncidentStatus.Closed) throw new BusinessException("Инцидент уже закрыт.");

        inc.Type = classification; inc.Measures = measures.Trim(); inc.Cause = cause.Trim();
        inc.SupportNotified = notifySupport; inc.Status = IncidentStatus.Closed; inc.ClosedDate = DateTime.Now;
        if (notifySupport)
        {
            foreach (var a in (await uow.Administrators.ListAsync()).Where(a => a.Role == StaffRoles.Support && a.Status == AccountStatus.Active))
                uow.Notify(a.AdminId, UserTypes.Staff, NotificationTypes.Order, $"Инцидент № {inc.IncidentId} ({inc.Type}) закрыт. Причина: {inc.Cause}");
        }
        await uow.SaveOrConflictAsync();
    }

    // ---------- журнал аудита ----------

    public async Task<List<AuditRow>> QueryAuditAsync(int adminId, string userText, string action, DateTime? from, DateTime? to)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ManageSystem);

        List<(string, int)> users = null;
        if (!string.IsNullOrWhiteSpace(userText))
        {
            var t = userText.Trim();
            users = new List<(string, int)>();
            users.AddRange((await uow.Buyers.ListAsync()).Where(b => b.Email.Contains(t, StringComparison.OrdinalIgnoreCase)).Select(b => (UserTypes.Buyer, b.BuyerId)));
            users.AddRange((await uow.Sellers.ListAsync()).Where(s => s.Email.Contains(t, StringComparison.OrdinalIgnoreCase)).Select(s => (UserTypes.Seller, s.SellerId)));
            users.AddRange((await uow.Administrators.ListAsync()).Where(a => a.Email.Contains(t, StringComparison.OrdinalIgnoreCase)).Select(a => (UserTypes.Staff, a.AdminId)));
        }

        var entries = await uow.Audit.QueryAsync(users, action, from?.Date, to?.Date.AddDays(1), 200);
        var buyers = await uow.Buyers.GetNamesAsync(entries.Where(e => e.UserType == UserTypes.Buyer).Select(e => e.UserId));
        var sellers = await uow.Sellers.GetNamesAsync(entries.Where(e => e.UserType == UserTypes.Seller).Select(e => e.UserId));
        var staff = await uow.Administrators.GetNamesAsync(entries.Where(e => e.UserType == UserTypes.Staff).Select(e => e.UserId));

        string Label(AuditLog e)
        {
            var dict = e.UserType == UserTypes.Buyer ? buyers : e.UserType == UserTypes.Seller ? sellers : staff;
            return dict.TryGetValue(e.UserId, out var n) ? n : e.UserType == "Система" ? "Система" : $"{e.UserType} №{e.UserId}";
        }
        return entries.Select(e => new AuditRow { Entry = e, UserLabel = Label(e) }).ToList();
    }

    private static async Task SetAsync(IUnitOfWork uow, string key, string value, int adminId)
    {
        var s = await uow.Settings.GetAsync(key);
        if (s == null)
        {
            s = new SystemSetting { SettingKey = key };
            uow.Settings.Add(s);
        }
        s.Value = value; s.UpdatedBy = adminId; s.UpdatedDate = DateTime.Now;
    }
}
