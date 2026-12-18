using System.Globalization;
using System.Text.RegularExpressions;

namespace ReminderBot;

/// <summary>
/// Разбирает одиночные даты в поддерживаемых пользовательских форматах.
/// </summary>
internal static partial class DateParser
{
    /// <summary>
    /// Разбирает одиночную дату относительно системного времени.
    /// </summary>
    internal static DateTime ParseSingleDate(string dateStr)
        => ParseSingleDate(dateStr, TimeProvider.System);

    /// <summary>
    /// Разбирает одиночную дату относительно времени из переданного провайдера.
    /// </summary>
    internal static DateTime ParseSingleDate(string dateStr, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        return ParseDate(dateStr, timeProvider);
    }

    /// <summary>
    /// Разбирает дату с возможной отдельной опорной датой для конца диапазона.
    /// </summary>
    internal static DateTime ParseDate(
        string dateStr, TimeProvider timeProvider, DateTime? referenceDate = null)
    {
        DateTime now = referenceDate ?? timeProvider.GetLocalNow().DateTime;
        dateStr = dateStr.Trim();

        if (RegexDdmmyyyy().IsMatch(dateStr))
            return DateTime.ParseExact(dateStr, "d.M.yyyy", CultureInfo.InvariantCulture);

        if (RegexDdmmyy().IsMatch(dateStr))
            return ParseTwoDigitYear(dateStr);

        if (RegexYyyymmdd().IsMatch(dateStr))
            return DateTime.ParseExact(dateStr, "yyyy.M.d", CultureInfo.InvariantCulture);

        if (RegexDdmm().IsMatch(dateStr))
        {
            string[] parts = dateStr.Split('.');
            return ResolveRelativeDate(int.Parse(parts[0]), int.Parse(parts[1]), now);
        }

        if (RegexDd().IsMatch(dateStr))
            return ResolveDayOfMonth(int.Parse(dateStr), now);

        DayOfWeek? dayOfWeek = RussianDateVocabulary.ParseDayOfWeek(dateStr);
        if (dayOfWeek.HasValue)
            return ResolveDayOfWeek(dayOfWeek.Value, now);

        Match monthMatch = RegexDdMonth().Match(dateStr);
        if (monthMatch.Success)
        {
            int day = int.Parse(monthMatch.Groups[1].Value);
            string monthStr = monthMatch.Groups[2].Value.Trim().ToLower();
            int? month = RussianDateVocabulary.ParseMonth(monthStr);
            if (month.HasValue)
                return ResolveRelativeDate(day, month.Value, now);
        }

        throw new ArgumentException($"Не удалось распознать дату: {dateStr}");
    }

    /// <summary>
    /// Разбирает дату с двузначным годом и проверяет её существование.
    /// </summary>
    private static DateTime ParseTwoDigitYear(string dateStr)
    {
        string[] parts = dateStr.Split('.');
        int day = int.Parse(parts[0]);
        int month = int.Parse(parts[1]);
        int year = 2000 + int.Parse(parts[2]);
        if (month < 1 || month > 12)
            throw new ArgumentException($"Неверный месяц: {month}");
        if (day < 1 || day > DateTime.DaysInMonth(year, month))
            throw new ArgumentException($"Неверный день для месяца {month}: {day}");
        return new DateTime(year, month, day);
    }

    /// <summary>
    /// Находит ближайший подходящий день месяца.
    /// </summary>
    private static DateTime ResolveDayOfMonth(int day, DateTime now)
    {
        int year = now.Year;
        int month = now.Month;
        if (day < now.Day)
        {
            month++;
            if (month == 13)
            {
                month = 1;
                year++;
            }
        }

        while (day > DateTime.DaysInMonth(year, month))
        {
            month++;
            if (month == 13)
            {
                month = 1;
                year++;
            }
        }
        return new DateTime(year, month, day);
    }

    /// <summary>
    /// Находит строго будущий день недели.
    /// </summary>
    private static DateTime ResolveDayOfWeek(DayOfWeek dayOfWeek, DateTime now)
    {
        DateTime date = now.Date.AddDays(1);
        while (date.DayOfWeek != dayOfWeek)
            date = date.AddDays(1);
        return date;
    }

    /// <summary>
    /// Находит ближайшую дату, пропуская годы без нужного числа.
    /// </summary>
    private static DateTime ResolveRelativeDate(int day, int month, DateTime now)
    {
        if (month < 1 || month > 12)
            throw new ArgumentException($"Неверный месяц: {month}");
        if (day < 1 || day > 31)
            throw new ArgumentException($"Неверный день: {day}");
        if (day > DateTime.DaysInMonth(2024, month))
            throw new ArgumentException($"Неверный день для месяца {month}: {day}");

        for (int year = now.Year; year <= DateTime.MaxValue.Year; year++)
        {
            if (day > DateTime.DaysInMonth(year, month))
                continue;
            DateTime date = new(year, month, day);
            if (date >= now.Date)
                return date;
        }
        throw new ArgumentException("Не удалось найти будущую дату");
    }

    [GeneratedRegex(@"^\d{1,2}\.\d{1,2}\.\d{4}$")]
    private static partial Regex RegexDdmmyyyy();
    [GeneratedRegex(@"^\d{4}\.\d{1,2}\.\d{1,2}$")]
    private static partial Regex RegexYyyymmdd();
    [GeneratedRegex(@"^\d{1,2}\.\d{1,2}$")]
    private static partial Regex RegexDdmm();
    [GeneratedRegex(@"^\d{1,2}\.\d{1,2}\.\d{2}$")]
    private static partial Regex RegexDdmmyy();
    [GeneratedRegex(@"^\d{1,2}$")]
    private static partial Regex RegexDd();
    [GeneratedRegex(@"^(\d{1,2})\s+(.+)$")]
    private static partial Regex RegexDdMonth();
}
