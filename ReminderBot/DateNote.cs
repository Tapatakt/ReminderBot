using System.Globalization;

namespace ReminderBot;

/// <summary>
/// Заметка, привязанная к календарной дате и чату Telegram.
/// </summary>
public class DateNote
{
    /// <summary>
    /// Создаёт заметку с полностью определёнными данными.
    /// </summary>
    public DateNote(DateTime date, string text, DateTime createdAt, long chatId)
    {
        Date = date;
        Text = text;
        CreatedAt = createdAt;
        ChatId = chatId;
    }

    /// <summary>
    /// Дата, на которую назначена заметка.
    /// </summary>
    public DateTime Date { get; }

    /// <summary>
    /// Пользовательский текст заметки.
    /// </summary>
    public string Text { get; }

    /// <summary>
    /// Дата и время создания заметки.
    /// </summary>
    public DateTime CreatedAt { get; }

    /// <summary>
    /// Идентификатор чата, которому принадлежит заметка.
    /// </summary>
    public long ChatId { get; }

    /// <summary>
    /// Возвращает русское название дня недели заметки.
    /// </summary>
    public string DayName() => Date.ToString("dddd", CultureInfo.GetCultureInfo("ru-RU"));
}
