/*
  Marketplace — физическая модель базы данных MarketplaceDb (Microsoft SQL Server).
  Скрипт соответствует классам и конфигурациям проекта Marketplace.Data (Entity Framework Core).

  Запуск: откройте скрипт в SQL Server Management Studio или в Visual Studio
  (Обозреватель объектов SQL Server -> правый щелчок по серверу -> Создать запрос) и выполните.
  Для LocalDB: сервер (localdb)\MSSQLLocalDB.

  Скрипт можно выполнять повторно: существующие объекты не пересоздаются.
  Демонстрационные данные загружает приложение при первом запуске (если таблица Categories пуста).
*/
SET NOCOUNT ON;
GO

IF DB_ID(N'MarketplaceDb') IS NULL
    CREATE DATABASE [MarketplaceDb];
GO

USE [MarketplaceDb];
GO

-- Buyers: Покупатели
IF OBJECT_ID(N'dbo.Buyers', N'U') IS NULL
CREATE TABLE [dbo].[Buyers] (
    [BuyerId] int IDENTITY(1,1) NOT NULL,
    [Email] nvarchar(256) NOT NULL,
    [PasswordHash] nvarchar(100) NOT NULL,
    [FirstName] nvarchar(100) NOT NULL,
    [LastName] nvarchar(100) NOT NULL,
    [Phone] nvarchar(32) NOT NULL,
    [BirthDate] datetime2 NOT NULL,
    [DefaultAddress] nvarchar(500) NULL,
    [RegistrationDate] datetime2 NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    CONSTRAINT [PK_Buyers] PRIMARY KEY CLUSTERED ([BuyerId])
);
GO

-- Sellers: Продавцы
IF OBJECT_ID(N'dbo.Sellers', N'U') IS NULL
CREATE TABLE [dbo].[Sellers] (
    [SellerId] int IDENTITY(1,1) NOT NULL,
    [Email] nvarchar(256) NOT NULL,
    [PasswordHash] nvarchar(100) NOT NULL,
    [CompanyName] nvarchar(200) NOT NULL,
    [Inn] nvarchar(12) NOT NULL,
    [Ogrn] nvarchar(15) NOT NULL,
    [Phone] nvarchar(32) NOT NULL,
    [Address] nvarchar(500) NOT NULL,
    [BankAccount] nvarchar(20) NOT NULL,
    [Bik] nvarchar(9) NOT NULL,
    [RegistrationDate] datetime2 NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    CONSTRAINT [PK_Sellers] PRIMARY KEY CLUSTERED ([SellerId])
);
GO

-- Administrators: Сотрудники платформы
IF OBJECT_ID(N'dbo.Administrators', N'U') IS NULL
CREATE TABLE [dbo].[Administrators] (
    [AdminId] int IDENTITY(1,1) NOT NULL,
    [Email] nvarchar(256) NOT NULL,
    [PasswordHash] nvarchar(100) NOT NULL,
    [FullName] nvarchar(200) NOT NULL,
    [Role] nvarchar(50) NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [CreatedDate] datetime2 NOT NULL,
    CONSTRAINT [PK_Administrators] PRIMARY KEY CLUSTERED ([AdminId])
);
GO

-- PaymentPartners: Платёжные партнёры (внешние системы)
IF OBJECT_ID(N'dbo.PaymentPartners', N'U') IS NULL
CREATE TABLE [dbo].[PaymentPartners] (
    [PartnerId] int IDENTITY(1,1) NOT NULL,
    [Name] nvarchar(100) NOT NULL,
    [ApiKey] nvarchar(200) NULL,
    [Status] nvarchar(20) NOT NULL,
    [ContactInfo] nvarchar(300) NULL,
    CONSTRAINT [PK_PaymentPartners] PRIMARY KEY CLUSTERED ([PartnerId])
);
GO

-- LogisticsPartners: Логистические партнёры (внешние системы)
IF OBJECT_ID(N'dbo.LogisticsPartners', N'U') IS NULL
CREATE TABLE [dbo].[LogisticsPartners] (
    [PartnerId] int IDENTITY(1,1) NOT NULL,
    [Name] nvarchar(100) NOT NULL,
    [ApiKey] nvarchar(200) NULL,
    [Status] nvarchar(20) NOT NULL,
    [ContactInfo] nvarchar(300) NULL,
    CONSTRAINT [PK_LogisticsPartners] PRIMARY KEY CLUSTERED ([PartnerId])
);
GO

-- Categories: Категории товаров
IF OBJECT_ID(N'dbo.Categories', N'U') IS NULL
CREATE TABLE [dbo].[Categories] (
    [CategoryId] int IDENTITY(1,1) NOT NULL,
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(500) NULL,
    [ParentCategoryId] int NULL,
    CONSTRAINT [PK_Categories] PRIMARY KEY CLUSTERED ([CategoryId])
);
GO

