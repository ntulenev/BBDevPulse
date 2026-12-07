using System.Globalization;

using BBDevPulse.Abstractions;
using BBDevPulse.Math;
using BBDevPulse.Models;

using Spectre.Console;

namespace BBDevPulse.Presentation;

/// <summary>
/// Spectre.Console statistics presenter.
/// </summary>
public sealed class SpectreStatisticsPresenter : IStatisticsPresenter
{

    /// <summary>
    /// Initializes a new instance of the <see cref="SpectreStatisticsPresenter"/> class.
    /// </summary>
    /// <param name="statisticsCalculator">Statistics calculator.</param>
    /// <param name="dateDiffFormatter">Date difference formatter.</param>
    public SpectreStatisticsPresenter(
        IStatisticsCalculator statisticsCalculator,
        IDateDiffFormatter dateDiffFormatter)
    {
        ArgumentNullException.ThrowIfNull(statisticsCalculator);
        ArgumentNullException.ThrowIfNull(dateDiffFormatter);
        _statisticsCalculator = statisticsCalculator;
        _dateDiffFormatter = dateDiffFormatter;
    }

    /// <inheritdoc />
    public void RenderMainMetrics(ReportData reportData)
    {
        ArgumentNullException.ThrowIfNull(reportData);
        var grid = new Grid().AddColumns(WORST_PULL_REQUEST_LIMIT);
        foreach (var row in MainMetrics.GetRows(reportData, _statisticsCalculator))
        {
            _ = grid.AddRow(row.Select(metric =>
                $"[grey]{metric.Label}[/]\n[bold]{metric.Value}[/]").ToArray());
        }

        AnsiConsole.Write(new Panel(new Rows(new Markup(MainMetrics.CAPTION), grid))
            .Header(MainMetrics.TITLE).RoundedBorder());
    }

    /// <inheritdoc />
    public void RenderPrThroughputStats(ReportData reportData)
    {
        ArgumentNullException.ThrowIfNull(reportData);

        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Metric")
            .AddColumn("Count");

        _ = table.AddRow("PRs Created", reportData.PullRequestsCreatedInRange.ToString(CultureInfo.InvariantCulture));
        _ = table.AddRow("PRs Merged", reportData.PullRequestsMergedInRange.ToString(CultureInfo.InvariantCulture));
        _ = table.AddRow("PRs Rejected", reportData.PullRequestsRejectedInRange.ToString(CultureInfo.InvariantCulture));

        AnsiConsole.Write(new Rule("PR Throughput").RuleStyle("grey"));
        AnsiConsole.Write(table);
    }

    /// <inheritdoc />
    public void RenderPrsPerDeveloperStats(ReportData reportData)
    {
        ArgumentNullException.ThrowIfNull(reportData);

        var openedPullRequestCounts = reportData.GetOpenedPullRequestCountsPerDeveloper();
        if (openedPullRequestCounts.Count == 0)
        {
            AnsiConsole.Write(new Rule("PRs per Developer").RuleStyle("grey"));
            AnsiConsole.MarkupLine("[yellow]No authored pull request data available in the report.[/]");
            return;
        }

        var min = openedPullRequestCounts.First();
        var max = openedPullRequestCounts.Last();
        var median = _statisticsCalculator.Percentile(openedPullRequestCounts, MEDIAN_PERCENTILE);
        var p75 = _statisticsCalculator.Percentile(openedPullRequestCounts, UPPER_QUARTILE_PERCENTILE);

        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Metric")
            .AddColumn("Count");

        _ = table.AddRow("Min PRs/Developer", min.ToString("0.##", CultureInfo.InvariantCulture));
        _ = table.AddRow("Max PRs/Developer", max.ToString("0.##", CultureInfo.InvariantCulture));
        _ = table.AddRow("Median", median.ToString("0.##", CultureInfo.InvariantCulture));
        _ = table.AddRow("75P", p75.ToString("0.##", CultureInfo.InvariantCulture));

        AnsiConsole.Write(new Rule("PRs per Developer").RuleStyle("grey"));
        AnsiConsole.Write(table);
    }

