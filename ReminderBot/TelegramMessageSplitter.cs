using System.Text;

namespace ReminderBot;

/// <summary>
/// Делит текст на части, не превышающие лимит сообщения Telegram.
/// </summary>
internal static class TelegramMessageSplitter
{
    /// <summary>
    /// Максимальная длина текстового сообщения Telegram.
    /// </summary>
    internal const int MaxMessageLength = 4096;

    /// <summary>
    /// Делит текст по строкам, а слишком длинные строки — по безопасным позициям.
    /// </summary>
    internal static IReadOnlyList<string> Split(string text, int maxLength = MaxMessageLength)
    {
        if (maxLength <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxLength));
        if (text.Length == 0)
            return [];

        List<string> result = [];
        StringBuilder current = new();
        string[] lines = text.Split('\n');

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i] + (i < lines.Length - 1 ? "\n" : string.Empty);
            if (current.Length > 0 && current.Length + line.Length > maxLength)
            {
                result.Add(current.ToString());
                current.Clear();
            }

            if (line.Length > maxLength)
                result.AddRange(SplitLongLine(line, maxLength));
            else
                current.Append(line);
        }

        if (current.Length > 0)
            result.Add(current.ToString());
        return result;
    }

    /// <summary>
    /// Делит строку, которая сама превышает максимальную длину.
    /// </summary>
    private static IEnumerable<string> SplitLongLine(string line, int maxLength)
    {
        for (int start = 0; start < line.Length;)
        {
            int end = Math.Min(start + maxLength, line.Length);
            end = FindSafeEnd(line, start, end);
            yield return line[start..end];
            start = end;
        }
    }

    /// <summary>
    /// Не разрывает эмодзи, HTML-теги и HTML-сущности на границе части.
    /// </summary>
    private static int FindSafeEnd(string text, int start, int end)
    {
        if (end == text.Length)
            return end;

        int originalEnd = end;
        if (char.IsHighSurrogate(text[end - 1]) && char.IsLowSurrogate(text[end]))
            end--;

        end = MoveOutsideMarkup(text, start, end, '<', '>');
        end = MoveOutsideMarkup(text, start, end, '&', ';');
        return end > start ? end : originalEnd;
    }

    /// <summary>
    /// Переносит границу перед незакрытой парой символов разметки.
    /// </summary>
    private static int MoveOutsideMarkup(
        string text, int start, int end, char opening, char closing)
    {
        int lastOpening = text.LastIndexOf(opening, end - 1, end - start);
        int lastClosing = text.LastIndexOf(closing, end - 1, end - start);
        return lastOpening >= start && lastOpening > lastClosing ? lastOpening : end;
    }
}