-- Products: Товары
IF OBJECT_ID(N'dbo.Products', N'U') IS NULL
CREATE TABLE [dbo].[Products] (
    [ProductId] int IDENTITY(1,1) NOT NULL,
    [SellerId] int NOT NULL,
    [CategoryId] int NOT NULL,
    [Name] nvarchar(200) NOT NULL,
    [Description] nvarchar(4000) NULL,
    [Characteristics] nvarchar(4000) NULL,
    [Price] decimal(18,2) NOT NULL,
    [Quantity] int NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [CreatedDate] datetime2 NOT NULL,
    [UpdatedDate] datetime2 NOT NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_Products] PRIMARY KEY CLUSTERED ([ProductId]),
    CONSTRAINT [CK_Products_Price] CHECK ([Price] > 0)
);
GO

-- ProductPhotos: Фотографии товаров
IF OBJECT_ID(N'dbo.ProductPhotos', N'U') IS NULL
CREATE TABLE [dbo].[ProductPhotos] (
    [PhotoId] int IDENTITY(1,1) NOT NULL,
    [ProductId] int NOT NULL,
    [Url] nvarchar(500) NOT NULL,
    [SortOrder] int NOT NULL,
    CONSTRAINT [PK_ProductPhotos] PRIMARY KEY CLUSTERED ([PhotoId])
);
GO

-- Reviews: Отзывы о товарах
IF OBJECT_ID(N'dbo.Reviews', N'U') IS NULL
CREATE TABLE [dbo].[Reviews] (
    [ReviewId] int IDENTITY(1,1) NOT NULL,
    [ProductId] int NOT NULL,
    [BuyerId] int NOT NULL,
    [Rating] int NOT NULL,
    [Text] nvarchar(2000) NULL,
    [Status] nvarchar(20) NOT NULL,
    [CreatedDate] datetime2 NOT NULL,
    [SellerReply] nvarchar(2000) NULL,
    [ReplyDate] datetime2 NULL,
    CONSTRAINT [PK_Reviews] PRIMARY KEY CLUSTERED ([ReviewId]),
    CONSTRAINT [CK_Reviews_Rating] CHECK ([Rating] >= 1 AND [Rating] <= 5)
);
GO

-- ReviewPhotos: Фотографии отзывов
IF OBJECT_ID(N'dbo.ReviewPhotos', N'U') IS NULL
CREATE TABLE [dbo].[ReviewPhotos] (
    [PhotoId] int IDENTITY(1,1) NOT NULL,
    [ReviewId] int NOT NULL,
    [Url] nvarchar(500) NOT NULL,
    CONSTRAINT [PK_ReviewPhotos] PRIMARY KEY CLUSTERED ([PhotoId])
);
GO

-- PromoCodes: Промокоды
IF OBJECT_ID(N'dbo.PromoCodes', N'U') IS NULL
CREATE TABLE [dbo].[PromoCodes] (
    [PromoCodeId] int IDENTITY(1,1) NOT NULL,
    [Code] nvarchar(50) NOT NULL,
    [DiscountPercent] decimal(5,2) NOT NULL,
    [ValidFrom] datetime2 NOT NULL,
    [ValidTo] datetime2 NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [MaxUsages] int NOT NULL,
    [CurrentUsages] int NOT NULL,
    CONSTRAINT [PK_PromoCodes] PRIMARY KEY CLUSTERED ([PromoCodeId])
);
GO

-- Orders: Заказы (подзаказы: один заказ — один продавец)
IF OBJECT_ID(N'dbo.Orders', N'U') IS NULL
CREATE TABLE [dbo].[Orders] (
    [OrderId] int IDENTITY(1,1) NOT NULL,
    [BuyerId] int NOT NULL,
    [OrderDate] datetime2 NOT NULL,
    [Status] nvarchar(30) NOT NULL,
    [TotalAmount] decimal(18,2) NOT NULL,
    [DeliveryAddress] nvarchar(500) NOT NULL,
    [PaymentMethod] nvarchar(50) NOT NULL,
    [PromoCodeId] int NULL,
    [Comment] nvarchar(500) NULL,
    CONSTRAINT [PK_Orders] PRIMARY KEY CLUSTERED ([OrderId])
);
GO

-- OrderItems: Позиции заказов
IF OBJECT_ID(N'dbo.OrderItems', N'U') IS NULL
CREATE TABLE [dbo].[OrderItems] (
    [OrderItemId] int IDENTITY(1,1) NOT NULL,
    [OrderId] int NOT NULL,
    [ProductId] int NOT NULL,
    [Quantity] int NOT NULL,
    [Price] decimal(18,2) NOT NULL,
    CONSTRAINT [PK_OrderItems] PRIMARY KEY CLUSTERED ([OrderItemId]),
    CONSTRAINT [CK_OrderItems_Quantity] CHECK ([Quantity] > 0)
);
GO

