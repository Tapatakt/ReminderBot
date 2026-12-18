using System.Globalization;
using System.Text.RegularExpressions;

namespace ReminderBot;

/// <summary>
/// Преобразует заметки в строки файла notes.txt и обратно.
/// </summary>
internal static partial class DateNoteFileSerializer
{
    /// <summary>
    /// Восстанавливает заметку из файловой строки.
    /// </summary>
    internal static DateNote Deserialize(string lineFromFile)
    {
        string message = lineFromFile.Trim();
        Match match = RegexFromFile().Match(message);
        if (!match.Success)
            throw new ArgumentException("Неверный формат строки файла");

        DateTime date = DateTime.ParseExact(
            match.Groups[1].Value, "dd.MM.yyyy", CultureInfo.InvariantCulture);
        string text = match.Groups[2].Value.Trim().Replace("\\n", "\n");
        DateTime createdAt = DateTime.ParseExact(
            match.Groups[3].Value, "dd.MM.yyyy", CultureInfo.InvariantCulture);
        string chatIdStr = match.Groups[4].Value.Trim();
        if (string.IsNullOrEmpty(chatIdStr))
            throw new ArgumentException("Неверный формат строки файла: отсутствует chat_id");
        return new DateNote(date, text, createdAt, long.Parse(chatIdStr));
    }

    /// <summary>
    /// Преобразует заметку в одну строку файла, экранируя переносы текста.
    /// </summary>
    internal static string Serialize(DateNote note)
    {
        string safeText = note.Text.Replace("\n", "\\n").Replace("\r", "");
        return $"{note.Date:dd.MM.yyyy}: {safeText} (от {note.CreatedAt:dd.MM.yyyy}) [#{note.ChatId}]";
    }

    [GeneratedRegex(@"^(\d{2}\.\d{2}\.\d{4}):\s*(.+?)\s*\(от\s+(\d{2}\.\d{2}\.\d{4})\)\s*\[#(-?\d+)\]$")]
    private static partial Regex RegexFromFile();
}
