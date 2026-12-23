namespace Marketplace.Services;

public static class BusinessCalendar
{
    /// <summary>BR-25: новый период начинается 1 января каждого календарного года.</summary>
    public static DateTime NextReturnReset(DateTime today) => new DateTime(today.Year + 1, 1, 1);

    /// <summary>Прибавляет рабочие дни (суббота и воскресенье пропускаются; праздники не учитываются).</summary>
    public static DateTime AddBusinessDays(DateTime start, int days)
    {
        var date = start;
        while (days > 0)
        {
            date = date.AddDays(1);
            if (date.DayOfWeek != DayOfWeek.Saturday && date.DayOfWeek != DayOfWeek.Sunday) days--;
        }
        return date;
    }
}