-- Payments: Платежи
IF OBJECT_ID(N'dbo.Payments', N'U') IS NULL
CREATE TABLE [dbo].[Payments] (
    [PaymentId] int IDENTITY(1,1) NOT NULL,
    [OrderId] int NOT NULL,
    [PartnerId] int NOT NULL,
    [Amount] decimal(18,2) NOT NULL,
    [PaymentMethod] nvarchar(50) NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [TransactionId] nvarchar(100) NULL,
    [PaymentDate] datetime2 NOT NULL,
    CONSTRAINT [PK_Payments] PRIMARY KEY CLUSTERED ([PaymentId])
);
GO

-- Deliveries: Доставки
IF OBJECT_ID(N'dbo.Deliveries', N'U') IS NULL
CREATE TABLE [dbo].[Deliveries] (
    [DeliveryId] int IDENTITY(1,1) NOT NULL,
    [OrderId] int NOT NULL,
    [PartnerId] int NOT NULL,
    [TrackingNumber] nvarchar(50) NULL,
    [DeliveryAddress] nvarchar(500) NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [DeliveryDate] datetime2 NULL,
    [Cost] decimal(18,2) NOT NULL,
    CONSTRAINT [PK_Deliveries] PRIMARY KEY CLUSTERED ([DeliveryId])
);
GO

-- Returns: Заявки на возврат
IF OBJECT_ID(N'dbo.Returns', N'U') IS NULL
CREATE TABLE [dbo].[Returns] (
    [ReturnId] int IDENTITY(1,1) NOT NULL,
    [OrderId] int NOT NULL,
    [ProductId] int NOT NULL,
    [BuyerId] int NOT NULL,
    [Reason] nvarchar(1000) NOT NULL,
    [ReasonType] nvarchar(30) NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [ReturnDate] datetime2 NOT NULL,
    [PaymentAmount] decimal(18,2) NOT NULL,
    [SellerComment] nvarchar(1000) NULL,
    [SupportDecision] nvarchar(1000) NULL,
    [DecisionDate] datetime2 NULL,
    [AppealText] nvarchar(2000) NULL,
    [AppealDate] datetime2 NULL,
    CONSTRAINT [PK_Returns] PRIMARY KEY CLUSTERED ([ReturnId])
);
GO

-- ReturnLimits: Лимиты возвратов покупателей по годам
IF OBJECT_ID(N'dbo.ReturnLimits', N'U') IS NULL
CREATE TABLE [dbo].[ReturnLimits] (
    [LimitId] int IDENTITY(1,1) NOT NULL,
    [BuyerId] int NOT NULL,
    [Year] int NOT NULL,
    [UsedCount] int NOT NULL,
    [MaxCount] int NOT NULL,
    [PaymentAmount] decimal(18,2) NOT NULL,
    CONSTRAINT [PK_ReturnLimits] PRIMARY KEY CLUSTERED ([LimitId])
);
GO

-- ReturnLimitSettings: Глобальные настройки лимитов возвратов
IF OBJECT_ID(N'dbo.ReturnLimitSettings', N'U') IS NULL
CREATE TABLE [dbo].[ReturnLimitSettings] (
    [SettingsId] int IDENTITY(1,1) NOT NULL,
    [MaxCountPerYear] int NOT NULL,
    [PaymentAmount] decimal(18,2) NOT NULL,
    [ApplicableCategories] nvarchar(500) NULL,
    [ResetDate] datetime2 NOT NULL,
    [UpdatedBy] int NULL,
    [UpdatedDate] datetime2 NOT NULL,
    CONSTRAINT [PK_ReturnLimitSettings] PRIMARY KEY CLUSTERED ([SettingsId])
);
GO

-- SupportTickets: Обращения в службу поддержки
IF OBJECT_ID(N'dbo.SupportTickets', N'U') IS NULL
CREATE TABLE [dbo].[SupportTickets] (
    [TicketId] int IDENTITY(1,1) NOT NULL,
    [UserId] int NOT NULL,
    [UserType] nvarchar(20) NOT NULL,
    [Type] nvarchar(30) NOT NULL,
    [Text] nvarchar(4000) NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [Resolution] nvarchar(2000) NULL,
    [AssignedTo] int NULL,
    [CreatedDate] datetime2 NOT NULL,
    [ClosedDate] datetime2 NULL,
    CONSTRAINT [PK_SupportTickets] PRIMARY KEY CLUSTERED ([TicketId])
);
GO

-- Complaints: Жалобы покупателей на продавцов
IF OBJECT_ID(N'dbo.Complaints', N'U') IS NULL
CREATE TABLE [dbo].[Complaints] (
    [ComplaintId] int IDENTITY(1,1) NOT NULL,
    [OrderId] int NOT NULL,
    [BuyerId] int NOT NULL,
    [SellerId] int NOT NULL,
    [Text] nvarchar(4000) NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [Decision] nvarchar(2000) NULL,
    [ProcessedBy] int NULL,
    [CreatedDate] datetime2 NOT NULL,
    [ResolvedDate] datetime2 NULL,
    CONSTRAINT [PK_Complaints] PRIMARY KEY CLUSTERED ([ComplaintId])
);
GO

