using System.Globalization;

namespace BBDevPulse.Configuration;

/// <summary>Report bounds in UTC and exceptions to the working calendar.</summary>
/// <param name="From">Inclusive start of the report window.</param>
/// <param name="ToExclusive">Exclusive end for an explicit date range.</param>
/// <param name="ExcludedDays">Dates to exclude from working time.</param>
/// <param name="ForcedIncludeDates">Dates that override other working-time rules.</param>
internal sealed record ReportCalendar(
    DateTimeOffset From,
    DateTimeOffset? ToExclusive,
    DateOnly[] ExcludedDays,
    DateOnly[] ForcedIncludeDates)
{
    /// <summary>Resolves the configured report window and working dates.</summary>
    /// <param name="options">Bitbucket report settings.</param>
    internal static ReportCalendar FromOptions(BitbucketOptions options)
    {
        var (from, toExclusive) = ResolveWindow(options);
        return new ReportCalendar(
            from,
            toExclusive,
            ParseDates(options.ExcludedDays, "excluded day"),
            ParseDates(options.ForcedIncludeDates, "forced include date"));
    }

    private static (DateTimeOffset From, DateTimeOffset? ToExclusive) ResolveWindow(
        BitbucketOptions options)
    {
        var hasStart = !string.IsNullOrWhiteSpace(options.FromDate);
        var hasEnd = !string.IsNullOrWhiteSpace(options.ToDate);
        if (hasStart != hasEnd)
        {
            throw new FormatException(
                "Bitbucket:FromDate and Bitbucket:ToDate must be configured together.");
        }

        if (hasStart)
        {
            var from = ParseDate(options.FromDate!, nameof(options.FromDate));
            var to = ParseDate(options.ToDate!, nameof(options.ToDate));
            if (to < from)
            {
                throw new FormatException(
                    $"ToDate '{to:yyyy-MM-dd}' must be on or after " +
                    $"FromDate '{from:yyyy-MM-dd}'.");
            }

            if (to == DateOnly.MaxValue)
            {
                throw new FormatException("Bitbucket:ToDate must be before 9999-12-31.");
            }

            return (UtcMidnight(from), UtcMidnight(to.AddDays(1)));
        }

        if (options.Days is not > 0)
        {
            throw new FormatException("Bitbucket:Days must be greater than 0 when " +
                "Bitbucket:FromDate and Bitbucket:ToDate are not configured.");
        }

        var now = DateTimeOffset.UtcNow;
        if (options.Days.Value > (now - DateTimeOffset.MinValue).Days)
        {
            throw new FormatException(
                "Bitbucket:Days extends before the earliest supported date.");
        }

        return (now.AddDays(-options.Days.Value), null);
    }

    private static DateTimeOffset UtcMidnight(DateOnly day) =>
        new(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

    private static DateOnly[] ParseDates(IReadOnlyList<string>? values, string label) =>
        values is null ? [] : [.. values
            .Where(static value => !string.IsNullOrWhiteSpace(value))
            .Select(value => ParseDate(value, label))];

    private static DateOnly ParseDate(string value, string label)
    {
        var trimmed = value.Trim();
        return DateOnly.TryParseExact(trimmed, _dateFormats, CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var date)
            ? date
            : throw new FormatException(
                $"Invalid {label} '{trimmed}'. Expected dd.MM.yyyy or yyyy-MM-dd.");
    }

    private static readonly string[] _dateFormats = ["dd.MM.yyyy", "yyyy-MM-dd"];
}