    /// <inheritdoc />
    public void RenderCommentsStats(ReportData reportData)
    {
        ArgumentNullException.ThrowIfNull(reportData);
        var comments = reportData.Reports
            .Where(static report => report.IncludeInMetrics)
            .Select(static report => (double)report.Comments)
            .OrderBy(static value => value)
            .ToList();

        if (comments.Count == 0)
        {
            AnsiConsole.Write(new Rule("Comments Stats").RuleStyle("grey"));
            AnsiConsole.MarkupLine("[yellow]No comments data available in the report.[/]");
            return;
        }

        var min = comments.First();
        var max = comments.Last();
        var median = _statisticsCalculator.Percentile(comments, MEDIAN_PERCENTILE);
        var p75 = _statisticsCalculator.Percentile(comments, UPPER_QUARTILE_PERCENTILE);

        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Metric")
            .AddColumn("Count");

        _ = table.AddRow("Min Comments", min.ToString("0.##", CultureInfo.InvariantCulture));
        _ = table.AddRow("Max Comments", max.ToString("0.##", CultureInfo.InvariantCulture));
        _ = table.AddRow("Median", median.ToString("0.##", CultureInfo.InvariantCulture));
        _ = table.AddRow("75P", p75.ToString("0.##", CultureInfo.InvariantCulture));

        AnsiConsole.Write(new Rule("Comments Stats").RuleStyle("grey"));
        AnsiConsole.Write(table);
    }

    /// <inheritdoc />
    public void RenderPeerCommentsStats(ReportData reportData)
    {
        ArgumentNullException.ThrowIfNull(reportData);
        var peerComments = reportData.GetPeerCommentCountsPerDeveloper();

        if (peerComments.Count == 0)
        {
            AnsiConsole.Write(new Rule("Peer Comments Stats").RuleStyle("grey"));
            AnsiConsole.MarkupLine("[yellow]No peer comment data available in the report.[/]");
            return;
        }

        var min = peerComments.First();
        var max = peerComments.Last();
        var median = _statisticsCalculator.Percentile(peerComments, MEDIAN_PERCENTILE);
        var p75 = _statisticsCalculator.Percentile(peerComments, UPPER_QUARTILE_PERCENTILE);

        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Metric")
            .AddColumn("Count");

        _ = table.AddRow("Min Peer Comments", min.ToString("0.##", CultureInfo.InvariantCulture));
        _ = table.AddRow("Max Peer Comments", max.ToString("0.##", CultureInfo.InvariantCulture));
        _ = table.AddRow("Median", median.ToString("0.##", CultureInfo.InvariantCulture));
        _ = table.AddRow("75P", p75.ToString("0.##", CultureInfo.InvariantCulture));

        AnsiConsole.Write(new Rule("Peer Comments Stats").RuleStyle("grey"));
        AnsiConsole.Write(table);
    }

    /// <inheritdoc />
    public void RenderMergeTimeStats(ReportData reportData)
    {
        ArgumentNullException.ThrowIfNull(reportData);
        var excludeWeekend = reportData.Parameters.ExcludeWeekend;
        var excludedDays = reportData.Parameters.ExcludedDays;
        var forcedIncludeDates = reportData.Parameters.ForcedIncludeDates;
        var mergeDays = reportData.Reports
            .Where(static report => report.IncludeInMetrics)
            .Where(r => r.MergedOn.HasValue)
            .Select(r => WorkDurationCalculator.Calculate(r.CreatedOn, r.MergedOn!.Value, excludeWeekend, excludedDays, forcedIncludeDates).TotalDays)
            .OrderBy(days => days)
            .ToList();

        if (mergeDays.Count == 0)
        {
            AnsiConsole.Write(new Rule("Merge Time Stats").RuleStyle("grey"));
            AnsiConsole.MarkupLine("[yellow]No merged pull requests in the report.[/]");
            return;
        }

        var best = mergeDays.First();
        var longest = mergeDays.Last();
        var median = _statisticsCalculator.Percentile(mergeDays, MEDIAN_PERCENTILE);
        var p75 = _statisticsCalculator.Percentile(mergeDays, UPPER_QUARTILE_PERCENTILE);

        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Metric")
            .AddColumn("Time");

        _ = table.AddRow("Best Merge Time", _dateDiffFormatter.Format(DateTimeOffset.MinValue, DateTimeOffset.MinValue.AddDays(best)));
        _ = table.AddRow("Longest Merge Time", _dateDiffFormatter.Format(DateTimeOffset.MinValue, DateTimeOffset.MinValue.AddDays(longest)));
        _ = table.AddRow("Median", _dateDiffFormatter.Format(DateTimeOffset.MinValue, DateTimeOffset.MinValue.AddDays(median)));
        _ = table.AddRow("75P", _dateDiffFormatter.Format(DateTimeOffset.MinValue, DateTimeOffset.MinValue.AddDays(p75)));

        AnsiConsole.Write(new Rule("Merge Time Stats").RuleStyle("grey"));
        AnsiConsole.Write(table);
    }

