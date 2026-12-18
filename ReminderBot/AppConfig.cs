namespace ReminderBot;

/// <summary>
/// Настройки запуска бота.
/// </summary>
public class AppConfig
{
    /// <summary>
    /// Токен Telegram-бота.
    /// </summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>
    /// Идентификатор пользователя Telegram с правами администратора.
    /// </summary>
    public long AdminId { get; set; } = 0;

    /// <summary>
    /// Путь к файлу хранения заметок.
    /// </summary>
    public string NotesFileName { get; set; } = "notes.txt";

    /// <summary>
    /// Проверяет обязательные настройки и сообщает обо всех ошибках сразу.
    /// </summary>
    public void Validate()
    {
        List<string> errors = [];
        if (string.IsNullOrWhiteSpace(Token))
            errors.Add("Token: укажите непустой токен Telegram-бота");
        if (AdminId <= 0)
            errors.Add("AdminId: укажите положительный идентификатор пользователя Telegram");
        if (string.IsNullOrWhiteSpace(NotesFileName))
            errors.Add("NotesFileName: укажите непустой путь к файлу заметок");

        if (errors.Count > 0)
            throw new InvalidOperationException(
                $"Ошибка конфигурации:{Environment.NewLine}- {string.Join($"{Environment.NewLine}- ", errors)}");
    }
}
