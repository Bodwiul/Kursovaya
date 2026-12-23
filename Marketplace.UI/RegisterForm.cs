using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Services;
using Marketplace.Services.Models;

namespace Marketplace.UI
{
    /// <summary>Ф2. Регистрация покупателя / продавца (FE-1, BR-1…BR-6). Проверки выполняет AuthService.</summary>
    public class RegisterForm : BaseForm
    {
        private readonly TabControl _tabs;
        private readonly TextBox _bEmail, _bFirst, _bLast, _bPass, _bPass2, _bPhone, _bAddress;
        private readonly DateTimePicker _bBirth;
        private readonly CheckBox _age, _bAgree;
        private readonly TextBox _sEmail, _sCompany, _sPass, _sInn, _sPhone, _sOgrn, _sAddress, _sAccount, _sBik;
        private readonly CheckBox _sAgree;

        public RegisterForm() : base("Регистрация", 600, 690)
        {
            _tabs = new TabControl { Left = 16, Top = 70, Width = 568, Height = 520 };
            var tb = new TabPage("Покупатель");
            var ts = new TabPage("Продавец");
            _tabs.TabPages.Add(tb); _tabs.TabPages.Add(ts);
            Controls.Add(_tabs);

            // --- покупатель ---
            int y = 14;
            Lbl(tb, "Email *", 20, y, 250); Lbl(tb, "Имя *", 290, y, 240); y += 24;
            _bEmail = Txt(tb, 20, y, 250, "name@example.com"); _bFirst = Txt(tb, 290, y, 240, "Иван"); y += 44;
            Lbl(tb, "Пароль *", 20, y, 250); Lbl(tb, "Фамилия *", 290, y, 240); y += 24;
            _bPass = Txt(tb, 20, y, 250, "Не менее 8 символов", pwd: true); _bLast = Txt(tb, 290, y, 240, "Иванов"); y += 44;
            Lbl(tb, "Повторите пароль *", 20, y, 250); Lbl(tb, "Телефон *", 290, y, 240); y += 24;
            _bPass2 = Txt(tb, 20, y, 250, "", pwd: true); _bPhone = Txt(tb, 290, y, 240, "+7 (___) ___-__-__"); y += 44;
            Lbl(tb, "Дата рождения *", 20, y, 250); Lbl(tb, "Адрес доставки по умолчанию", 290, y, 240); y += 24;
            _bBirth = new DateTimePicker
            {
                Left = 20, Top = y, Width = 250, Format = DateTimePickerFormat.Short,
                MaxDate = DateTime.Today, Value = DateTime.Today.AddYears(-25)
            };
            tb.Controls.Add(_bBirth);
            _bAddress = Txt(tb, 290, y, 240, "Город, улица, дом, кв."); y += 50;
            Lbl(tb, "Пароль: минимум 8 символов, заглавные и строчные буквы, цифры.", 20, y, 520, false, Muted); y += 34;
            _age = Chk(tb, "Мне исполнилось 18 лет", 20, y, 400); y += 28;
            _bAgree = Chk(tb, "Принимаю пользовательское соглашение и политику конфиденциальности", 20, y, 520);

            // --- продавец ---
            y = 14;
            Lbl(ts, "Email *", 20, y, 250); Lbl(ts, "Название компании / ИП *", 290, y, 240); y += 24;
            _sEmail = Txt(ts, 20, y, 250, "shop@example.com"); _sCompany = Txt(ts, 290, y, 240, "ООО «ТехноМир»"); y += 44;
            Lbl(ts, "Пароль *", 20, y, 250); Lbl(ts, "ИНН *", 290, y, 240); y += 24;
            _sPass = Txt(ts, 20, y, 250, "Не менее 8 символов", pwd: true); _sInn = Txt(ts, 290, y, 240, "10 или 12 цифр"); y += 44;
            Lbl(ts, "Контактный телефон *", 20, y, 250); Lbl(ts, "ОГРН *", 290, y, 240); y += 24;
            _sPhone = Txt(ts, 20, y, 250, "+7 (___) ___-__-__"); _sOgrn = Txt(ts, 290, y, 240, "13 или 15 цифр"); y += 44;
            Lbl(ts, "Юридический адрес *", 20, y, 510); y += 24;
            _sAddress = Txt(ts, 20, y, 510, "Индекс, город, улица, дом"); y += 44;
            Lbl(ts, "Расчётный счёт для выплат *", 20, y, 250); Lbl(ts, "БИК *", 290, y, 240); y += 24;
            _sAccount = Txt(ts, 20, y, 250, "20 цифр"); _sBik = Txt(ts, 290, y, 240, "9 цифр"); y += 50;
            Lbl(ts, "После регистрации аккаунт продавца проверяется администратором платформы.", 20, y, 520, false, Muted, 40);
            y += 44;
            _sAgree = Chk(ts, "Принимаю пользовательское соглашение и политику конфиденциальности", 20, y, 520);

            Btn(this, "Зарегистрироваться", 16, 606, 270, true, Async(OnRegisterAsync), 40);
            Btn(this, "Отмена", 306, 606, 278, false, (s, e) => Close(), 40);
        }

        private async Task OnRegisterAsync()
        {
            if (_tabs.SelectedIndex == 0)
            {
                if (_bPass.Text != _bPass2.Text) { Warn("Пароли не совпадают."); return; }
                await AppServices.Auth.RegisterBuyerAsync(new RegisterBuyerRequest
                {
                    Email = _bEmail.Text, Password = _bPass.Text, PasswordRepeat = _bPass2.Text,
                    FirstName = _bFirst.Text, LastName = _bLast.Text, Phone = _bPhone.Text,
                    BirthDate = _bBirth.Value, DefaultAddress = _bAddress.Text,
                    AgeConfirmed = _age.Checked, TermsAccepted = _bAgree.Checked
                });
                Info("Регистрация выполнена. Теперь вы можете войти в систему.");
            }
            else
            {
                await AppServices.Auth.RegisterSellerAsync(new RegisterSellerRequest
                {
                    Email = _sEmail.Text, Password = _sPass.Text, CompanyName = _sCompany.Text,
                    Inn = _sInn.Text.Trim(), Ogrn = _sOgrn.Text.Trim(), Phone = _sPhone.Text,
                    Address = _sAddress.Text, BankAccount = _sAccount.Text.Trim(), Bik = _sBik.Text.Trim(),
                    TermsAccepted = _sAgree.Checked
                });
                Info("Заявка продавца принята. Аккаунт будет активирован после проверки администратором.");
            }
            Close();
        }
    }

    internal static class ControlExt
    {
        public static T AddTo<T>(this T c, Control parent) where T : Control { parent.Controls.Add(c); return c; }
    }
}