    /// <inheritdoc />
    public void RenderTtfrStats(ReportData reportData)
    {
        ArgumentNullException.ThrowIfNull(reportData);
        var statistics = reportData.GetTtfrStatistics(_statisticsCalculator);
        var ttfrDays = statistics.OrderedDays;

        if (ttfrDays.Count == 0)
        {
            AnsiConsole.Write(new Rule("TTFR Stats").RuleStyle("grey"));
            AnsiConsole.MarkupLine("[yellow]No TTFR data available in the report.[/]");
            return;
        }

        var best = ttfrDays[0];
        var longest = ttfrDays[^1];
        var median = statistics.MedianDays;
        var p75 = statistics.P75Days;

        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Metric")
            .AddColumn("Time");

        _ = table.AddRow("Best TTFR", _dateDiffFormatter.Format(DateTimeOffset.MinValue, DateTimeOffset.MinValue.AddDays(best)));
        _ = table.AddRow("Longest TTFR", _dateDiffFormatter.Format(DateTimeOffset.MinValue, DateTimeOffset.MinValue.AddDays(longest)));
        _ = table.AddRow("Median", _dateDiffFormatter.Format(DateTimeOffset.MinValue, DateTimeOffset.MinValue.AddDays(median)));
        _ = table.AddRow("75P", _dateDiffFormatter.Format(DateTimeOffset.MinValue, DateTimeOffset.MinValue.AddDays(p75)));

        AnsiConsole.Write(new Rule("TTFR Stats").RuleStyle("grey"));
        AnsiConsole.Write(table);
    }

    /// <inheritdoc />
    public void RenderCorrectionsStats(ReportData reportData)
    {
        ArgumentNullException.ThrowIfNull(reportData);
        var corrections = reportData.Reports
            .Where(static report => report.IncludeInMetrics)
            .Where(static report => report.HasCorrectionsData)
            .Select(r => (double)r.Corrections)
            .OrderBy(value => value)
            .ToList();

        if (corrections.Count == 0)
        {
            AnsiConsole.Write(new Rule("Corrections Stats").RuleStyle("grey"));
            AnsiConsole.MarkupLine("[yellow]No corrections data available in the report.[/]");
            return;
        }

        var min = corrections.First();
        var max = corrections.Last();
        var median = _statisticsCalculator.Percentile(corrections, MEDIAN_PERCENTILE);
        var p75 = _statisticsCalculator.Percentile(corrections, UPPER_QUARTILE_PERCENTILE);

        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Metric")
            .AddColumn("Count");

        _ = table.AddRow("Min Corrections", min.ToString("0.##", CultureInfo.InvariantCulture));
        _ = table.AddRow("Max Corrections", max.ToString("0.##", CultureInfo.InvariantCulture));
        _ = table.AddRow("Median", median.ToString("0.##", CultureInfo.InvariantCulture));
        _ = table.AddRow("75P", p75.ToString("0.##", CultureInfo.InvariantCulture));

        AnsiConsole.Write(new Rule("Corrections Stats").RuleStyle("grey"));
        AnsiConsole.Write(table);
    }

