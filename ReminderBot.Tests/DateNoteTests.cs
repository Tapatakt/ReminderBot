namespace ReminderBot.Tests;

/// <summary>
/// Тесты создания и преобразования заметок с датами.
/// </summary>
public sealed class DateNoteTests
{
    /// <summary>
    /// Проверяет создание заметки из команды с полной датой.
    /// </summary>
    [Fact]
    public void Constructor_AddCommandWithFullDate_CreatesNote()
    {
        DateNote note = DateNoteFactory.FromAddCommand(
            "/add 18.09.2026: Встреча с клиентом", chatId: 42, timeProvider: TimeProvider.System);

        Assert.Equal(new DateTime(2026, 9, 18), note.Date);
        Assert.Equal("Встреча с клиентом", note.Text);
        Assert.Equal(42, note.ChatId);
    }
}
