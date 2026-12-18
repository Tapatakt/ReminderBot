using System.Collections.Concurrent;

namespace ReminderBot;

/// <summary>
/// Ограниченно хранит идентификаторы отправленных сообщений для /clean.
/// </summary>
internal sealed class MessageTracker
{
    private const int MaxPerChat = 100;
    private const int MaxTotal = 10000;
    private readonly ConcurrentDictionary<long, ConcurrentQueue<int>> _messages = new();
    private int _total;

    /// <summary>
    /// Добавляет сообщение и удаляет старые записи при превышении лимитов.
    /// </summary>
    internal void Track(long chatId, int messageId)
    {
        ConcurrentQueue<int> queue = _messages.GetOrAdd(chatId, _ => new ConcurrentQueue<int>());
        queue.Enqueue(messageId);
        int total = Interlocked.Increment(ref _total);
        if (queue.Count > MaxPerChat)
            queue.TryDequeue(out _);
        if (total > MaxTotal)
        {
            foreach (ConcurrentQueue<int> q in _messages.Values)
                while (q.Count > MaxPerChat / 2 && q.TryDequeue(out _)) { }
            Interlocked.Exchange(ref _total, _messages.Values.Sum(q => q.Count));
        }
    }

    /// <summary>
    /// Атомарно забирает все отслеживаемые сообщения чата.
    /// </summary>
    internal List<int> Take(long chatId)
    {
        if (!_messages.TryGetValue(chatId, out ConcurrentQueue<int>? queue) || queue.IsEmpty)
            return [];
        List<int> ids = [.. queue];
        while (queue.TryDequeue(out _)) { }
        Interlocked.Add(ref _total, -ids.Count);
        return ids;
    }
}
