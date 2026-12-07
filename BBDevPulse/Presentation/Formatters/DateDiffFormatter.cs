using BBDevPulse.Abstractions;

namespace BBDevPulse.Presentation.Formatters;

/// <summary>
/// Formats date differences using report-friendly thresholds.
/// </summary>
public sealed class DateDiffFormatter : IDateDiffFormatter
{
    /// <inheritdoc />
    public string Format(DateTimeOffset startPeriod, DateTimeOffset endPeriod)
    {
        var days = (endPeriod - startPeriod).TotalDays;
        if (days < 1)
        {
            var hours = days * HOURS_PER_DAY;
            return hours < 1 ? "<1h" : $"{hours:0.0} hours";
        }

        var totalHours = days * HOURS_PER_DAY;
        return $"{days:0.0} days ({totalHours:0.0} hours)";
    }

    private const int HOURS_PER_DAY = 24;
}
