using Marketplace.Data.Entities;
using Marketplace.Services.Models;

namespace Marketplace.UI;

/// <summary>Навигация между рабочими областями: открытие главной формы роли и выход из системы.</summary>
public static class Navigator
{
    public static LoginForm LoginForm { get; set; }
    private static bool _loggingOut;

    /// <summary>Открывает главную форму роли пользователя (граф переходов, лабораторная работа № 6).</summary>
    public static void OpenHome(UserSession session)
    {
        Form home;
        if (session.IsBuyer) home = new CatalogForm();
        else if (session.IsSeller) home = new SellerProductsForm();
        else
        {
            home = session.Role switch
            {
                StaffRoles.Administrator => new AdminModerationForm(),
                StaffRoles.Support => new SupportQueueForm(),
                StaffRoles.Owner => new OwnerDashboardForm(),
                StaffRoles.Marketer => new MarketingSalesForm(),
                _ => new StaffRolesForm()
            };
        }

        // Закрытие главной формы роли завершает приложение; при выходе из системы оно остаётся запущенным.
        home.FormClosed += (s, e) => { if (!_loggingOut) Application.Exit(); };
        home.Show();
        LoginForm?.Hide();
    }

    public static void Logout()
    {
        _loggingOut = true;
        AppServices.Auth.Logout();
        AppSession.Clear();
        foreach (var form in Application.OpenForms.Cast<Form>().ToList())
        {
            if (!ReferenceEquals(form, LoginForm)) form.Close();
        }
        _loggingOut = false;
        LoginForm?.ResetAndShow();
    }
}
