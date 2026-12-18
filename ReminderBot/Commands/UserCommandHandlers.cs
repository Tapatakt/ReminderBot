namespace ReminderBot;

/// <summary>
/// Обработчики команд, доступных в разрешённых чатах.
/// </summary>
internal sealed class UserCommandHandlers
{
    private readonly NotesService _notesService;
    private readonly ICommandRuntime _runtime;

    /// <summary>
    /// Создаёт обработчики с сервисом заметок и инфраструктурой бота.
    /// </summary>
    public UserCommandHandlers(NotesService notesService, ICommandRuntime runtime)
    {
        _notesService = notesService;
        _runtime = runtime;
    }

    /// <summary>
    /// Отвечает pong и показывает идентификатор чата.
    /// </summary>
    internal async Task Ping(long chatId, string args)
        => await _runtime.SendAsync(chatId, $"pong! chatId: {chatId}");

    /// <summary>
    /// Добавляет заметку и отправляет диагностический отчёт при ошибке.
    /// </summary>
    internal Task Add(long chatId, string args)
        => ExecuteWithErrorReport(chatId, () => AddCore(chatId, args));

    /// <summary>
    /// Возвращает заметки по запросу и отправляет отчёт при ошибке.
    /// </summary>
    internal Task Get(long chatId, string args)
        => ExecuteWithErrorReport(chatId, () => GetCore(chatId, args));

    /// <summary>
    /// Возвращает все текущие и будущие заметки чата.
    /// </summary>
    internal async Task GetAll(long chatId, string args)
    {
        List<DateNote> notes = await _notesService.GetAllAsync(chatId, _runtime.CancellationToken);
        await SendNotesOrEmpty(chatId, notes);
    }

    /// <summary>
    /// Удаляет заметку по дате и номеру.
    /// </summary>
    internal async Task Remove(long chatId, string args)
    {
        string[] parts = args.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2)
        {
            await _runtime.SendAsync(chatId,
                "❌ Укажите дату и номер: /remove <дата> <номер>\nПример: /remove 15.02 2");
            return;
        }
        string dateStr = string.Join(' ', parts[..^1]);
        if (!int.TryParse(parts[^1], out int number) || number < 1)
        {
            await _runtime.SendAsync(chatId, "❌ Номер должен быть положительным числом");
            return;
        }

        DateTime targetDate;
        try
        {
            targetDate = DateParser.ParseSingleDate(dateStr, _runtime.TimeProvider);
        }
        catch (Exception ex)
        {
            await _runtime.SendAsync(chatId, $"❌ Ошибка парсинга даты: {ex.Message}");
            return;
        }

        NoteRemovalResult result = await _notesService.RemoveAsync(
            chatId, targetDate, number, _runtime.CancellationToken);
        await _runtime.SendAsync(chatId, result.RemovedNote is null
            ? $"❌ На {targetDate:dd.MM.yyyy} найдено только {result.NotesOnDateCount} заметок"
            : $"✅ Заметка \"{result.RemovedNote.Text}\" удалена");
    }

    /// <summary>
    /// Удаляет отслеживаемые сообщения текущей сессии.
    /// </summary>
    internal async Task Clean(long chatId, string args)
    {
        CleanMessagesResult result = await _runtime.CleanMessagesAsync(chatId);
        if (!result.HadMessages)
        {
            await _runtime.SendAsync(chatId,
                "ℹ️ Нет сообщений для удаления (бот не отслеживает сообщения старше текущей сессии)");
            return;
        }
        await _runtime.SendDirectAsync(chatId,
            $"🧹 Удалено {result.DeletedCount} сообщений" +
            (result.FailedCount > 0 ? $", не удалось: {result.FailedCount}" : ""));
    }

    /// <summary>
    /// Отправляет пользовательскую справку.
    /// </summary>
    internal async Task Help(long chatId, string args)
        => await _runtime.SendAsync(chatId, HelpTextProvider.User());

    /// <summary>
    /// Добавляет заметку в сервис.
    /// </summary>
    private async Task AddCore(long chatId, string args)
    {
        DateNote note = await _notesService.AddFromCommandAsync(
            $"/add {args}", chatId, _runtime.CancellationToken);
        await _runtime.SendAsync(chatId, $"✅ Заметка сохранена на {note.Date:dd.MM.yyyy}");
    }

    /// <summary>
    /// Выполняет поиск заметок в сервисе.
    /// </summary>
    private async Task GetCore(long chatId, string args)
    {
        List<DateNote> notes = await _notesService.FindByCommandAsync(
            $"/get {args}", chatId, _runtime.CancellationToken);
        await SendNotesOrEmpty(chatId, notes);
    }

    /// <summary>
    /// Форматирует список или сообщает об отсутствии заметок.
    /// </summary>
    private async Task SendNotesOrEmpty(long chatId, List<DateNote> notes)
        => await _runtime.SendAsync(chatId,
            notes.Count == 0 ? "🔍 Заметки не найдены" : NotesFormatter.FormatNumberedNotes(notes));

    /// <summary>
    /// Превращает исключение команды в сообщение и txt-отчёт.
    /// </summary>
    private async Task ExecuteWithErrorReport(long chatId, Func<Task> action)
    {
        try { await action(); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await _runtime.SendErrorReportAsync(chatId, ex);
        }
    }
}
