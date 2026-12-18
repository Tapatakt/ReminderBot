namespace ReminderBot;

/// <summary>
/// Результат удаления заметки по номеру на указанную дату.
/// </summary>
internal readonly record struct NoteRemovalResult(int NotesOnDateCount, DateNote? RemovedNote);
