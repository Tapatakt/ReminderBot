using System.Text;

namespace ReminderBot.Tests;

/// <summary>
/// Интеграционные тесты административной настройки часового пояса.
/// </summary>
public sealed class TimeZoneCommandTests : IDisposable
{
    private readonly string _directory;
    private readonly string _notesFilePath;

    /// <summary>
    /// Создаёт отдельную базу и настройки для каждого теста.
    /// </summary>
    public TimeZoneCommandTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), $"reminderbot-timezone-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_directory);
        _notesFilePath = Path.Combine(_directory, "notes.txt");
        File.WriteAllText(_notesFilePath, "#allowed_chats: 1", Encoding.UTF8);
    }

    /// <summary>
    /// Проверяет установку зоны, локальное время и восстановление из файла.
    /// </summary>
    [Fact]
    public async Task TimeZone_SetAndReload_RestoresConfiguredZone()
    {
        CommandTestBot firstBot = new(_notesFilePath, FixedUtcNow());

        await firstBot.ProcessCommand("/timezone Europe/Moscow", chatId: 999, userId: 999);

        Assert.Contains("Europe/Moscow", firstBot.Replies[0].Text);
        Assert.Contains("19.12.2026 01:30:00 +03:00", firstBot.Replies[1].Text);
        CommandTestBot secondBot = new(_notesFilePath, FixedUtcNow());
        await secondBot.ProcessCommand("/timezone", chatId: 999, userId: 999);
        Assert.Contains("Europe/Moscow", Assert.Single(secondBot.Replies).Text);
    }

    /// <summary>
    /// Проверяет немедленное применение новой зоны к относительной дате.
    /// </summary>
    [Fact]
    public async Task TimeZone_ChangeZone_ImmediatelyAffectsDateParsing()
    {
        CommandTestBot bot = new(_notesFilePath, FixedUtcNow());
        await bot.ProcessCommand("/timezone Europe/Moscow", chatId: 999, userId: 999);

        await bot.ProcessCommand("/add 18.12: Уже прошедший день в Москве");

        Assert.Contains("18.12.2027", bot.Replies[^1].Text);
    }

    /// <summary>
    /// Проверяет отклонение неизвестной зоны без создания файла настройки.
    /// </summary>
    [Fact]
    public async Task TimeZone_InvalidId_ReturnsErrorAndKeepsCurrentZone()
    {
        CommandTestBot bot = new(_notesFilePath, FixedUtcNow());

        await bot.ProcessCommand("/timezone Invalid/Zone", chatId: 999, userId: 999);
        await bot.ProcessCommand("/timezone", chatId: 999, userId: 999);

        Assert.Contains("❌", bot.Replies[0].Text);
        Assert.Contains("UTC", bot.Replies[1].Text);
        Assert.False(File.Exists($"{_notesFilePath}.timezone.txt"));
    }

    /// <summary>
    /// Проверяет, что обычный пользователь не может менять глобальную зону.
    /// </summary>
    [Fact]
    public async Task TimeZone_NonAdmin_IsIgnored()
    {
        CommandTestBot bot = new(_notesFilePath, FixedUtcNow());

        await bot.ProcessCommand("/timezone UTC");

        Assert.Empty(bot.Replies);
        Assert.False(File.Exists($"{_notesFilePath}.timezone.txt"));
    }

    /// <summary>
    /// Возвращает фиксированное UTC-время, в котором в Москве уже следующие сутки.
    /// </summary>
    private static FixedTimeProvider FixedUtcNow()
        => new(new DateTime(2026, 12, 18, 22, 30, 0));

    /// <summary>
    /// Удаляет базу и сохранённую настройку зоны.
    /// </summary>
    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }
}
