namespace ReminderBot;

/// <summary>
/// Хранит состояние заметок и выполняет операции с ними под общей блокировкой.
/// </summary>
internal sealed class NotesService
{
    private readonly FileNotesRepository _repository;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _fileSemaphore = new(1, 1);
    private readonly object _chatLock = new();
    private List<DateNote> _notes;
    private HashSet<long> _allowedChatIds;

    /// <summary>
    /// Загружает состояние из файла при создании сервиса.
    /// </summary>
    public NotesService(string filePath, TimeProvider timeProvider)
    {
        _repository = new FileNotesRepository(filePath);
        _timeProvider = timeProvider;
        NotesFileData data = _repository.Load();
        _notes = data.Notes;
        _allowedChatIds = data.AllowedChatIds;
    }

    /// <summary>
    /// Путь к файлу заметок.
    /// </summary>
    internal string FilePath => _repository.FilePath;

    /// <summary>
    /// Текущее количество заметок; вызывается под файловым семафором.
    /// </summary>
    internal int NotesCount => _notes.Count;

    /// <summary>
    /// Текущее количество разрешённых чатов.
    /// </summary>
    internal int AllowedChatCount
    {
        get { lock (_chatLock) return _allowedChatIds.Count; }
    }

    /// <summary>
    /// Проверяет доступ чата к пользовательским командам.
    /// </summary>
    internal bool IsChatAllowed(long chatId)
    {
        lock (_chatLock)
            return _allowedChatIds.Contains(chatId);
    }

    /// <summary>
    /// Добавляет заметку из команды и сохраняет файл.
    /// </summary>
    internal async Task<DateNote> AddFromCommandAsync(
        string fullCommand, long chatId, CancellationToken cancellationToken)
    {
        await _fileSemaphore.WaitAsync(cancellationToken);
        try
        {
            DateNote note = DateNoteFactory.FromAddCommand(fullCommand, chatId, _timeProvider);
            _notes.Add(note);
            await SaveAsync(cancellationToken);
            return note;
        }
        finally { _fileSemaphore.Release(); }
    }

    /// <summary>
    /// Выполняет поиск по тексту команды /get.
    /// </summary>
    internal async Task<List<DateNote>> FindByCommandAsync(
        string fullCommand, long chatId, CancellationToken cancellationToken)
    {
        await _fileSemaphore.WaitAsync(cancellationToken);
        try
        {
            return NoteSearcher.FindNotes(
                _notes, fullCommand, chatId, _timeProvider.GetLocalNow().Date, _timeProvider);
        }
        finally { _fileSemaphore.Release(); }
    }

    /// <summary>
    /// Возвращает все текущие и будущие заметки чата.
    /// </summary>
    internal async Task<List<DateNote>> GetAllAsync(long chatId, CancellationToken cancellationToken)
    {
        await _fileSemaphore.WaitAsync(cancellationToken);
        try
        {
            DateTime today = _timeProvider.GetLocalNow().Date;
            return [.. _notes.Where(n => n.ChatId == chatId && n.Date.Date >= today)
                .OrderBy(n => n.Date.Date).ThenBy(n => n.CreatedAt)];
        }
        finally { _fileSemaphore.Release(); }
    }

    /// <summary>
    /// Удаляет заметку по дате и номеру, если номер существует.
    /// </summary>
    internal async Task<NoteRemovalResult> RemoveAsync(
        long chatId, DateTime targetDate, int number, CancellationToken cancellationToken)
    {
        await _fileSemaphore.WaitAsync(cancellationToken);
        try
        {
            List<DateNote> notesOnDate = [.. _notes
                .Where(n => n.ChatId == chatId && n.Date.Date == targetDate.Date)
                .OrderBy(n => n.CreatedAt)];
            if (number > notesOnDate.Count)
                return new NoteRemovalResult(notesOnDate.Count, null);
            DateNote removed = notesOnDate[number - 1];
            _notes.Remove(removed);
            await SaveAsync(cancellationToken);
            return new NoteRemovalResult(notesOnDate.Count, removed);
        }
        finally { _fileSemaphore.Release(); }
    }

