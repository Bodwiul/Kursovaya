using Marketplace.Data.Entities;
using Marketplace.Data.Repositories;
using Marketplace.Services.Models;

namespace Marketplace.Services;

/// <summary>Обращения в службу поддержки (BR-42): создание пользователями и обработка сотрудниками.</summary>
public class SupportService
{
    private readonly IUnitOfWorkFactory _factory;

    public SupportService(IUnitOfWorkFactory factory)
    {
        _factory = factory;
    }

    // ---------- пользователь ----------

    public async Task<int> CreateTicketAsync(int userId, string userType, string type, string text)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new BusinessException("Опишите проблему.");
        if (text.Length > 4000) throw new BusinessException("Текст обращения не должен превышать 4000 символов.");
        if (userType != UserTypes.Buyer && userType != UserTypes.Seller)
            throw new BusinessException("Обращение могут создавать покупатели и продавцы.");

        await using var uow = _factory.Create();
        var ticket = new SupportTicket
        {
            UserId = userId, UserType = userType, Type = type, Text = text.Trim(),
            Status = TicketStatus.New, CreatedDate = DateTime.Now
        };
        uow.Tickets.Add(ticket);
        await uow.SaveOrConflictAsync();
        return ticket.TicketId;
    }

    /// <summary>Жалоба покупателя на продавца по оформленному заказу; рассматривается администратором.</summary>
    public async Task<int> CreateComplaintAsync(int buyerId, int orderId, string text)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new BusinessException("Опишите суть жалобы.");
        await using var uow = _factory.Create();
        var order = await uow.Orders.GetWithDetailsAsync(orderId);
        if (order == null || order.BuyerId != buyerId) throw new BusinessException("Заказ не найден.");
        if (order.Status == OrderStatus.AwaitingPayment || order.Status == OrderStatus.Cancelled)
            throw new BusinessException("Жалобу можно подать только по оплаченному заказу.");
        if (await uow.Complaints.ExistsAsync(orderId, buyerId))
            throw new BusinessException("По этому заказу уже есть жалоба на рассмотрении.");

        var complaint = new Complaint
        {
            OrderId = orderId, BuyerId = buyerId, SellerId = order.Items.First().Product.SellerId,
            Text = text.Trim(), Status = ComplaintStatus.New, CreatedDate = DateTime.Now
        };
        uow.Complaints.Add(complaint);
        await uow.SaveOrConflictAsync();
        return complaint.ComplaintId;
    }

    public async Task<List<SupportTicket>> ListMyTicketsAsync(int userId, string userType)
    {
        await using var uow = _factory.Create();
        return await uow.Tickets.ListByUserAsync(userId, userType);
    }

    // ---------- сотрудник поддержки ----------

    public async Task<Dictionary<string, int>> GetCountersAsync(int adminId)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ViewTickets);
        return new Dictionary<string, int>
        {
            [TicketStatus.New] = await uow.Tickets.CountByStatusAsync(TicketStatus.New),
            [TicketStatus.InProgress] = await uow.Tickets.CountByStatusAsync(TicketStatus.InProgress),
            [TicketStatus.WaitingForUser] = await uow.Tickets.CountByStatusAsync(TicketStatus.WaitingForUser)
        };
    }

    public async Task<List<TicketRow>> QueueAsync(int adminId, string userType, string type, string status)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ViewTickets);
        var tickets = await uow.Tickets.QueueAsync(userType, type, status);
        return await AttachNamesAsync(uow, tickets);
    }

    public async Task<TicketRow> GetAsync(int adminId, int ticketId)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ViewTickets);
        var ticket = await uow.Tickets.GetByIdAsync(ticketId) ?? throw new BusinessException("Обращение не найдено.");
        return (await AttachNamesAsync(uow, new List<SupportTicket> { ticket })).First();
    }

    /// <summary>Ответ пользователю: уведомление и перевод обращения «в обработку».</summary>
    public async Task ReplyAsync(int adminId, int ticketId, string message)
    {
        await ChangeAsync(adminId, ticketId, message, TicketStatus.InProgress, requireMessage: true);
    }

    /// <summary>Запрос дополнительных данных: обращение переходит в статус «Ожидает ответа».</summary>
    public async Task RequestInfoAsync(int adminId, int ticketId, string message)
    {
        await ChangeAsync(adminId, ticketId, message, TicketStatus.WaitingForUser, requireMessage: true);
    }

    public async Task ResolveAsync(int adminId, int ticketId, string resolution)
    {
        if (string.IsNullOrWhiteSpace(resolution)) throw new BusinessException("Зафиксируйте решение по обращению.");
        await using var uow = _factory.Create();
        var admin = await uow.RequirePermissionAsync(adminId, Permissions.ReplyTickets);
        var ticket = await uow.Tickets.GetByIdAsync(ticketId) ?? throw new BusinessException("Обращение не найдено.");
        if (ticket.Status == TicketStatus.Closed) throw new BusinessException("Обращение уже закрыто.");

        ticket.Status = TicketStatus.Resolved;
        ticket.Resolution = resolution.Trim();
        ticket.AssignedTo = admin.AdminId;
        uow.Notify(ticket.UserId, ticket.UserType, NotificationTypes.Order,
            $"Обращение № {ticket.TicketId} решено: {resolution.Trim()}");
        await uow.SaveOrConflictAsync();
    }

    public async Task CloseAsync(int adminId, int ticketId)
    {
        await using var uow = _factory.Create();
        await uow.RequirePermissionAsync(adminId, Permissions.ReplyTickets);
        var ticket = await uow.Tickets.GetByIdAsync(ticketId) ?? throw new BusinessException("Обращение не найдено.");
        if (ticket.Status == TicketStatus.Closed) throw new BusinessException("Обращение уже закрыто.");
        ticket.Status = TicketStatus.Closed;
        ticket.ClosedDate = DateTime.Now;
        await uow.SaveOrConflictAsync();
    }

    private async Task ChangeAsync(int adminId, int ticketId, string message, string newStatus, bool requireMessage)
    {
        if (requireMessage && string.IsNullOrWhiteSpace(message)) throw new BusinessException("Введите текст сообщения пользователю.");
        await using var uow = _factory.Create();
        var admin = await uow.RequirePermissionAsync(adminId, Permissions.ReplyTickets);
        var ticket = await uow.Tickets.GetByIdAsync(ticketId) ?? throw new BusinessException("Обращение не найдено.");
        if (ticket.Status == TicketStatus.Closed || ticket.Status == TicketStatus.Resolved)
            throw new BusinessException("Обращение уже решено или закрыто.");

        ticket.Status = newStatus;
        ticket.AssignedTo = admin.AdminId;
        uow.Notify(ticket.UserId, ticket.UserType, NotificationTypes.Order,
            $"Служба поддержки по обращению № {ticket.TicketId}: {message.Trim()}");
        await uow.SaveOrConflictAsync();
    }

    private static async Task<List<TicketRow>> AttachNamesAsync(IUnitOfWork uow, List<SupportTicket> tickets)
    {
        var buyerNames = await uow.Buyers.GetNamesAsync(tickets.Where(t => t.UserType == UserTypes.Buyer).Select(t => t.UserId));
        var sellerNames = await uow.Sellers.GetNamesAsync(tickets.Where(t => t.UserType == UserTypes.Seller).Select(t => t.UserId));
        return tickets.Select(t => new TicketRow
        {
            Ticket = t,
            UserName = (t.UserType == UserTypes.Buyer ? buyerNames : sellerNames).TryGetValue(t.UserId, out var n) ? n : "—"
        }).ToList();
    }
}

/// <summary>Уведомления пользователя (FE-12): просмотр и отметка о прочтении.</summary>
public class NotificationService
{
    private readonly IUnitOfWorkFactory _factory;

    public NotificationService(IUnitOfWorkFactory factory)
    {
        _factory = factory;
    }

    public async Task<List<Notification>> ListAsync(int userId, string userType)
    {
        await using var uow = _factory.Create();
        return await uow.Notifications.ListByUserAsync(userId, userType);
    }

    public async Task MarkAllReadAsync(int userId, string userType)
    {
        await using var uow = _factory.Create();
        var unread = await uow.Notifications.ListUnreadTrackedAsync(userId, userType);
        foreach (var n in unread) n.IsRead = true;
        await uow.SaveOrConflictAsync();
    }
}
