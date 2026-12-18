namespace ReminderBot.Tests;

/// <summary>
/// Тесты разбиения длинных сообщений Telegram.
/// </summary>
public sealed class TelegramMessageSplitterTests
{
    /// <summary>
    /// Проверяет, что короткий текст и пустая строка не дают лишних частей.
    /// </summary>
    [Theory]
    [InlineData("Короткий текст", 1)]
    [InlineData("", 0)]
    public void Split_TextWithinLimit_ReturnsExpectedPartCount(string text, int expectedCount)
    {
        IReadOnlyList<string> parts = TelegramMessageSplitter.Split(text);

        Assert.Equal(expectedCount, parts.Count);
        Assert.Equal(text, string.Concat(parts));
    }

    /// <summary>
    /// Проверяет разбиение по границам строк с полным сохранением текста.
    /// </summary>
    [Fact]
    public void Split_MultilineText_PrefersLineBoundaries()
    {
        string text = $"{new string('a', 6)}\n{new string('b', 6)}\n";

        IReadOnlyList<string> parts = TelegramMessageSplitter.Split(text, maxLength: 10);

        Assert.Equal(2, parts.Count);
        Assert.All(parts, part => Assert.True(part.Length <= 10));
        Assert.Equal(text, string.Concat(parts));
        Assert.EndsWith("\n", parts[0]);
    }

    /// <summary>
    /// Проверяет принудительное разбиение одиночной длинной строки.
    /// </summary>
    [Fact]
    public void Split_SingleLongLine_SplitsWithoutLosingCharacters()
    {
        string text = new('x', 25);

        IReadOnlyList<string> parts = TelegramMessageSplitter.Split(text, maxLength: 10);

        Assert.Equal(3, parts.Count);
        Assert.All(parts, part => Assert.True(part.Length <= 10));
        Assert.Equal(text, string.Concat(parts));
    }

    /// <summary>
    /// Проверяет, что граница не проходит между кодовыми единицами эмодзи.
    /// </summary>
    [Fact]
    public void Split_EmojiAtBoundary_DoesNotSplitSurrogatePair()
    {
        string text = new string('a', 9) + "😀" + new string('b', 10);

        IReadOnlyList<string> parts = TelegramMessageSplitter.Split(text, maxLength: 10);

        Assert.Equal(text, string.Concat(parts));
        Assert.All(parts, part => Assert.False(char.IsHighSurrogate(part[^1])));
        Assert.All(parts, part => Assert.False(char.IsLowSurrogate(part[0])));
    }

    /// <summary>
    /// Проверяет, что HTML-сущность целиком остаётся в одной части.
    /// </summary>
    [Fact]
    public void Split_HtmlEntityAtBoundary_DoesNotSplitEntity()
    {
        string text = new string('a', 8) + "&amp;" + new string('b', 10);

        IReadOnlyList<string> parts = TelegramMessageSplitter.Split(text, maxLength: 10);

        Assert.Equal(text, string.Concat(parts));
        Assert.Single(parts, part => part.Contains("&amp;"));
        Assert.DoesNotContain(parts, part => part.EndsWith("&am"));
    }

    /// <summary>
    /// Проверяет проверку максимально допустимой длины.
    /// </summary>
    [Fact]
    public void Split_NonPositiveLimit_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => TelegramMessageSplitter.Split("текст", maxLength: 0));
    }
}
