using System.Diagnostics;
using Marketplace.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Data.Repositories;

public class StaffRoleRepository : Repository<StaffRole>
{
    public StaffRoleRepository(MarketplaceDbContext db) : base(db) { }

    public override Task<List<StaffRole>> ListAsync() => Set.AsNoTracking().OrderBy(r => r.Name).ToListAsync();

    public Task<StaffRole> GetByNameAsync(string name) => Set.FirstOrDefaultAsync(r => r.Name == name);

    public Task<bool> ExistsAsync(string name) => Set.AnyAsync(r => r.Name == name);

    public Task<List<RolePermission>> ListPermissionsAsync(int roleId) =>
        Db.RolePermissions.Where(p => p.RoleId == roleId).ToListAsync();

    public Task<bool> HasPermissionAsync(string roleName, string permission) =>
        Db.RolePermissions.AnyAsync(p => p.Role.Name == roleName && p.Permission == permission);

    public void AddPermission(RolePermission permission) => Db.RolePermissions.Add(permission);

    public void RemovePermission(RolePermission permission) => Db.RolePermissions.Remove(permission);

    public Task<int> CountStaffAsync(string roleName) => Db.Administrators.CountAsync(a => a.Role == roleName);
}

public class PasswordResetTokenRepository : Repository<PasswordResetToken>
{
    public PasswordResetTokenRepository(MarketplaceDbContext db) : base(db) { }

    public Task<List<PasswordResetToken>> ListActiveAsync(string userType, int userId) =>
        Set.Where(t => t.UserType == userType && t.UserId == userId && !t.IsUsed && t.ExpiresAt > DateTime.Now)
           .OrderByDescending(t => t.TokenId).ToListAsync();
}

public class StrategicDecisionRepository : Repository<StrategicDecision>
{
    public StrategicDecisionRepository(MarketplaceDbContext db) : base(db) { }

    public override Task<List<StrategicDecision>> ListAsync() =>
        Set.AsNoTracking().OrderByDescending(d => d.DecisionId).ToListAsync();
}

public class CustomerSegmentRepository : Repository<CustomerSegment>
{
    public CustomerSegmentRepository(MarketplaceDbContext db) : base(db) { }

    public override Task<List<CustomerSegment>> ListAsync() =>
        Set.AsNoTracking().Include(s => s.Category).OrderBy(s => s.Name).ToListAsync();
}

public class IncidentRepository : Repository<Incident>
{
    public IncidentRepository(MarketplaceDbContext db) : base(db) { }

    public override Task<List<Incident>> ListAsync() =>
        Set.AsNoTracking().OrderByDescending(i => i.IncidentId).ToListAsync();

    public Task<int> CountOpenAsync() => Set.CountAsync(i => i.Status != IncidentStatus.Closed);
}

public class SystemSettingRepository : Repository<SystemSetting>
{
    public SystemSettingRepository(MarketplaceDbContext db) : base(db) { }

    public Task<SystemSetting> GetAsync(string key) => Set.FirstOrDefaultAsync(s => s.SettingKey == key);

    public async Task<Dictionary<string, string>> GetAllAsync() =>
        await Set.AsNoTracking().ToDictionaryAsync(s => s.SettingKey, s => s.Value);
}

/// <summary>Показатели работы системы и резервное копирование базы данных (NFR-10, NFR-22).</summary>
public class SystemRepository
{
    private readonly MarketplaceDbContext _db;

    public SystemRepository(MarketplaceDbContext db)
    {
        _db = db;
    }

    public Task<List<BackupRecord>> ListBackupsAsync() =>
        _db.BackupRecords.OrderByDescending(b => b.BackupId).Take(50).ToListAsync();

    public Task<BackupRecord> GetBackupAsync(int id) => _db.BackupRecords.FirstOrDefaultAsync(b => b.BackupId == id);

    public void AddBackup(BackupRecord record) => _db.BackupRecords.Add(record);

    /// <summary>Время отклика базы данных в миллисекундах (простой запрос) или null, если база недоступна.</summary>
    public async Task<double?> PingAsync()
    {
        try
        {
            var sw = Stopwatch.StartNew();
            await _db.Database.ExecuteSqlRawAsync("SELECT 1");
            sw.Stop();
            return sw.Elapsed.TotalMilliseconds;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Размер файлов базы данных в мегабайтах.</summary>
    public async Task<double> GetDatabaseSizeMbAsync()
    {
        var rows = await _db.Database
            .SqlQueryRaw<double>("SELECT CAST(SUM(size) * 8.0 / 1024 AS float) AS Value FROM sys.database_files")
            .ToListAsync();
        return rows.Count == 0 ? 0 : rows[0];
    }

    public string DatabaseName => _db.Database.GetDbConnection().Database;

    /// <summary>Создаёт полную резервную копию базы данных в указанный файл (операция BACKUP DATABASE).</summary>
    public Task BackupAsync(string filePath) =>
        _db.Database.ExecuteSqlRawAsync("BACKUP DATABASE [" + DatabaseName.Replace("]", "]]") + "] TO DISK = {0} WITH INIT, CHECKSUM", filePath);

    /// <summary>Проверяет целостность файла резервной копии (RESTORE VERIFYONLY).</summary>
    public Task VerifyBackupAsync(string filePath) =>
        _db.Database.ExecuteSqlRawAsync("RESTORE VERIFYONLY FROM DISK = {0} WITH CHECKSUM", filePath);

    /// <summary>Читает заголовок резервной копии: подтверждает, что копию можно использовать для восстановления.</summary>
    public Task ReadBackupHeaderAsync(string filePath) =>
        _db.Database.ExecuteSqlRawAsync("RESTORE HEADERONLY FROM DISK = {0}", filePath);

    public Task<List<DateTime>> GetAuditTimesSinceAsync(DateTime since) =>
        _db.AuditLogs.AsNoTracking().Where(a => a.Timestamp >= since).Select(a => a.Timestamp).ToListAsync();

    public Task<int> CountTablesRowsAsync() => _db.AuditLogs.CountAsync();
}
