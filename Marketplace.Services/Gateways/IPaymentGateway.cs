namespace Marketplace.Services.Gateways;

public class CardData
{
    public string Number { get; set; }
    public string Expiry { get; set; }
    public string Cvc { get; set; }
    public string Holder { get; set; }
}

public class GatewayResult
{
    public bool Success { get; set; }
    public string TransactionId { get; set; }
    public string Error { get; set; }
}

/// <summary>
/// Граница интеграции с внешним платёжным шлюзом (NFR-34, например ЮKassa). В прототипе используется
/// заглушка; для реального шлюза достаточно написать другую реализацию интерфейса.
/// </summary>
public interface IPaymentGateway
{
    Task<GatewayResult> ChargeAsync(decimal amount, CardData card);
    Task<GatewayResult> RefundAsync(string transactionId, decimal amount);
}

/// <summary>Заглушка платёжного шлюза для прототипа. Проверяет данные карты, номер 4000 0000 0000 0002 всегда отклоняется.</summary>
public class FakePaymentGateway : IPaymentGateway
{
    public Task<GatewayResult> ChargeAsync(decimal amount, CardData card)
    {
        var digits = new string((card.Number ?? "").Where(char.IsDigit).ToArray());
        if (digits.Length != 16 || !PassesLuhn(digits))
            return Task.FromResult(Fail("Номер карты указан неверно. Проверьте 16 цифр и повторите ввод."));
        if (!ExpiryIsValid(card.Expiry))
            return Task.FromResult(Fail("Срок действия карты указан неверно или истёк. Укажите его в формате ММ/ГГ."));
        if (string.IsNullOrWhiteSpace(card.Cvc) || card.Cvc.Length != 3 || !card.Cvc.All(char.IsDigit))
            return Task.FromResult(Fail("CVC/CVV должен состоять из трёх цифр."));
        if (string.IsNullOrWhiteSpace(card.Holder))
            return Task.FromResult(Fail("Укажите владельца карты."));
        if (digits == "4000000000000002")
            return Task.FromResult(Fail("Платёж отклонён банком. Проверьте остаток на карте или выберите другую карту."));

        return Task.FromResult(new GatewayResult { Success = true, TransactionId = "TX-" + Guid.NewGuid().ToString("N").Substring(0, 16).ToUpper() });
    }

    public Task<GatewayResult> RefundAsync(string transactionId, decimal amount) =>
        Task.FromResult(new GatewayResult { Success = true, TransactionId = "RF-" + Guid.NewGuid().ToString("N").Substring(0, 16).ToUpper() });

    private static GatewayResult Fail(string error) => new() { Success = false, Error = error };

    private static bool PassesLuhn(string digits)
    {
        int sum = 0;
        bool alternate = false;
        for (int i = digits.Length - 1; i >= 0; i--)
        {
            int d = digits[i] - '0';
            if (alternate)
            {
                d *= 2;
                if (d > 9) d -= 9;
            }
            sum += d;
            alternate = !alternate;
        }
        return sum % 10 == 0;
    }

    private static bool ExpiryIsValid(string expiry)
    {
        if (string.IsNullOrWhiteSpace(expiry)) return false;
        var parts = expiry.Split('/');
        if (parts.Length != 2 || !int.TryParse(parts[0], out var month) || !int.TryParse(parts[1], out var year)) return false;
        if (month < 1 || month > 12) return false;
        if (year < 100) year += 2000;
        var lastDay = new DateTime(year, month, 1).AddMonths(1).AddDays(-1);
        return lastDay >= DateTime.Today;
    }
}