-- Notifications: Уведомления пользователей
IF OBJECT_ID(N'dbo.Notifications', N'U') IS NULL
CREATE TABLE [dbo].[Notifications] (
    [NotificationId] int IDENTITY(1,1) NOT NULL,
    [UserId] int NOT NULL,
    [UserType] nvarchar(20) NOT NULL,
    [Type] nvarchar(20) NOT NULL,
    [Message] nvarchar(500) NOT NULL,
    [IsRead] bit NOT NULL,
    [CreatedDate] datetime2 NOT NULL,
    CONSTRAINT [PK_Notifications] PRIMARY KEY CLUSTERED ([NotificationId])
);
GO

-- AuditLog: Журнал аудита (NFR-21)
IF OBJECT_ID(N'dbo.AuditLog', N'U') IS NULL
CREATE TABLE [dbo].[AuditLog] (
    [LogId] int IDENTITY(1,1) NOT NULL,
    [UserId] int NOT NULL,
    [UserType] nvarchar(20) NOT NULL,
    [Action] nvarchar(50) NOT NULL,
    [EntityType] nvarchar(50) NOT NULL,
    [EntityId] int NOT NULL,
    [OldValue] nvarchar(2000) NULL,
    [NewValue] nvarchar(2000) NULL,
    [Timestamp] datetime2 NOT NULL,
    CONSTRAINT [PK_AuditLog] PRIMARY KEY CLUSTERED ([LogId])
);
GO

-- StaffRoles: Роли сотрудников платформы
IF OBJECT_ID(N'dbo.StaffRoles', N'U') IS NULL
CREATE TABLE [dbo].[StaffRoles] (
    [RoleId] int IDENTITY(1,1) NOT NULL,
    [Name] nvarchar(50) NOT NULL,
    [Description] nvarchar(300) NULL,
    CONSTRAINT [PK_StaffRoles] PRIMARY KEY CLUSTERED ([RoleId])
);
GO

-- RolePermissions: Права доступа ролей
IF OBJECT_ID(N'dbo.RolePermissions', N'U') IS NULL
CREATE TABLE [dbo].[RolePermissions] (
    [RolePermissionId] int IDENTITY(1,1) NOT NULL,
    [RoleId] int NOT NULL,
    [Permission] nvarchar(100) NOT NULL,
    CONSTRAINT [PK_RolePermissions] PRIMARY KEY CLUSTERED ([RolePermissionId])
);
GO

-- PasswordResetTokens: Коды восстановления пароля
IF OBJECT_ID(N'dbo.PasswordResetTokens', N'U') IS NULL
CREATE TABLE [dbo].[PasswordResetTokens] (
    [TokenId] int IDENTITY(1,1) NOT NULL,
    [UserType] nvarchar(20) NOT NULL,
    [UserId] int NOT NULL,
    [CodeHash] nvarchar(100) NOT NULL,
    [CreatedDate] datetime2 NOT NULL,
    [ExpiresAt] datetime2 NOT NULL,
    [IsUsed] bit NOT NULL,
    CONSTRAINT [PK_PasswordResetTokens] PRIMARY KEY CLUSTERED ([TokenId])
);
GO

-- StrategicDecisions: Стратегические решения владельца
IF OBJECT_ID(N'dbo.StrategicDecisions', N'U') IS NULL
CREATE TABLE [dbo].[StrategicDecisions] (
    [DecisionId] int IDENTITY(1,1) NOT NULL,
    [Type] nvarchar(50) NOT NULL,
    [Description] nvarchar(2000) NOT NULL,
    [Deadline] datetime2 NOT NULL,
    [Responsible] nvarchar(300) NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [HasAnalytics] bit NOT NULL,
    [CreatedBy] int NULL,
    [CreatedDate] datetime2 NOT NULL,
    CONSTRAINT [PK_StrategicDecisions] PRIMARY KEY CLUSTERED ([DecisionId])
);
GO

-- CustomerSegments: Клиентские сегменты маркетолога
IF OBJECT_ID(N'dbo.CustomerSegments', N'U') IS NULL
CREATE TABLE [dbo].[CustomerSegments] (
    [SegmentId] int IDENTITY(1,1) NOT NULL,
    [Name] nvarchar(200) NOT NULL,
    [Frequency] nvarchar(40) NOT NULL,
    [MinTotal] decimal(18,2) NOT NULL,
    [Region] nvarchar(100) NULL,
    [CategoryId] int NULL,
    [CreatedBy] int NULL,
    [CreatedDate] datetime2 NOT NULL,
    CONSTRAINT [PK_CustomerSegments] PRIMARY KEY CLUSTERED ([SegmentId])
);
GO

