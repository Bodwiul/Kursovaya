using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Data.Entities;
using Marketplace.Services;

namespace Marketplace.UI
{
    /// <summary>Ф1. Вход в систему (FE-1). Выполняет аутентификацию через AuthService.</summary>
    public class LoginForm : BaseForm
    {
        private readonly TextBox _email, _password;
        private readonly Label _error;
        private readonly ComboBox _type;

        public LoginForm() : base("Вход в систему", 480, 480)
        {
            Navigator.LoginForm = this;

            Lbl(this, "Добро пожаловать на маркетплейс", 40, 76, 400, true);
            Lbl(this, "Войдите, чтобы оформлять заказы и управлять аккаунтом", 40, 102, 400, false, Muted);

            Lbl(this, "Email", 40, 142, 100);
            _email = Txt(this, 40, 168, 400, "name@example.com");

            Lbl(this, "Пароль", 40, 208, 100);
            _password = Txt(this, 40, 234, 400, "Введите пароль", pwd: true);

            Lbl(this, "Тип учётной записи", 40, 274, 200);
            _type = Combo(this, 40, 300, 400, "Покупатель", "Продавец", "Сотрудник платформы");

            _error = Lbl(this, "", 40, 336, 400, false, Danger);

            Chk(this, "Запомнить меня", 40, 362, 200);
            var forgot = new LinkLabel { Text = "Забыли пароль?", Left = 300, Top = 364, Width = 140, TextAlign = ContentAlignment.MiddleRight };
            forgot.Click += (s, e) => new PasswordRecoveryForm().Show();
            Controls.Add(forgot);

            var login = Btn(this, "Войти", 40, 396, 190, true, Async(OnLoginAsync), 38);
            Btn(this, "Регистрация", 250, 396, 190, false, (s, e) => new RegisterForm().Show(), 38);
            AcceptButton = login;

            Lbl(this, "Демо-доступ: ivanov@example.com / Passw0rd1", 40, 444, 400, false, Muted);
        }

        private async Task OnLoginAsync()
        {
            _error.Text = "";
            try
            {
                var type = _type.SelectedIndex == 0 ? UserTypes.Buyer : _type.SelectedIndex == 1 ? UserTypes.Seller : UserTypes.Staff;
                var session = await AppServices.Auth.LoginAsync(_email.Text, _password.Text, type);
                AppSession.User = session;
                AppSession.Cart.Clear();
                _password.Clear();
                Navigator.OpenHome(session);
            }
            catch (BusinessException ex)
            {
                _error.Text = ex.Message;
            }
        }

        public void ResetAndShow()
        {
            _password.Clear();
            _error.Text = "";
            Show();
            Activate();
        }
    }
}
