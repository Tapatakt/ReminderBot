using System.Text;

namespace ReminderBot.Tests;

/// <summary>
/// Тесты прав доступа к пользовательским и административным командам.
/// </summary>
public sealed class BotAccessTests : IDisposable
{
    private readonly string _notesFilePath;

    /// <summary>
    /// Создаёт базу с разрешённым чатом 1.
    /// </summary>
    public BotAccessTests()
    {
        _notesFilePath = Path.Combine(
            Path.GetTempPath(), $"reminderbot-access-{Guid.NewGuid():N}.txt");
        File.WriteAllText(_notesFilePath, "#allowed_chats: 1", Encoding.UTF8);
    }

    /// <summary>
    /// Проверяет выполнение обычной команды в разрешённом чате.
    /// </summary>
    [Fact]
    public async Task Ping_AllowedChat_ReturnsChatId()
    {
        CommandTestBot bot = new(_notesFilePath);

        await bot.ProcessCommand("/ping");

        (long chatId, string text) = Assert.Single(bot.Replies);
        Assert.Equal(1, chatId);
        Assert.Contains("pong", text);
        Assert.Contains("chatId: 1", text);
    }

    /// <summary>
    /// Проверяет молчаливое игнорирование обычного пользователя вне разрешённого чата.
    /// </summary>
    [Fact]
    public async Task Ping_NotAllowedChat_IsIgnored()
    {
        CommandTestBot bot = new(_notesFilePath);

        await bot.ProcessCommand("/ping", chatId: 2);

        Assert.Empty(bot.Replies);
    }

    /// <summary>
    /// Проверяет, что обычный пользователь не может выполнить админскую команду.
    /// </summary>
    [Fact]
    public async Task Chats_NonAdmin_IsIgnored()
    {
        CommandTestBot bot = new(_notesFilePath);

        await bot.ProcessCommand("/chats");

        Assert.Empty(bot.Replies);
    }

    /// <summary>
    /// Проверяет админскую команду из чата вне белого списка.
    /// </summary>
    [Fact]
    public async Task Chats_AdminFromNotAllowedChat_ReturnsAllowedChats()
    {
        CommandTestBot bot = new(_notesFilePath);

        await bot.ProcessCommand("/chats", chatId: 2, userId: 999);

        (_, string text) = Assert.Single(bot.Replies);
        Assert.Contains("Разрешённые чаты", text);
        Assert.Contains("1", text);
    }

    /// <summary>
    /// Проверяет обычную команду администратора из любого чата.
    /// </summary>
    [Fact]
    public async Task Ping_AdminFromNotAllowedChat_ReturnsPong()
    {
        CommandTestBot bot = new(_notesFilePath);

        await bot.ProcessCommand("/ping", chatId: 2, userId: 999);

        (long chatId, string text) = Assert.Single(bot.Replies);
        Assert.Equal(2, chatId);
        Assert.Contains("pong", text);
    }

    /// <summary>
    /// Удаляет временный файл заметок.
    /// </summary>
    public void Dispose()
    {
        if (File.Exists(_notesFilePath))
            File.Delete(_notesFilePath);
    }
}
