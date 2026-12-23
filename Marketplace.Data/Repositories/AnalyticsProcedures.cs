using Microsoft.EntityFrameworkCore;

namespace Marketplace.Data.Repositories;

/// <summary>Устанавливает отсутствующие процедуры при запуске (в том числе после EnsureCreated).
/// Определения синхронизированы с Database/04_stored_procedures.sql.
/// Для обновления уже установленных процедур применяется отдельный SQL-скрипт.</summary>
public static class AnalyticsProcedures
{
    private static readonly (string Name, string Sql)[] Definitions =
    {
        ("usp_GetSaleLines", """
        CREATE OR ALTER PROCEDURE dbo.usp_GetSaleLines
            @From datetime2(7),
            @To datetime2(7),
            @SellerId int = NULL,
            @CategoryId int = NULL
        AS
        BEGIN
            SET NOCOUNT ON;
            IF @From IS NULL OR @To IS NULL OR @From >= @To
                THROW 51001, N'Начало периода должно быть раньше окончания.', 1;

            SELECT o.OrderId, o.OrderDate, p.ProductId, p.Name AS ProductName,
                   p.CategoryId, c.Name AS CategoryName, p.SellerId, s.CompanyName AS SellerName,
                   i.Quantity, CAST(i.Price * i.Quantity AS decimal(28,2)) AS Amount,
                   o.TotalAmount AS OrderTotal, o.PromoCodeId
            FROM dbo.OrderItems AS i
            JOIN dbo.Orders AS o ON o.OrderId = i.OrderId
            JOIN dbo.Products AS p ON p.ProductId = i.ProductId
            JOIN dbo.Categories AS c ON c.CategoryId = p.CategoryId
            JOIN dbo.Sellers AS s ON s.SellerId = p.SellerId
            WHERE o.OrderDate >= @From AND o.OrderDate < @To
              AND o.Status NOT IN (N'Отменён', N'Ожидает оплаты')
              AND (@SellerId IS NULL OR p.SellerId = @SellerId)
              AND (@CategoryId IS NULL OR p.CategoryId = @CategoryId);
        END;
        """),
        ("usp_GetReturnLines", """
        CREATE OR ALTER PROCEDURE dbo.usp_GetReturnLines
            @From datetime2(7),
            @To datetime2(7),
            @SellerId int = NULL,
            @CategoryId int = NULL
        AS
        BEGIN
            SET NOCOUNT ON;
            IF @From IS NULL OR @To IS NULL OR @From >= @To
                THROW 51001, N'Начало периода должно быть раньше окончания.', 1;

            SELECT r.ReturnId, r.ReturnDate, r.Status, r.ReasonType, r.Reason,
                   r.PaymentAmount AS Fee, p.ProductId, p.Name AS ProductName,
                   p.CategoryId, c.Name AS CategoryName, p.SellerId, s.CompanyName AS SellerName,
                   CAST(COALESCE(r.RefundBaseAmount, x.ItemAmount, 0) AS decimal(28,2)) AS ItemAmount
            FROM dbo.Returns AS r
            JOIN dbo.Products AS p ON p.ProductId = r.ProductId
            JOIN dbo.Categories AS c ON c.CategoryId = p.CategoryId
            JOIN dbo.Sellers AS s ON s.SellerId = p.SellerId
            OUTER APPLY (
                SELECT SUM(i.Price * i.Quantity) AS ItemAmount
                FROM dbo.OrderItems AS i
                WHERE i.OrderId = r.OrderId AND i.ProductId = r.ProductId
            ) AS x
            WHERE r.ReturnDate >= @From AND r.ReturnDate < @To
              AND (@SellerId IS NULL OR p.SellerId = @SellerId)
              AND (@CategoryId IS NULL OR p.CategoryId = @CategoryId);
        END;
        """),
        ("usp_GetOrdersReport", """
        CREATE OR ALTER PROCEDURE dbo.usp_GetOrdersReport
            @From datetime2(7),
            @To datetime2(7)
        AS
        BEGIN
            SET NOCOUNT ON;
            IF @From IS NULL OR @To IS NULL OR @From >= @To
                THROW 51001, N'Начало периода должно быть раньше окончания.', 1;

            SELECT o.OrderId, o.OrderDate, o.Status, o.TotalAmount
            FROM dbo.Orders AS o
            WHERE o.OrderDate >= @From AND o.OrderDate < @To;
        END;
        """),
        ("usp_GetPromoOrderLines", """
        CREATE OR ALTER PROCEDURE dbo.usp_GetPromoOrderLines
            @From datetime2(7),
            @To datetime2(7)
        AS
        BEGIN
            SET NOCOUNT ON;
            IF @From IS NULL OR @To IS NULL OR @From >= @To
                THROW 51001, N'Начало периода должно быть раньше окончания.', 1;

            SELECT o.PromoCodeId, o.OrderId, o.OrderDate, o.TotalAmount AS OrderTotal,
                   CAST(COALESCE(x.ItemsAmount, 0) AS decimal(28,2)) AS ItemsAmount
            FROM dbo.Orders AS o
            OUTER APPLY (
                SELECT SUM(i.Price * i.Quantity) AS ItemsAmount
                FROM dbo.OrderItems AS i
                WHERE i.OrderId = o.OrderId
            ) AS x
            WHERE o.PromoCodeId IS NOT NULL AND o.OrderDate >= @From AND o.OrderDate < @To
              AND o.Status NOT IN (N'Отменён', N'Ожидает оплаты');
        END;
        """),
        ("usp_GetBuyerReturnLimit", """
        CREATE OR ALTER PROCEDURE dbo.usp_GetBuyerReturnLimit
            @BuyerId int,
            @AsOf date = NULL
        AS
        BEGIN
            SET NOCOUNT ON;
            SET @AsOf = COALESCE(@AsOf, CONVERT(date, SYSDATETIME()));
            DECLARE @Year int = YEAR(@AsOf);
            SELECT b.BuyerId, @Year AS [Year],
                   COALESCE(l.UsedCount, 0) AS UsedCount,
                   COALESCE(s.MaxCountPerYear, 5) AS MaxCount,
                   CAST(COALESCE(s.PaymentAmount, 300.00) AS decimal(18,2)) AS Fee,
                   CAST(DATEFROMPARTS(@Year + 1, 1, 1) AS datetime2(7)) AS ResetDate,
                   b.ReturnBalance
            FROM dbo.Buyers AS b
            LEFT JOIN dbo.ReturnLimits AS l ON l.BuyerId = b.BuyerId AND l.[Year] = @Year
            OUTER APPLY (
                SELECT TOP (1) MaxCountPerYear, PaymentAmount
                FROM dbo.ReturnLimitSettings ORDER BY SettingsId DESC
            ) AS s
            WHERE b.BuyerId = @BuyerId;
        END;
        """),
        ("usp_UpdateReturnLimitSettings", """
        CREATE OR ALTER PROCEDURE dbo.usp_UpdateReturnLimitSettings
            @AdminId int,
            @MaxCountPerYear int,
            @Fee decimal(18,2),
            @ApplicableCategories nvarchar(max) = N''
        AS
        BEGIN
            SET NOCOUNT ON;
            SET XACT_ABORT ON;
            IF @MaxCountPerYear IS NULL OR @MaxCountPerYear NOT BETWEEN 1 AND 50
                THROW 51011, N'Число возвратов в год должно быть от 1 до 50.', 1;
            IF @Fee IS NULL OR @Fee < 0
                THROW 51012, N'Плата за возврат не может быть отрицательной.', 1;
            SET @ApplicableCategories = COALESCE(@ApplicableCategories, N'');
            IF DATALENGTH(@ApplicableCategories) > 1000
                THROW 51013, N'Список категорий превышает 500 символов.', 1;

            BEGIN TRY
                BEGIN TRANSACTION;
                -- Проверка актуальных прав также выполняется сервером, даже при прямом вызове.
                IF NOT EXISTS (
                    SELECT 1 FROM dbo.Administrators a
                    JOIN dbo.StaffRoles r ON r.Name = a.Role
                    JOIN dbo.RolePermissions p ON p.RoleId = r.RoleId
                    WHERE a.AdminId = @AdminId AND a.Status = N'Активен'
                      AND p.Permission = N'Редактирование настроек'
                )
                    THROW 51014, N'Недостаточно прав для изменения настроек.', 1;

                IF @ApplicableCategories <> N'' AND EXISTS (
                SELECT 1 FROM STRING_SPLIT(@ApplicableCategories, N',') AS v
                LEFT JOIN dbo.Categories AS c 
                ON c.CategoryId = TRY_CONVERT(int, v.value)
                WHERE c.CategoryId IS NULL
                )
                THROW 51013, N'Список содержит неизвестную категорию.', 1;

                DECLARE @SettingsId int, @OldMax int, @OldFee decimal(18,2),
                        @OldCats nvarchar(500), @OldReset datetime2(7), @OldBy int;
                DECLARE @Now datetime2(7) = SYSDATETIME();
                DECLARE @ResetDate date = DATEFROMPARTS(YEAR(@Now) + 1, 1, 1);
                -- Блокировка строки/диапазона до конца транзакции.
                SELECT TOP (1) @SettingsId = SettingsId, @OldMax = MaxCountPerYear,
                    @OldFee = PaymentAmount, @OldCats = ApplicableCategories,
                    @OldReset = ResetDate, @OldBy = UpdatedBy
                FROM dbo.ReturnLimitSettings WITH (UPDLOCK, HOLDLOCK)
                ORDER BY SettingsId DESC;

                DECLARE @Action nvarchar(50) = N'Изменение',
                        @OldValue nvarchar(2000) = NULL, @NewValue nvarchar(2000);

                IF @SettingsId IS NULL
                BEGIN
                    INSERT dbo.ReturnLimitSettings
                        (MaxCountPerYear, PaymentAmount, ApplicableCategories, ResetDate, UpdatedBy, UpdatedDate)
                    VALUES (@MaxCountPerYear, @Fee, @ApplicableCategories, @ResetDate, @AdminId, @Now);
                    SET @SettingsId = CONVERT(int, SCOPE_IDENTITY());
                    SET @Action = N'Создание';
                END
                ELSE
                BEGIN
                    SET @OldValue = CONCAT(N'MaxCountPerYear: ', @OldMax, N'; PaymentAmount: ', @OldFee,
                        N'; ApplicableCategories: ', COALESCE(@OldCats,N''), N'; ResetDate: ',
                        CONVERT(nvarchar(10), @OldReset, 23), N'; UpdatedBy: ', @OldBy);
                    UPDATE dbo.ReturnLimitSettings
                    SET MaxCountPerYear = @MaxCountPerYear, PaymentAmount = @Fee,
                        ApplicableCategories = @ApplicableCategories, ResetDate = @ResetDate,
                        UpdatedBy = @AdminId, UpdatedDate = @Now
                    WHERE SettingsId = @SettingsId;
                END;

                SET @NewValue = CONCAT(N'MaxCountPerYear: ', @MaxCountPerYear, N'; PaymentAmount: ', @Fee,
                    N'; ApplicableCategories: ', @ApplicableCategories, N'; ResetDate: ',
                    CONVERT(nvarchar(10), @ResetDate, 23), N'; UpdatedBy: ', @AdminId);
                -- Прямой SQL не проходит через EF SaveChanges, поэтому аудит находится в той же транзакции.
                INSERT dbo.AuditLog (UserId, UserType, [Action], EntityType, EntityId, OldValue, NewValue, [Timestamp])
                VALUES (@AdminId, N'Сотрудник', @Action, N'ReturnLimitSettings', @SettingsId, @OldValue, @NewValue, @Now);

                COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                THROW;
            END CATCH;
        END;
        """),
    };

    public static async Task EnsureInstalledAsync(MarketplaceDbContext db)
    {
        foreach (var (name, sql) in Definitions)
        {
            // Все имена и SQL-определения — константы приложения, пользовательские данные не подставляются.
            var batch = "IF OBJECT_ID(N'dbo." + name + "', N'P') IS NULL EXEC(N'"
                        + sql.Replace("'", "''") + "');";
            await db.Database.ExecuteSqlRawAsync(batch);
        }
    }
}
