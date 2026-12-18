using System.Text;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace ReminderBot.Tests;

/// <summary>
/// Тесты получателей и HTML-форматирования ежедневного дайджеста.
/// </summary>
public sealed class SchedulerTests : IDisposable
{
    private readonly string _notesFilePath;

    /// <summary>
    /// Задаёт путь отдельного файла заметок для каждого теста.
    /// </summary>
    public SchedulerTests()
    {
        _notesFilePath = Path.Combine(
            Path.GetTempPath(), $"reminderbot-scheduler-{Guid.NewGuid():N}.txt");
    }

    /// <summary>
    /// Проверяет, что заметки из удалённого чата не приводят к рассылке в него.
    /// </summary>
    [Fact]
    public async Task SendDailyDigest_RemovedChatWithNotes_DoesNotSendMessage()
    {
        WriteNotes(allowedChats: "1", noteChatId: 2, noteText: "Не отправлять");
        TestBot bot = new(_notesFilePath);

        await bot.SendDigest();

        Assert.Empty(bot.DirectMessages);
    }

    /// <summary>
    /// Проверяет экранирование пользовательского текста без экранирования служебного HTML.
    /// </summary>
    [Fact]
    public async Task SendDailyDigest_NoteText_EscapesHtml()
    {
        WriteNotes(allowedChats: "1", noteChatId: 1, noteText: "2 < 3 & <b>текст</b>");
        TestBot bot = new(_notesFilePath);

        await bot.SendDigest();

        (long chatId, string text, ParseMode parseMode) = Assert.Single(bot.DirectMessages);
        Assert.Equal(1, chatId);
        Assert.Equal(ParseMode.Html, parseMode);
        Assert.Contains("<b>🔔 Напоминание", text);
        Assert.Contains("2 &lt; 3 &amp; &lt;b&gt;текст&lt;/b&gt;", text);
        Assert.DoesNotContain("2 < 3", text);
    }

    /// <summary>
    /// Проверяет разбиение дайджеста с заметкой длиннее лимита Telegram.
    /// </summary>
    [Fact]
    public async Task SendDailyDigest_NoteLongerThanLimit_SplitsIntoValidMessages()
    {
        string noteText = new('x', TelegramMessageSplitter.MaxMessageLength + 500);
        WriteNotes(allowedChats: "1", noteChatId: 1, noteText: noteText);
        TestBot bot = new(_notesFilePath);

        await bot.SendDigest();

        Assert.True(bot.DirectMessages.Count > 1);
        Assert.All(bot.DirectMessages, message =>
            Assert.True(message.Text.Length <= TelegramMessageSplitter.MaxMessageLength));
        Assert.Equal(noteText.Length, bot.DirectMessages.Sum(message => message.Text.Count(c => c == 'x')));
    }

    /// <summary>
    /// Создаёт файл с одной заметкой на сегодня в указанном чате.
    /// </summary>
    private void WriteNotes(string allowedChats, long noteChatId, string noteText)
    {
        string today = DateTime.Today.ToString("dd.MM.yyyy");
        string content =
            $"#allowed_chats: {allowedChats}\n" +
            $"{today}: {noteText} (от 01.01.2020) [#{noteChatId}]";
        File.WriteAllText(_notesFilePath, content, Encoding.UTF8);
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
    /// Бот с перехватом прямых сообщений планировщика.
    /// </summary>
    private sealed class TestBot : Bot
    {
        /// <summary>
        /// Сообщения, отправленные планировщиком.
        /// </summary>
        public List<(long ChatId, string Text, ParseMode ParseMode)> DirectMessages { get; } = [];

        /// <summary>
        /// Создаёт тестового бота с указанным файлом заметок.
        /// </summary>
        public TestBot(string notesFilePath)
            : base("123456:ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghi", notesFilePath, adminId: 999)
        {
        }

        /// <summary>
        /// Запускает формирование дайджеста без ожидания расписания.
        /// </summary>
        public Task SendDigest() => SendDailyDigestAsync(CancellationToken.None);

        /// <summary>
        /// Сохраняет сообщение вместо обращения к Telegram.
        /// </summary>
        public override Task<Message> SendTextAsync(
            long chatId, string text, ParseMode parseMode, CancellationToken cancellationToken)
        {
            DirectMessages.Add((chatId, text, parseMode));
            return Task.FromResult(new Message());
        }
    }
}
