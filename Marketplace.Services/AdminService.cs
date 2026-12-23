using Marketplace.Data.Entities;
using Marketplace.Data.Repositories;
using Marketplace.Services.Models;

namespace Marketplace.Services;

/// <summary>Администратор платформы: пользователи и жалобы (FE-9, BR-11, BR-38).</summary>
public class AdminService
{
    public const string DecisionForBuyer = "В пользу покупателя";
    public const string DecisionForSeller = "В пользу продавца";
    public const string DecisionRequestInfo = "Запросить материалы";
    public const string DecisionToSupport = "Передать в поддержку";

    private readonly IUnitOfWorkFactory _factory;

    public AdminService(IUnitOfWorkFactory factory)
    {
        _factory = factory;
    }

    // ---------- пользователи ----------

    /// <param name="type">Покупатель, Продавец, Сотрудник или null для всех.</param>
    public async Task<List<UserRow>> ListUsersAsync(int adminId, string type, string status, string text)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ManageUsers);

        var logins = await uow.Audit.GetLastLoginsAsync();
        var rows = new List<UserRow>();
        DateTime? Last(string t, int id) => logins.TryGetValue((t, id), out var d) ? d : (DateTime?)null;

        if (type == null || type == UserTypes.Buyer)
            rows.AddRange((await uow.Buyers.ListAsync()).Select(b => new UserRow
            {
                Id = b.BuyerId, Type = UserTypes.Buyer, Name = b.FullName, Email = b.Email, Role = UserTypes.Buyer,
                Status = b.Status, Registered = b.RegistrationDate, LastActivity = Last(UserTypes.Buyer, b.BuyerId)
            }));
        if (type == null || type == UserTypes.Seller)
            rows.AddRange((await uow.Sellers.ListAsync()).Select(s => new UserRow
            {
                Id = s.SellerId, Type = UserTypes.Seller, Name = s.CompanyName, Email = s.Email, Role = UserTypes.Seller,
                Status = s.Status, Registered = s.RegistrationDate, LastActivity = Last(UserTypes.Seller, s.SellerId)
            }));
        if (type == null || type == UserTypes.Staff)
            rows.AddRange((await uow.Administrators.ListAsync()).Select(a => new UserRow
            {
                Id = a.AdminId, Type = UserTypes.Staff, Name = a.FullName, Email = a.Email, Role = a.Role,
                Status = a.Status, Registered = a.CreatedDate, LastActivity = Last(UserTypes.Staff, a.AdminId)
            }));

        if (!string.IsNullOrWhiteSpace(status)) rows = rows.Where(r => r.Status == status).ToList();
        if (!string.IsNullOrWhiteSpace(text))
        {
            var t = text.Trim();
            rows = rows.Where(r => r.Name.Contains(t, StringComparison.OrdinalIgnoreCase)
                                   || r.Email.Contains(t, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        return rows.OrderBy(r => r.Type).ThenBy(r => r.Name).ToList();
    }

    public async Task<List<AuditLog>> GetHistoryAsync(int adminId, string type, int id)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ManageUsers);
        var entity = type == UserTypes.Buyer ? "Buyer" : type == UserTypes.Seller ? "Seller" : "Administrator";
        return await uow.Audit.ListForUserAsync(type, id, entity, 20);
    }

    /// <summary>Блокировка и разблокировка. Сотрудников блокирует только администратор с правом «Управление сотрудниками» (см. ItService).</summary>
    public async Task SetBlockedAsync(int adminId, string type, int id, bool blocked, string reason)
    {
        if (blocked && string.IsNullOrWhiteSpace(reason)) throw new BusinessException("Укажите причину блокировки.");
        if (type == UserTypes.Staff) throw new BusinessException("Учётными записями сотрудников управляет ИТ-администратор.");
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ManageUsers);

        string newStatus = blocked ? AccountStatus.Blocked : AccountStatus.Active;
        if (type == UserTypes.Buyer)
        {
            var b = await uow.Buyers.GetByIdAsync(id) ?? throw new BusinessException("Пользователь не найден.");
            b.Status = newStatus;
        }
        else if (type == UserTypes.Seller)
        {
            var s = await uow.Sellers.GetByIdAsync(id) ?? throw new BusinessException("Пользователь не найден.");
            s.Status = newStatus;
        }
        else throw new BusinessException("Неизвестный тип пользователя.");

        uow.Audit.Add(new AuditLog
        {
            UserId = adminId, UserType = UserTypes.Staff, Action = blocked ? "Блокировка" : "Разблокировка",
            EntityType = type == UserTypes.Buyer ? "Buyer" : "Seller", EntityId = id,
            NewValue = blocked ? "Причина: " + reason.Trim() : "Доступ восстановлен", Timestamp = DateTime.Now
        });
        if (blocked)
            uow.Notify(id, type, NotificationTypes.Order, "Ваш аккаунт заблокирован. Причина: " + reason.Trim());
        await uow.SaveOrConflictAsync();
    }

    /// <summary>Одобрение продавца, ожидающего проверки (BR-6).</summary>
    public async Task ApproveSellerAsync(int adminId, int sellerId)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ManageUsers);
        var s = await uow.Sellers.GetByIdAsync(sellerId) ?? throw new BusinessException("Продавец не найден.");
        if (s.Status != AccountStatus.OnModeration) throw new BusinessException("Продавец не ожидает проверки.");
        s.Status = AccountStatus.Active;
        uow.Notify(sellerId, UserTypes.Seller, NotificationTypes.Order, "Ваш аккаунт продавца проверен и активирован.");
        await uow.SaveOrConflictAsync();
    }

    // ---------- жалобы ----------

    public async Task<List<ComplaintRow>> ListComplaintsAsync(int adminId)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.HandleComplaints);
        var list = await uow.Complaints.ListWithPartiesAsync();
        return list.Select(c => new ComplaintRow { Complaint = c, BuyerName = c.Buyer.FullName, SellerName = c.Seller.CompanyName }).ToList();
    }

    public async Task DecideComplaintAsync(int adminId, int complaintId, string decision, string comment)
    {
        if (string.IsNullOrWhiteSpace(comment)) throw new BusinessException("Укажите обоснование решения.");
        await using var uow = _factory.Create();
        await uow.BeginTransactionAsync();
        await uow.RequirePermissionAsync(adminId, Permissions.HandleComplaints);
        var c = await uow.Complaints.GetWithPartiesAsync(complaintId) ?? throw new BusinessException("Жалоба не найдена.");
        if (c.Status == ComplaintStatus.Resolved) throw new BusinessException("Жалоба уже рассмотрена.");

        c.ProcessedBy = adminId;
        c.Decision = decision + ": " + comment.Trim();
        switch (decision)
        {
            case DecisionForBuyer:
            case DecisionForSeller:
                c.Status = ComplaintStatus.Resolved;
                c.ResolvedDate = DateTime.Now;
                uow.Notify(c.BuyerId, UserTypes.Buyer, NotificationTypes.Order, $"Жалоба № {c.ComplaintId} рассмотрена: {c.Decision}");
                uow.Notify(c.SellerId, UserTypes.Seller, NotificationTypes.Order, $"Жалоба № {c.ComplaintId} по заказу № {c.OrderId} рассмотрена: {c.Decision}");
                break;
            case DecisionRequestInfo:
                c.Status = ComplaintStatus.InProgress;
                uow.Notify(c.BuyerId, UserTypes.Buyer, NotificationTypes.Order, $"По жалобе № {c.ComplaintId} запрошены дополнительные материалы: {comment.Trim()}");
                uow.Notify(c.SellerId, UserTypes.Seller, NotificationTypes.Order, $"По жалобе № {c.ComplaintId} запрошены дополнительные материалы: {comment.Trim()}");
                break;
            case DecisionToSupport:
                c.Status = ComplaintStatus.InProgress;
                uow.Tickets.Add(new SupportTicket
                {
                    UserId = c.BuyerId, UserType = UserTypes.Buyer, Type = TicketTypes.Order,
                    Text = $"Жалоба № {c.ComplaintId} по заказу № {c.OrderId} передана из администрирования. {comment.Trim()}",
                    Status = TicketStatus.New, CreatedDate = DateTime.Now
                });
                break;
            default:
                throw new BusinessException("Выберите решение.");
        }
        await uow.SaveOrConflictAsync();
        await uow.CommitAsync();
    }
}