    /// <inheritdoc />
    public void RenderPullRequestSizeStats(ReportData reportData)
    {
        ArgumentNullException.ThrowIfNull(reportData);
        var pullRequestSizeMode = reportData.Parameters.PullRequestSizeMode;
        var pullRequestSizes = reportData.Reports
            .Where(static report => report.IncludeInMetrics)
            .Where(report => report.HasSizeDataForMode(pullRequestSizeMode))
            .Select(report => (double)report.GetSizeMetricValue(pullRequestSizeMode))
            .OrderBy(static value => value)
            .ToList();

        if (pullRequestSizes.Count == 0)
        {
            AnsiConsole.Write(new Rule("PR Size Stats").RuleStyle("grey"));
            AnsiConsole.MarkupLine("[yellow]No PR size data available in the report.[/]");
            return;
        }

        var smallest = pullRequestSizes.First();
        var biggest = pullRequestSizes.Last();
        var median = _statisticsCalculator.Percentile(pullRequestSizes, MEDIAN_PERCENTILE);
        var p75 = _statisticsCalculator.Percentile(pullRequestSizes, UPPER_QUARTILE_PERCENTILE);

        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Metric")
            .AddColumn(GetPullRequestSizeMetricLabel(pullRequestSizeMode));

        _ = table.AddRow("Smallest PR", smallest.ToString("0.##", CultureInfo.InvariantCulture));
        _ = table.AddRow("Biggest PR", biggest.ToString("0.##", CultureInfo.InvariantCulture));
        _ = table.AddRow("Median", median.ToString("0.##", CultureInfo.InvariantCulture));
        _ = table.AddRow("75P", p75.ToString("0.##", CultureInfo.InvariantCulture));

        AnsiConsole.Write(new Rule("PR Size Stats").RuleStyle("grey"));
        AnsiConsole.Write(table);
    }

    /// <inheritdoc />
    public void RenderWorstPullRequestsTable(ReportData reportData)
    {
        ArgumentNullException.ThrowIfNull(reportData);
        var pullRequestSizeMode = reportData.Parameters.PullRequestSizeMode;
        var metricReports = reportData.Reports
            .Where(static report => report.IncludeInMetrics)
            .ToList();

        if (metricReports.Count == 0)
        {
            AnsiConsole.Write(new Rule("Worst PRs by Metric").RuleStyle("grey"));
            AnsiConsole.MarkupLine("[yellow]No pull requests available to calculate worst metrics.[/]");
            return;
        }

        var excludeWeekend = reportData.Parameters.ExcludeWeekend;
        var excludedDays = reportData.Parameters.ExcludedDays;
        var forcedIncludeDates = reportData.Parameters.ForcedIncludeDates;

        var mergeCandidates = metricReports
            .Where(static report => report.MergedOn.HasValue)
            .Select(report => new MetricCandidate(
                report,
                WorkDurationCalculator.Calculate(report.CreatedOn, report.MergedOn!.Value, excludeWeekend, excludedDays, forcedIncludeDates).TotalDays))
            .OrderByDescending(static candidate => candidate.Value)
            .ToList();

        var ttfrCandidates = metricReports
            .Where(static report => report.FirstReactionOn.HasValue)
            .Select(report => new MetricCandidate(
                report,
                WorkDurationCalculator.Calculate(report.CreatedOn, report.FirstReactionOn!.Value, excludeWeekend, excludedDays, forcedIncludeDates).TotalDays))
            .OrderByDescending(static candidate => candidate.Value)
            .ToList();

        var correctionCandidates = metricReports
            .Where(static report => report.HasCorrectionsData)
            .Select(static report => new MetricCandidate(report, report.Corrections))
            .OrderByDescending(static candidate => candidate.Value)
            .ToList();

        var commentCandidates = metricReports
            .Select(static report => new MetricCandidate(report, report.Comments))
            .OrderByDescending(static candidate => candidate.Value)
            .ToList();

        var sizeCandidates = metricReports
            .Where(report => report.HasSizeDataForMode(pullRequestSizeMode))
            .Select(report => new MetricCandidate(report, report.GetSizeMetricValue(pullRequestSizeMode)))
            .OrderByDescending(static candidate => candidate.Value)
            .ToList();

        var usedPrKeys = new HashSet<string>(StringComparer.Ordinal);
        var longestMerge = SelectDistinctWorst(mergeCandidates, usedPrKeys);
        var longestTtfr = SelectDistinctWorst(ttfrCandidates, usedPrKeys);
        var mostComments = SelectDistinctWorst(commentCandidates, usedPrKeys);
        var mostCorrections = SelectDistinctWorst(correctionCandidates, usedPrKeys);
        var biggestPr = SelectDistinctWorst(sizeCandidates, usedPrKeys);

        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Metric")
            .AddColumn("Repository")
            .AddColumn("PR ID")
            .AddColumn("Author")
            .AddColumn("Value");

        AddWorstMetricRow(
            table,
            "Longest Merge Time",
            longestMerge,
            candidate => FormatDurationFromDays(candidate.Value));

        AddWorstMetricRow(
            table,
            "Longest TTFR",
            longestTtfr,
            candidate => FormatDurationFromDays(candidate.Value));

        AddWorstMetricRow(
            table,
            "Most Comments",
            mostComments,
            candidate => candidate.Value.ToString("0.##", CultureInfo.InvariantCulture));

        AddWorstMetricRow(
            table,
            "Most Corrections",
            mostCorrections,
            candidate => candidate.Value.ToString("0.##", CultureInfo.InvariantCulture));

        AddWorstMetricRow(
            table,
            "Biggest PR",
            biggestPr,
            candidate => FormatPullRequestSize(candidate.Value, pullRequestSizeMode));

        AnsiConsole.Write(new Rule("Worst PRs by Metric").RuleStyle("grey"));
        AnsiConsole.Write(table);
    }

