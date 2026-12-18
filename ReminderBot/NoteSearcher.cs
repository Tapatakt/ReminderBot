using System.Text.RegularExpressions;

namespace ReminderBot;

/// <summary>
/// Выполняет поиск заметок по одиночным датам и диапазонам.
/// </summary>
internal static partial class NoteSearcher
{
    /// <summary>
    /// Находит заметки чата по тексту команды /get.
    /// </summary>
    internal static List<DateNote> FindNotes(
        List<DateNote> notes,
        string queryMessage,
        long chatId,
        DateTime? fromDate = null,
        TimeProvider? timeProvider = null)
    {
        TimeProvider clock = timeProvider ?? TimeProvider.System;
        Match match = RegexGet().Match(queryMessage.Trim());
        if (!match.Success)
            return [];

        string query = match.Groups[1].Value.Trim();
        Match openEndMatch = RegexOpenEndRange().Match(query);
        if (openEndMatch.Success)
        {
            DateTime startDate = DateParser.ParseDate(
                openEndMatch.Groups[1].Value.Trim(), clock);
            return FilterAndSort(notes, chatId, startDate, endDate: null);
        }

        Match openStartMatch = RegexOpenStartRange().Match(query);
        if (openStartMatch.Success)
        {
            DateTime endDate = DateParser.ParseDate(openStartMatch.Groups[1].Value.Trim(), clock);
            DateTime startDate = fromDate ?? clock.GetLocalNow().Date;
            return FilterAndSort(notes, chatId, startDate, endDate);
        }

        Match rangeMatch = RegexRange().Match(query);
        if (rangeMatch.Success)
        {
            DateTime startDate = DateParser.ParseDate(rangeMatch.Groups[1].Value.Trim(), clock);
            DateTime endDate = DateParser.ParseDate(
                rangeMatch.Groups[2].Value.Trim(), clock, referenceDate: startDate);
            return FilterAndSort(notes, chatId, startDate, endDate);
        }

        DateTime targetDate = DateParser.ParseDate(query, clock);
        return FilterAndSort(notes, chatId, targetDate, targetDate);
    }

    /// <summary>
    /// Фильтрует заметки по чату и границам и сортирует результат.
    /// </summary>
    private static List<DateNote> FilterAndSort(
        List<DateNote> notes, long chatId, DateTime startDate, DateTime? endDate)
        => [.. notes
            .Where(n => n.ChatId == chatId
                && n.Date.Date >= startDate.Date
                && (!endDate.HasValue || n.Date.Date <= endDate.Value.Date))
            .OrderBy(n => n.Date.Date)
            .ThenBy(n => n.CreatedAt)];

    [GeneratedRegex(@"^/get\s+(.+)$", RegexOptions.IgnoreCase, "ru-RU")]
    private static partial Regex RegexGet();
    [GeneratedRegex(@"^(.+?)\s*-\s*(.+)$")]
    private static partial Regex RegexRange();
    [GeneratedRegex(@"^(.+?)\s*-\s*$")]
    private static partial Regex RegexOpenEndRange();
    [GeneratedRegex(@"^-\s*(.+)$")]
    private static partial Regex RegexOpenStartRange();
}
