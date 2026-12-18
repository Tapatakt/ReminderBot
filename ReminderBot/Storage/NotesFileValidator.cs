namespace ReminderBot;

/// <summary>
/// Проверяет структуру и содержимое файла, загружаемого через /upload.
/// </summary>
internal static class NotesFileValidator
{
    /// <summary>
    /// Проверяет заголовок, список чатов и каждую строку заметки.
    /// </summary>
    internal static async Task<NotesFileValidationResult> ValidateAsync(string filePath)
    {
        try
        {
            string[] lines = await File.ReadAllLinesAsync(filePath);
            if (lines.Length == 0)
                return NotesFileValidationResult.Fail("Файл пуст");
            if (!lines[0].StartsWith(AllowedChatsHeaderParser.Prefix))
                return NotesFileValidationResult.Fail(
                    $"Первая строка должна содержать {AllowedChatsHeaderParser.Prefix}");

            NotesFileValidationResult? headerError = ValidateHeader(lines[0]);
            if (headerError.HasValue)
                return headerError.Value;

            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line))
                    continue;
                try
                {
                    _ = DateNoteFileSerializer.Deserialize(line);
                }
                catch (Exception ex)
                {
                    return NotesFileValidationResult.Fail($"Ошибка в строке {i + 1}: {ex.Message}");
                }
            }
            return NotesFileValidationResult.Success();
        }
        catch (Exception ex)
        {
            return NotesFileValidationResult.Fail($"Ошибка чтения файла: {ex.Message}");
        }
    }

    /// <summary>
    /// Проверяет идентификаторы чатов в первой строке.
    /// </summary>
    private static NotesFileValidationResult? ValidateHeader(string headerLine)
    {
        try
        {
            foreach (long _ in AllowedChatsHeaderParser.Parse(headerLine)) { }
            return null;
        }
        catch (Exception ex) when (ex is FormatException or OverflowException)
        {
            return NotesFileValidationResult.Fail(
                $"Ошибка в списке разрешённых чатов: {ex.Message}");
        }
    }
}
