using Marketplace.Data.Entities;
using Marketplace.Data.Repositories;
using Marketplace.Services.Security;

namespace Marketplace.Services;

/// <summary>
/// Создание базы данных по модели и начальное наполнение демонстрационными данными.
/// Выполняется один раз: если категории уже есть, данные не дублируются.
/// Пароль всех демонстрационных учётных записей — Passw0rd1.
/// </summary>
public static class DatabaseInitializer
{
    public const string DemoPassword = "Passw0rd1";

    public static async Task InitializeAsync(UnitOfWorkFactory factory)
    {
        await factory.EnsureDatabaseCreatedAsync();

        await using var uow = factory.Create();
        if ((await uow.Categories.ListAsync()).Count > 0) return;

        await uow.BeginTransactionAsync();
        var pendingReturns = new List<Return>();
        var hash = PasswordHasher.Hash(DemoPassword);
        var now = DateTime.Now;

        // ----- справочники -----
        var electronics = new Category { Name = "Электроника", Description = "Гаджеты и аксессуары" };
        var clothes = new Category { Name = "Одежда", Description = "Одежда, обувь, сумки" };
        var home = new Category { Name = "Дом и сад", Description = "Товары для дома" };
        var sport = new Category { Name = "Спорт", Description = "Спортивные товары" };
        uow.Categories.AddRange(new[] { electronics, clothes, home, sport });

        var payPartner = new PaymentPartner { Name = "ЮKassa (заглушка)", ApiKey = "demo-key", Status = PartnerStatus.Active, ContactInfo = "support@payments.example" };
        var logPartner = new LogisticsPartner { Name = "СДЭК (заглушка)", ApiKey = "demo-key", Status = PartnerStatus.Active, ContactInfo = "api@logistics.example" };
        uow.Partners.AddPartners(payPartner, logPartner);

        // ----- сотрудники платформы -----
        Administrator Staff(string email, string name, string role) => new()
        {
            Email = email, PasswordHash = hash, FullName = name, Role = role, Status = AccountStatus.Active, CreatedDate = now
        };
        var admin = Staff("admin@market.local", "Смирнова Ольга", StaffRoles.Administrator);
        var support = Staff("support@market.local", "Козлов Дмитрий", StaffRoles.Support);
        var owner = Staff("owner@market.local", "Волков Андрей", StaffRoles.Owner);
        var marketer = Staff("marketing@market.local", "Лебедева Наталья", StaffRoles.Marketer);
        var it = Staff("it@market.local", "Орлов Игорь", StaffRoles.IT);
        uow.Administrators.AddRange(new[] { admin, support, owner, marketer, it });

        // ----- продавцы -----
        Seller NewSeller(string email, string company, string inn, string ogrn) => new()
        {
            Email = email, PasswordHash = hash, CompanyName = company, Inn = inn, Ogrn = ogrn,
            Phone = "+7 (812) 000-00-00", Address = "Санкт-Петербург, ул. Торговая, 1",
            BankAccount = "40702810000000000001", Bik = "044525225",
            RegistrationDate = now.AddMonths(-6), Status = AccountStatus.Active
        };
        var tm = NewSeller("technomir@market.local", "ТехноМир", "7801234567", "1027800000001");
        var sl = NewSeller("sportline@market.local", "SportLine", "7802345678", "1027800000002");
        var rk = NewSeller("rukzaki@market.local", "Рюкзаки+", "7803456789", "1027800000003");
        var dm = NewSeller("dom@market.local", "Дом и свет", "7804567890", "1027800000004");
        uow.Sellers.AddRange(new[] { tm, sl, rk, dm });

        // ----- покупатели -----
        var ivanov = new Buyer
        {
            Email = "ivanov@example.com", PasswordHash = hash, FirstName = "Иван", LastName = "Иванов",
            Phone = "+7 (900) 111-22-33", BirthDate = new DateTime(1995, 5, 14),
            DefaultAddress = "Санкт-Петербург, ул. Большая Морская, 67, кв. 12",
            RegistrationDate = now.AddMonths(-8), Status = AccountStatus.Active
        };
        var petrova = new Buyer
        {
            Email = "petrova@example.com", PasswordHash = hash, FirstName = "Анна", LastName = "Петрова",
            Phone = "+7 (900) 444-55-66", BirthDate = new DateTime(1992, 11, 3),
            DefaultAddress = "Москва, ул. Тверская, 10, кв. 5",
            RegistrationDate = now.AddMonths(-5), Status = AccountStatus.Active
        };
        uow.Buyers.AddRange(new[] { ivanov, petrova });

        // ----- товары -----
        Product Prod(Seller s, Category c, string name, string desc, string chars, decimal price, int qty, string status, string slug)
        {
            var p = new Product
            {
                Seller = s, Category = c, Name = name, Description = desc, Characteristics = chars,
                Price = price, Quantity = qty, Status = status, CreatedDate = now.AddMonths(-2), UpdatedDate = now.AddDays(-3)
            };
            p.Photos.Add(new ProductPhoto { Url = $"images/{slug}-1.jpg", SortOrder = 0 });
            p.Photos.Add(new ProductPhoto { Url = $"images/{slug}-2.jpg", SortOrder = 1 });
            return p;
        }

        var aurora = Prod(tm, electronics, "Беспроводные наушники Aurora",
            "Наушники с активным шумоподавлением. До 30 часов работы без подзарядки, быстрая зарядка, Bluetooth 5.3.",
            "Тип подключения: Bluetooth 5.3\nВремя работы: до 30 часов\nВес: 250 г\nГарантия: 12 месяцев", 4990m, 24, ProductStatus.Published, "aurora");
        var pulse = Prod(tm, electronics, "Смарт-часы Pulse 2",
            "Умные часы с датчиком пульса, GPS и защитой от воды.",
            "Экран: AMOLED 1,4\"\nЗащита: IP68\nАвтономность: до 7 дней\nГарантия: 12 месяцев", 7490m, 11, ProductStatus.Published, "pulse");
        var boom = Prod(tm, electronics, "Портативная колонка Boom",
            "Компактная колонка с насыщенным басом и защитой от брызг.",
            "Мощность: 20 Вт\nАвтономность: 12 часов\nЗащита: IPX5", 3200m, 30, ProductStatus.Published, "boom");
        var cable = Prod(tm, electronics, "Кабель USB-C 2 м",
            "Прочный кабель в оплётке для быстрой зарядки и передачи данных.",
            "Длина: 2 м\nМощность: до 100 Вт", 490m, 150, ProductStatus.OnModeration, "cable");
        var watchCase = Prod(tm, electronics, "Чехол для часов",
            "Защитный силиконовый чехол для смарт-часов.", "Материал: силикон", 690m, 40, ProductStatus.Draft, "case");
        var sprint = Prod(sl, sport, "Кроссовки беговые Sprint",
            "Лёгкие кроссовки для бега по асфальту с амортизирующей подошвой.",
            "Материал верха: текстиль\nСезон: лето\nГарантия: 6 месяцев", 5300m, 15, ProductStatus.Published, "sprint");
        var jacket = Prod(sl, clothes, "Куртка зимняя",
            "Тёплая куртка с влагозащитной пропиткой и съёмным капюшоном.",
            "Утеплитель: пух\nСезон: зима", 8900m, 8, ProductStatus.Published, "jacket");
        var urban = Prod(rk, clothes, "Рюкзак городской Urban",
            "Вместительный рюкзак с отделением для ноутбука 15\".",
            "Объём: 25 л\nМатериал: полиэстер", 2150m, 40, ProductStatus.Published, "urban");
        var lumo = Prod(dm, home, "Лампа настольная Lumo",
            "Светодиодная лампа с регулировкой яркости и цветовой температуры.",
            "Мощность: 9 Вт\nРегулировка: 3 режима", 1290m, 50, ProductStatus.Published, "lumo");
        var thermos = Prod(dm, home, "Термос стальной 1 л",
            "Сохраняет тепло до 24 часов.", "Объём: 1 л\nМатериал: нержавеющая сталь", 1050m, 0, ProductStatus.Published, "thermos");
        var dishes = Prod(dm, home, "Набор посуды",
            "Набор из 6 предметов с антипригарным покрытием.", "Предметов: 6", 3400m, 12, ProductStatus.Published, "dishes");
        uow.Products.AddRange(new[] { aurora, pulse, boom, cable, watchCase, sprint, jacket, urban, lumo, thermos, dishes });

        // ----- промокоды и настройки возвратов -----
        var promoFirst = new PromoCode { Code = "PERVYI10", DiscountPercent = 10m, ValidFrom = new DateTime(2026, 1, 1), ValidTo = new DateTime(2027, 12, 31), Status = PromoStatus.Active, MaxUsages = 1000, CurrentUsages = 0 };
        var promoOld = new PromoCode { Code = "BLACK20", DiscountPercent = 20m, ValidFrom = new DateTime(2025, 11, 20), ValidTo = new DateTime(2025, 11, 30), Status = PromoStatus.Expired, MaxUsages = 500, CurrentUsages = 480 };
        uow.PromoCodes.AddRange(new[] { promoFirst, promoOld });
        uow.ReturnSettings.Add(new ReturnLimitSettings
        {
            MaxCountPerYear = 5, PaymentAmount = 300m, ApplicableCategories = "",
            ResetDate = new DateTime(now.Year + 1, 1, 1), UpdatedByAdmin = admin, UpdatedDate = now.AddMonths(-1)
        });

        // ----- заказы покупателя Иванова в разных статусах -----
        Order MakeOrder(Buyer b, Product p, int qty, string status, DateTime date, string tracking, string deliveryStatus, DateTime? delivered)
        {
            var o = new Order
            {
                Buyer = b, OrderDate = date, Status = status, DeliveryAddress = b.DefaultAddress,
                PaymentMethod = "Банковская карта", TotalAmount = p.Price * qty + OrderService.DeliveryCostPerOrder
            };
            o.Items.Add(new OrderItem { Product = p, Quantity = qty, Price = p.Price });
            o.Payment = new Payment
            {
                Partner = payPartner, Amount = o.TotalAmount, PaymentMethod = o.PaymentMethod,
                Status = PaymentStatus.Success, TransactionId = "TX-SEED" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper(),
                PaymentDate = date.AddMinutes(5)
            };
            if (tracking != null)
                o.Delivery = new Delivery
                {
                    Partner = logPartner, TrackingNumber = tracking, DeliveryAddress = o.DeliveryAddress,
                    Status = deliveryStatus, DeliveryDate = delivered, Cost = OrderService.DeliveryCostPerOrder
                };
            return o;
        }

        var o1 = MakeOrder(ivanov, sprint, 1, OrderStatus.Delivered, now.AddDays(-6), "RB555000111", DeliveryStatus.Delivered, now.AddDays(-3));
        var o2 = MakeOrder(ivanov, lumo, 1, OrderStatus.Delivered, now.AddDays(-14), "RB555000222", DeliveryStatus.Delivered, now.AddDays(-10));
        var o3 = MakeOrder(ivanov, aurora, 1, OrderStatus.Shipped, now.AddDays(-2), "RB123456789", DeliveryStatus.InTransit, null);
        var o4 = MakeOrder(ivanov, pulse, 1, OrderStatus.Paid, now.AddDays(-1), null, null, null);
        var o5 = MakeOrder(petrova, boom, 1, OrderStatus.Delivered, now.AddDays(-9), "RB555000333", DeliveryStatus.Delivered, now.AddDays(-7));
        uow.Orders.AddRange(new[] { o1, o2, o3, o4, o5 });

        // ----- роли и права доступа -----
        StaffRole Role(string name, string description, params string[] permissions)
        {
            var r = new StaffRole { Name = name, Description = description };
            uow.Roles.Add(r);
            foreach (var p in permissions) uow.Roles.AddPermission(new RolePermission { Role = r, Permission = p });
            return r;
        }
        Role(StaffRoles.Administrator, "Модерация, пользователи, жалобы, настройки", Permissions.ModerateContent, Permissions.ManageUsers,
             Permissions.HandleComplaints, Permissions.ViewReports, Permissions.EditSettings, Permissions.ViewTickets, Permissions.ReplyTickets, Permissions.ReviewAppeals);
        Role(StaffRoles.Support, "Обращения и обжалования возвратов", Permissions.ViewTickets, Permissions.ReplyTickets, Permissions.ReviewAppeals);
        Role(StaffRoles.Owner, "Аналитика и стратегические решения", Permissions.ViewReports, Permissions.MakeDecisions);
        Role(StaffRoles.Marketer, "Маркетинговая аналитика", Permissions.ViewReports);
        Role(StaffRoles.IT, "Сотрудники, мониторинг, копирование, журнал", Permissions.ManageStaff, Permissions.ManageSystem);

        // ----- системные настройки -----
        void Setting(string key, string value) =>
            uow.Settings.Add(new SystemSetting { SettingKey = key, Value = value, UpdatedDate = now });
        Setting(SettingKeys.BackupFrequency, "Ежедневно");
        Setting(SettingKeys.BackupTime, "03:00");
        Setting(SettingKeys.CommissionPercent, "10");    // BR-33

        // ----- решения владельца, сегменты, инциденты -----
        uow.Decisions.AddRange(new[]
        {
            new StrategicDecision { Type = DecisionTypes.Commission, Description = "Пересмотр комиссии для категории «Электроника»", Deadline = now.Date.AddDays(14), Responsible = "Коммерческий отдел", Status = DecisionStatus.InProgress, HasAnalytics = true, CreatedByAdmin = owner, CreatedDate = now.AddDays(-10) },
            new StrategicDecision { Type = DecisionTypes.Features, Description = "Запуск программы лояльности для покупателей", Deadline = now.Date.AddMonths(3), Responsible = "Продуктовая команда", Status = DecisionStatus.Planned, CreatedByAdmin = owner, CreatedDate = now.AddDays(-5) },
            new StrategicDecision { Type = DecisionTypes.Platform, Description = "Подключение второго логистического партнёра", Deadline = now.Date.AddDays(-5), Responsible = "Операционный отдел", Status = DecisionStatus.Done, CreatedByAdmin = owner, CreatedDate = now.AddDays(-60) }
        });
        uow.Segments.AddRange(new[]
        {
            new CustomerSegment { Name = "Покупатели с заказами", Frequency = SegmentFrequencies.Any, MinTotal = 0, CreatedBy = null, CreatedDate = now.AddDays(-20) },
            new CustomerSegment { Name = "Крупные чеки", Frequency = SegmentFrequencies.Any, MinTotal = 10000m, CreatedDate = now.AddDays(-15) },
            new CustomerSegment { Name = "Электроника, Санкт-Петербург", Frequency = SegmentFrequencies.Any, MinTotal = 0, Region = "Санкт-Петербург", Category = electronics, CreatedDate = now.AddDays(-8) }
        });
        uow.Incidents.AddRange(new[]
        {
            new Incident { Type = IncidentTypes.Error, Source = "Сервер приложений", Description = "Ошибка 500 на странице каталога", Status = IncidentStatus.Active, CreatedDate = now.AddHours(-3) },
            new Incident { Type = IncidentTypes.Unauthorized, Source = "Вход в систему", Description = "Серия неудачных попыток входа с одного адреса", Status = IncidentStatus.InProgress, CreatedDate = now.AddDays(-1) },
            new Incident { Type = IncidentTypes.Failure, Source = "Платёжный шлюз", Description = "Кратковременная недоступность платёжного шлюза", Status = IncidentStatus.Closed, Measures = "Переключение на резервный канал", Cause = "Сбой на стороне партнёра", SupportNotified = true, CreatedDate = now.AddDays(-4), ClosedDate = now.AddDays(-4).AddHours(2) }
        });

        // ----- исторические заказы за 5 месяцев для аналитики и отчётов -----
        var catalogue = new[] { aurora, pulse, boom, sprint, jacket, urban, lumo, dishes };
        var historyReasons = new[] { "Не подошёл размер: маловат", "Не соответствует описанию: цвет отличается", "Обнаружен брак: не включается", "Передумал: не подошло по дизайну" };
        int seq = 0;
        for (int month = 1; month <= 5; month++)
        {
            for (int k = 0; k < 5; k++)
            {
                var buyer = (seq % 2 == 0) ? ivanov : petrova;
                var product = catalogue[(month * 3 + k) % catalogue.Length];
                int qty = 1 + (seq % 2);
                var date = now.AddMonths(-month).AddDays(-k * 4 - 1);
                bool withPromo = seq % 4 == 0;
                var items = product.Price * qty;
                var discount = withPromo ? Math.Round(items * promoFirst.DiscountPercent / 100m, 2) : 0m;

                var h = new Order
                {
                    Buyer = buyer, OrderDate = date, Status = OrderStatus.Delivered, DeliveryAddress = buyer.DefaultAddress,
                    PaymentMethod = "Банковская карта", PromoCode = withPromo ? promoFirst : null,
                    TotalAmount = items - discount + OrderService.DeliveryCostPerOrder
                };
                h.Items.Add(new OrderItem { Product = product, Quantity = qty, Price = product.Price });
                h.Payment = new Payment
                {
                    Partner = payPartner, Amount = h.TotalAmount, PaymentMethod = h.PaymentMethod, Status = PaymentStatus.Success,
                    TransactionId = "TX-HIST" + seq.ToString("D4"), PaymentDate = date.AddMinutes(4)
                };
                h.Delivery = new Delivery
                {
                    Partner = logPartner, TrackingNumber = "RB9" + seq.ToString("D8"), DeliveryAddress = h.DeliveryAddress,
                    Status = DeliveryStatus.Delivered, DeliveryDate = date.AddDays(3), Cost = OrderService.DeliveryCostPerOrder
                };
                uow.Orders.Add(h);
                if (withPromo) promoFirst.CurrentUsages++;

                if (seq % 5 == 2)    // часть заказов завершилась возвратом
                {
                    var reason = historyReasons[seq % historyReasons.Length];
                    pendingReturns.Add(new Return
                    {
                        Order = h, Product = product, Buyer = buyer, Reason = reason,
                        ReasonType = reason.StartsWith("Обнаружен брак") ? ReasonTypes.Defect : ReasonTypes.GoodQuality,
                        Status = ReturnStatus.Completed, ReturnDate = date.AddDays(5), PaymentAmount = 0m,
                        DecisionDate = date.AddDays(6)
                    });
                }
                seq++;
            }
        }

        // Лимит возвратов Иванова: использовано 3 из 5.
        uow.ReturnLimits.Add(new ReturnLimit { Buyer = ivanov, Year = now.Year, UsedCount = 3, MaxCount = 5, PaymentAmount = 300m });

        // Отклонённая продавцом заявка — для демонстрации обжалования (срок 7 дней ещё не истёк).
        pendingReturns.Add(new Return
        {
            Order = o2, Product = lumo, Buyer = ivanov, Reason = "Передумал, лампа не подходит по цвету",
            ReasonType = ReasonTypes.GoodQuality, Status = ReturnStatus.Rejected, ReturnDate = now.AddDays(-6),
            PaymentAmount = 0m, SellerComment = "Товар использовался, на корпусе следы эксплуатации.",
            DecisionDate = now.AddDays(-2)
        });

        // ----- отзывы, обращения, жалобы, уведомления -----
        uow.Reviews.AddRange(new[]
        {
            new Review { Product = aurora, Buyer = petrova, Rating = 5, Text = "Отличный звук, шумоподавление работает.", Status = ReviewStatus.Published, CreatedDate = now.AddDays(-20) },
            new Review { Product = boom, Buyer = petrova, Rating = 4, Text = "Хорошая колонка, но тихая.", Status = ReviewStatus.Published, CreatedDate = now.AddDays(-5), SellerReply = "Спасибо за отзыв! Громкость можно увеличить в настройках приложения.", ReplyDate = now.AddDays(-4) },
            new Review { Product = pulse, Buyer = ivanov, Rating = 2, Text = "Через неделю треснул корпус.", Status = ReviewStatus.Published, CreatedDate = now.AddDays(-2) },
            new Review { Product = urban, Buyer = petrova, Rating = 5, Text = "Удобный рюкзак, ноутбук помещается.", Status = ReviewStatus.OnModeration, CreatedDate = now.AddHours(-5) }
        });
        uow.Tickets.AddRange(new[]
        {
            new SupportTicket { UserId = 0, UserType = UserTypes.Buyer, Type = TicketTypes.Return, Text = "Не могу оформить возврат часов, система сообщает об ошибке.", Status = TicketStatus.New, CreatedDate = now.AddDays(-2) }
        });
        uow.Complaints.Add(new Complaint
        {
            Order = o5, Buyer = petrova, Seller = tm, Text = "Колонка не соответствует описанию: заявлена мощность 20 Вт, фактически слабее.",
            Status = ComplaintStatus.New, CreatedDate = now.AddDays(-1)
        });
        uow.Notifications.AddRange(new[]
        {
            new Notification { UserId = 0, UserType = UserTypes.Buyer, Type = NotificationTypes.Order, Message = "Добро пожаловать! Демонстрационные данные загружены.", IsRead = false, CreatedDate = now }
        });

        await uow.SaveChangesAsync();

        // Триггер возврата проверяет позиции уже сохранённых заказов.
        foreach (var ret in pendingReturns) uow.Returns.Add(ret);

        // Идентификаторы пользователей, на которые ссылаются полиморфные поля, известны только после первого сохранения.
        var ticket = (await uow.Tickets.ListAsync()).First();
        var tracked = await uow.Tickets.GetByIdAsync(ticket.TicketId);
        tracked.UserId = ivanov.BuyerId;
        foreach (var n in await uow.Notifications.ListUnreadTrackedAsync(0, UserTypes.Buyer)) n.UserId = ivanov.BuyerId;
        // События журнала аудита: входы за последние дни и операции за последние часы (для отчётов и мониторинга).
        var actors = new (string Type, int Id)[]
        {
            (UserTypes.Buyer, ivanov.BuyerId), (UserTypes.Buyer, petrova.BuyerId),
            (UserTypes.Seller, tm.SellerId), (UserTypes.Seller, sl.SellerId), (UserTypes.Staff, admin.AdminId), (UserTypes.Staff, support.AdminId)
        };
        for (int d = 0; d < 12; d++)
        {
            for (int a = 0; a < actors.Length; a++)
            {
                if ((d + a) % 3 == 2) continue;
                uow.Audit.Add(new AuditLog
                {
                    UserId = actors[a].Id, UserType = actors[a].Type, Action = "Вход", EntityType = actors[a].Type,
                    EntityId = actors[a].Id, Timestamp = now.AddDays(-d).AddHours(-a)
                });
            }
        }
        for (int h = 0; h < 8; h++)
        {
            for (int e = 0; e <= (h * 3) % 4; e++)
            {
                uow.Audit.Add(new AuditLog
                {
                    UserId = tm.SellerId, UserType = UserTypes.Seller, Action = "Изменение", EntityType = "Order", EntityId = o3.OrderId,
                    OldValue = "Status: Оплачен", NewValue = "Status: Подтверждён", Timestamp = now.AddHours(-h).AddMinutes(-5 * e)
                });
            }
        }
        await uow.SaveChangesAsync();
        await uow.CommitAsync();
    }
}