-- BackupRecords: История резервных копий (NFR-10)
IF OBJECT_ID(N'dbo.BackupRecords', N'U') IS NULL
CREATE TABLE [dbo].[BackupRecords] (
    [BackupId] int IDENTITY(1,1) NOT NULL,
    [StartedAt] datetime2 NOT NULL,
    [Objects] nvarchar(200) NOT NULL,
    [FilePath] nvarchar(500) NULL,
    [SizeBytes] bigint NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [IntegrityChecked] bit NOT NULL,
    [Message] nvarchar(1000) NULL,
    [CreatedBy] int NULL,
    CONSTRAINT [PK_BackupRecords] PRIMARY KEY CLUSTERED ([BackupId])
);
GO

-- Incidents: Инциденты (сбои, ошибки, попытки несанкционированного доступа)
IF OBJECT_ID(N'dbo.Incidents', N'U') IS NULL
CREATE TABLE [dbo].[Incidents] (
    [IncidentId] int IDENTITY(1,1) NOT NULL,
    [Type] nvarchar(60) NOT NULL,
    [Source] nvarchar(100) NOT NULL,
    [Description] nvarchar(2000) NULL,
    [Status] nvarchar(20) NOT NULL,
    [Measures] nvarchar(2000) NULL,
    [Cause] nvarchar(2000) NULL,
    [SupportNotified] bit NOT NULL,
    [CreatedBy] int NULL,
    [CreatedDate] datetime2 NOT NULL,
    [ClosedDate] datetime2 NULL,
    CONSTRAINT [PK_Incidents] PRIMARY KEY CLUSTERED ([IncidentId])
);
GO

-- SystemSettings: Системные настройки «ключ — значение»
IF OBJECT_ID(N'dbo.SystemSettings', N'U') IS NULL
CREATE TABLE [dbo].[SystemSettings] (
    [SettingKey] nvarchar(100) NOT NULL,
    [Value] nvarchar(500) NULL,
    [UpdatedBy] int NULL,
    [UpdatedDate] datetime2 NOT NULL,
    CONSTRAINT [PK_SystemSettings] PRIMARY KEY CLUSTERED ([SettingKey])
);
GO

