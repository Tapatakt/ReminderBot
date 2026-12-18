using System.Net;
using System.Text;

namespace ReminderBot;

/// <summary>
/// Планирует ежедневные дайджесты и рассылает их разрешённым чатам.
/// </summary>
internal sealed class ReminderScheduler
{
    private readonly NotesService _notesService;
    private readonly TimeProvider _timeProvider;
    private readonly Func<long, string, CancellationToken, Task> _sendHtmlAsync;
    private readonly CancellationTokenSource _cts = new();
    private TaskCompletionSource _scheduleChanged = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// Создаёт планировщик с сервисом заметок и делегатом HTML-отправки.
    /// </summary>
    public ReminderScheduler(
        NotesService notesService,
        TimeProvider timeProvider,
        Func<long, string, CancellationToken, Task> sendHtmlAsync)
    {
        _notesService = notesService;
        _timeProvider = timeProvider;
        _sendHtmlAsync = sendHtmlAsync;
    }

    /// <summary>
    /// Запускает фоновой цикл ожидания следующей рассылки.
    /// </summary>
    internal void Start() => _ = Task.Run(() => RunAsync(_cts.Token));

    /// <summary>
    /// Прерывает текущее ожидание, чтобы пересчитать 01:00 после смены зоны.
    /// </summary>
    internal void Reschedule()
        => Interlocked.Exchange(
            ref _scheduleChanged,
            new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously)).TrySetResult();

    /// <summary>
    /// Формирует и отправляет дайджест для текущего дня.
    /// </summary>
    internal async Task SendDailyDigestAsync(CancellationToken cancellationToken)
    {
        DateTime today = _timeProvider.GetLocalNow().Date;
        int daysLookahead = today.DayOfWeek == DayOfWeek.Sunday ? 8 : 2;
        DateTime endDate = today.AddDays(daysLookahead);
        Dictionary<long, List<DateNote>> notesByChat =
            await _notesService.GetDigestNotesAsync(today, endDate, cancellationToken);
        if (notesByChat.Count == 0)
            return;

        string periodName = daysLookahead == 8 ? "неделю" : "2 дня";
        foreach (KeyValuePair<long, List<DateNote>> pair in notesByChat)
        {
            if (pair.Value.Count == 0)
                continue;
            string text = BuildDigest(pair.Value, periodName);
            try
            {
                foreach (string part in TelegramMessageSplitter.Split(text))
                    await _sendHtmlAsync(pair.Key, part, cancellationToken);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Не удалось отправить дайджест в чат {pair.Key}: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Ожидает 01:00 следующего подходящего дня и запускает рассылку.
    /// </summary>
    private async Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                Task changeTask = _scheduleChanged.Task;
                DateTime now = _timeProvider.GetLocalNow().DateTime;
                DateTime nextRun = now.Date.AddHours(1);
                if (now.Hour >= 1)
                    nextRun = nextRun.AddDays(1);
                Task delayTask = Task.Delay(nextRun - now, cancellationToken);
                Task completedTask = await Task.WhenAny(delayTask, changeTask);
                if (completedTask == changeTask)
                    continue;
                await delayTask;
                await SendDailyDigestAsync(cancellationToken);
                await Task.Delay(TimeSpan.FromMinutes(1), cancellationToken);
            }
            catch (TaskCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка в планировщике: {ex.Message}");
                await Task.Delay(TimeSpan.FromHours(6), cancellationToken);
            }
        }
    }

    /// <summary>
    /// Форматирует дайджест с экранированным пользовательским текстом.
    /// </summary>
    private static string BuildDigest(List<DateNote> notes, string periodName)
    {
        StringBuilder builder = new();
        builder.AppendLine($"<b>🔔 Напоминание на {periodName}:</b>");
        builder.AppendLine();
        DateTime lastDate = DateTime.MinValue;
        foreach (DateNote note in notes)
        {
            if (note.Date != lastDate)
            {
                builder.AppendLine($"📅 {note.Date:dd.MM.yyyy} ({note.DayName()})");
                lastDate = note.Date;
            }
            builder.AppendLine(WebUtility.HtmlEncode(note.Text));
            builder.AppendLine();
        }
        return builder.ToString();
    }
}
