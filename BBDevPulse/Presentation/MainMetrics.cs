using System.Globalization;

using BBDevPulse.Abstractions;
using BBDevPulse.Math;
using BBDevPulse.Models;

namespace BBDevPulse.Presentation;

/// <summary>
/// Provides the same main metric values and reading order for every report format.
/// </summary>
internal static class MainMetrics
{
    /// <summary>
    /// Builds the three summary rows from the report's eligible observations.
    /// </summary>
    /// <param name="data">Report for the selected scope and date window.</param>
    /// <param name="calculator">Calculator used in the detailed tables.</param>
    internal static (string Label, string Value)[][] GetRows(
        ReportData data, IStatisticsCalculator calculator)
    {
        var culture = CultureInfo.InvariantCulture;
        var options = data.Parameters;
        var reports = data.Reports.Where(r => r.IncludeInMetrics).ToList();
        var ttfr = data.GetTtfrStatistics(calculator);
        var responseHours = ttfr.Count == 0 ? UNAVAILABLE
            : TimeSpan.FromDays(ttfr.P75Days).TotalHours.ToString(HOURS_FORMAT, culture);
        var mergeHours = reports.Where(r => r.MergedOn.HasValue)
            .Select(r => WorkDurationCalculator.Calculate(r.CreatedOn, r.MergedOn!.Value,
                options.ExcludeWeekend, options.ExcludedDays,
                options.ForcedIncludeDates).TotalHours);
        var sizeMode = options.PullRequestSizeMode;
        var sizes = reports.Where(r => r.HasSizeDataForMode(sizeMode))
            .Select(r => (double)r.GetSizeMetricValue(sizeMode));
        var corrections = reports.Where(r => r.HasCorrectionsData)
            .Select(r => (double)r.Corrections);

        string P75(IEnumerable<double> observations, string format = "0.##")
        {
            var ordered = observations.Order().ToArray();
            return ordered.Length == 0 ? UNAVAILABLE
                : calculator.Percentile(ordered, PERCENTILE).ToString(format, culture);
        }

        return [
            [("First Response Hours", responseHours),
             ("PRs Created", data.PullRequestsCreatedInRange.ToString(culture)),
             ("Comments per PR", P75(reports.Select(r => (double)r.Comments)))],
            [("Merge Time Hours", P75(mergeHours, HOURS_FORMAT)),
             ("PRs Merged", data.PullRequestsMergedInRange.ToString(culture)),
             ("PRs per Developer", P75(data.GetOpenedPullRequestCountsPerDeveloper()))],
            [($"PR Size ({sizeMode})", P75(sizes)),
             ("PRs Rejected", data.PullRequestsRejectedInRange.ToString(culture)),
             ("Corrections", P75(corrections))]
        ];
    }

    internal const string TITLE = "Main metrics";
    internal const string CAPTION =
        "75th percentile (P75) · PRs created, merged and rejected are totals";
    private const int PERCENTILE = 75;
    private const string HOURS_FORMAT = "0.0";
    private const string UNAVAILABLE = "N/A";
}
