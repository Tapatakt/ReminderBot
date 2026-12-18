using System.Globalization;

namespace ReminderBot.Tests;

/// <summary>
/// Характеризационные тесты существующего поведения парсера дат.
/// </summary>
public sealed class DateParserTests
{
    /// <summary>
    /// Проверяет полные форматы дат, включая прошедшие и високосные даты.
    /// </summary>
    [Theory]
    [InlineData("18.09.2026", 2026, 9, 18)]
    [InlineData("8.9.2026", 2026, 9, 8)]
    [InlineData("20.02.26", 2026, 2, 20)]
    [InlineData("2026.12.28", 2026, 12, 28)]
    [InlineData("29.02.2024", 2024, 2, 29)]
    [InlineData("18.09.2020", 2020, 9, 18)]
    [InlineData(" 18.09.2026 ", 2026, 9, 18)]
    public void ParseSingleDate_ExplicitFormats_ReturnsExpectedDate(
        string input, int year, int month, int day)
    {
        DateTime result = DateNote.ParseSingleDate(input);

        Assert.Equal(new DateTime(year, month, day), result);
    }

    /// <summary>
    /// Проверяет выбор дня и месяца в текущем году для будущей даты.
    /// </summary>
    [Fact]
    public void ParseSingleDate_FutureDayAndMonth_ReturnsTomorrow()
    {
        DateTime tomorrow = DateTime.Today.AddDays(1);
        string input = tomorrow.ToString("dd.MM", CultureInfo.InvariantCulture);

        Assert.Equal(tomorrow, DateNote.ParseSingleDate(input));
    }

    /// <summary>
    /// Проверяет перенос прошедшего дня и месяца на следующий год.
    /// </summary>
    [Fact]
    public void ParseSingleDate_PastDayAndMonth_MovesToNextYear()
    {
        DateTime today = DateTime.Today;
        DateTime yesterday = today.AddDays(-1);
        DateTime expected = new(today.Year, yesterday.Month, yesterday.Day);
        if (expected < today)
            expected = expected.AddYears(1);

        string input = yesterday.ToString("dd.MM", CultureInfo.InvariantCulture);

        Assert.Equal(expected, DateNote.ParseSingleDate(input));
    }

    /// <summary>
    /// Проверяет выбор дня месяца для завтрашней даты.
    /// </summary>
    [Fact]
    public void ParseSingleDate_TomorrowsDayOfMonth_ReturnsTomorrow()
    {
        DateTime tomorrow = DateTime.Today.AddDays(1);
        string input = tomorrow.Day.ToString(CultureInfo.InvariantCulture);

        Assert.Equal(tomorrow, DateNote.ParseSingleDate(input));
    }

    /// <summary>
    /// Проверяет перенос первого числа на следующий месяц после его прохождения.
    /// </summary>
    [Fact]
    public void ParseSingleDate_FirstDayOfMonth_MovesToNextMonthWhenNeeded()
    {
        DateTime today = DateTime.Today;
        DateTime expected = new(today.Year, today.Month, 1);
        if (expected < today)
            expected = expected.AddMonths(1);

        Assert.Equal(expected, DateNote.ParseSingleDate("1"));
    }

    /// <summary>
    /// Проверяет полные, сокращённые и слегка ошибочные написания дней недели.
    /// </summary>
    [Theory]
    [InlineData("понедельник", DayOfWeek.Monday)]
    [InlineData("пн", DayOfWeek.Monday)]
    [InlineData("вторник", DayOfWeek.Tuesday)]
    [InlineData("ВТ", DayOfWeek.Tuesday)]
    [InlineData("среда", DayOfWeek.Wednesday)]
    [InlineData("ср", DayOfWeek.Wednesday)]
    [InlineData("четверг", DayOfWeek.Thursday)]
    [InlineData("чт", DayOfWeek.Thursday)]
    [InlineData("пятница", DayOfWeek.Friday)]
    [InlineData("пт", DayOfWeek.Friday)]
    [InlineData("суббота", DayOfWeek.Saturday)]
    [InlineData("сб", DayOfWeek.Saturday)]
    [InlineData("воскресенье", DayOfWeek.Sunday)]
    [InlineData("вс", DayOfWeek.Sunday)]
    [InlineData("понедельни", DayOfWeek.Monday)]
    [InlineData("суббот", DayOfWeek.Saturday)]
    public void ParseSingleDate_DayOfWeekVariants_ReturnsNearestOccurrence(
        string input, DayOfWeek expectedDay)
    {
        DateTime expected = DateTime.Today;
        while (expected.DayOfWeek != expectedDay)
            expected = expected.AddDays(1);

        Assert.Equal(expected, DateNote.ParseSingleDate(input));
    }

    /// <summary>
    /// Фиксирует текущее поведение: совпадающий день недели означает сегодня.
    /// </summary>
    [Fact]
    public void ParseSingleDate_CurrentDayOfWeek_ReturnsToday()
    {
        DateTime today = DateTime.Today;
        string input = today.ToString("dddd", CultureInfo.GetCultureInfo("ru-RU"));

        Assert.Equal(today, DateNote.ParseSingleDate(input));
    }

    /// <summary>
    /// Проверяет полные и сокращённые названия месяцев с переходом на следующий год.
    /// </summary>
    [Theory]
    [InlineData("16 января", 1, 16)]
    [InlineData("23 июл", 7, 23)]
    public void ParseSingleDate_DayAndMonthName_ReturnsNearestOccurrence(
        string input, int month, int day)
    {
        DateTime today = DateTime.Today;
        DateTime expected = new(today.Year, month, day);
        if (expected < today)
            expected = expected.AddYears(1);

        Assert.Equal(expected, DateNote.ParseSingleDate(input));
    }

    /// <summary>
    /// Проверяет ошибки для нераспознанных дат и невозможных относительных дат.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("не дата")]
    [InlineData("32.01")]
    [InlineData("30.02.26")]
    public void ParseSingleDate_UnrecognizedOrInvalidRelativeDate_ThrowsArgumentException(string input)
    {
        Assert.ThrowsAny<ArgumentException>(() => DateNote.ParseSingleDate(input));
    }

    /// <summary>
    /// Проверяет ошибки для невозможных полных дат.
    /// </summary>
    [Theory]
    [InlineData("32.01.2026")]
    [InlineData("2026.13.01")]
    public void ParseSingleDate_InvalidExplicitDate_ThrowsFormatException(string input)
    {
        Assert.Throws<FormatException>(() => DateNote.ParseSingleDate(input));
    }
}
