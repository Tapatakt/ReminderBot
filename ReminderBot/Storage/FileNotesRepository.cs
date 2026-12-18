using System.Text;

namespace ReminderBot;

/// <summary>
/// Читает, сохраняет и заменяет файл заметок.
/// </summary>
internal sealed class FileNotesRepository
{
    /// <summary>
    /// Создаёт репозиторий для указанного файла.
    /// </summary>
    public FileNotesRepository(string filePath)
    {
        FilePath = filePath;
    }

    /// <summary>
    /// Путь к основному файлу заметок.
    /// </summary>
    internal string FilePath { get; }

    /// <summary>
    /// Загружает заметки и чаты, создавая пустой файл при его отсутствии.
    /// </summary>
    internal NotesFileData Load()
    {
        if (!File.Exists(FilePath))
        {
            File.WriteAllText(FilePath, $"{AllowedChatsHeaderParser.Prefix} ", Encoding.UTF8);
            return new NotesFileData([], []);
        }

        List<DateNote> notes = [];
        HashSet<long> allowedChatIds = [];
        using StreamReader reader = new(FilePath, Encoding.UTF8);
        string? firstLine = reader.ReadLine();
        if (firstLine != null && firstLine.StartsWith(AllowedChatsHeaderParser.Prefix))
            foreach (long chatId in AllowedChatsHeaderParser.Parse(firstLine))
                allowedChatIds.Add(chatId);

        int lineNumber = 1;
        while (!reader.EndOfStream)
        {
            lineNumber++;
            string? line = reader.ReadLine();
            if (string.IsNullOrWhiteSpace(line))
                continue;
            try
            {
                notes.Add(DateNoteFileSerializer.Deserialize(line));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки строки {lineNumber}: {ex.Message}");
            }
        }
        return new NotesFileData(notes, allowedChatIds);
    }

    /// <summary>
    /// Атомарно сохраняет текущие заметки и белый список.
    /// </summary>
    internal async Task SaveAsync(
        IEnumerable<DateNote> notes,
        IEnumerable<long> allowedChatIds,
        CancellationToken cancellationToken)
    {
        List<string> lines = [$"{AllowedChatsHeaderParser.Prefix} {string.Join(", ", allowedChatIds)}"];
        lines.AddRange(notes.Select(DateNoteFileSerializer.Serialize));
        await WriteNotesFileAtomicallyAsync(FilePath, lines, cancellationToken);
    }

    /// <summary>
    /// Создаёт резервную копию и заменяет основной файл загруженным.
    /// </summary>
    internal void ReplaceUploadedFile(string uploadedFilePath)
    {
        if (File.Exists(FilePath))
        {
            string backupFileName = $"{FilePath}.backup";
            if (File.Exists(backupFileName))
                File.Delete(backupFileName);
            File.Copy(FilePath, backupFileName);
        }
        File.Move(uploadedFilePath, FilePath, overwrite: true);
    }

    /// <summary>
    /// Записывает строки во временный файл и атомарно заменяет им основной.
    /// </summary>
    internal static async Task WriteNotesFileAtomicallyAsync(
        string filePath, IEnumerable<string> lines, CancellationToken cancellationToken)
    {
        string fullPath = Path.GetFullPath(filePath);
        string directory = Path.GetDirectoryName(fullPath)
            ?? throw new ArgumentException("Не удалось определить папку файла", nameof(filePath));
        string tempPath = Path.Combine(
            directory, $".{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");
        try
        {
            await File.WriteAllLinesAsync(tempPath, lines, Encoding.UTF8, cancellationToken);
            File.Move(tempPath, fullPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
                File.Delete(tempPath);
        }
    }
}