    /// <summary>
    /// Добавляет чат и сохраняет файл, если чат ещё не был разрешён.
    /// </summary>
    internal async Task<bool> AddChatAsync(long chatId, CancellationToken cancellationToken)
    {
        await _fileSemaphore.WaitAsync(cancellationToken);
        try
        {
            bool added;
            lock (_chatLock) added = _allowedChatIds.Add(chatId);
            if (added)
                await SaveAsync(cancellationToken);
            return added;
        }
        finally { _fileSemaphore.Release(); }
    }

    /// <summary>
    /// Удаляет чат и сохраняет файл, если чат был разрешён.
    /// </summary>
    internal async Task<bool> RemoveChatAsync(long chatId, CancellationToken cancellationToken)
    {
        await _fileSemaphore.WaitAsync(cancellationToken);
        try
        {
            bool removed;
            lock (_chatLock) removed = _allowedChatIds.Remove(chatId);
            if (removed)
                await SaveAsync(cancellationToken);
            return removed;
        }
        finally { _fileSemaphore.Release(); }
    }

    /// <summary>
    /// Возвращает снимок белого списка для отображения.
    /// </summary>
    internal long[] GetAllowedChats()
    {
        lock (_chatLock)
            return [.. _allowedChatIds];
    }

    /// <summary>
    /// Возвращает заметки для дайджеста только в разрешённых чатах.
    /// </summary>
    internal async Task<Dictionary<long, List<DateNote>>> GetDigestNotesAsync(
        DateTime today, DateTime endDate, CancellationToken cancellationToken)
    {
        await _fileSemaphore.WaitAsync(cancellationToken);
        try
        {
            return _notes.Where(n => _allowedChatIds.Contains(n.ChatId)
                    && n.Date.Date >= today && n.Date.Date < endDate)
                .GroupBy(n => n.ChatId)
                .ToDictionary(g => g.Key, g => g.OrderBy(n => n.Date).ToList());
        }
        finally { _fileSemaphore.Release(); }
    }

    /// <summary>
    /// Удерживает блокировку файла на время его отправки администратору.
    /// </summary>
    internal async Task<bool> ExportAsync(
        Func<string, int, Task> exportAsync, CancellationToken cancellationToken)
    {
        await _fileSemaphore.WaitAsync(cancellationToken);
        try
        {
            if (!File.Exists(FilePath))
                return false;
            await exportAsync(FilePath, NotesCount);
            return true;
        }
        finally { _fileSemaphore.Release(); }
    }

    /// <summary>
    /// Скачивает, валидирует и устанавливает новый файл заметок.
    /// </summary>
    internal async Task<NotesUploadResult> UploadAsync(
        Func<string, Task> downloadAsync, CancellationToken cancellationToken)
    {
        string tempFilePath = Path.GetTempFileName();
        bool tempFileMoved = false;
        await _fileSemaphore.WaitAsync(cancellationToken);
        try
        {
            await downloadAsync(tempFilePath);
            NotesFileValidationResult validation = await NotesFileValidator.ValidateAsync(tempFilePath);
            if (!validation.IsValid)
                return NotesUploadResult.Failure(validation.ErrorMessage);

            ReplaceUploadedFile(tempFilePath);
            tempFileMoved = true;
            Reload();
            return new NotesUploadResult(true, string.Empty, NotesCount, AllowedChatCount);
        }
        finally
        {
            _fileSemaphore.Release();
            if (!tempFileMoved && File.Exists(tempFilePath))
                File.Delete(tempFilePath);
        }
    }

    /// <summary>
    /// Заменяет файл загруженным; вызывается под файловым семафором.
    /// </summary>
    private void ReplaceUploadedFile(string uploadedFilePath)
        => _repository.ReplaceUploadedFile(uploadedFilePath);

    /// <summary>
    /// Перечитывает состояние после загрузки; вызывается под файловым семафором.
    /// </summary>
    private void Reload()
    {
        NotesFileData data = _repository.Load();
        _notes = data.Notes;
        lock (_chatLock) _allowedChatIds = data.AllowedChatIds;
    }

    /// <summary>
    /// Сохраняет состояние без повторного захвата семафора.
    /// </summary>
    private async Task SaveAsync(CancellationToken cancellationToken)
        => await _repository.SaveAsync(_notes, _allowedChatIds, cancellationToken);
}
