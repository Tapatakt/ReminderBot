namespace ReminderBot;

/// <summary>
/// TimeProvider с возможностью смены локального часового пояса во время работы.
/// </summary>
internal sealed class ConfigurableTimeProvider : TimeProvider
{
    private readonly TimeProvider _inner;
    private readonly object _zoneLock = new();
    private TimeZoneInfo _timeZone;

    /// <summary>
    /// Создаёт провайдер поверх базовых часов и начальной зоны.
    /// </summary>
    public ConfigurableTimeProvider(TimeProvider inner, TimeZoneInfo timeZone)
    {
        _inner = inner;
        _timeZone = timeZone;
    }

    /// <summary>
    /// Возникает после успешной смены зоны.
    /// </summary>
    internal event EventHandler? TimeZoneChanged;

    /// <summary>
    /// Текущая зона, используемая базовой реализацией GetLocalNow.
    /// </summary>
    public override TimeZoneInfo LocalTimeZone
    {
        get { lock (_zoneLock) return _timeZone; }
    }

    /// <summary>
    /// Делегирует UTC-время базовому провайдеру.
    /// </summary>
    public override DateTimeOffset GetUtcNow() => _inner.GetUtcNow();

    /// <summary>
    /// Устанавливает новую зону и уведомляет подписчиков.
    /// </summary>
    internal void SetTimeZone(TimeZoneInfo timeZone)
    {
        lock (_zoneLock) _timeZone = timeZone;
        TimeZoneChanged?.Invoke(this, EventArgs.Empty);
    }
}
