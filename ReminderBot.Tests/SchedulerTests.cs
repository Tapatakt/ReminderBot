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
    /// Проверяет двухдневный период обычного дня и его исключённые границы.
    /// </summary>
    [Fact]
    public async Task SendDailyDigest_RegularDay_IncludesTodayAndTomorrowOnly()
    {
        DateTime monday = new(2026, 12, 14);
        WriteNotes("1",
            (monday.AddDays(1), "Завтра", 1),
            (monday.AddDays(-1), "Вчера", 1),
            (monday.AddDays(2), "После периода", 1),
            (monday, "Сегодня", 1));
        TestBot bot = new(_notesFilePath, new FixedTimeProvider(monday.AddHours(1)));

        await bot.SendDigest();

        string text = Assert.Single(bot.DirectMessages).Text;
        Assert.Contains("2 дня", text);
        Assert.Contains("Сегодня", text);
        Assert.Contains("Завтра", text);
        Assert.DoesNotContain("Вчера", text);
        Assert.DoesNotContain("После периода", text);
        Assert.True(text.IndexOf("Сегодня") < text.IndexOf("Завтра"));
    }

    /// <summary>
    /// Проверяет воскресные восемь дней от текущего до следующего воскресенья включительно.
    /// </summary>
    [Fact]
    public async Task SendDailyDigest_Sunday_IncludesEightDayPeriod()
    {
        DateTime sunday = new(2026, 12, 20);
        WriteNotes("1",
            (sunday.AddDays(-1), "Суббота", 1),
            (sunday, "Первое воскресенье", 1),
            (sunday.AddDays(7), "Второе воскресенье", 1),
            (sunday.AddDays(8), "Понедельник после периода", 1));
        TestBot bot = new(_notesFilePath, new FixedTimeProvider(sunday.AddHours(1)));

        await bot.SendDigest();

        string text = Assert.Single(bot.DirectMessages).Text;
        Assert.Contains("неделю", text);
        Assert.Contains("Первое воскресенье", text);
        Assert.Contains("Второе воскресенье", text);
        Assert.DoesNotContain("Суббота", text);
        Assert.DoesNotContain("Понедельник после периода", text);
    }

    /// <summary>
    /// Проверяет, что границы дайджеста определяются по сохранённой зоне, а не по UTC.
    /// </summary>
    [Fact]
    public async Task SendDailyDigest_ConfiguredZone_UsesLocalCalendarDay()
    {
        File.WriteAllText($"{_notesFilePath}.timezone.txt", "Europe/Moscow");
        DateTime utcDay = new(2026, 12, 18);
        WriteNotes("1",
            (utcDay, "День UTC", 1),
            (utcDay.AddDays(1), "Сегодня в Москве", 1),
            (utcDay.AddDays(2), "Завтра в Москве", 1),
            (utcDay.AddDays(3), "После периода", 1));
        FixedTimeProvider baseTime = new(new DateTime(2026, 12, 18, 22, 30, 0));
        TestBot bot = new(_notesFilePath, baseTime);

        await bot.SendDigest();

        string text = Assert.Single(bot.DirectMessages).Text;
        Assert.DoesNotContain("День UTC", text);
        Assert.Contains("Сегодня в Москве", text);
        Assert.Contains("Завтра в Москве", text);
        Assert.DoesNotContain("После периода", text);
    }

    /// <summary>
    /// Создаёт файл с одной заметкой на сегодня в указанном чате.
    /// </summary>
    private void WriteNotes(string allowedChats, long noteChatId, string noteText)
        => WriteNotes(allowedChats, [(DateTime.Today, noteText, noteChatId)]);

    /// <summary>
    /// Создаёт файл с произвольным набором заметок.
    /// </summary>
    private void WriteNotes(
        string allowedChats, params (DateTime Date, string Text, long ChatId)[] notes)
    {
        List<string> lines = [$"#allowed_chats: {allowedChats}"];
        lines.AddRange(notes.Select(note =>
            $"{note.Date:dd.MM.yyyy}: {note.Text} (от 01.01.2020) [#{note.ChatId}]"));
        File.WriteAllLines(_notesFilePath, lines, Encoding.UTF8);
    }

    /// <summary>
    /// Удаляет временный файл заметок.
    /// </summary>
    public void Dispose()
    {
        if (File.Exists(_notesFilePath))
            File.Delete(_notesFilePath);
        if (File.Exists($"{_notesFilePath}.timezone.txt"))
            File.Delete($"{_notesFilePath}.timezone.txt");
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
        public TestBot(string notesFilePath, TimeProvider? timeProvider = null)
            : base("123456:ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghi", notesFilePath,
                adminId: 999, timeProvider: timeProvider ?? TimeProvider.System)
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
