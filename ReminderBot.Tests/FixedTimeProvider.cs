namespace ReminderBot.Tests;

/// <summary>
/// Провайдер времени, который всегда возвращает заранее заданный момент.
/// </summary>
internal sealed class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _now;

    /// <summary>
    /// Создаёт провайдер с фиксированным локальным временем.
    /// </summary>
    public FixedTimeProvider(DateTime now)
    {
        _now = new DateTimeOffset(now, TimeSpan.Zero);
    }

    /// <summary>
    /// Использует UTC как локальную зону, чтобы время не получало дополнительное смещение.
    /// </summary>
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    /// <summary>
    /// Возвращает фиксированное время UTC.
    /// </summary>
    public override DateTimeOffset GetUtcNow() => _now;
}
