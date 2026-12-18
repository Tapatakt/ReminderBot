using System.Text;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace ReminderBot.Tests;

/// <summary>
/// Тесты ответов и файловых отчётов при ошибках команд.
/// </summary>
public sealed class BotErrorHandlingTests : IDisposable
{
    private readonly string _notesFilePath;

    /// <summary>
    /// Создаёт отдельный файл заметок с одним разрешённым чатом.
    /// </summary>
    public BotErrorHandlingTests()
    {
        _notesFilePath = Path.Combine(
            Path.GetTempPath(), $"reminderbot-tests-{Guid.NewGuid():N}.txt");
        File.WriteAllText(_notesFilePath, "#allowed_chats: 1\n", Encoding.UTF8);
    }

    /// <summary>
    /// Проверяет отправку отчёта при неправильной дате в команде добавления.
    /// </summary>
    [Fact]
    public async Task Add_InvalidDate_SendsMessageAndTextReport()
    {
        TestBot bot = new(_notesFilePath);

        await bot.ProcessCommand("/add не-дата: Текст заметки");

        AssertErrorReport(bot, "Не удалось распознать дату");
    }

    /// <summary>
    /// Проверяет отправку отчёта при неправильной дате в команде поиска.
    /// </summary>
    [Fact]
    public async Task Get_InvalidDate_SendsMessageAndTextReport()
    {
        TestBot bot = new(_notesFilePath);

        await bot.ProcessCommand("/get не-дата");

        AssertErrorReport(bot, "Не удалось распознать дату");
    }

    /// <summary>
    /// Проверяет, что успешные команды работают без создания отчётов.
    /// </summary>
    [Fact]
    public async Task AddAndGet_ValidCommands_DoNotSendErrorReports()
    {
        TestBot bot = new(_notesFilePath);

        await bot.ProcessCommand("/add 18.12.2027: Тестовая заметка");
        await bot.ProcessCommand("/get 18.12.2027");

        Assert.Empty(bot.Files);
        Assert.Equal(2, bot.Messages.Count);
        Assert.Contains("✅", bot.Messages[0]);
        Assert.Contains("Тестовая заметка", bot.Messages[1]);
    }

    /// <summary>
    /// Проверяет разбиение длинного результата поиска на допустимые сообщения.
    /// </summary>
    [Fact]
    public async Task Get_ResultLongerThanLimit_SplitsIntoValidMessages()
    {
        TestBot bot = new(_notesFilePath);
        string noteText = new('x', TelegramMessageSplitter.MaxMessageLength + 500);
        await bot.ProcessCommand($"/add 18.12.2027: {noteText}");

        await bot.ProcessCommand("/get 18.12.2027");

        List<string> resultMessages = bot.Messages.Skip(1).ToList();
        Assert.True(resultMessages.Count > 1);
        Assert.All(resultMessages, message =>
            Assert.True(message.Length <= TelegramMessageSplitter.MaxMessageLength));
        Assert.Equal(noteText.Length, resultMessages.Sum(message => message.Count(c => c == 'x')));
    }

    /// <summary>
    /// Проверяет краткий ответ, содержимое отчёта и удаление временного файла.
    /// </summary>
    private static void AssertErrorReport(TestBot bot, string expectedMessage)
    {
        string response = Assert.Single(bot.Messages);
        Assert.Contains("❌", response);
        Assert.Contains(expectedMessage, response);

        (string path, string fileName, string content) = Assert.Single(bot.Files);
        Assert.EndsWith(".txt", fileName);
        Assert.Contains("System.ArgumentException", content);
        Assert.Contains(expectedMessage, content);
        Assert.Contains("Стек", content);
        Assert.Contains("DateParser.ParseDate", content);
        Assert.False(File.Exists(path));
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
    /// Бот с перехватом исходящих сообщений и файлов вместо обращения к Telegram.
    /// </summary>
    private sealed class TestBot : Bot
    {
        /// <summary>
        /// Тексты отправленных сообщений.
        /// </summary>
        public List<string> Messages { get; } = [];

        /// <summary>
        /// Пути, имена и содержимое отправленных файлов.
        /// </summary>
        public List<(string Path, string FileName, string Content)> Files { get; } = [];

        /// <summary>
        /// Создаёт тестового бота с указанным файлом заметок.
        /// </summary>
        public TestBot(string notesFilePath)
            : base("123456:ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghi", notesFilePath, adminId: 999)
        {
        }

        /// <summary>
        /// Передаёт команду через обычную обработку входящего обновления.
        /// </summary>
        public Task ProcessCommand(string text)
        {
            Update update = new()
            {
                Message = new Message
                {
                    Text = text,
                    Chat = new Chat { Id = 1 },
                    From = new User { Id = 42, FirstName = "Test" }
                }
            };
            return ProcessUpdateAsync(update, CancellationToken.None);
        }

        /// <summary>
        /// Сохраняет текст сообщения вместо отправки в Telegram.
        /// </summary>
        public override Task<Message> SendTextWithReplyAsync(
            long chatId, string text, ParseMode parseMode = ParseMode.None)
        {
            Messages.Add(text);
            return Task.FromResult(new Message());
        }

        /// <summary>
        /// Считывает содержимое файла вместо отправки в Telegram.
        /// </summary>
        public override async Task SendFileAsync(long chatId, string filePath, string caption = "")
        {
            string content = await File.ReadAllTextAsync(filePath);
            Files.Add((filePath, Path.GetFileName(filePath), content));
        }
    }
}