    /// <inheritdoc />
    public void RenderDeveloperStatsTable(ReportData reportData)
    {
        ArgumentNullException.ThrowIfNull(reportData);
        var showDeveloperUuidInStats = reportData.Parameters.ShowDeveloperUuidInStats;
        var dateWindowLabel = reportData.Parameters.GetDateWindowLabel();
        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("#")
            .AddColumn("Developer");

        if (showDeveloperUuidInStats)
        {
            _ = table.AddColumn("UUID");
        }

        _ = table.AddColumn("Grade")
            .AddColumn("Department")
            .AddColumn("PRs Opened")
            .AddColumn("PRs Merged")
            .AddColumn("Comments")
            .AddColumn("Peer Comments")
            .AddColumn("Approvals")
            .AddColumn("Corrections");

        var index = 1;
        foreach (var stat in reportData.DeveloperStats.Values
            .OrderByDescending(s => s.PrsOpenedSince)
            .ThenBy(s => s.DisplayName.Value, StringComparer.OrdinalIgnoreCase))
        {
            var row = new List<string>
            {
                index.ToString(CultureInfo.InvariantCulture),
                stat.DisplayName.Value,
            };

            if (showDeveloperUuidInStats)
            {
                row.Add(stat.BitbucketUuid?.Value ?? DeveloperStats.NOT_AVAILABLE);
            }

            row.Add(stat.Grade);
            row.Add(stat.Department);
            row.Add(stat.PrsOpenedSince.ToString(CultureInfo.InvariantCulture));
            row.Add(stat.PrsMergedAfter.ToString(CultureInfo.InvariantCulture));
            row.Add(stat.CommentsAfter.ToString(CultureInfo.InvariantCulture));
            row.Add(stat.PeerCommentsAfter.ToString(CultureInfo.InvariantCulture));
            row.Add(stat.ApprovalsAfter.ToString(CultureInfo.InvariantCulture));
            var corrections = stat.Corrections.ToString(CultureInfo.InvariantCulture);
            row.Add(stat.HasCompleteCorrectionsData ? corrections : $"{corrections} (partial)");
            _ = table.AddRow([.. row]);
            index++;
        }

        AnsiConsole.Write(new Rule($"Developer Stats ({dateWindowLabel})").RuleStyle("grey"));
        AnsiConsole.Write(table);
    }

