namespace ReminderBot.Tests;

/// <summary>
/// Тесты проверки обязательных настроек приложения.
/// </summary>
public sealed class AppConfigTests
{
    /// <summary>
    /// Проверяет, что полностью корректная конфигурация проходит валидацию.
    /// </summary>
    [Fact]
    public void Validate_ValidConfig_DoesNotThrow()
    {
        AppConfig config = new()
        {
            Token = "token",
            AdminId = 123,
            NotesFileName = "custom-notes.txt"
        };

        config.Validate();
    }

    /// <summary>
    /// Проверяет обязательность и допустимые значения отдельных настроек.
    /// </summary>
    [Theory]
    [InlineData("", 123, "notes.txt", "Token")]
    [InlineData(" ", 123, "notes.txt", "Token")]
    [InlineData("token", 0, "notes.txt", "AdminId")]
    [InlineData("token", -1, "notes.txt", "AdminId")]
    [InlineData("token", 123, "", "NotesFileName")]
    [InlineData("token", 123, " ", "NotesFileName")]
    public void Validate_InvalidSetting_ThrowsWithSettingName(
        string token, long adminId, string notesFileName, string expectedSetting)
    {
        AppConfig config = new()
        {
            Token = token,
            AdminId = adminId,
            NotesFileName = notesFileName
        };

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(config.Validate);
        Assert.Contains(expectedSetting, exception.Message);
    }

    /// <summary>
    /// Проверяет одновременный вывод всех отсутствующих обязательных настроек.
    /// </summary>
    [Fact]
    public void Validate_SeveralInvalidSettings_ReportsAllOfThem()
    {
        AppConfig config = new() { Token = "", AdminId = 0, NotesFileName = "" };

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(config.Validate);

        Assert.Contains("Token", exception.Message);
        Assert.Contains("AdminId", exception.Message);
        Assert.Contains("NotesFileName", exception.Message);
    }
}
