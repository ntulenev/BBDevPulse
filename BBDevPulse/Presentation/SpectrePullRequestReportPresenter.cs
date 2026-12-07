using System.Globalization;

using BBDevPulse.Abstractions;
using BBDevPulse.Math;
using BBDevPulse.Models;

using Spectre.Console;

namespace BBDevPulse.Presentation;

/// <summary>
/// Spectre.Console pull request report presenter.
/// </summary>
public sealed class SpectrePullRequestReportPresenter : IPullRequestReportPresenter
{

    /// <summary>
    /// Initializes a new instance of the <see cref="SpectrePullRequestReportPresenter"/>
    /// class.
    /// </summary>
    /// <param name="dateDiffFormatter">Date difference formatter.</param>
    public SpectrePullRequestReportPresenter(IDateDiffFormatter dateDiffFormatter)
    {
        ArgumentNullException.ThrowIfNull(dateDiffFormatter);
        _dateDiffFormatter = dateDiffFormatter;
    }

    /// <inheritdoc />
    public void RenderPullRequestTable(
        ReportData reportData,
        DateTimeOffset filterDate)
    {
        ArgumentNullException.ThrowIfNull(reportData);
        var pullRequestSizeMode = reportData.Parameters.PullRequestSizeMode;
        var excludeWeekend = reportData.Parameters.ExcludeWeekend;
        var excludedDays = reportData.Parameters.ExcludedDays;
        var forcedIncludeDates = reportData.Parameters.ForcedIncludeDates;
        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("#")
            .AddColumn("Repository")
            .AddColumn("Author")
            .AddColumn("Target")
            .AddColumn("Created")
            .AddColumn("TTFR")
            .AddColumn("Last Activity")
            .AddColumn("Merged")
            .AddColumn("Rejected")
            .AddColumn("PR Age (days)")
            .AddColumn("Time to Merge")
            .AddColumn("Comments")
            .AddColumn("Corrections")
            .AddColumn("Size")
            .AddColumn("PR ID");

        var index = 1;
        foreach (var report in reportData.Reports.OrderBy(static report => report.CreatedOn))
        {
            var timeToMerge = report.MergedOn.HasValue
                ? FormatDuration(report.CreatedOn, report.MergedOn.Value, excludeWeekend, excludedDays, forcedIncludeDates)
                : "-";
            var prAge = report.State == PullRequestState.Open
                ? WorkDurationCalculator.Calculate(report.CreatedOn, DateTimeOffset.UtcNow, excludeWeekend, excludedDays, forcedIncludeDates)
                    .TotalDays
                    .ToString("0.0", CultureInfo.InvariantCulture)
                : "-";
            var ttfr = report.FirstReactionOn.HasValue
                ? FormatDuration(report.CreatedOn, report.FirstReactionOn.Value, excludeWeekend, excludedDays, forcedIncludeDates)
                : "-";
            var size = FormatPullRequestSize(report, pullRequestSizeMode);
            var createdCell = report.CreatedOn < filterDate && !report.IsActivityOnlyMatch
                ? $"[red]{report.CreatedOn:yyyy-MM-dd}[/]"
                : FormatCell(report.CreatedOn.ToString(DATE_FORMAT, CultureInfo.InvariantCulture), report.IsActivityOnlyMatch);
            _ = table.AddRow(
                FormatCell(index.ToString(CultureInfo.InvariantCulture), report.IsActivityOnlyMatch),
                FormatCell(report.Repository, report.IsActivityOnlyMatch),
                FormatCell(report.Author, report.IsActivityOnlyMatch),
                FormatCell(report.TargetBranch, report.IsActivityOnlyMatch),
                createdCell,
                FormatCell(ttfr, report.IsActivityOnlyMatch),
                FormatCell(report.LastActivity.ToString(DATE_FORMAT, CultureInfo.InvariantCulture), report.IsActivityOnlyMatch),
                FormatCell(report.MergedOn?.ToString(DATE_FORMAT, CultureInfo.InvariantCulture) ?? "-", report.IsActivityOnlyMatch),
                FormatCell(report.RejectedOn?.ToString(DATE_FORMAT, CultureInfo.InvariantCulture) ?? "-", report.IsActivityOnlyMatch),
                FormatCell(prAge, report.IsActivityOnlyMatch),
                FormatCell(timeToMerge, report.IsActivityOnlyMatch),
                FormatCell(report.Comments.ToString(CultureInfo.InvariantCulture), report.IsActivityOnlyMatch),
                FormatCell(report.HasCorrectionsData ? report.Corrections.ToString(CultureInfo.InvariantCulture) : "Unavailable", report.IsActivityOnlyMatch),
                FormatCell(size, report.IsActivityOnlyMatch),
                FormatCell(report.Id.Value.ToString(CultureInfo.InvariantCulture), report.IsActivityOnlyMatch)
        );

            index++;
        }

        AnsiConsole.Write(new Rule("Pull Requests").RuleStyle("grey"));
        AnsiConsole.Write(table);
        if (reportData.Reports.Any(static report => report.IsActivityOnlyMatch))
        {
            AnsiConsole.MarkupLine(
                $"[{ACTIVITY_ONLY_MARKUP_COLOR}]Orange rows indicate PRs authored outside the selected team but with team activity. They do not count in PR metrics and are used only for comment/approval counts in developer stats.[/]");
        }
    }

    private static string FormatCell(string value, bool highlight)
    {
        var escaped = Markup.Escape(value);
        return highlight
            ? $"[{ACTIVITY_ONLY_MARKUP_COLOR}]{escaped}[/]"
            : escaped;
    }

    private static string FormatPullRequestSize(
        PullRequestReport report,
        PullRequestSizeMode sizeMode)
    {
        if (!report.HasSizeDataForMode(sizeMode))
        {
            return "Unavailable";
        }

        var sizeValue = report.GetSizeMetricValue(sizeMode);
        var tier = report.GetSizeTier(sizeMode);
        return $"{tier} ({sizeValue.ToString(CultureInfo.InvariantCulture)})";
    }

    private string FormatDuration(
        DateTimeOffset start,
        DateTimeOffset end,
        bool excludeWeekend,
        IReadOnlySet<DateOnly> excludedDays,
        IReadOnlySet<DateOnly> forcedIncludeDates)
    {
        var duration = WorkDurationCalculator.Calculate(start, end, excludeWeekend, excludedDays, forcedIncludeDates);
        return _dateDiffFormatter.Format(DateTimeOffset.MinValue, DateTimeOffset.MinValue.Add(duration));
    }
    private const string ACTIVITY_ONLY_MARKUP_COLOR = "orange1";
    private readonly IDateDiffFormatter _dateDiffFormatter;

    private const string DATE_FORMAT = "yyyy-MM-dd";
}
