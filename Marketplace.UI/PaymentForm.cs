using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;
using Marketplace.Services;
using Marketplace.Services.Models;
using Marketplace.Services.Gateways;

namespace Marketplace.UI
{
    /// <summary>
    /// Ф8. Оплата заказа (FE-5, BR-18, BR-19, BR-21, NFR-34). Моделирует страницу внешнего платёжного шлюза;
    /// вызов шлюза выполняет OrderService через интерфейс IPaymentGateway.
    /// </summary>
    public class PaymentForm : BaseForm
    {
        private readonly List<int> _orderIds;
        private readonly TextBox _number, _expiry, _cvc, _holder;
        private readonly Label _error;

        public PaymentForm(PlacedOrders placed) : base("Оплата заказа", 520, 560)
        {
            _orderIds = placed.OrderIds;
            Lbl(this, "Заказы: " + string.Join(", ", placed.OrderIds.ConvertAll(i => "№ " + i)), 30, 74, 450, true);
            Lbl(this, "Сумма к оплате: " + Money(placed.Total), 30, 100, 450, true);

            Lbl(this, "Номер карты", 30, 144, 300);
            _number = Txt(this, 30, 170, 450, "0000 0000 0000 0000");
            Lbl(this, "Срок действия", 30, 214, 200);
            _expiry = Txt(this, 30, 240, 200, "ММ/ГГ");
            Lbl(this, "CVC / CVV", 280, 214, 200);
            _cvc = Txt(this, 280, 240, 200, "•••", pwd: true);
            Lbl(this, "Владелец карты", 30, 284, 300);
            _holder = Txt(this, 30, 310, 450, "IVAN IVANOV");

            _error = Lbl(this, "", 30, 350, 450, false, Danger, 44);
            Lbl(this, "Платёж проводится через защищённое соединение. Средства холдируются до подтверждения получения товара.", 30, 398, 450, false, Muted, 44);
            Lbl(this, "Тестовые карты: 4242 4242 4242 4242 — успешно; 4000 0000 0000 0002 — отклонена.", 30, 440, 450, false, Muted, 40);

            Btn(this, "Оплатить " + Money(placed.Total), 30, 490, 270, true, Async(PayAsync), 40);
            Btn(this, "Оплатить позже", 320, 490, 160, false, (s, e) => Close(), 40);
        }

        private async Task PayAsync()
        {
            _error.Text = "";
            var card = new CardData { Number = _number.Text, Expiry = _expiry.Text, Cvc = _cvc.Text, Holder = _holder.Text };
            var outcome = await AppServices.Orders.PayAsync(AppSession.User.UserId, _orderIds, card);
            if (!outcome.Success)
            {
                _error.Text = outcome.Error;
                return;
            }
            Info("Оплата прошла успешно. Заказ передан продавцам.");
            new BuyerCabinetForm().Show();
            Close();
        }
    }
}
