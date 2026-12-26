namespace CalendarFlyout;

/// <summary>Локализованные строки (ru) без зависимости от системных культур.</summary>
internal static class Ru
{
    public static readonly string[] Months =
    {
        "январь", "февраль", "март", "апрель", "май", "июнь",
        "июль", "август", "сентябрь", "октябрь", "ноябрь", "декабрь",
    };

    public static readonly string[] MonthsShort =
    {
        "янв", "фев", "мар", "апр", "май", "июн", "июл", "авг", "сен", "окт", "ноя", "дек",
    };

    public static readonly string[] WeekdaysShort = { "пн", "вт", "ср", "чт", "пт", "сб", "вс" };

    public static readonly string[] WeekdaysFull =
    {
        "понедельник", "вторник", "среда", "четверг", "пятница", "суббота", "воскресенье",
    };

    public static string MonthYear(int year, int month) => $"{Months[month - 1]} {year}";

    public static string LongDate(DateTime date)
    {
        int dow = ((int)date.DayOfWeek + 6) % 7; // понедельник = 0
        return $"{WeekdaysFull[dow]}, {date.Day} {Months[date.Month - 1]} {date.Year}";
    }

    public static string ShortDate(DateTime date)
    {
        int dow = ((int)date.DayOfWeek + 6) % 7;
        return $"{WeekdaysShort[dow]}, {date.Day} {MonthsShort[date.Month - 1]}";
    }
}

/// <summary>Ячейка сетки календаря.</summary>
public readonly record struct DayCell(DateTime Date, bool IsCurrentMonth);

public static class CalendarModel
{
    /// <summary>Сетка 6×7 (42 дня) для месяца с понедельника как первым днём недели.</summary>
    public static IReadOnlyList<DayCell> BuildMonth(int year, int month)
    {
        var first = new DateTime(year, month, 1);
        int offset = ((int)first.DayOfWeek + 6) % 7;
        var start = first.AddDays(-offset);

        var cells = new List<DayCell>(42);
        for (int i = 0; i < 42; i++)
        {
            var date = start.AddDays(i);
            cells.Add(new DayCell(date, date.Month == month));
        }
        return cells;
    }
}