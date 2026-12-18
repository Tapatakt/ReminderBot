using System.Text;

namespace ReminderBot.Tests;

/// <summary>
/// Сквозные тесты команд бота и сохранения их изменений в файле.
/// </summary>
public sealed class BotCommandTests : IDisposable
{
    private readonly string _directory;
    private readonly string _notesFilePath;

    /// <summary>
    /// Создаёт отдельную базу с разрешённым чатом 1.
    /// </summary>
    public BotCommandTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), $"reminderbot-commands-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_directory);
        _notesFilePath = Path.Combine(_directory, "notes.txt");
        WriteFile("#allowed_chats: 1");
    }

    /// <summary>
    /// Проверяет полный цикл добавления, получения и удаления с записью на диск.
    /// </summary>
    [Fact]
    public async Task AddGetRemove_Commands_PersistChanges()
    {
        CommandTestBot bot = new(_notesFilePath);
        await bot.ProcessCommand("/add 18.12.2027: Первая");
        await bot.ProcessCommand("/add 18.12.2027: Вторая");

        await bot.ProcessCommand("/remove 18.12.2027 1");
        await bot.ProcessCommand("/get 18.12.2027");

        string response = bot.Replies[^1].Text;
        string fileContent = await File.ReadAllTextAsync(_notesFilePath);
        Assert.DoesNotContain("1. Первая", response);
        Assert.Contains("1. Вторая", response);
        Assert.DoesNotContain("Первая", fileContent);
        Assert.Contains("Вторая", fileContent);
    }

    /// <summary>
    /// Проверяет изменение белого списка и фактического доступа чата.
    /// </summary>
    [Fact]
    public async Task AddAndRemoveChat_Commands_UpdateAccessAndFile()
    {
        CommandTestBot bot = new(_notesFilePath);
        await bot.ProcessCommand("/addchat 2", chatId: 999, userId: 999);
        await bot.ProcessCommand("/ping", chatId: 2);
        await bot.ProcessCommand("/removechat 2", chatId: 999, userId: 999);
        await bot.ProcessCommand("/ping", chatId: 2);

        Assert.Equal(3, bot.Replies.Count);
        Assert.DoesNotContain("2", await File.ReadAllTextAsync(_notesFilePath));
    }

    /// <summary>
    /// Проверяет фильтрацию прошлого и других чатов с сортировкой будущих заметок.
    /// </summary>
    [Fact]
    public async Task GetAll_MixedNotes_ReturnsSortedCurrentAndFutureNotesOnly()
    {
        DateTime today = DateTime.Today;
        WriteFile(string.Join('\n',
            "#allowed_chats: 1",
            NoteLine(today.AddDays(1), "Завтра", 1),
            NoteLine(today.AddDays(-1), "Вчера", 1),
            NoteLine(today, "Сегодня", 1),
            NoteLine(today, "Другой чат", 2)));
        CommandTestBot bot = new(_notesFilePath);

        await bot.ProcessCommand("/getall");

        string response = Assert.Single(bot.Replies).Text;
        Assert.DoesNotContain("Вчера", response);
        Assert.DoesNotContain("Другой чат", response);
        Assert.True(response.IndexOf("Сегодня") < response.IndexOf("Завтра"));
    }

    /// <summary>
    /// Проверяет отправку текущего файла администратору.
    /// </summary>
    [Fact]
    public async Task Load_Admin_SendsCurrentFile()
    {
        CommandTestBot bot = new(_notesFilePath);

        await bot.ProcessCommand("/load", chatId: 999, userId: 999);

        (string path, string caption, string content) = Assert.Single(bot.Files);
        Assert.Equal(_notesFilePath, path);
        Assert.Contains("0 шт.", caption);
        Assert.Contains("#allowed_chats: 1", content);
    }

    /// <summary>
    /// Проверяет удаление сообщений, отслеживаемых текущей сессией.
    /// </summary>
    [Fact]
    public async Task Clean_AfterTrackedReply_DeletesMessage()
    {
        CommandTestBot bot = new(_notesFilePath);
        await bot.ProcessCommand("/ping");

        await bot.ProcessCommand("/clean");

        Assert.Single(bot.DeletedMessages);
        Assert.Equal(2, bot.Replies.Count);
        Assert.Contains("Удалено 1", bot.Replies[^1].Text);
    }

    /// <summary>
    /// Проверяет понятный ответ админу при загрузке без приложенного документа.
    /// </summary>
    [Fact]
    public async Task Upload_WithoutDocument_ReturnsError()
    {
        CommandTestBot bot = new(_notesFilePath);

        await bot.ProcessCommand("/upload", chatId: 999, userId: 999);

        Assert.Contains("Прикрепите файл", Assert.Single(bot.Replies).Text);
    }

    /// <summary>
    /// Проверяет различие пользовательской и административной справки.
    /// </summary>
    [Fact]
    public async Task Help_UserAndAdmin_ReturnDifferentCommandLists()
    {
        CommandTestBot bot = new(_notesFilePath);

        await bot.ProcessCommand("/help");
        await bot.ProcessCommand("/help", chatId: 2, userId: 999);

        Assert.DoesNotContain("/addchat", bot.Replies[0].Text);
        Assert.Contains("/addchat", bot.Replies[1].Text);
    }

    /// <summary>
    /// Проверяет создание отсутствующего файла при запуске бота.
    /// </summary>
    [Fact]
    public void Constructor_MissingFile_CreatesEmptyDatabase()
    {
        File.Delete(_notesFilePath);

        _ = new CommandTestBot(_notesFilePath);

        Assert.True(File.Exists(_notesFilePath));
        Assert.Contains("#allowed_chats:", File.ReadAllText(_notesFilePath));
    }

    /// <summary>
    /// Проверяет, что повреждённая строка не мешает читать корректные заметки.
    /// </summary>
    [Fact]
    public async Task Constructor_MalformedNote_LoadsOtherNotes()
    {
        WriteFile(
            "#allowed_chats: 1\n" +
            "повреждённая строка\n" +
            NoteLine(new DateTime(2027, 12, 18), "Корректная", 1));
        CommandTestBot bot = new(_notesFilePath);

        await bot.ProcessCommand("/get 18.12.2027");

        Assert.Contains("Корректная", Assert.Single(bot.Replies).Text);
    }

    /// <summary>
    /// Возвращает строку заметки в файловом формате.
    /// </summary>
    private static string NoteLine(DateTime date, string text, long chatId)
        => $"{date:dd.MM.yyyy}: {text} (от 01.01.2020) [#{chatId}]";

    /// <summary>
    /// Полностью заменяет содержимое тестовой базы.
    /// </summary>
    private void WriteFile(string content) => File.WriteAllText(_notesFilePath, content, Encoding.UTF8);

    /// <summary>
    /// Удаляет временную папку с базой.
    /// </summary>
    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }
}
