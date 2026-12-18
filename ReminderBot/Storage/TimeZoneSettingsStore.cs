namespace ReminderBot;

/// <summary>
/// Читает и сохраняет идентификатор часового пояса рядом с базой заметок.
/// </summary>
internal sealed class TimeZoneSettingsStore
{
    private readonly string _settingsFilePath;

    /// <summary>
    /// Создаёт хранилище настройки для указанного файла заметок.
    /// </summary>
    public TimeZoneSettingsStore(string notesFilePath)
    {
        _settingsFilePath = $"{notesFilePath}.timezone.txt";
    }

    /// <summary>
    /// Загружает сохранённую зону или возвращает зону базовых часов.
    /// </summary>
    internal TimeZoneInfo Load(TimeZoneInfo fallback)
    {
        if (!File.Exists(_settingsFilePath))
            return fallback;
        try
        {
            string id = File.ReadAllText(_settingsFilePath).Trim();
            return string.IsNullOrWhiteSpace(id) ? fallback : TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException or IOException)
        {
            Console.WriteLine($"Не удалось загрузить часовой пояс: {ex.Message}");
            return fallback;
        }
    }

    /// <summary>
    /// Атомарно сохраняет идентификатор выбранной зоны.
    /// </summary>
    internal async Task SaveAsync(TimeZoneInfo timeZone, CancellationToken cancellationToken)
        => await FileNotesRepository.WriteNotesFileAtomicallyAsync(
            _settingsFilePath, [timeZone.Id], cancellationToken);
}
