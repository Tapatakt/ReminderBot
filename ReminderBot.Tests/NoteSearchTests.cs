namespace ReminderBot.Tests;

/// <summary>
/// Тесты поиска заметок по одиночным датам и диапазонам.
/// </summary>
public sealed class NoteSearchTests
{
    /// <summary>
    /// Проверяет фильтрацию по дате и чату с сортировкой по времени создания.
    /// </summary>
    [Fact]
    public void FindNotes_SingleDate_ReturnsMatchingChatOrderedByCreation()
    {
        List<DateNote> notes =
        [
            Note("10.01.2026", "Поздняя", createdAt: "03.01.2026"),
            Note("11.01.2026", "Другая дата"),
            Note("10.01.2026", "Другой чат", chatId: 2),
            Note("10.01.2026", "Ранняя", createdAt: "02.01.2026")
        ];

        List<DateNote> found = NoteSearcher.FindNotes(notes, "/get 10.01.2026", chatId: 1);

        Assert.Equal(["Ранняя", "Поздняя"], Texts(found));
    }

    /// <summary>
    /// Проверяет включительные границы закрытого диапазона и сортировку по датам.
    /// </summary>
    [Fact]
    public void FindNotes_ClosedRange_IncludesBoundariesAndSortsByDate()
    {
        List<DateNote> notes =
        [
            Note("20.01.2026", "Конец"),
            Note("09.01.2026", "До диапазона"),
            Note("15.01.2026", "Середина"),
            Note("10.01.2026", "Начало"),
            Note("21.01.2026", "После диапазона")
        ];

        List<DateNote> found = NoteSearcher.FindNotes(
            notes, "/get 10.01.2026-20.01.2026", chatId: 1);

        Assert.Equal(["Начало", "Середина", "Конец"], Texts(found));
    }

    /// <summary>
    /// Проверяет закрытый диапазон с относительным концом через Новый год.
    /// </summary>
    [Fact]
    public void FindNotes_RangeAcrossNewYear_ResolvesEndRelativeToStart()
    {
        List<DateNote> notes =
        [
            Note("29.12.2026", "До диапазона"),
            Note("30.12.2026", "Начало"),
            Note("01.01.2027", "Новый год"),
            Note("02.01.2027", "Конец"),
            Note("03.01.2027", "После диапазона")
        ];

        List<DateNote> found = NoteSearcher.FindNotes(notes, "/get 30.12.2026-2.01", chatId: 1);

        Assert.Equal(["Начало", "Новый год", "Конец"], Texts(found));
    }

    /// <summary>
    /// Проверяет включительный диапазон от даты без верхней границы.
    /// </summary>
    [Fact]
    public void FindNotes_OpenEndRange_ReturnsNotesFromStartDate()
    {
        List<DateNote> notes =
        [
            Note("21.01.2026", "Позже"),
            Note("14.01.2026", "Раньше"),
            Note("15.01.2026", "Граница"),
            Note("21.01.2026", "Другой чат", chatId: 2)
        ];

        List<DateNote> found = NoteSearcher.FindNotes(notes, "/get 15.01.2026-", chatId: 1);

        Assert.Equal(["Граница", "Позже"], Texts(found));
    }

    /// <summary>
    /// Проверяет включительный диапазон от переданной даты до указанной границы.
    /// </summary>
    [Fact]
    public void FindNotes_OpenStartRange_UsesProvidedStartDate()
    {
        List<DateNote> notes =
        [
            Note("09.01.2026", "Раньше"),
            Note("10.01.2026", "Начало"),
            Note("15.01.2026", "Середина"),
            Note("20.01.2026", "Конец"),
            Note("21.01.2026", "Позже")
        ];

        List<DateNote> found = NoteSearcher.FindNotes(
            notes, "/get -20.01.2026", chatId: 1, fromDate: new DateTime(2026, 1, 10));

        Assert.Equal(["Начало", "Середина", "Конец"], Texts(found));
    }

    /// <summary>
    /// Проверяет применение строго будущего дня недели к концу диапазона.
    /// </summary>
    [Fact]
    public void FindNotes_EndWithSameWeekdayAsStart_UsesNextWeek()
    {
        List<DateNote> notes =
        [
            Note("18.12.2026", "Начало"),
            Note("24.12.2026", "Внутри"),
            Note("25.12.2026", "Следующая пятница"),
            Note("26.12.2026", "После диапазона")
        ];

        List<DateNote> found = NoteSearcher.FindNotes(notes, "/get 18.12.2026-пятница", chatId: 1);

        Assert.Equal(["Начало", "Внутри", "Следующая пятница"], Texts(found));
    }

    /// <summary>
    /// Проверяет, что диапазон с концом раньше начала ничего не возвращает.
    /// </summary>
    [Fact]
    public void FindNotes_ReversedExplicitRange_ReturnsEmptyList()
    {
        List<DateNote> notes = [Note("15.01.2026", "Заметка")];

        List<DateNote> found = NoteSearcher.FindNotes(
            notes, "/get 20.01.2026-10.01.2026", chatId: 1);

        Assert.Empty(found);
    }

    /// <summary>
    /// Проверяет, что строки без корректной команды поиска ничего не возвращают.
    /// </summary>
    [Theory]
    [InlineData("/get")]
    [InlineData("/getall")]
    [InlineData("без команды")]
    public void FindNotes_InvalidQuery_ReturnsEmptyList(string query)
    {
        List<DateNote> notes = [Note("15.01.2026", "Заметка")];

        Assert.Empty(NoteSearcher.FindNotes(notes, query, chatId: 1));
    }

    /// <summary>
    /// Создаёт заметку через её файловое представление.
    /// </summary>
    private static DateNote Note(
        string date, string text, long chatId = 1, string createdAt = "01.01.2026")
        => DateNoteFileSerializer.Deserialize($"{date}: {text} (от {createdAt}) [#{chatId}]");

    /// <summary>
    /// Возвращает тексты заметок для компактных проверок порядка.
    /// </summary>
    private static string[] Texts(IEnumerable<DateNote> notes)
        => [.. notes.Select(note => note.Text)];
}
