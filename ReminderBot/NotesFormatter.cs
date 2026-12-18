using System.Text;

namespace ReminderBot;

/// <summary>
/// Форматирует списки заметок для ответов пользователю.
/// </summary>
internal static class NotesFormatter
{
    /// <summary>
    /// Группирует заметки по датам и нумерует их внутри каждой даты.
    /// </summary>
    internal static string FormatNumberedNotes(IEnumerable<DateNote> notes)
    {
        StringBuilder response = new();
        DateTime lastDate = DateTime.MinValue;
        int number = 1;
        foreach (DateNote note in notes)
        {
            if (note.Date != lastDate)
            {
                response.AppendLine($"📅 {note.Date:dd.MM.yyyy} ({note.DayName()})");
                lastDate = note.Date;
                number = 1;
            }
            response.AppendLine($"{number}. {note.Text}");
            number++;
        }
        return response.ToString();
    }
}
