using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Data.Entities;

namespace Marketplace.UI
{
    /// <summary>Ф19. Восстановление пароля по одноразовому коду (FE-1, BR-4). Письмо в прототипе сохраняется в файл outbox/emails.txt.</summary>
    public class PasswordRecoveryForm : BaseForm
    {
        private readonly ComboBox _type;
        private readonly TextBox _email, _code, _pass1, _pass2;

        public PasswordRecoveryForm() : base("Восстановление пароля", 500, 660)
        {
            var a = Group(this, "Шаг 1. Получите код", 24, 76, 450, 190);
            Lbl(a, "Тип учётной записи", 14, 28, 300);
            _type = Combo(a, 14, 54, 420, "Покупатель", "Продавец", "Сотрудник платформы");
            Lbl(a, "Email, указанный при регистрации", 14, 92, 400);
            _email = Txt(a, 14, 118, 420, "name@example.com");
            Btn(a, "Отправить код на почту", 14, 150, 250, false, Async(RequestAsync), 32);

            var b = Group(this, "Шаг 2. Новый пароль", 24, 282, 450, 280);
            Lbl(b, "Код из письма", 14, 28, 300);
            _code = Txt(b, 14, 54, 200, "6 цифр");
            Lbl(b, "Новый пароль", 14, 94, 300);
            _pass1 = Txt(b, 14, 120, 420, "Не менее 8 символов", pwd: true);
            Lbl(b, "Повторите пароль", 14, 160, 300);
            _pass2 = Txt(b, 14, 186, 420, "", pwd: true);
            Lbl(b, "Пароль: минимум 8 символов, заглавные и строчные буквы, цифры. Код действует 15 минут.", 14, 222, 420, false, Muted, 44);

            Btn(this, "Сохранить пароль", 24, 580, 250, true, Async(ConfirmAsync), 40);
            Btn(this, "Отмена", 290, 580, 184, false, (s, e) => Close(), 40);
        }

        private string AccountType => _type.SelectedIndex == 0 ? UserTypes.Buyer : _type.SelectedIndex == 1 ? UserTypes.Seller : UserTypes.Staff;

        private async Task RequestAsync()
        {
            await AppServices.PasswordReset.RequestAsync(_email.Text, AccountType);
            Info("Если такой адрес зарегистрирован, код отправлен.\n\n" +
                 "В прототипе вместо отправки по почте письмо сохранено в файл:\n" + AppServices.Email.FilePath);
        }

        private async Task ConfirmAsync()
        {
            await AppServices.PasswordReset.ConfirmAsync(_email.Text, AccountType, _code.Text, _pass1.Text, _pass2.Text);
            Info("Пароль изменён. Войдите с новым паролем.");
            Close();
        }
    }
}
