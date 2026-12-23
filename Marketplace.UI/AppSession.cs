using Marketplace.Services.Models;

namespace Marketplace.UI;

/// <summary>Состояние клиента: вошедший пользователь, корзина и применённый промокод.</summary>
public static class AppSession
{
    public static UserSession User { get; set; }
    public static Cart Cart { get; } = new Cart();
    public static string PromoCode { get; set; }

    public static void Clear()
    {
        User = null;
        Cart.Clear();
        PromoCode = null;
    }
}