-- ===== Внешние ключи =====
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Categories_Categories_ParentCategoryId')
    ALTER TABLE [dbo].[Categories] ADD CONSTRAINT [FK_Categories_Categories_ParentCategoryId] FOREIGN KEY ([ParentCategoryId]) REFERENCES [dbo].[Categories] ([CategoryId]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Products_Sellers_SellerId')
    ALTER TABLE [dbo].[Products] ADD CONSTRAINT [FK_Products_Sellers_SellerId] FOREIGN KEY ([SellerId]) REFERENCES [dbo].[Sellers] ([SellerId]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Products_Categories_CategoryId')
    ALTER TABLE [dbo].[Products] ADD CONSTRAINT [FK_Products_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [dbo].[Categories] ([CategoryId]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProductPhotos_Products_ProductId')
    ALTER TABLE [dbo].[ProductPhotos] ADD CONSTRAINT [FK_ProductPhotos_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Products] ([ProductId]) ON DELETE CASCADE;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Reviews_Products_ProductId')
    ALTER TABLE [dbo].[Reviews] ADD CONSTRAINT [FK_Reviews_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Products] ([ProductId]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Reviews_Buyers_BuyerId')
    ALTER TABLE [dbo].[Reviews] ADD CONSTRAINT [FK_Reviews_Buyers_BuyerId] FOREIGN KEY ([BuyerId]) REFERENCES [dbo].[Buyers] ([BuyerId]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ReviewPhotos_Reviews_ReviewId')
    ALTER TABLE [dbo].[ReviewPhotos] ADD CONSTRAINT [FK_ReviewPhotos_Reviews_ReviewId] FOREIGN KEY ([ReviewId]) REFERENCES [dbo].[Reviews] ([ReviewId]) ON DELETE CASCADE;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Orders_Buyers_BuyerId')
    ALTER TABLE [dbo].[Orders] ADD CONSTRAINT [FK_Orders_Buyers_BuyerId] FOREIGN KEY ([BuyerId]) REFERENCES [dbo].[Buyers] ([BuyerId]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Orders_PromoCodes_PromoCodeId')
    ALTER TABLE [dbo].[Orders] ADD CONSTRAINT [FK_Orders_PromoCodes_PromoCodeId] FOREIGN KEY ([PromoCodeId]) REFERENCES [dbo].[PromoCodes] ([PromoCodeId]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_OrderItems_Orders_OrderId')
    ALTER TABLE [dbo].[OrderItems] ADD CONSTRAINT [FK_OrderItems_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Orders] ([OrderId]) ON DELETE CASCADE;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_OrderItems_Products_ProductId')
    ALTER TABLE [dbo].[OrderItems] ADD CONSTRAINT [FK_OrderItems_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Products] ([ProductId]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Payments_Orders_OrderId')
    ALTER TABLE [dbo].[Payments] ADD CONSTRAINT [FK_Payments_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Orders] ([OrderId]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Payments_PaymentPartners_PartnerId')
    ALTER TABLE [dbo].[Payments] ADD CONSTRAINT [FK_Payments_PaymentPartners_PartnerId] FOREIGN KEY ([PartnerId]) REFERENCES [dbo].[PaymentPartners] ([PartnerId]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Deliveries_Orders_OrderId')
    ALTER TABLE [dbo].[Deliveries] ADD CONSTRAINT [FK_Deliveries_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Orders] ([OrderId]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Deliveries_LogisticsPartners_PartnerId')
    ALTER TABLE [dbo].[Deliveries] ADD CONSTRAINT [FK_Deliveries_LogisticsPartners_PartnerId] FOREIGN KEY ([PartnerId]) REFERENCES [dbo].[LogisticsPartners] ([PartnerId]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Returns_Orders_OrderId')
    ALTER TABLE [dbo].[Returns] ADD CONSTRAINT [FK_Returns_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Orders] ([OrderId]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Returns_Products_ProductId')
    ALTER TABLE [dbo].[Returns] ADD CONSTRAINT [FK_Returns_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Products] ([ProductId]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Returns_Buyers_BuyerId')
    ALTER TABLE [dbo].[Returns] ADD CONSTRAINT [FK_Returns_Buyers_BuyerId] FOREIGN KEY ([BuyerId]) REFERENCES [dbo].[Buyers] ([BuyerId]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ReturnLimits_Buyers_BuyerId')
    ALTER TABLE [dbo].[ReturnLimits] ADD CONSTRAINT [FK_ReturnLimits_Buyers_BuyerId] FOREIGN KEY ([BuyerId]) REFERENCES [dbo].[Buyers] ([BuyerId]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ReturnLimitSettings_Administrators_UpdatedBy')
    ALTER TABLE [dbo].[ReturnLimitSettings] ADD CONSTRAINT [FK_ReturnLimitSettings_Administrators_UpdatedBy] FOREIGN KEY ([UpdatedBy]) REFERENCES [dbo].[Administrators] ([AdminId]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_SupportTickets_Administrators_AssignedTo')
    ALTER TABLE [dbo].[SupportTickets] ADD CONSTRAINT [FK_SupportTickets_Administrators_AssignedTo] FOREIGN KEY ([AssignedTo]) REFERENCES [dbo].[Administrators] ([AdminId]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Complaints_Orders_OrderId')
    ALTER TABLE [dbo].[Complaints] ADD CONSTRAINT [FK_Complaints_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Orders] ([OrderId]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Complaints_Buyers_BuyerId')
    ALTER TABLE [dbo].[Complaints] ADD CONSTRAINT [FK_Complaints_Buyers_BuyerId] FOREIGN KEY ([BuyerId]) REFERENCES [dbo].[Buyers] ([BuyerId]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Complaints_Sellers_SellerId')
    ALTER TABLE [dbo].[Complaints] ADD CONSTRAINT [FK_Complaints_Sellers_SellerId] FOREIGN KEY ([SellerId]) REFERENCES [dbo].[Sellers] ([SellerId]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Complaints_Administrators_ProcessedBy')
    ALTER TABLE [dbo].[Complaints] ADD CONSTRAINT [FK_Complaints_Administrators_ProcessedBy] FOREIGN KEY ([ProcessedBy]) REFERENCES [dbo].[Administrators] ([AdminId]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RolePermissions_StaffRoles_RoleId')
    ALTER TABLE [dbo].[RolePermissions] ADD CONSTRAINT [FK_RolePermissions_StaffRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [dbo].[StaffRoles] ([RoleId]) ON DELETE CASCADE;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_StrategicDecisions_Administrators_CreatedBy')
    ALTER TABLE [dbo].[StrategicDecisions] ADD CONSTRAINT [FK_StrategicDecisions_Administrators_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [dbo].[Administrators] ([AdminId]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CustomerSegments_Categories_CategoryId')
    ALTER TABLE [dbo].[CustomerSegments] ADD CONSTRAINT [FK_CustomerSegments_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [dbo].[Categories] ([CategoryId]) ON DELETE NO ACTION;
GO

-- ===== Индексы =====
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Buyers_Email' AND object_id = OBJECT_ID(N'dbo.Buyers'))
    CREATE UNIQUE NONCLUSTERED INDEX [UX_Buyers_Email] ON [dbo].[Buyers] ([Email]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Sellers_Email' AND object_id = OBJECT_ID(N'dbo.Sellers'))
    CREATE UNIQUE NONCLUSTERED INDEX [UX_Sellers_Email] ON [dbo].[Sellers] ([Email]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Administrators_Email' AND object_id = OBJECT_ID(N'dbo.Administrators'))
    CREATE UNIQUE NONCLUSTERED INDEX [UX_Administrators_Email] ON [dbo].[Administrators] ([Email]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Categories_ParentCategoryId' AND object_id = OBJECT_ID(N'dbo.Categories'))
    CREATE NONCLUSTERED INDEX [IX_Categories_ParentCategoryId] ON [dbo].[Categories] ([ParentCategoryId]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Products_SellerId' AND object_id = OBJECT_ID(N'dbo.Products'))
    CREATE NONCLUSTERED INDEX [IX_Products_SellerId] ON [dbo].[Products] ([SellerId]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Products_Status_CategoryId' AND object_id = OBJECT_ID(N'dbo.Products'))
    CREATE NONCLUSTERED INDEX [IX_Products_Status_CategoryId] ON [dbo].[Products] ([Status], [CategoryId]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ProductPhotos_ProductId' AND object_id = OBJECT_ID(N'dbo.ProductPhotos'))
    CREATE NONCLUSTERED INDEX [IX_ProductPhotos_ProductId] ON [dbo].[ProductPhotos] ([ProductId]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Reviews_ProductId_Status' AND object_id = OBJECT_ID(N'dbo.Reviews'))
    CREATE NONCLUSTERED INDEX [IX_Reviews_ProductId_Status] ON [dbo].[Reviews] ([ProductId], [Status]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Reviews_BuyerId' AND object_id = OBJECT_ID(N'dbo.Reviews'))
    CREATE NONCLUSTERED INDEX [IX_Reviews_BuyerId] ON [dbo].[Reviews] ([BuyerId]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ReviewPhotos_ReviewId' AND object_id = OBJECT_ID(N'dbo.ReviewPhotos'))
    CREATE NONCLUSTERED INDEX [IX_ReviewPhotos_ReviewId] ON [dbo].[ReviewPhotos] ([ReviewId]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_PromoCodes_Code' AND object_id = OBJECT_ID(N'dbo.PromoCodes'))
    CREATE UNIQUE NONCLUSTERED INDEX [UX_PromoCodes_Code] ON [dbo].[PromoCodes] ([Code]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Orders_BuyerId_OrderDate' AND object_id = OBJECT_ID(N'dbo.Orders'))
    CREATE NONCLUSTERED INDEX [IX_Orders_BuyerId_OrderDate] ON [dbo].[Orders] ([BuyerId], [OrderDate]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Orders_PromoCodeId' AND object_id = OBJECT_ID(N'dbo.Orders'))
    CREATE NONCLUSTERED INDEX [IX_Orders_PromoCodeId] ON [dbo].[Orders] ([PromoCodeId]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OrderItems_OrderId' AND object_id = OBJECT_ID(N'dbo.OrderItems'))
    CREATE NONCLUSTERED INDEX [IX_OrderItems_OrderId] ON [dbo].[OrderItems] ([OrderId]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OrderItems_ProductId' AND object_id = OBJECT_ID(N'dbo.OrderItems'))
    CREATE NONCLUSTERED INDEX [IX_OrderItems_ProductId] ON [dbo].[OrderItems] ([ProductId]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Payments_OrderId' AND object_id = OBJECT_ID(N'dbo.Payments'))
    CREATE UNIQUE NONCLUSTERED INDEX [UX_Payments_OrderId] ON [dbo].[Payments] ([OrderId]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Payments_PartnerId' AND object_id = OBJECT_ID(N'dbo.Payments'))
    CREATE NONCLUSTERED INDEX [IX_Payments_PartnerId] ON [dbo].[Payments] ([PartnerId]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Deliveries_OrderId' AND object_id = OBJECT_ID(N'dbo.Deliveries'))
    CREATE UNIQUE NONCLUSTERED INDEX [UX_Deliveries_OrderId] ON [dbo].[Deliveries] ([OrderId]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Deliveries_PartnerId' AND object_id = OBJECT_ID(N'dbo.Deliveries'))
    CREATE NONCLUSTERED INDEX [IX_Deliveries_PartnerId] ON [dbo].[Deliveries] ([PartnerId]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Returns_OrderId_ProductId' AND object_id = OBJECT_ID(N'dbo.Returns'))
    CREATE NONCLUSTERED INDEX [IX_Returns_OrderId_ProductId] ON [dbo].[Returns] ([OrderId], [ProductId]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Returns_Status' AND object_id = OBJECT_ID(N'dbo.Returns'))
    CREATE NONCLUSTERED INDEX [IX_Returns_Status] ON [dbo].[Returns] ([Status]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Returns_ProductId' AND object_id = OBJECT_ID(N'dbo.Returns'))
    CREATE NONCLUSTERED INDEX [IX_Returns_ProductId] ON [dbo].[Returns] ([ProductId]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Returns_BuyerId' AND object_id = OBJECT_ID(N'dbo.Returns'))
    CREATE NONCLUSTERED INDEX [IX_Returns_BuyerId] ON [dbo].[Returns] ([BuyerId]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_ReturnLimits_BuyerId_Year' AND object_id = OBJECT_ID(N'dbo.ReturnLimits'))
    CREATE UNIQUE NONCLUSTERED INDEX [UX_ReturnLimits_BuyerId_Year] ON [dbo].[ReturnLimits] ([BuyerId], [Year]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ReturnLimitSettings_UpdatedBy' AND object_id = OBJECT_ID(N'dbo.ReturnLimitSettings'))
    CREATE NONCLUSTERED INDEX [IX_ReturnLimitSettings_UpdatedBy] ON [dbo].[ReturnLimitSettings] ([UpdatedBy]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SupportTickets_Status' AND object_id = OBJECT_ID(N'dbo.SupportTickets'))
    CREATE NONCLUSTERED INDEX [IX_SupportTickets_Status] ON [dbo].[SupportTickets] ([Status]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SupportTickets_UserId_UserType' AND object_id = OBJECT_ID(N'dbo.SupportTickets'))
    CREATE NONCLUSTERED INDEX [IX_SupportTickets_UserId_UserType] ON [dbo].[SupportTickets] ([UserId], [UserType]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SupportTickets_AssignedTo' AND object_id = OBJECT_ID(N'dbo.SupportTickets'))
    CREATE NONCLUSTERED INDEX [IX_SupportTickets_AssignedTo] ON [dbo].[SupportTickets] ([AssignedTo]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Complaints_OrderId' AND object_id = OBJECT_ID(N'dbo.Complaints'))
    CREATE NONCLUSTERED INDEX [IX_Complaints_OrderId] ON [dbo].[Complaints] ([OrderId]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Complaints_BuyerId' AND object_id = OBJECT_ID(N'dbo.Complaints'))
    CREATE NONCLUSTERED INDEX [IX_Complaints_BuyerId] ON [dbo].[Complaints] ([BuyerId]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Complaints_SellerId' AND object_id = OBJECT_ID(N'dbo.Complaints'))
    CREATE NONCLUSTERED INDEX [IX_Complaints_SellerId] ON [dbo].[Complaints] ([SellerId]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Complaints_ProcessedBy' AND object_id = OBJECT_ID(N'dbo.Complaints'))
    CREATE NONCLUSTERED INDEX [IX_Complaints_ProcessedBy] ON [dbo].[Complaints] ([ProcessedBy]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Notifications_UserId_UserType_IsRead' AND object_id = OBJECT_ID(N'dbo.Notifications'))
    CREATE NONCLUSTERED INDEX [IX_Notifications_UserId_UserType_IsRead] ON [dbo].[Notifications] ([UserId], [UserType], [IsRead]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AuditLog_Timestamp' AND object_id = OBJECT_ID(N'dbo.AuditLog'))
    CREATE NONCLUSTERED INDEX [IX_AuditLog_Timestamp] ON [dbo].[AuditLog] ([Timestamp]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_StaffRoles_Name' AND object_id = OBJECT_ID(N'dbo.StaffRoles'))
    CREATE UNIQUE NONCLUSTERED INDEX [UX_StaffRoles_Name] ON [dbo].[StaffRoles] ([Name]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_RolePermissions_RoleId_Permission' AND object_id = OBJECT_ID(N'dbo.RolePermissions'))
    CREATE UNIQUE NONCLUSTERED INDEX [UX_RolePermissions_RoleId_Permission] ON [dbo].[RolePermissions] ([RoleId], [Permission]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PasswordResetTokens_UserType_UserId' AND object_id = OBJECT_ID(N'dbo.PasswordResetTokens'))
    CREATE NONCLUSTERED INDEX [IX_PasswordResetTokens_UserType_UserId] ON [dbo].[PasswordResetTokens] ([UserType], [UserId]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_StrategicDecisions_CreatedBy' AND object_id = OBJECT_ID(N'dbo.StrategicDecisions'))
    CREATE NONCLUSTERED INDEX [IX_StrategicDecisions_CreatedBy] ON [dbo].[StrategicDecisions] ([CreatedBy]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CustomerSegments_CategoryId' AND object_id = OBJECT_ID(N'dbo.CustomerSegments'))
    CREATE NONCLUSTERED INDEX [IX_CustomerSegments_CategoryId] ON [dbo].[CustomerSegments] ([CategoryId]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Incidents_Status' AND object_id = OBJECT_ID(N'dbo.Incidents'))
    CREATE NONCLUSTERED INDEX [IX_Incidents_Status] ON [dbo].[Incidents] ([Status]);
GO

PRINT N'Готово. Таблиц в базе MarketplaceDb: ' + CAST((SELECT COUNT(*) FROM sys.tables) AS nvarchar(10));
GO
