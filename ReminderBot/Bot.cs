using System.Text;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using TelegramFile = Telegram.Bot.Types.TGFile;

namespace ReminderBot;

/// <summary>
/// Собирает компоненты бота и связывает обработчики команд с Telegram-инфраструктурой.
/// </summary>
public class Bot : TelegramBotBase, ICommandRuntime
{
    private readonly TimeProvider _timeProvider;
    private readonly ConfigurableTimeProvider _configurableTimeProvider;
    private readonly NotesService _notesService;
    private readonly ReminderScheduler _scheduler;
    private readonly MessageTracker _messageTracker = new();

    /// <summary>
    /// Создаёт бота с системными часами.
    /// </summary>
    public Bot(string token, string notesFileName, long adminId)
        : this(token, notesFileName, adminId, TimeProvider.System)
    {
    }

    /// <summary>
    /// Создаёт бота с переданным источником времени.
    /// </summary>
    internal Bot(string token, string notesFileName, long adminId, TimeProvider timeProvider)
        : base(token, [], [adminId])
    {
        TimeZoneService timeZoneService = new(timeProvider, notesFileName);
        _configurableTimeProvider = timeZoneService.Provider;
        _timeProvider = _configurableTimeProvider;
        _notesService = new NotesService(notesFileName, _timeProvider);
        UserCommandHandlers userHandlers = new(_notesService, this);
        AdminCommandHandlers adminHandlers = new(_notesService, this, timeZoneService);
        RegisterCommands(userHandlers, adminHandlers);
        _scheduler = new ReminderScheduler(_notesService, _timeProvider, SendDigestPartAsync);
        _configurableTimeProvider.TimeZoneChanged += (_, _) => _scheduler.Reschedule();
        _scheduler.Start();
    }

    /// <summary>
    /// Текущее сообщение для обработчиков команд.
    /// </summary>
    Message? ICommandRuntime.CurrentMessage => _currentMessage;

    /// <summary>
    /// Токен текущей операции для обработчиков команд.
    /// </summary>
    CancellationToken ICommandRuntime.CancellationToken => _currentCancellationToken;

    /// <summary>
    /// Общие часы для обработчиков команд.
    /// </summary>
    TimeProvider ICommandRuntime.TimeProvider => _timeProvider;

    /// <summary>
    /// Проверяет белый список через сервис заметок.
    /// </summary>
    protected override bool IsChatAllowed(long chatId)
        => _notesService?.IsChatAllowed(chatId) ?? false;

    /// <summary>
    /// Игнорирует сообщения без распознанных команд.
    /// </summary>
    protected override Task DefaultResponse(long chatId, string username, string message)
        => Task.CompletedTask;

    /// <summary>
    /// Запускает дайджест через выделенный планировщик.
    /// </summary>
    internal async Task SendDailyDigestAsync(CancellationToken cancellationToken)
        => await _scheduler.SendDailyDigestAsync(cancellationToken);

    /// <summary>
    /// Регистрирует пользовательские и административные команды.
    /// </summary>
    private void RegisterCommands(
        UserCommandHandlers user, AdminCommandHandlers admin)
    {
        RegisterAdminCommand("load", admin.Load);
        RegisterAdminCommand("upload", admin.Upload);
        RegisterAdminCommand("chats", admin.Chats);
        RegisterAdminCommand("addchat", admin.AddChat);
        RegisterAdminCommand("removechat", admin.RemoveChat);
        RegisterAdminCommand("timezone", admin.TimeZone);
        RegisterAdminCommand("help", admin.Help);
        RegisterUserCommand("ping", user.Ping);
        RegisterUserCommand("add", user.Add);
        RegisterUserCommand("get", user.Get);
        RegisterUserCommand("getall", user.GetAll);
        RegisterUserCommand("remove", user.Remove);
        RegisterUserCommand("clean", user.Clean);
        RegisterUserCommand("help", user.Help);
    }

    /// <summary>
    /// Отправляет отслеживаемый ответ обработчика команды.
    /// </summary>
    Task ICommandRuntime.SendAsync(long chatId, string text) => SendWithTracking(chatId, text);

    /// <summary>
    /// Отправляет неотслеживаемый ответ обработчика команды.
    /// </summary>
    async Task ICommandRuntime.SendDirectAsync(long chatId, string text)
        => await SendTextWithReplyAsync(chatId, text);

    /// <summary>
    /// Получает сведения о документе для административной загрузки.
    /// </summary>
    async Task<TelegramFile> ICommandRuntime.GetFileAsync(string fileId)
        => await _botClient.GetFile(fileId, cancellationToken: _currentCancellationToken);

    /// <summary>
    /// Удаляет отслеживаемые сообщения чата.
    /// </summary>
    async Task<CleanMessagesResult> ICommandRuntime.CleanMessagesAsync(long chatId)
        => await CleanMessagesAsync(chatId);

    /// <summary>
    /// Отправляет диагностический отчёт об ошибке команды.
    /// </summary>
    async Task ICommandRuntime.SendErrorReportAsync(long chatId, Exception exception)
        => await SendErrorReportAsync(chatId, exception);

    /// <summary>
    /// Удаляет сообщения из снимка MessageTracker и считает ошибки Telegram.
    /// </summary>
    private async Task<CleanMessagesResult> CleanMessagesAsync(long chatId)
    {
        List<int> messageIds = _messageTracker.Take(chatId);
        if (messageIds.Count == 0)
            return new CleanMessagesResult(0, 0, HadMessages: false);

        int deletedCount = 0;
        int failedCount = 0;
        foreach (int messageId in messageIds)
        {
            try
            {
                await DeleteMessageAsync(chatId, messageId);
                deletedCount++;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Не удалось удалить сообщение {messageId}: {ex.Message}");
                failedCount++;
            }
        }
        return new CleanMessagesResult(deletedCount, failedCount, HadMessages: true);
    }

    /// <summary>
    /// Отправляет краткую причину ошибки и txt-файл с диагностическими данными.
    /// </summary>
    private async Task SendErrorReportAsync(long chatId, Exception exception)
    {
        string reportPath = Path.Combine(
            Path.GetTempPath(), $"reminderbot-error-{Guid.NewGuid():N}.txt");
        try
        {
            string report =
                $"Тип ошибки: {exception.GetType().FullName}{Environment.NewLine}" +
                $"Сообщение: {exception.Message}{Environment.NewLine}{Environment.NewLine}" +
                $"Стек:{Environment.NewLine}{exception.StackTrace ?? "Стек недоступен"}";
            await File.WriteAllTextAsync(
                reportPath, report, Encoding.UTF8, _currentCancellationToken);
            await SendWithTracking(chatId,
                $"❌ Команда не выполнена: {exception.Message}\n📄 Подробности во вложении.");
            await SendFileAsync(chatId, reportPath, "📄 Отчёт об ошибке");
        }
        finally
        {
            if (File.Exists(reportPath))
                File.Delete(reportPath);
        }
    }

    /// <summary>
    /// Разбивает сообщение, отправляет части и отслеживает их для /clean.
    /// </summary>
    private async Task SendWithTracking(long chatId, string text)
    {
        foreach (string part in TelegramMessageSplitter.Split(text))
        {
            Message sent = await SendTextWithReplyAsync(chatId, part);
            _messageTracker.Track(chatId, sent.MessageId);
        }
    }

    /// <summary>
    /// Отправляет одну HTML-часть дайджеста.
    /// </summary>
    private async Task SendDigestPartAsync(
        long chatId, string text, CancellationToken cancellationToken)
        => await SendTextAsync(chatId, text, ParseMode.Html, cancellationToken);
}
