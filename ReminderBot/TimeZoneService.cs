namespace ReminderBot;

/// <summary>
/// Управляет текущей зоной приложения и её сохранением.
/// </summary>
internal sealed class TimeZoneService
{
    private readonly TimeZoneSettingsStore _store;

    /// <summary>
    /// Загружает сохранённую зону и создаёт общий настраиваемый провайдер.
    /// </summary>
    public TimeZoneService(TimeProvider baseTimeProvider, string notesFilePath)
    {
        _store = new TimeZoneSettingsStore(notesFilePath);
        TimeZoneInfo initialZone = _store.Load(baseTimeProvider.LocalTimeZone);
        Provider = new ConfigurableTimeProvider(baseTimeProvider, initialZone);
    }

    /// <summary>
    /// Общие часы приложения с настраиваемой локальной зоной.
    /// </summary>
    internal ConfigurableTimeProvider Provider { get; }

    /// <summary>
    /// Проверяет идентификатор, сохраняет и применяет новую зону.
    /// </summary>
    internal async Task<TimeZoneInfo> SetAsync(string id, CancellationToken cancellationToken)
    {
        TimeZoneInfo timeZone = TimeZoneInfo.FindSystemTimeZoneById(id.Trim());
        await _store.SaveAsync(timeZone, cancellationToken);
        Provider.SetTimeZone(timeZone);
        return timeZone;
    }
}
