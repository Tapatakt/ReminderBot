using Microsoft.Extensions.Configuration;

namespace ReminderBot;
internal class Program
{
    static async Task Main()
    {
        // Строим конфигурацию: переменные окружения > user-secrets > config.json
        IConfiguration configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("config.json", optional: true, reloadOnChange: true)
            .AddUserSecrets<Program>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        // Читаем и проверяем настройки до создания бота
        AppConfig botConfig = configuration.Get<AppConfig>() ?? new AppConfig();
        botConfig.Validate();

        Bot bot = new(botConfig.Token, botConfig.NotesFileName, botConfig.AdminId);
        bot.Start();

        Console.WriteLine("Бот запущен.");
        await Task.Delay(-1);
    }
}
