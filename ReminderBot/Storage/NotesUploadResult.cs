namespace ReminderBot;

/// <summary>
/// Результат замены базы через /upload.
/// </summary>
internal readonly record struct NotesUploadResult(
    bool IsValid, string ErrorMessage, int NotesCount, int AllowedChatCount)
{
    /// <summary>
    /// Создаёт результат отклонённого файла.
    /// </summary>
    internal static NotesUploadResult Failure(string errorMessage)
        => new(false, errorMessage, 0, 0);
}
