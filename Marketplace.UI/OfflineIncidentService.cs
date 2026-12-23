using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Marketplace.Data.Entities;
using Marketplace.Services;
using Marketplace.Services.Security;
using Microsoft.Data.SqlClient;

namespace Marketplace.UI;

/// <summary>Автономный доступ только к опубликованным инцидентам и локальному аудиту.</summary>
internal sealed class OfflineIncidentService
{
    internal record Session(int AdminId, string FullName);
    internal record Row(int Id, string Type, string Description, string Status, string Cause, string Measures, DateTime Created);
    private readonly string _connection;
    internal string Source { get; }
    internal string Label => Source == "CATALOG" ? "Каталог" : "Аналитика";

    internal OfflineIncidentService(string source)
    {
        if (source != "CATALOG" && source != "ANALYTICS") throw new ArgumentException(nameof(source));
        Source = source;
        string name = source == "CATALOG" ? "MarketplaceITCatalogDb" : "MarketplaceITAnalyticsDb";
        string key = source == "CATALOG" ? "ITCatalog" : "ITAnalytics";
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = @"DESKTOP-DB0RVCC\ITCATALOG", InitialCatalog = name,
            IntegratedSecurity = true, TrustServerCertificate = true, ConnectTimeout = 5,
            ApplicationName = "Marketplace.UI.Offline." + source
        };
        string path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (File.Exists(path))
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            if (doc.RootElement.TryGetProperty("ConnectionStrings", out var cs) &&
                cs.TryGetProperty(key, out var value) && !string.IsNullOrWhiteSpace(value.GetString()))
                builder = new SqlConnectionStringBuilder(value.GetString());
        }
        if (!string.Equals(builder.InitialCatalog, name, StringComparison.OrdinalIgnoreCase))
            throw new BusinessException("Неверная локальная база данных для выбранной подсистемы.");
        builder.ConnectTimeout = 5;
        builder.ApplicationName = "Marketplace.UI.Offline." + source;
        _connection = builder.ConnectionString;
    }

    private async Task<SqlConnection> OpenAsync()
    {
        var c = new SqlConnection(_connection);
        try { await c.OpenAsync(); return c; }
        catch { c.Dispose(); throw; }
    }
    private static SqlCommand Cmd(SqlConnection c, string sql, SqlTransaction tx = null)
        => new SqlCommand(sql, c, tx) { CommandTimeout = 15 };
    private static void Str(SqlCommand c, string key, int length, string value)
        => c.Parameters.Add(key, SqlDbType.NVarChar, length).Value = (object)value ?? DBNull.Value;
    private static void Int(SqlCommand c, string key, int value)
        => c.Parameters.Add(key, SqlDbType.Int).Value = value;
    private const string Eligible = @"a.Role = @role AND a.Status = @active AND EXISTS
        (SELECT 1 FROM dbo.StaffRoles r JOIN dbo.RolePermissions p ON p.RoleId = r.RoleId
         WHERE r.Name = a.Role AND p.Permission = @permission)";
    private static void Rights(SqlCommand cmd)
    {
        Str(cmd, "@role", 50, StaffRoles.IT);
        Str(cmd, "@active", 20, AccountStatus.Active);
        Str(cmd, "@permission", 100, Permissions.ManageSystem);
    }
    private async Task RequireAsync(SqlConnection c, int id, SqlTransaction tx = null)
    {
        using var cmd = Cmd(c, "SELECT COUNT(*) FROM dbo.Administrators a WHERE a.AdminId = @id AND " + Eligible, tx);
        Int(cmd, "@id", id); Rights(cmd);
        if ((int)await cmd.ExecuteScalarAsync() != 1)
            throw new BusinessException("Локальная учётная запись неактивна или не имеет права обработки инцидентов.");
    }
    private async Task AuditAsync(SqlConnection c, SqlTransaction tx, int id, string action, int? incidentId, string detail)
    {
        using var cmd = Cmd(c, @"INSERT dbo.OfflineIncidentAudit(AdminId, Source, Action, IncidentId, Detail, LoggedAt)
            VALUES (@admin, @source, @action, @incident, @detail, SYSDATETIME())", tx);
        Int(cmd, "@admin", id); Str(cmd, "@source", 100, Source); Str(cmd, "@action", 30, action);
        cmd.Parameters.Add("@incident", SqlDbType.Int).Value = (object)incidentId ?? DBNull.Value;
        Str(cmd, "@detail", 2000, detail);
        await cmd.ExecuteNonQueryAsync();
    }
    internal async Task<Session> LoginAsync(string email, string password)
    {
        await using var c = await OpenAsync();
        Session user = null;
        string hash = null;
        using (var cmd = Cmd(c, "SELECT a.AdminId, a.FullName, a.PasswordHash FROM dbo.Administrators a WHERE a.Email = @email AND " + Eligible))
        {
            Str(cmd, "@email", 256, (email ?? "").Trim().ToLowerInvariant()); Rights(cmd);
            using var r = await cmd.ExecuteReaderAsync();
            if (await r.ReadAsync()) { user = new Session(r.GetInt32(0), r.GetString(1)); hash = r.GetString(2); }
        }
        if (user == null || !PasswordHasher.Verify(password, hash))
            throw new BusinessException("Неверные данные или недоступна локальная учётная запись ИТ-администратора.");
        await AuditAsync(c, null, user.AdminId, "Вход", null, "Автономный вход");
        return user;
    }
    internal async Task<List<Row>> ListAsync(Session user)
    {
        await using var c = await OpenAsync();
        await RequireAsync(c, user.AdminId);
        using var cmd = Cmd(c, @"SELECT IncidentId, Type, COALESCE(Description,N''), Status,
            COALESCE(Cause,N''), COALESCE(Measures,N''), CreatedDate
            FROM dbo.Incidents WHERE Source = @source ORDER BY CreatedDate DESC, IncidentId DESC");
        Str(cmd, "@source", 100, Source);
        using var r = await cmd.ExecuteReaderAsync();
        var list = new List<Row>();
        while (await r.ReadAsync()) list.Add(new Row(r.GetInt32(0),r.GetString(1),r.GetString(2),r.GetString(3),r.GetString(4),r.GetString(5),r.GetDateTime(6)));
        return list;
    }
    internal async Task<int> CreateAsync(Session user, string type, string description)
    {
        description = (description ?? "").Trim();
        if (description.Length == 0 || description.Length > 2000) throw new BusinessException("Введите описание от 1 до 2000 символов.");
        if (type != IncidentTypes.Error && type != IncidentTypes.Failure && type != IncidentTypes.Unauthorized)
            throw new BusinessException("Выберите тип инцидента.");
        await using var c = await OpenAsync();
        using var tx = c.BeginTransaction();
        await RequireAsync(c, user.AdminId, tx);
        using var cmd = Cmd(c, @"SET NOCOUNT ON;
            INSERT dbo.Incidents(Type, Source, Description, Status, SupportNotified, CreatedBy, CreatedDate)
            VALUES (@type,@source,@description,@status,0,@admin,SYSDATETIME());
            SELECT CAST(SCOPE_IDENTITY() AS int);", tx);
        Str(cmd, "@type", 60, type); Str(cmd, "@source", 100, Source); Str(cmd, "@description", 2000, description);
        Str(cmd, "@status", 20, IncidentStatus.Active); Int(cmd, "@admin", user.AdminId);
        int id = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        await AuditAsync(c, tx, user.AdminId, "Создание", id, description);
        tx.Commit(); return id;
    }
    internal async Task SaveAsync(Session user, Row original, string cause, string measures, bool close)
    {
        cause = (cause ?? "").Trim(); measures = (measures ?? "").Trim();
        if (cause.Length > 2000 || measures.Length > 2000) throw new BusinessException("Причина и меры: не более 2000 символов каждое поле.");
        if (close && (cause.Length == 0 || measures.Length == 0)) throw new BusinessException("Для закрытия заполните причину и принятые меры.");
        if (original == null || original.Status == IncidentStatus.Closed) throw new BusinessException("Выберите незакрытый инцидент.");
        await using var c = await OpenAsync();
        using var tx = c.BeginTransaction();
        await RequireAsync(c, user.AdminId, tx);
        using var cmd = Cmd(c, @"SET NOCOUNT ON;
            UPDATE dbo.Incidents SET Cause = NULLIF(@cause,N''), Measures = NULLIF(@measures,N''),
              Status = @status, ClosedDate = CASE WHEN @close=1 THEN SYSDATETIME() ELSE NULL END
            WHERE IncidentId=@id AND Source=@source AND Status=@oldstatus
              AND COALESCE(Cause,N'')=@oldcause AND COALESCE(Measures,N'')=@oldmeasures;
            SELECT @@ROWCOUNT;", tx);
        Int(cmd, "@id", original.Id); Str(cmd, "@source", 100, Source);
        Str(cmd, "@cause", 2000, cause); Str(cmd, "@measures", 2000, measures);
        Str(cmd, "@oldcause", 2000, original.Cause); Str(cmd, "@oldmeasures", 2000, original.Measures);
        Str(cmd, "@oldstatus", 20, original.Status);
        Str(cmd, "@status", 20, close ? IncidentStatus.Closed : IncidentStatus.InProgress);
        cmd.Parameters.Add("@close", SqlDbType.Bit).Value = close;
        if (Convert.ToInt32(await cmd.ExecuteScalarAsync()) != 1)
            throw new BusinessException("Данные были изменены. Обновите список и повторите операцию.");
        string detail = $"Статус: {original.Status} -> {(close ? IncidentStatus.Closed : IncidentStatus.InProgress)}; Причина: {cause}; Меры: {measures}";
        await AuditAsync(c, tx, user.AdminId, close ? "Закрытие" : "Изменение", original.Id, detail.Length > 2000 ? detail.Substring(0,2000) : detail);
        tx.Commit();
    }
}
