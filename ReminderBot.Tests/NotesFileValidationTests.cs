using System.Text;

namespace ReminderBot.Tests;

/// <summary>
/// Тесты валидации файлов, загружаемых командой /upload.
/// </summary>
public sealed class NotesFileValidationTests
{
    /// <summary>
    /// Проверяет корректные заголовки, пустые базы и файлы с заметками.
    /// </summary>
    [Theory]
    [InlineData("#allowed_chats: ")]
    [InlineData("#allowed_chats: 1, -1001234567890")]
    [InlineData("#allowed_chats: 1,, 2")]
    [InlineData("#allowed_chats: 1\n15.02.2025: Встреча (от 08.02.2025) [#1]")]
    [InlineData("#allowed_chats: 1\n\n15.02.2025: Встреча (от 08.02.2025) [#1]")]
    public async Task ValidateNotesFile_ValidFile_ReturnsSuccess(string content)
    {
        NotesFileValidationResult result = await Validate(content);

        Assert.True(result.IsValid, result.ErrorMessage);
        Assert.Equal(string.Empty, result.ErrorMessage);
    }

    /// <summary>
    /// Проверяет отклонение нечисловых и слишком больших идентификаторов чатов.
    /// </summary>
    [Theory]
    [InlineData("#allowed_chats: abc")]
    [InlineData("#allowed_chats: 1, abc")]
    [InlineData("#allowed_chats: 999999999999999999999")]
    public async Task ValidateNotesFile_InvalidChatId_ReturnsFailure(string content)
    {
        NotesFileValidationResult result = await Validate(content);

        Assert.False(result.IsValid);
        Assert.Contains("разрешённых чатов", result.ErrorMessage);
    }

    /// <summary>
    /// Проверяет отклонение пустого файла.
    /// </summary>
    [Fact]
    public async Task ValidateNotesFile_EmptyFile_ReturnsFailure()
    {
        NotesFileValidationResult result = await Validate(string.Empty);

        Assert.False(result.IsValid);
        Assert.Contains("Файл пуст", result.ErrorMessage);
    }

    /// <summary>
    /// Проверяет, что заголовок разрешённых чатов обязателен в первой строке.
    /// </summary>
    [Theory]
    [InlineData("15.02.2025: Встреча (от 08.02.2025) [#1]")]
    [InlineData("\n#allowed_chats: 1")]
    [InlineData(" #allowed_chats: 1")]
    public async Task ValidateNotesFile_MissingHeader_ReturnsFailure(string content)
    {
        NotesFileValidationResult result = await Validate(content);

        Assert.False(result.IsValid);
        Assert.Contains("Первая строка", result.ErrorMessage);
    }

    /// <summary>
    /// Проверяет, что повторный заголовок не может маскироваться под корректный файл.
    /// </summary>
    [Fact]
    public async Task ValidateNotesFile_RepeatedHeader_ReturnsFailureWithLineNumber()
    {
        NotesFileValidationResult result = await Validate(
            "#allowed_chats: 1\n#allowed_chats: 2");

        Assert.False(result.IsValid);
        Assert.Contains("строке 2", result.ErrorMessage);
    }

    /// <summary>
    /// Проверяет отклонение повреждённой заметки с указанием номера строки.
    /// </summary>
    [Fact]
    public async Task ValidateNotesFile_InvalidNote_ReturnsFailureWithLineNumber()
    {
        NotesFileValidationResult result = await Validate(
            "#allowed_chats: 1\n15.02.2025: Неправильная строка");

        Assert.False(result.IsValid);
        Assert.Contains("строке 2", result.ErrorMessage);
    }

    /// <summary>
    /// Записывает содержимое во временный файл, валидирует его и удаляет файл.
    /// </summary>
    private static async Task<NotesFileValidationResult> Validate(string content)
    {
        string path = Path.Combine(
            Path.GetTempPath(), $"reminderbot-validation-{Guid.NewGuid():N}.txt");
        await File.WriteAllTextAsync(path, content, Encoding.UTF8);

        try
        {
            return await NotesFileValidator.ValidateAsync(path);
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }
}
