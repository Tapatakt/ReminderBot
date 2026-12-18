namespace ReminderBot;

/// <summary>
/// Количество удалённых и неудачно обработанных сообщений команды /clean.
/// </summary>
internal readonly record struct CleanMessagesResult(int DeletedCount, int FailedCount, bool HadMessages);
