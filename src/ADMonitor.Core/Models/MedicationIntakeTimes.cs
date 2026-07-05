namespace ADMonitor.Core.Models;

public static class MedicationIntakeTimes
{
    public static IReadOnlyList<string> ParseList(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return [];

        return value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(IsValidTime)
            .OrderBy(x => x, StringComparer.Ordinal)
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    public static string FormatList(IEnumerable<string> times) =>
        string.Join(",", ParseList(string.Join(",", times)));

    public static string AddTime(string current, TimeSpan time)
    {
        var list = ParseList(current).ToList();
        var formatted = time.ToString(@"hh\:mm");
        if (!list.Contains(formatted, StringComparer.Ordinal))
            list.Add(formatted);

        return FormatList(list);
    }

    public static string RemoveTime(string current, string time)
    {
        var list = ParseList(current)
            .Where(x => !x.Equals(time, StringComparison.Ordinal))
            .ToList();
        return FormatList(list);
    }

    public static string ToDisplay(string? value)
    {
        var list = ParseList(value);
        return list.Count == 0 ? "Время приёма не указано" : string.Join(", ", list);
    }

    private static bool IsValidTime(string value) =>
        TimeSpan.TryParseExact(value, @"hh\:mm", null, out _);
}
