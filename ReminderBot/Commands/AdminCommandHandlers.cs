using System.Text;
using Telegram.Bot.Types;
using TelegramFile = Telegram.Bot.Types.TGFile;

namespace ReminderBot;

/// <summary>
/// Обработчики административных команд бота.
/// </summary>
internal sealed class AdminCommandHandlers
{
    private readonly NotesService _notesService;
    private readonly ICommandRuntime _runtime;
    private readonly TimeZoneService _timeZoneService;

    /// <summary>
    /// Создаёт обработчики с сервисом заметок и инфраструктурой бота.
    /// </summary>
    public AdminCommandHandlers(
        NotesService notesService, ICommandRuntime runtime, TimeZoneService timeZoneService)
    {
        _notesService = notesService;
        _runtime = runtime;
        _timeZoneService = timeZoneService;
    }

    /// <summary>
    /// Отправляет текущий файл заметок.
    /// </summary>
    internal async Task Load(long chatId, string args)
    {
        bool exists = await _notesService.ExportAsync(
            (path, count) => _runtime.SendFileAsync(
                chatId, path, $"📄 Файл с заметками ({count} шт.)"),
            _runtime.CancellationToken);
        if (!exists)
            await _runtime.SendAsync(chatId, "❌ Файл с заметками не найден");
    }

    /// <summary>
    /// Проверяет и устанавливает приложенный файл заметок.
    /// </summary>
    internal async Task Upload(long chatId, string args)
    {
        Document? document = _runtime.CurrentMessage?.Document;
        if (document is null)
        {
            await _runtime.SendAsync(chatId, "❌ Прикрепите файл к команде /upload");
            return;
        }

        TelegramFile fileInfo = await _runtime.GetFileAsync(document.FileId);
        if (fileInfo.FilePath is null)
        {
            await _runtime.SendAsync(chatId, "❌ Не удалось получить информацию о файле");
            return;
        }

        NotesUploadResult result = await _notesService.UploadAsync(
            path => _runtime.DownloadFileAsync(document.FileId, path),
            _runtime.CancellationToken);
        if (!result.IsValid)
        {
            await _runtime.SendAsync(chatId,
                $"❌ Файл не прошёл валидацию: {result.ErrorMessage}");
            return;
        }
        await _runtime.SendAsync(chatId,
            $"✅ Файл загружен!\n📝 Загружено заметок: {result.NotesCount}\n" +
            $"📋 Разрешённых чатов: {result.AllowedChatCount}");
    }

    /// <summary>
    /// Показывает белый список чатов.
    /// </summary>
    internal async Task Chats(long chatId, string args)
    {
        StringBuilder builder = new();
        builder.AppendLine("📋 Разрешённые чаты:");
        foreach (long id in _notesService.GetAllowedChats())
            builder.AppendLine($"{id}");
        await _runtime.SendAsync(chatId, builder.ToString());
    }

    /// <summary>
    /// Добавляет чат в белый список.
    /// </summary>
    internal async Task AddChat(long chatId, string args)
    {
        if (!TryParseChatId(args, out long newChatId))
        {
            await _runtime.SendAsync(chatId, "❌ Укажите id чата: /addchat <id>");
            return;
        }
        bool added = await _notesService.AddChatAsync(newChatId, _runtime.CancellationToken);
        await _runtime.SendAsync(chatId, added
            ? $"✅ Чат {newChatId} добавлен"
            : $"⚠️ Чат {newChatId} уже в списке");
    }

    /// <summary>
    /// Удаляет чат из белого списка.
    /// </summary>
    internal async Task RemoveChat(long chatId, string args)
    {
        if (!TryParseChatId(args, out long chatIdToRemove))
        {
            await _runtime.SendAsync(chatId, "❌ Укажите id чата: /removechat <id>");
            return;
        }
        bool removed = await _notesService.RemoveChatAsync(chatIdToRemove, _runtime.CancellationToken);
        await _runtime.SendAsync(chatId, removed
            ? $"✅ Чат {chatIdToRemove} удалён"
            : $"⚠️ Чат {chatIdToRemove} не найден в списке");
    }

    /// <summary>
    /// Показывает или изменяет глобальный часовой пояс бота.
    /// </summary>
    internal async Task TimeZone(long chatId, string args)
    {
        if (string.IsNullOrWhiteSpace(args))
        {
            await SendCurrentTimeZone(chatId);
            return;
        }

        try
        {
            TimeZoneInfo zone = await _timeZoneService.SetAsync(args, _runtime.CancellationToken);
            await _runtime.SendAsync(chatId, $"✅ Часовой пояс установлен: {zone.Id}");
            await SendCurrentTimeZone(chatId);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await _runtime.SendAsync(chatId,
                $"❌ Не удалось установить часовой пояс: {ex.Message}\n" +
                "Пример: /timezone Europe/Moscow");
        }
    }

    /// <summary>
    /// Отправляет идентификатор зоны и текущее локальное время.
    /// </summary>
    private async Task SendCurrentTimeZone(long chatId)
    {
        DateTimeOffset now = _timeZoneService.Provider.GetLocalNow();
        await _runtime.SendAsync(chatId,
            $"🕒 Часовой пояс: {_timeZoneService.Provider.LocalTimeZone.Id}\n" +
            $"Локальное время: {now:dd.MM.yyyy HH:mm:ss zzz}");
    }

    /// <summary>
    /// Отправляет расширенную справку администратора.
    /// </summary>
    internal async Task Help(long chatId, string args)
        => await _runtime.SendAsync(chatId, HelpTextProvider.Admin());

    /// <summary>
    /// Разбирает первый аргумент как идентификатор чата.
    /// </summary>
    private static bool TryParseChatId(string args, out long chatId)
    {
        string[] parts = args.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        chatId = 0;
        return parts.Length >= 1 && long.TryParse(parts[0], out chatId);
    }
}
