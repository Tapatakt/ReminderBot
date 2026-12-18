using Telegram.Bot.Types;
using TelegramFile = Telegram.Bot.Types.TGFile;

namespace ReminderBot;

/// <summary>
/// Операции инфраструктуры бота, необходимые обработчикам команд.
/// </summary>
internal interface ICommandRuntime
{
    /// <summary>
    /// Текущее входящее сообщение.
    /// </summary>
    Message? CurrentMessage { get; }

    /// <summary>
    /// Токен отмены текущей операции.
    /// </summary>
    CancellationToken CancellationToken { get; }

    /// <summary>
    /// Общие часы приложения.
    /// </summary>
    TimeProvider TimeProvider { get; }

    /// <summary>
    /// Отправляет отслеживаемый ответ.
    /// </summary>
    Task SendAsync(long chatId, string text);

    /// <summary>
    /// Отправляет ответ без отслеживания для /clean.
    /// </summary>
    Task SendDirectAsync(long chatId, string text);

    /// <summary>
    /// Отправляет файл.
    /// </summary>
    Task SendFileAsync(long chatId, string filePath, string caption = "");

    /// <summary>
    /// Получает сведения о документе Telegram.
    /// </summary>
    Task<TelegramFile> GetFileAsync(string fileId);

    /// <summary>
    /// Скачивает документ Telegram.
    /// </summary>
    Task DownloadFileAsync(string fileId, string destinationPath);

    /// <summary>
    /// Удаляет отслеживаемые сообщения чата.
    /// </summary>
    Task<CleanMessagesResult> CleanMessagesAsync(long chatId);

    /// <summary>
    /// Отправляет диагностический отчёт об ошибке.
    /// </summary>
    Task SendErrorReportAsync(long chatId, Exception exception);
}
