namespace ReminderBot.Tests;

/// <summary>
/// Тесты чтения и записи файлового представления заметок.
/// </summary>
public sealed class DateNoteFileFormatTests
{
    /// <summary>
    /// Проверяет восстановление всех свойств заметки из корректной строки.
    /// </summary>
    [Fact]
    public void Deserialize_ValidLine_RestoresAllProperties()
    {
        DateNote note = DateNoteFileSerializer.Deserialize(
            "18.09.2026: Встреча с клиентом (от 01.09.2026) [#-1001234567890]");

        Assert.Equal(new DateTime(2026, 9, 18), note.Date);
        Assert.Equal("Встреча с клиентом", note.Text);
        Assert.Equal(new DateTime(2026, 9, 1), note.CreatedAt);
        Assert.Equal(-1001234567890, note.ChatId);
    }

    /// <summary>
    /// Проверяет точное файловое представление заметки.
    /// </summary>
    [Fact]
    public void Serialize_FileNote_ReturnsExpectedLine()
    {
        DateNote note = DateNoteFileSerializer.Deserialize(
            "18.09.2026: Текст (от 01.09.2026) [#42]");

        Assert.Equal(
            "18.09.2026: Текст (от 01.09.2026) [#42]",
            DateNoteFileSerializer.Serialize(note));
    }

    /// <summary>
    /// Проверяет сохранение многострочного текста при цикле записи и чтения.
    /// </summary>
    [Fact]
    public void FileFormat_MultilineText_RoundTripsWithoutLosingContent()
    {
        const string line =
            "18.09.2026: Первая строка\\nВторая строка (от 01.09.2026) [#42]";
        DateNote original = DateNoteFileSerializer.Deserialize(line);

        string serialized = DateNoteFileSerializer.Serialize(original);
        DateNote restored = DateNoteFileSerializer.Deserialize(serialized);

        Assert.Equal("Первая строка\nВторая строка", original.Text);
        Assert.Equal(line, serialized);
        Assert.Equal(original.Date, restored.Date);
        Assert.Equal(original.Text, restored.Text);
        Assert.Equal(original.CreatedAt, restored.CreatedAt);
        Assert.Equal(original.ChatId, restored.ChatId);
    }

    /// <summary>
    /// Проверяет текст, который сам содержит фрагменты, похожие на метаданные.
    /// </summary>
    [Fact]
    public void FileFormat_TextWithMetadataLikeFragments_RoundTripsCorrectly()
    {
        const string text = "Дедлайн (от 12.12.2025) и код [#123]";
        DateNote original = DateNoteFileSerializer.Deserialize(
            $"18.09.2026: {text} (от 01.09.2026) [#42]");

        DateNote restored = DateNoteFileSerializer.Deserialize(
            DateNoteFileSerializer.Serialize(original));

        Assert.Equal(text, restored.Text);
        Assert.Equal(new DateTime(2026, 9, 1), restored.CreatedAt);
        Assert.Equal(42, restored.ChatId);
    }

    /// <summary>
    /// Проверяет отклонение строк, не соответствующих файловому формату.
    /// </summary>
    [Theory]
    [InlineData("не заметка")]
    [InlineData("18.09.2026: Без метаданных")]
    [InlineData("18.09.2026: Текст (от 01.09.2026)")]
    [InlineData("18.09.2026: Текст (от 01.09.2026) [#abc]")]
    [InlineData("18.09.2026: Текст (от 01.09.2026) [#42")]
    public void Deserialize_MalformedLine_ThrowsArgumentException(string line)
    {
        Assert.Throws<ArgumentException>(() => DateNoteFileSerializer.Deserialize(line));
    }

    /// <summary>
    /// Проверяет отклонение невозможных дат заметки и создания.
    /// </summary>
    [Theory]
    [InlineData("32.09.2026: Текст (от 01.09.2026) [#42]")]
    [InlineData("18.09.2026: Текст (от 32.09.2026) [#42]")]
    public void Deserialize_InvalidDate_ThrowsFormatException(string line)
    {
        Assert.Throws<FormatException>(() => DateNoteFileSerializer.Deserialize(line));
    }

    /// <summary>
    /// Проверяет отклонение идентификатора чата вне диапазона Int64.
    /// </summary>
    [Fact]
    public void Deserialize_ChatIdOutsideInt64Range_ThrowsOverflowException()
    {
        const string line =
            "18.09.2026: Текст (от 01.09.2026) [#999999999999999999999]";

        Assert.Throws<OverflowException>(() => DateNoteFileSerializer.Deserialize(line));
    }
}
