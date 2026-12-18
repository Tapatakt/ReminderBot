namespace ReminderBot;

/// <summary>
/// Распознаёт русские названия дней недели и месяцев.
/// </summary>
internal static class RussianDateVocabulary
{
    /// <summary>
    /// Возвращает день недели по точному названию или небольшой опечатке.
    /// </summary>
    internal static DayOfWeek? ParseDayOfWeek(string str)
    {
        str = str.ToLower().Trim();
        Dictionary<string, DayOfWeek> days = new()
        {
            { "понедельник", DayOfWeek.Monday }, { "пн", DayOfWeek.Monday },
            { "вторник", DayOfWeek.Tuesday }, { "вт", DayOfWeek.Tuesday },
            { "среда", DayOfWeek.Wednesday }, { "ср", DayOfWeek.Wednesday },
            { "четверг", DayOfWeek.Thursday }, { "чт", DayOfWeek.Thursday },
            { "пятница", DayOfWeek.Friday }, { "пт", DayOfWeek.Friday },
            { "суббота", DayOfWeek.Saturday }, { "сб", DayOfWeek.Saturday },
            { "воскресенье", DayOfWeek.Sunday }, { "вс", DayOfWeek.Sunday }
        };

        foreach (KeyValuePair<string, DayOfWeek> kvp in days)
            if (str == kvp.Key || (LevenshteinDistance(str, kvp.Key) < 2 && kvp.Key.Length >= 3))
                return kvp.Value;
        return null;
    }

    /// <summary>
    /// Возвращает номер месяца по точному русскому названию.
    /// </summary>
    internal static int? ParseMonth(string str)
    {
        str = str.ToLower().Trim();
        Dictionary<string, int> months = new()
        {
            { "январь", 1 }, { "января", 1 }, { "янв", 1 },
            { "февраль", 2 }, { "февраля", 2 }, { "фев", 2 },
            { "март", 3 }, { "марта", 3 }, { "мар", 3 },
            { "апрель", 4 }, { "апреля", 4 }, { "апр", 4 },
            { "май", 5 }, { "мая", 5 },
            { "июнь", 6 }, { "июня", 6 }, { "июн", 6 },
            { "июль", 7 }, { "июля", 7 }, { "июл", 7 },
            { "август", 8 }, { "августа", 8 }, { "авг", 8 },
            { "сентябрь", 9 }, { "сентября", 9 }, { "сен", 9 },
            { "октябрь", 10 }, { "октября", 10 }, { "окт", 10 },
            { "ноябрь", 11 }, { "ноября", 11 }, { "ноя", 11 },
            { "декабрь", 12 }, { "декабря", 12 }, { "дек", 12 }
        };

        foreach (KeyValuePair<string, int> kvp in months)
            if (str == kvp.Key)
                return kvp.Value;
        return null;
    }

    /// <summary>
    /// Вычисляет расстояние Левенштейна между двумя строками.
    /// </summary>
    private static int LevenshteinDistance(string s1, string s2)
    {
        int[,] d = new int[s1.Length + 1, s2.Length + 1];
        for (int i = 0; i <= s1.Length; i++)
            d[i, 0] = i;
        for (int j = 0; j <= s2.Length; j++)
            d[0, j] = j;

        for (int j = 1; j <= s2.Length; j++)
            for (int i = 1; i <= s1.Length; i++)
            {
                int cost = s1[i - 1] == s2[j - 1] ? 0 : 1;
                d[i, j] = Math.Min(
                    Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                    d[i - 1, j - 1] + cost);
            }
        return d[s1.Length, s2.Length];
    }
}
