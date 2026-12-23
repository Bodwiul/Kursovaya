namespace Marketplace.Data.Entities;

// Допустимые значения статусов и типов (словарь данных, лабораторная работа № 5).
// Хранятся в БД строками на русском языке, как указано в словаре данных.

public static class UserTypes
{
    public const string Buyer = "Покупатель";
    public const string Seller = "Продавец";
    public const string Staff = "Сотрудник";
}

public static class StaffRoles
{
    public const string Administrator = "Администратор";
    public const string Support = "Служба поддержки";
    public const string IT = "ИТ-администратор";
    public const string Owner = "Владелец платформы";
    public const string Marketer = "Маркетолог";
}

public static class AccountStatus
{
    public const string Active = "Активен";
    public const string Blocked = "Заблокирован";
    public const string OnModeration = "На модерации";
}

public static class ProductStatus
{
    public const string Draft = "Черновик";
    public const string OnModeration = "На модерации";
    public const string Published = "Опубликован";
    public const string Rejected = "Отклонён";
    public const string Archived = "Архив";
}

public static class OrderStatus
{
    public const string AwaitingPayment = "Ожидает оплаты";
    public const string Paid = "Оплачен";
    public const string Confirmed = "Подтверждён";
    public const string Shipped = "Отправлен";
    public const string Delivered = "Доставлен";
    public const string Cancelled = "Отменён";
}

public static class PaymentStatus
{
    public const string Pending = "Ожидает";
    public const string Success = "Успешно";
    public const string Declined = "Отклонён";
    public const string Refunded = "Возвращён";
}

public static class DeliveryStatus
{
    public const string Accepted = "Принят";
    public const string InTransit = "В пути";
    public const string Delivered = "Доставлен";
    public const string Returned = "Возврат";
}

public static class ReturnStatus
{
    public const string Created = "Создан";
    public const string UnderReview = "На рассмотрении";
    public const string Accepted = "Принят";
    public const string Rejected = "Отклонён";
    public const string Appealed = "Обжалован";
    public const string Completed = "Завершён";
}

public static class ReasonTypes
{
    public const string GoodQuality = "Надлежащее качество";
    public const string Defect = "Брак";
}

public static class ReviewStatus
{
    public const string OnModeration = "На модерации";
    public const string Published = "Опубликован";
    public const string Rejected = "Отклонён";
}

public static class TicketStatus
{
    public const string New = "Новое";
    public const string InProgress = "В обработке";
    public const string WaitingForUser = "Ожидает ответа";
    public const string Resolved = "Решено";
    public const string Closed = "Закрыто";
}

public static class TicketTypes
{
    public const string Order = "Заказ";
    public const string Payment = "Оплата";
    public const string Delivery = "Доставка";
    public const string Return = "Возврат";
    public const string Other = "Другое";
}

public static class ComplaintStatus
{
    public const string New = "Новая";
    public const string InProgress = "В обработке";
    public const string Resolved = "Решена";
}

public static class PromoStatus
{
    public const string Active = "Активен";
    public const string Used = "Использован";
    public const string Expired = "Истёк";
}

public static class NotificationTypes
{
    public const string Order = "Заказ";
    public const string Return = "Возврат";
    public const string Payment = "Платёж";
    public const string Promo = "Акция";
}

public static class PartnerStatus
{
    public const string Active = "Активен";
    public const string Disabled = "Отключён";
}

/// <summary>Права доступа ролей сотрудников. Проверяются в сервисах, а не только в интерфейсе.</summary>
public static class Permissions
{
    public const string ModerateContent = "Модерация контента";
    public const string ManageUsers = "Управление пользователями";
    public const string HandleComplaints = "Обработка жалоб";
    public const string ViewReports = "Просмотр отчётов и аналитики";
    public const string EditSettings = "Редактирование настроек";
    public const string ViewTickets = "Просмотр обращений";
    public const string ReplyTickets = "Ответ на обращения";
    public const string ReviewAppeals = "Рассмотрение обжалований";
    public const string ManageStaff = "Управление сотрудниками и ролями";
    public const string ManageSystem = "Мониторинг, копирование, инциденты";
    public const string MakeDecisions = "Стратегические решения";

    public static readonly string[] All =
    {
        ModerateContent, ManageUsers, HandleComplaints, ViewReports, EditSettings, ViewTickets,
        ReplyTickets, ReviewAppeals, ManageStaff, ManageSystem, MakeDecisions
    };
}

public static class IncidentStatus
{
    public const string Active = "Активен";
    public const string InProgress = "В работе";
    public const string Closed = "Закрыт";
}

public static class IncidentTypes
{
    public const string Failure = "Сбой";
    public const string Error = "Ошибка";
    public const string Unauthorized = "Попытка несанкционированного доступа";
}

public static class DecisionStatus
{
    public const string Planned = "Запланировано";
    public const string InProgress = "В работе";
    public const string Done = "Выполнено";
}

public static class DecisionTypes
{
    public const string Platform = "Развитие платформы";
    public const string Commission = "Изменение комиссии";
    public const string Features = "Запуск новых функций";
}

public static class SegmentFrequencies
{
    public const string Any = "Любая";
    public const string OneTwo = "1–2 заказа в год";
    public const string ThreeFive = "3–5 заказов в год";
    public const string MoreThanFive = "более 5 заказов в год";
}

public static class BackupStatus
{
    public const string Success = "Выполнено";
    public const string Failed = "Ошибка";
}

public static class SettingKeys
{
    public const string BackupFrequency = "Backup.Frequency";
    public const string BackupTime = "Backup.Time";
    public const string BackupDatabases = "Backup.Databases";
    public const string BackupFiles = "Backup.Files";
    public const string CommissionPercent = "Platform.CommissionPercent";
}
