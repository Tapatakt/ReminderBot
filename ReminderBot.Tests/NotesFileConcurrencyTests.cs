using System.Text;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace ReminderBot.Tests;

/// <summary>
/// Тесты синхронизации чтения и изменения файла заметок.
/// </summary>
public sealed class NotesFileConcurrencyTests : IDisposable
{
    private readonly string _notesFilePath;

    /// <summary>
    /// Создаёт файл с разрешённым тестовым чатом.
    /// </summary>
    public NotesFileConcurrencyTests()
    {
        _notesFilePath = Path.Combine(
            Path.GetTempPath(), $"reminderbot-concurrency-{Guid.NewGuid():N}.txt");
        File.WriteAllText(_notesFilePath, "#allowed_chats: 1", Encoding.UTF8);
    }

    /// <summary>
    /// Проверяет, что добавление ждёт завершения отправки файла командой /load.
    /// </summary>
    [Fact]
    public async Task Add_WhileLoadIsSendingFile_WaitsForLoadCompletion()
    {
        BlockingLoadBot bot = new(_notesFilePath);
        Task loadTask = bot.ProcessCommand("/load", userId: 999);
        await bot.LoadStarted.WaitAsync(TimeSpan.FromSeconds(2));
        Task addTask = bot.ProcessCommand("/add 18.12.2027: Новая заметка", userId: 42);

        try
        {
            Task completed = await Task.WhenAny(addTask, Task.Delay(100));
            Assert.NotSame(addTask, completed);
            Assert.False(addTask.IsCompleted);
        }
        finally
        {
            bot.ReleaseLoad();
        }

        await Task.WhenAll(loadTask, addTask).WaitAsync(TimeSpan.FromSeconds(2));
    }

    /// <summary>
    /// Удаляет временный файл заметок.
    /// </summary>
    public void Dispose()
    {
        if (File.Exists(_notesFilePath))
            File.Delete(_notesFilePath);
    }

    /// <summary>
    /// Бот, блокирующий отправку файла до явного разрешения теста.
    /// </summary>
    private sealed class BlockingLoadBot : Bot
    {
        private readonly TaskCompletionSource _loadStarted = new(
            TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _releaseLoad = new(
            TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>
        /// Сигнализирует о начале отправки файла.
        /// </summary>
        public Task LoadStarted => _loadStarted.Task;

        /// <summary>
        /// Создаёт тестового бота с указанным файлом заметок.
        /// </summary>
        public BlockingLoadBot(string notesFilePath)
            : base("123456:ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghi", notesFilePath, adminId: 999)
        {
        }

        /// <summary>
        /// Передаёт команду от пользователя с указанным идентификатором.
        /// </summary>
        public Task ProcessCommand(string text, long userId)
        {
            Update update = new()
            {
                Message = new Message
                {
                    Text = text,
                    Chat = new Chat { Id = 1 },
                    From = new User { Id = userId, FirstName = "Test" }
                }
            };
            return ProcessUpdateAsync(update, CancellationToken.None);
        }

        /// <summary>
        /// Разрешает заблокированной отправке файла завершиться.
        /// </summary>
        public void ReleaseLoad() => _releaseLoad.TrySetResult();

        /// <summary>
        /// Возвращает фиктивное сообщение без обращения к Telegram.
        /// </summary>
        public override Task<Message> SendTextWithReplyAsync(
            long chatId, string text, ParseMode parseMode = ParseMode.None)
            => Task.FromResult(new Message());

        /// <summary>
        /// Блокирует отправку файла до вызова ReleaseLoad.
        /// </summary>
        public override async Task SendFileAsync(long chatId, string filePath, string caption = "")
        {
            _loadStarted.TrySetResult();
            await _releaseLoad.Task;
        }
    }
}
