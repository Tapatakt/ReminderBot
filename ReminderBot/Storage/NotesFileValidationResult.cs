namespace ReminderBot;

/// <summary>
/// Результат проверки загружаемого файла заметок.
/// </summary>
internal readonly record struct NotesFileValidationResult(bool IsValid, string ErrorMessage)
{
    /// <summary>
    /// Создаёт успешный результат.
    /// </summary>
    public static NotesFileValidationResult Success() => new(true, string.Empty);

    /// <summary>
    /// Создаёт результат с описанием ошибки.
    /// </summary>
    public static NotesFileValidationResult Fail(string message) => new(false, message);
}
