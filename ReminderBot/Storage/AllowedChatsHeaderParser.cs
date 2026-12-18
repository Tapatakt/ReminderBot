namespace ReminderBot;

/// <summary>
/// Разбирает заголовок со списком разрешённых чатов.
/// </summary>
internal static class AllowedChatsHeaderParser
{
    /// <summary>
    /// Обязательный префикс первой строки файла.
    /// </summary>
    internal const string Prefix = "#allowed_chats:";

    /// <summary>
    /// Преобразует значения заголовка в идентификаторы Int64.
    /// </summary>
    internal static IEnumerable<long> Parse(string headerLine)
    {
        string chatsPart = headerLine[Prefix.Length..].Trim();
        return chatsPart
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => long.Parse(s.Trim()));
    }
}
