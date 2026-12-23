using Microsoft.EntityFrameworkCore;

namespace Marketplace.Data.Repositories;

/// <summary>Установка отсутствующих триггеров; обновление через 11_triggers.sql.</summary>
public static class IntegrityTriggers
{
    private static readonly (string Name, string Sql)[] Definitions =
    {
        ("TR_Returns_Validate", """
        CREATE OR ALTER TRIGGER dbo.TR_Returns_Validate
        ON dbo.Returns
        AFTER INSERT, UPDATE
        AS
        BEGIN
            SET NOCOUNT ON;
            IF EXISTS (
                SELECT 1 FROM inserted i
                JOIN dbo.Orders o ON o.OrderId=i.OrderId
                WHERE i.BuyerId<>o.BuyerId
            )
                THROW 51021, N'Заказ не принадлежит покупателю, оформляющему возврат.', 1;

            IF EXISTS (
                SELECT 1 FROM inserted i
                WHERE NOT EXISTS (
                    SELECT 1 FROM dbo.OrderItems oi
                    WHERE oi.OrderId=i.OrderId AND oi.ProductId=i.ProductId
                )
            )
                THROW 51022, N'Возвращаемый товар отсутствует в заказе.', 1;
        END;
        """),
        ("TR_OrderItems_ValidateSeller", """
        CREATE OR ALTER TRIGGER dbo.TR_OrderItems_ValidateSeller
        ON dbo.OrderItems
        AFTER INSERT, UPDATE
        AS
        BEGIN
            SET NOCOUNT ON;
            -- Проверка всех позиций затронутых заказов, включая ранее добавленные.
            IF EXISTS (
                SELECT oi.OrderId
                FROM dbo.OrderItems oi
                JOIN dbo.Products p ON p.ProductId=oi.ProductId
                JOIN (SELECT DISTINCT OrderId FROM inserted) a ON a.OrderId=oi.OrderId
                GROUP BY oi.OrderId
                HAVING COUNT(DISTINCT p.SellerId)>1
            )
                THROW 51023, N'Все товары одного подзаказа должны относиться к одному продавцу.', 1;
        END;
        """),
        ("TR_ReturnLimits_Validate", """
        CREATE OR ALTER TRIGGER dbo.TR_ReturnLimits_Validate
        ON dbo.ReturnLimits
        AFTER UPDATE
        AS
        BEGIN
            SET NOCOUNT ON;
            -- Годовая запись относится к одному покупателю и одному календарному году.
            IF EXISTS (
                SELECT 1 FROM inserted i JOIN deleted d ON d.LimitId=i.LimitId
                WHERE i.BuyerId<>d.BuyerId OR i.[Year]<>d.[Year]
            )
                THROW 51024, N'Нельзя переносить использованный лимит на другого покупателя или год.', 1;

            -- Новый год = новая запись; UsedCount не уменьшается в существующей.
            -- UsedCount > MaxCount допустимо: платные возвраты по BR-26.
            IF EXISTS (
                SELECT 1 FROM inserted i JOIN deleted d ON d.LimitId=i.LimitId
                WHERE i.UsedCount<d.UsedCount
            )
                THROW 51025, N'Нельзя уменьшать использованный счётчик возвратов за год.', 1;
        END;
        """),
    };

    public static async Task EnsureInstalledAsync(MarketplaceDbContext db)
    {
        foreach (var (name, sql) in Definitions)
        {
            // Имена и тексты являются константами, а не пользовательским вводом.
            var batch = "IF OBJECT_ID(N'dbo." + name + "', N'TR') IS NULL EXEC(N'"
                        + sql.Replace("'", "''") + "');";
            await db.Database.ExecuteSqlRawAsync(batch);
        }
    }
}
