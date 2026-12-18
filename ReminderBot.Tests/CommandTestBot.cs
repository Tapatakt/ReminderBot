using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace ReminderBot.Tests;

/// <summary>
/// Тестовый бот, перехватывающий ответы на команды без обращения к Telegram.
/// </summary>
internal sealed class CommandTestBot : Bot
{
    /// <summary>
    /// Текстовые ответы с идентификаторами чатов.
    /// </summary>
    public List<(long ChatId, string Text)> Replies { get; } = [];

    /// <summary>
    /// Отправленные файлы с подписями и содержимым.
    /// </summary>
    public List<(string Path, string Caption, string Content)> Files { get; } = [];

    /// <summary>
    /// Сообщения, удалённые командой /clean.
    /// </summary>
    public List<(long ChatId, int MessageId)> DeletedMessages { get; } = [];

    /// <summary>
    /// Создаёт бота с тестовым файлом заметок и администратором 999.
    /// </summary>
    public CommandTestBot(string notesFilePath, TimeProvider? timeProvider = null)
        : base("123456:ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghi", notesFilePath,
            adminId: 999, timeProvider: timeProvider ?? TimeProvider.System)
    {
    }

    /// <summary>
    /// Передаёт текст команды через обычную обработку обновления.
    /// </summary>
    public Task ProcessCommand(string text, long chatId = 1, long userId = 42)
    {
        Update update = new()
        {
            Message = new Message
            {
                Text = text,
                Chat = new Chat { Id = chatId },
                From = new User { Id = userId, FirstName = "Test" }
            }
        };
        return ProcessUpdateAsync(update, CancellationToken.None);
    }

    /// <summary>
    /// Сохраняет ответ вместо отправки в Telegram.
    /// </summary>
    public override Task<Message> SendTextWithReplyAsync(
        long chatId, string text, ParseMode parseMode = ParseMode.None)
    {
        Replies.Add((chatId, text));
        return Task.FromResult(new Message());
    }

    /// <summary>
    /// Считывает отправляемый файл вместо передачи в Telegram.
    /// </summary>
    public override async Task SendFileAsync(long chatId, string filePath, string caption = "")
    {
        Files.Add((filePath, caption, await File.ReadAllTextAsync(filePath)));
    }

    /// <summary>
    /// Сохраняет идентификатор удаляемого сообщения.
    /// </summary>
    public override Task DeleteMessageAsync(long chatId, int messageId)
    {
        DeletedMessages.Add((chatId, messageId));
        return Task.CompletedTask;
    }
}
