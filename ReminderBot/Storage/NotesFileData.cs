namespace ReminderBot;

/// <summary>
/// Данные, загруженные из файла заметок.
/// </summary>
internal sealed class NotesFileData
{
    /// <summary>
    /// Создаёт набор заметок и разрешённых чатов.
    /// </summary>
    public NotesFileData(List<DateNote> notes, HashSet<long> allowedChatIds)
    {
        Notes = notes;
        AllowedChatIds = allowedChatIds;
    }

    /// <summary>
    /// Заметки всех чатов.
    /// </summary>
    public List<DateNote> Notes { get; }

    /// <summary>
    /// Разрешённые идентификаторы чатов.
    /// </summary>
    public HashSet<long> AllowedChatIds { get; }
}
