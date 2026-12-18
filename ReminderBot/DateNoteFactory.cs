using System.Text.RegularExpressions;

namespace ReminderBot;

/// <summary>
/// Создаёт заметки из пользовательских команд.
/// </summary>
internal static partial class DateNoteFactory
{
    /// <summary>
    /// Создаёт заметку из команды /add, используя переданные часы.
    /// </summary>
    internal static DateNote FromAddCommand(string message, long chatId, TimeProvider timeProvider)
    {
        message = message.Trim();
        Match match = RegexAdd().Match(message);
        if (!match.Success)
            throw new ArgumentException("Неверный формат сообщения. Ожидается: /add <дата>: <текст>");

        string dateStr = match.Groups[1].Value.Trim();
        DateTime date = DateParser.ParseSingleDate(dateStr, timeProvider);
        string text = match.Groups[2].Value.Trim();
        DateTime createdAt = timeProvider.GetLocalNow().DateTime;
        return new DateNote(date, text, createdAt, chatId);
    }

    [GeneratedRegex(@"^/add\s+(.+?):\s*(.+)$", RegexOptions.IgnoreCase, "ru-RU")]
    private static partial Regex RegexAdd();
}
