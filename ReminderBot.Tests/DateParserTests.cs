namespace ReminderBot.Tests;

/// <summary>
/// Тесты поведения парсера дат.
/// </summary>
public sealed class DateParserTests
{
    /// <summary>
    /// Фиксированное опорное время: пятница, 18 декабря 2026 года.
    /// </summary>
    private static readonly DateTime ReferenceNow = new(2026, 12, 18, 15, 30, 0);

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
        DateTime result = ParseAt(input);

        Assert.Equal(new DateTime(year, month, day), result);
    }

    /// <summary>
    /// Проверяет выбор дня и месяца, включая переход через Новый год.
    /// </summary>
    [Theory]
    [InlineData("19.12", 2026, 12, 19)]
    [InlineData("18.12", 2026, 12, 18)]
    [InlineData("17.12", 2027, 12, 17)]
    [InlineData("01.01", 2027, 1, 1)]
    public void ParseSingleDate_DayAndMonth_ReturnsNearestOccurrence(
        string input, int year, int month, int day)
    {
        Assert.Equal(new DateTime(year, month, day), ParseAt(input));
    }

    /// <summary>
    /// Проверяет поиск ближайшего допустимого 29 февраля в обоих относительных форматах.
    /// </summary>
    [Theory]
    [InlineData("29.02", 2024, 3, 1, 2028, 2, 29)]
    [InlineData("29 февраля", 2024, 3, 1, 2028, 2, 29)]
    [InlineData("29.02", 2025, 1, 1, 2028, 2, 29)]
    [InlineData("29.02", 2024, 2, 28, 2024, 2, 29)]
    [InlineData("29.02", 2024, 2, 29, 2024, 2, 29)]
    public void ParseSingleDate_RelativeLeapDay_ReturnsNearestValidDate(
        string input,
        int nowYear, int nowMonth, int nowDay,
        int expectedYear, int expectedMonth, int expectedDay)
    {
        DateTime now = new(nowYear, nowMonth, nowDay);
        DateTime expected = new(expectedYear, expectedMonth, expectedDay);

        Assert.Equal(expected, ParseAt(input, now));
    }

    /// <summary>
    /// Проверяет выбор дня месяца, включая переход на следующий месяц и год.
    /// </summary>
    [Theory]
    [InlineData("19", 2026, 12, 19)]
    [InlineData("18", 2026, 12, 18)]
    [InlineData("17", 2027, 1, 17)]
    [InlineData("1", 2027, 1, 1)]
    public void ParseSingleDate_DayOfMonth_ReturnsNearestOccurrence(
        string input, int year, int month, int day)
    {
        Assert.Equal(new DateTime(year, month, day), ParseAt(input));
    }

    /// <summary>
    /// Проверяет пропуск месяцев, в которых отсутствует запрошенное число.
    /// </summary>
    [Fact]
    public void ParseSingleDate_DayMissingFromCurrentMonth_ReturnsNextValidMonth()
    {
        DateTime now = new(2026, 2, 20);

        Assert.Equal(new DateTime(2026, 3, 31), ParseAt("31", now));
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
    public void ParseSingleDate_DayOfWeekVariants_ReturnsNearestFutureOccurrence(
        string input, DayOfWeek expectedDay)
    {
        DateTime expected = ReferenceNow.Date.AddDays(1);
        while (expected.DayOfWeek != expectedDay)
            expected = expected.AddDays(1);

        Assert.Equal(expected, ParseAt(input));
    }

    /// <summary>
    /// Проверяет, что совпадающий день недели выбирается через неделю.
    /// </summary>
    [Fact]
    public void ParseSingleDate_CurrentDayOfWeek_ReturnsSameDayNextWeek()
    {
        Assert.Equal(ReferenceNow.Date.AddDays(7), ParseAt("пятница"));
    }

    /// <summary>
    /// Проверяет полные и сокращённые названия месяцев с переходом на следующий год.
    /// </summary>
    [Theory]
    [InlineData("16 января", 2027, 1, 16)]
    [InlineData("23 июл", 2027, 7, 23)]
    [InlineData("18 декабря", 2026, 12, 18)]
    [InlineData("19 декабря", 2026, 12, 19)]
    public void ParseSingleDate_DayAndMonthName_ReturnsNearestOccurrence(
        string input, int year, int month, int day)
    {
        Assert.Equal(new DateTime(year, month, day), ParseAt(input));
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
        Assert.ThrowsAny<ArgumentException>(() => ParseAt(input));
    }

    /// <summary>
    /// Проверяет ошибки для невозможных полных дат.
    /// </summary>
    [Theory]
    [InlineData("32.01.2026")]
    [InlineData("2026.13.01")]
    public void ParseSingleDate_InvalidExplicitDate_ThrowsFormatException(string input)
    {
        Assert.Throws<FormatException>(() => ParseAt(input));
    }

    /// <summary>
    /// Разбирает дату относительно общего фиксированного времени.
    /// </summary>
    private static DateTime ParseAt(string input) => ParseAt(input, ReferenceNow);

    /// <summary>
    /// Явно оборачивает заданное время в провайдер и разбирает дату.
    /// </summary>
    private static DateTime ParseAt(string input, DateTime now)
        => DateParser.ParseSingleDate(input, new FixedTimeProvider(now));
}
