namespace ReminderBot.Tests;

/// <summary>
/// Тесты атомарной замены файла заметок.
/// </summary>
public sealed class AtomicFileWriteTests : IDisposable
{
    private readonly string _directory;

    /// <summary>
    /// Создаёт отдельную временную папку для файлов теста.
    /// </summary>
    public AtomicFileWriteTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), $"reminderbot-atomic-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_directory);
    }

    /// <summary>
    /// Проверяет замену существующего содержимого без остаточных временных файлов.
    /// </summary>
    [Fact]
    public async Task WriteNotesFileAtomically_ExistingFile_ReplacesContents()
    {
        string path = Path.Combine(_directory, "notes.txt");
        await File.WriteAllLinesAsync(path, ["старая строка"]);

        await FileNotesRepository.WriteNotesFileAtomicallyAsync(
            path, ["первая строка", "вторая строка"], CancellationToken.None);

        Assert.Equal(["первая строка", "вторая строка"], await File.ReadAllLinesAsync(path));
        Assert.Single(Directory.GetFiles(_directory));
    }

    /// <summary>
    /// Проверяет создание отсутствующего файла через тот же механизм.
    /// </summary>
    [Fact]
    public async Task WriteNotesFileAtomically_MissingFile_CreatesFile()
    {
        string path = Path.Combine(_directory, "notes.txt");

        await FileNotesRepository.WriteNotesFileAtomicallyAsync(
            path, ["#allowed_chats: 1"], CancellationToken.None);

        Assert.Equal(["#allowed_chats: 1"], await File.ReadAllLinesAsync(path));
        Assert.Single(Directory.GetFiles(_directory));
    }

    /// <summary>
    /// Проверяет, что отмена записи сохраняет старый файл и удаляет временный.
    /// </summary>
    [Fact]
    public async Task WriteNotesFileAtomically_CancelledWrite_PreservesOriginalFile()
    {
        string path = Path.Combine(_directory, "notes.txt");
        await File.WriteAllLinesAsync(path, ["старая строка"]);
        using CancellationTokenSource cts = new();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            FileNotesRepository.WriteNotesFileAtomicallyAsync(path, ["новая строка"], cts.Token));

        Assert.Equal(["старая строка"], await File.ReadAllLinesAsync(path));
        Assert.Single(Directory.GetFiles(_directory));
    }

    /// <summary>
    /// Удаляет временную папку и все её файлы.
    /// </summary>
    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }
}