    /// <inheritdoc />
    public void RenderDeveloperDetails(ReportData reportData)
    {
        ArgumentNullException.ThrowIfNull(reportData);

        var pullRequestSizeMode = reportData.Parameters.PullRequestSizeMode;
        var orderedDeveloperStats = reportData.DeveloperStats.Values
            .OrderByDescending(static stat => stat.PrsOpenedSince)
            .ThenBy(static stat => stat.DisplayName.Value, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (orderedDeveloperStats.Count == 0)
        {
            AnsiConsole.Write(new Rule("Developer Details").RuleStyle("grey"));
            AnsiConsole.MarkupLine("[yellow]No developer activity found in the report.[/]");
            return;
        }

        AnsiConsole.Write(new Rule("Developer Details").RuleStyle("grey"));

        foreach (var stat in orderedDeveloperStats)
        {
            AnsiConsole.Write(new Rule(stat.DisplayName.Value).RuleStyle("grey"));

            RenderAuthoredPullRequests(stat, pullRequestSizeMode);
            RenderCommentActivities(stat);
            RenderApprovalActivities(stat);
            RenderCommitActivities(stat, reportData.Parameters.Workspace.Value, pullRequestSizeMode);
        }
    }

    /// <inheritdoc />
    public void RenderBitbucketTelemetry(BitbucketTelemetrySnapshot telemetrySnapshot)
    {
        ArgumentNullException.ThrowIfNull(telemetrySnapshot);

        if (!telemetrySnapshot.IsEnabled)
        {
            return;
        }

        var summaryTable = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Metric")
            .AddColumn("Value");

        _ = summaryTable.AddRow("HTTP Requests", telemetrySnapshot.TotalRequests.ToString(CultureInfo.InvariantCulture));
        _ = summaryTable.AddRow("Analysis Cache Hits", telemetrySnapshot.AnalysisSnapshotCacheHits.ToString(CultureInfo.InvariantCulture));
        _ = summaryTable.AddRow("Analysis Cache Misses", telemetrySnapshot.AnalysisSnapshotCacheMisses.ToString(CultureInfo.InvariantCulture));
        _ = summaryTable.AddRow("Analysis Cache Stores", telemetrySnapshot.AnalysisSnapshotCacheStores.ToString(CultureInfo.InvariantCulture));
        _ = summaryTable.AddRow("Estimated Avoided Requests", telemetrySnapshot.EstimatedAvoidedRequests.ToString(CultureInfo.InvariantCulture));

        var totalPotentialRequests = telemetrySnapshot.TotalRequests + telemetrySnapshot.EstimatedAvoidedRequests;
        var cacheEfficiency = totalPotentialRequests == 0
            ? "0%"
            : ((double)telemetrySnapshot.EstimatedAvoidedRequests / totalPotentialRequests)
                .ToString("P1", CultureInfo.InvariantCulture);
        _ = summaryTable.AddRow("Estimated Cache Efficiency", cacheEfficiency);

        AnsiConsole.Write(new Rule("Bitbucket Telemetry").RuleStyle("grey"));
        AnsiConsole.Write(summaryTable);

        if (telemetrySnapshot.RequestStatistics.Count == 0)
        {
            return;
        }

        var requestsTable = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("API")
            .AddColumn("Requests");

        foreach (var statistic in telemetrySnapshot.RequestStatistics)
        {
            _ = requestsTable.AddRow(
                statistic.ApiName,
                statistic.RequestCount.ToString(CultureInfo.InvariantCulture));
        }

        AnsiConsole.Write(requestsTable);
    }

    private static MetricCandidate? SelectDistinctWorst(
        IEnumerable<MetricCandidate> orderedCandidates,
        HashSet<string> usedPrKeys)
    {
        foreach (var candidate in orderedCandidates)
        {
            var key = BuildPrKey(candidate.Report);
            if (usedPrKeys.Add(key))
            {
                return candidate;
            }
        }

        return null;
    }

    private static void AddWorstMetricRow(
        Table table,
        string metricName,
        MetricCandidate? candidate,
        Func<MetricCandidate, string> formatValue)
    {
        if (candidate is null)
        {
            _ = table.AddRow(metricName, "-", "-", "-", "-");
            return;
        }

        _ = table.AddRow(
            metricName,
            candidate.Value.Report.Repository,
            candidate.Value.Report.Id.Value.ToString(CultureInfo.InvariantCulture),
            candidate.Value.Report.Author,
            formatValue(candidate.Value));
    }

    private string FormatDurationFromDays(double days) =>
        _dateDiffFormatter.Format(DateTimeOffset.MinValue, DateTimeOffset.MinValue.AddDays(days));

    private static string GetPullRequestSizeMetricLabel(PullRequestSizeMode mode)
    {
        return mode switch
        {
            PullRequestSizeMode.Lines => "Churn",
            PullRequestSizeMode.Files => "Files",
            _ => "Churn"
        };
    }

    private static string FormatPullRequestSize(double value, PullRequestSizeMode mode)
    {
        var rounded = (int)System.Math.Round(value, MidpointRounding.AwayFromZero);
        return $"{rounded.ToString(CultureInfo.InvariantCulture)} ({PullRequestSizeClassifier.Classify(rounded, mode)})";
    }

    private static string BuildPrKey(PullRequestReport report) =>
        $"{report.RepositorySlug}:{report.Id.Value.ToString(CultureInfo.InvariantCulture)}";

    private static void RenderAuthoredPullRequests(DeveloperStats stat, PullRequestSizeMode sizeMode)
    {
        var table = new Table()
            .Border(TableBorder.Rounded)
            .Title("Authored PRs")
            .AddColumn("Repository")
            .AddColumn("PR ID")
            .AddColumn("Target")
            .AddColumn("Created")
            .AddColumn("State")
            .AddColumn("Merged")
            .AddColumn("Comments")
            .AddColumn("Corrections")
            .AddColumn(GetPullRequestSizeMetricLabel(sizeMode));

        if (stat.AuthoredPullRequests.Count == 0)
        {
            _ = table.AddRow("No authored PRs", "-", "-", "-", "-", "-", "-", "-", "-");
            AnsiConsole.Write(table);
            return;
        }

        foreach (var report in stat.AuthoredPullRequests
            .OrderByDescending(static report => report.CreatedOn))
        {
            _ = table.AddRow(
                report.Repository,
                report.Id.Value.ToString(CultureInfo.InvariantCulture),
                report.TargetBranch,
                report.CreatedOn.ToString(DATE_FORMAT, CultureInfo.InvariantCulture),
                report.State.ToString(),
                report.MergedOn?.ToString(DATE_FORMAT, CultureInfo.InvariantCulture) ?? "-",
                report.Comments.ToString(CultureInfo.InvariantCulture),
                report.HasCorrectionsData ? report.Corrections.ToString(CultureInfo.InvariantCulture) : "Unavailable",
                report.HasSizeDataForMode(sizeMode)
                    ? $"{report.GetSizeMetricValue(sizeMode).ToString(CultureInfo.InvariantCulture)} ({report.GetSizeTier(sizeMode)})"
                    : "Unavailable");
        }

        AnsiConsole.Write(table);
    }

    private static void RenderCommentActivities(DeveloperStats stat)
    {
        var table = new Table()
            .Border(TableBorder.Rounded)
            .Title("Comments")
            .AddColumn("Repository")
            .AddColumn("PR ID")
            .AddColumn("PR Author")
            .AddColumn("Date");

        if (stat.CommentActivities.Count == 0)
        {
            _ = table.AddRow("No comments", "-", "-", "-");
            AnsiConsole.Write(table);
            return;
        }

        foreach (var activity in stat.CommentActivities
            .OrderByDescending(static activity => activity.Date))
        {
            _ = table.AddRow(
                activity.Repository,
                activity.PullRequestId.Value.ToString(CultureInfo.InvariantCulture),
                activity.PullRequestAuthor,
                activity.Date.ToString(DATE_TIME_FORMAT, CultureInfo.InvariantCulture));
        }

        AnsiConsole.Write(table);
    }

    private static void RenderApprovalActivities(DeveloperStats stat)
    {
        var table = new Table()
            .Border(TableBorder.Rounded)
            .Title("Approvals")
            .AddColumn("Repository")
            .AddColumn("PR ID")
            .AddColumn("PR Author")
            .AddColumn("Date");

        if (stat.ApprovalActivities.Count == 0)
        {
            _ = table.AddRow("No approvals", "-", "-", "-");
            AnsiConsole.Write(table);
            return;
        }

        foreach (var activity in stat.ApprovalActivities
            .OrderByDescending(static activity => activity.Date))
        {
            _ = table.AddRow(
                activity.Repository,
                activity.PullRequestId.Value.ToString(CultureInfo.InvariantCulture),
                activity.PullRequestAuthor,
                activity.Date.ToString(DATE_TIME_FORMAT, CultureInfo.InvariantCulture));
        }

        AnsiConsole.Write(table);
    }

    private static void RenderCommitActivities(
        DeveloperStats stat,
        string workspace,
        PullRequestSizeMode pullRequestSizeMode)
    {
        var table = new Table()
            .Border(TableBorder.Rounded)
            .Title("Follow-up Commits")
            .AddColumn("Repository")
            .AddColumn("PR ID")
            .AddColumn("Commit")
            .AddColumn("Message")
            .AddColumn(GetPullRequestSizeMetricLabel(pullRequestSizeMode))
            .AddColumn("Date");

        if (stat.CommitActivities.Count == 0)
        {
            _ = table.AddRow("No follow-up commits", "-", "-", "-", "-", "-");
            AnsiConsole.Write(table);
            return;
        }

        foreach (var activity in stat.CommitActivities
            .OrderByDescending(static activity => activity.Date))
        {
            _ = table.AddRow(
                activity.Repository,
                activity.PullRequestId.Value.ToString(CultureInfo.InvariantCulture),
                $"[link={BuildCommitUrl(workspace, activity.RepositorySlug, activity.CommitHash)}]{EscapeMarkup(ShortCommitHash(activity.CommitHash))}[/]",
                EscapeMarkup(TrimCommitMessage(activity.Message)),
                FormatCommitActivitySize(activity, pullRequestSizeMode),
                activity.Date.ToString(DATE_TIME_FORMAT, CultureInfo.InvariantCulture));
        }

        AnsiConsole.Write(table);
    }

    private static string FormatCommitActivitySize(
        DeveloperCommitActivity activity,
        PullRequestSizeMode pullRequestSizeMode) =>
        activity.HasSizeDataForMode(pullRequestSizeMode)
            ? activity.GetSizeMetricValue(pullRequestSizeMode).ToString(CultureInfo.InvariantCulture)
            : "Unavailable";

    private static string ShortCommitHash(string commitHash) =>
        commitHash.Length <= SHORT_COMMIT_HASH_LENGTH
            ? commitHash
            : commitHash[..SHORT_COMMIT_HASH_LENGTH];

    private static string TrimCommitMessage(string message) =>
        message
            .Replace("\r", " ", StringComparison.Ordinal)
            .Replace("\n", " ", StringComparison.Ordinal)
            .Trim();

    private static string BuildCommitUrl(string workspace, string repositorySlug, string commitHash) =>
        $"https://bitbucket.org/{Uri.EscapeDataString(workspace)}/{Uri.EscapeDataString(repositorySlug)}/commits/{Uri.EscapeDataString(commitHash)}";

    private static string EscapeMarkup(string value) => Markup.Escape(value);

    /// <summary>
    /// A pull request and its measured value for ranking report metrics.
    /// </summary>
    /// <param name="Report">Pull request selected for the metric.</param>
    /// <param name="Value">Measured metric value.</param>
    private readonly record struct MetricCandidate(PullRequestReport Report, double Value);
    private readonly IStatisticsCalculator _statisticsCalculator;
    private readonly IDateDiffFormatter _dateDiffFormatter;

    private const int WORST_PULL_REQUEST_LIMIT = 3;

    private const int MEDIAN_PERCENTILE = 50;

    private const int UPPER_QUARTILE_PERCENTILE = 75;

    private const string DATE_FORMAT = "yyyy-MM-dd";

    private const string DATE_TIME_FORMAT = "yyyy-MM-dd HH:mm";

    private const int SHORT_COMMIT_HASH_LENGTH = 12;
}
