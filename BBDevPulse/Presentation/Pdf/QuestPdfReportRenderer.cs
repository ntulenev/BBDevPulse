using System.Globalization;
using System.Text;

using BBDevPulse.Abstractions;
using BBDevPulse.Configuration;
using BBDevPulse.Math;
using BBDevPulse.Models;
using BBDevPulse.Presentation.Formatters;

using Microsoft.Extensions.Options;

using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

using QLicenseType = QuestPDF.Infrastructure.LicenseType;

namespace BBDevPulse.Presentation.Pdf;

/// <summary>
/// QuestPDF implementation for BBDevPulse report rendering.
/// </summary>
internal sealed class QuestPdfReportRenderer : IPdfReportRenderer
{
    /// <summary>
    /// Initializes a new instance of the <see cref="QuestPdfReportRenderer"/> class.
    /// </summary>
    /// <param name="options">Bitbucket options.</param>
    /// <param name="dateDiffFormatter">Date difference formatter.</param>
    /// <param name="statisticsCalculator">Statistics calculator.</param>
    /// <param name="pdfReportFileStore">PDF output file store.</param>
    public QuestPdfReportRenderer(
        IOptions<BitbucketOptions> options,
        IDateDiffFormatter dateDiffFormatter,
        IStatisticsCalculator statisticsCalculator,
        IPdfReportFileStore pdfReportFileStore)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(dateDiffFormatter);
        ArgumentNullException.ThrowIfNull(statisticsCalculator);
        ArgumentNullException.ThrowIfNull(pdfReportFileStore);

        _dateDiffFormatter = dateDiffFormatter;
        _statisticsCalculator = statisticsCalculator;
        _pdfReportFileStore = pdfReportFileStore;
        _pdfOptions = options.Value.DemoMode ? DemoReportOptions.Pdf : options.Value.Pdf ?? new PdfOptions();
    }

    /// <inheritdoc />
    public async Task RenderReportAsync(ReportData reportData, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reportData);

        if (!_pdfOptions.Enabled)
        {
            return;
        }

        var orderedReports = reportData.Reports
            .OrderBy(static report => report.CreatedOn)
            .ToList();
        var metricReports = orderedReports
            .Where(static report => report.IncludeInMetrics)
            .ToList();
        var outputPath = _pdfOptions.ResolveOutputPath(reportData.Parameters.TeamFilter);
        var filterDate = reportData.Parameters.FilterDate;
        var dateWindowLabel = reportData.Parameters.GetDateWindowLabel();
        var excludeWeekend = reportData.Parameters.ExcludeWeekend;
        var excludedDays = reportData.Parameters.ExcludedDays;
        var forcedIncludeDates = reportData.Parameters.ForcedIncludeDates;
        var pullRequestSizeMode = reportData.Parameters.PullRequestSizeMode;
        var workspace = reportData.Parameters.Workspace.Value;

        QuestPDF.Settings.License = QLicenseType.Community;

        var document = Document.Create(container =>
        {
            _ = container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(PAGE_MARGIN);
                page.DefaultTextStyle(static style => style.FontSize(BODY_FONT_SIZE));

                page.Header().Column(column =>
                {
                    column.Spacing(TIGHT_ROW_SPACING);
                    _ = column.Item().Text("BBDevPulse").Bold().FontSize(TITLE_FONT_SIZE);
                    if (reportData.Parameters.IsDemo)
                    {
                        _ = column.Item().Text("DEMO MODE · Synthetic sample data")
                            .Bold().FontColor(Colors.Orange.Medium);
                    }

                    _ = column.Item().Text(
                        string.Format(
                            CultureInfo.InvariantCulture,
                            _generationTimeFormat,
                            DateTimeOffset.Now));
                    _ = column.Item().Text("Workspace: " + reportData.Parameters.Workspace.Value);
                    _ = column.Item().Text(
                        "Date window: "
                        + dateWindowLabel
                        + "    Repositories analyzed: "
                        + orderedReports.Select(static report => report.Repository).Distinct(StringComparer.OrdinalIgnoreCase).Count().ToString(CultureInfo.InvariantCulture));
                });

                page.Content().PaddingTop(CONTENT_TOP_PADDING).Column(column =>
                {
                    column.Spacing(SECTION_SPACING);
                    if (reportData.Parameters.ShowMainMetricsOnTop)
                    {
                        ComposeMainMetrics(column, reportData);
                    }
                    if (reportData.HasMissingUserUuid)
                    {
                        _ = column.Item().Border(1).BorderColor(Colors.Red.Medium).Padding(WARNING_PADDING)
                            .Text(ReportData.MissingUserUuidWarning).Bold().FontColor(Colors.Red.Darken3);
                    }
                    foreach (var mismatch in reportData.GetNameMismatches())
                    {
                        _ = column.Item().Border(1).BorderColor(Colors.Orange.Darken3).Padding(WARNING_PADDING)
                            .Text(NameMismatchFormatter.Format(mismatch))
                            .FontColor(Colors.Orange.Darken3);
                    }
                    foreach (var collision in reportData.GetIdentityCollisionNotices())
                    {
                        var color = collision.IsError ? Colors.Red.Darken3 : Colors.Orange.Darken3;
                        column.Item().Border(1).BorderColor(color).Padding(WARNING_PADDING).Column(warning =>
                        {
                            _ = warning.Item().Text(ReportData.IdentityCollisionWarning).Bold().FontColor(color);
                            _ = warning.Item().Text(collision.Message).FontColor(color);
                            _ = warning.Item().Text(collision.Name + ": " + string.Join(", ", collision.Uuids)).FontColor(color);
                        });
                    }
                    ComposePullRequestSection(
                        column,
                        orderedReports,
                        filterDate,
                        workspace,
                        excludeWeekend,
                        excludedDays,
                        forcedIncludeDates,
                        pullRequestSizeMode);
                    ComposeDurationSection(
                        column,
                        "Merge Time Stats",
                        metricReports
                            .Where(static report => report.MergedOn.HasValue)
                            .Select(report => WorkDurationCalculator.Calculate(report.CreatedOn, report.MergedOn!.Value, excludeWeekend, excludedDays, forcedIncludeDates).TotalDays)
                            .OrderBy(static days => days)
                            .ToList(),
                        "Best Merge Time",
                        "Longest Merge Time");
                    ComposeDurationSection(
                        column,
                        "TTFR Stats",
                        reportData.GetTtfrStatistics(_statisticsCalculator).OrderedDays,
                        "Best TTFR",
                        "Longest TTFR",
                        reportData.GetTtfrStatistics(_statisticsCalculator));
                    ComposeCountSection(
                        column,
                        "Corrections Stats",
                        metricReports
                            .Where(static report => report.HasCorrectionsData)
                            .Select(static report => (double)report.Corrections)
                            .OrderBy(static value => value)
                            .ToList(),
                        "Min Corrections",
                        "Max Corrections");
                    ComposeCountSection(
                        column,
                        "PR Size Stats",
                        metricReports
                            .Where(report => report.HasSizeDataForMode(pullRequestSizeMode))
                            .Select(report => (double)report.GetSizeMetricValue(pullRequestSizeMode))
                            .OrderBy(static value => value)
                            .ToList(),
                        "Smallest PR",
                        "Biggest PR",
                        GetPullRequestSizeMetricLabel(pullRequestSizeMode));
                    ComposePrThroughputSection(column, reportData);
                    ComposePrsPerDeveloperSection(column, reportData);
                    ComposeCountSection(
                        column,
                        "Comments Stats",
                        metricReports
                            .Select(static report => (double)report.Comments)
                            .OrderBy(static value => value)
                            .ToList(),
                        "Min Comments",
                        "Max Comments");
                    ComposePeerCommentsSection(column, reportData);
                    ComposeWorstPullRequestsSection(
                        column,
                        metricReports,
                        workspace,
                        excludeWeekend,
                        excludedDays,
                        forcedIncludeDates,
                        pullRequestSizeMode);
                    ComposeDeveloperSection(column, reportData);
                    if (reportData.Parameters.ShowAllDetailsForDevelopers)
                    {
                        ComposeDeveloperDetailsSection(column, reportData, workspace);
                    }
                });

                page.Footer().AlignRight().Text(text =>
                {
                    _ = text.Span("Page ");
                    _ = text.CurrentPageNumber();
                    _ = text.Span(" / ");
                    _ = text.TotalPages();
                });
            });
        });

        await _pdfReportFileStore.SaveAsync(outputPath, document, cancellationToken).ConfigureAwait(false);

        Console.WriteLine($"PDF report saved to: {outputPath}");
    }

    private void ComposeMainMetrics(ColumnDescriptor column, ReportData reportData)
    {
        column.Item().ShowEntire().Border(1).BorderColor(Colors.BlueGrey.Lighten2)
            .Padding(SUMMARY_PADDING).Column(panel =>
            {
                panel.Spacing(METRIC_ROW_SPACING);
                _ = panel.Item().Text(MainMetrics.TITLE).Bold().FontSize(SECTION_FONT_SIZE);
                _ = panel.Item().Text(MainMetrics.CAPTION).FontColor(Colors.Grey.Darken2);
                foreach (var metrics in MainMetrics.GetRows(reportData, _statisticsCalculator))
                {
                    panel.Item().Row(row =>
                    {
                        foreach (var (label, value) in metrics)
                        {
                            row.RelativeItem().Text(text =>
                            {
                                _ = text.Span(label + "  ");
                                _ = text.Span(value).Bold();
                            });
                        }
                    });
                }
            });
    }

    private void ComposePullRequestSection(
        ColumnDescriptor column,
        List<PullRequestReport> reports,
        DateTimeOffset filterDate,
        string workspace,
        bool excludeWeekend,
        IReadOnlySet<DateOnly> excludedDays,
        IReadOnlySet<DateOnly> forcedIncludeDates,
        PullRequestSizeMode pullRequestSizeMode)
    {
        _ = column.Item().Text("Pull Requests").Bold().FontSize(SECTION_FONT_SIZE);
        if (reports.Count == 0)
        {
            _ = column.Item().Text("No pull requests in the report.");
            return;
        }

        column.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.ConstantColumn(INDEX_COLUMN_WIDTH);
                columns.RelativeColumn(PRIMARY_COLUMN_WEIGHT);
                columns.RelativeColumn(PRIMARY_COLUMN_WEIGHT);
                columns.RelativeColumn(SECONDARY_COLUMN_WEIGHT);
                columns.ConstantColumn(TIMESTAMP_COLUMN_WIDTH);
                columns.ConstantColumn(TIMESTAMP_COLUMN_WIDTH);
                columns.ConstantColumn(TIMESTAMP_COLUMN_WIDTH);
                columns.ConstantColumn(TIMESTAMP_COLUMN_WIDTH);
                columns.ConstantColumn(TIMESTAMP_COLUMN_WIDTH);
                columns.ConstantColumn(COUNT_COLUMN_WIDTH);
                columns.ConstantColumn(TIMESTAMP_COLUMN_WIDTH);
                columns.ConstantColumn(COMPACT_COLUMN_WIDTH);
                columns.ConstantColumn(COUNT_COLUMN_WIDTH);
                columns.ConstantColumn(TIMESTAMP_COLUMN_WIDTH);
                columns.ConstantColumn(SMALL_COUNT_COLUMN_WIDTH);
            });

            table.Header(header =>
            {
                _ = header.Cell().Element(HeaderCell).Text("#");
                _ = header.Cell().Element(HeaderCell).Text("Repository");
                _ = header.Cell().Element(HeaderCell).Text("Author");
                _ = header.Cell().Element(HeaderCell).Text("Target");
                _ = header.Cell().Element(HeaderCell).Text("Created");
                _ = header.Cell().Element(HeaderCell).Text("TTFR");
                _ = header.Cell().Element(HeaderCell).Text("Last Activity");
                _ = header.Cell().Element(HeaderCell).Text("Merged");
                _ = header.Cell().Element(HeaderCell).Text("Rejected");
                _ = header.Cell().Element(HeaderCell).Text("PR Age");
                _ = header.Cell().Element(HeaderCell).Text("Time to Merge");
                _ = header.Cell().Element(HeaderCell).Text("Comments");
                _ = header.Cell().Element(HeaderCell).Text("Corrections");
                _ = header.Cell().Element(HeaderCell).Text("Size");
                _ = header.Cell().Element(HeaderCell).Text("PR ID");
            });

            var index = 1;
            foreach (var report in reports)
            {
                var repositoryUrl = BuildRepositoryUrl(workspace, report.RepositorySlug);
                var pullRequestUrl = BuildPullRequestUrl(workspace, report.RepositorySlug, report.Id.Value);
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
                var created = report.CreatedOn.ToString(DATE_FORMAT, CultureInfo.InvariantCulture);
                if (report.CreatedOn < filterDate)
                {
                    created += " *";
                }

                AddBodyTextCell(table, index.ToString(CultureInfo.InvariantCulture), report.IsActivityOnlyMatch);
                AddHyperlinkCell(table, repositoryUrl, report.Repository, report.IsActivityOnlyMatch);
                AddBodyTextCell(table, report.Author, report.IsActivityOnlyMatch);
                AddBodyTextCell(table, report.TargetBranch, report.IsActivityOnlyMatch);
                AddBodyTextCell(table, created, report.IsActivityOnlyMatch);
                AddBodyTextCell(table, ttfr, report.IsActivityOnlyMatch);
                AddBodyTextCell(table, report.LastActivity.ToString(DATE_FORMAT, CultureInfo.InvariantCulture), report.IsActivityOnlyMatch);
                AddBodyTextCell(table, report.MergedOn?.ToString(DATE_FORMAT, CultureInfo.InvariantCulture) ?? "-", report.IsActivityOnlyMatch);
                AddBodyTextCell(table, report.RejectedOn?.ToString(DATE_FORMAT, CultureInfo.InvariantCulture) ?? "-", report.IsActivityOnlyMatch);
                AddBodyTextCell(table, prAge, report.IsActivityOnlyMatch);
                AddBodyTextCell(table, timeToMerge, report.IsActivityOnlyMatch);
                AddBodyTextCell(table, report.Comments.ToString(CultureInfo.InvariantCulture), report.IsActivityOnlyMatch);
                AddBodyTextCell(table, report.HasCorrectionsData ? report.Corrections.ToString(CultureInfo.InvariantCulture) : "Unavailable", report.IsActivityOnlyMatch);
                AddBodyTextCell(table, size, report.IsActivityOnlyMatch);
                AddHyperlinkCell(table, pullRequestUrl, report.Id.Value.ToString(CultureInfo.InvariantCulture), report.IsActivityOnlyMatch);
                index++;
            }
        });

        if (reports.Any(report => report.CreatedOn < filterDate))
        {
            _ = column.Item().PaddingTop(NOTE_TOP_PADDING).Text("* Created before filter date").Italic().FontSize(TABLE_FONT_SIZE);
        }

        if (reports.Any(static report => report.IsActivityOnlyMatch))
        {
            _ = column.Item().PaddingTop(NOTE_TOP_PADDING).Text("Orange rows indicate PRs authored outside the selected team but with team activity. They do not count in PR metrics and are used only for comment/approval counts in developer stats.")
                .Italic()
                .FontSize(TABLE_FONT_SIZE)
                .FontColor(_activityOnlyHighlightColor);
        }
    }

    private void ComposeDurationSection(
        ColumnDescriptor column,
        string title,
        IReadOnlyList<double> orderedDays,
        string bestLabel,
        string longestLabel,
        TtfrStatistics? statistics = null)
    {
        _ = column.Item().Text(title).Bold().FontSize(SECTION_FONT_SIZE);
        if (orderedDays.Count == 0)
        {
            _ = column.Item().Text("No data available in the report.");
            return;
        }

        var best = orderedDays[0];
        var longest = orderedDays[^1];
        var median = statistics?.MedianDays ?? _statisticsCalculator.Percentile(orderedDays, MEDIAN_PERCENTILE);
        var p75 = statistics?.P75Days ?? _statisticsCalculator.Percentile(orderedDays, UPPER_QUARTILE_PERCENTILE);

        column.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn();
                columns.RelativeColumn();
            });

            table.Header(header =>
            {
                _ = header.Cell().Element(HeaderCell).Text("Metric");
                _ = header.Cell().Element(HeaderCell).Text("Time");
            });

            AddMetricRow(table, bestLabel, FormatDuration(best));
            AddMetricRow(table, longestLabel, FormatDuration(longest));
            AddMetricRow(table, "Median", FormatDuration(median));
            AddMetricRow(table, "75P", FormatDuration(p75));
        });
    }

    private static void ComposePrThroughputSection(ColumnDescriptor column, ReportData reportData)
    {
        _ = column.Item().Text("PR Throughput").Bold().FontSize(SECTION_FONT_SIZE);

        column.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn();
                columns.RelativeColumn();
            });

            table.Header(header =>
            {
                _ = header.Cell().Element(HeaderCell).Text("Metric");
                _ = header.Cell().Element(HeaderCell).Text("Count");
            });

            AddMetricRow(table, "PRs Created", reportData.PullRequestsCreatedInRange.ToString(CultureInfo.InvariantCulture));
            AddMetricRow(table, "PRs Merged", reportData.PullRequestsMergedInRange.ToString(CultureInfo.InvariantCulture));
            AddMetricRow(table, "PRs Rejected", reportData.PullRequestsRejectedInRange.ToString(CultureInfo.InvariantCulture));
        });
    }

    private void ComposePrsPerDeveloperSection(ColumnDescriptor column, ReportData reportData)
    {
        _ = column.Item().Text("PRs per Developer").Bold().FontSize(SECTION_FONT_SIZE);

        var openedPullRequestCounts = reportData.GetOpenedPullRequestCountsPerDeveloper();
        if (openedPullRequestCounts.Count == 0)
        {
            _ = column.Item().Text("No authored pull request data available in the report.");
            return;
        }

        var min = openedPullRequestCounts[0];
        var max = openedPullRequestCounts[^1];
        var median = _statisticsCalculator.Percentile(openedPullRequestCounts, MEDIAN_PERCENTILE);
        var p75 = _statisticsCalculator.Percentile(openedPullRequestCounts, UPPER_QUARTILE_PERCENTILE);

        column.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn();
                columns.RelativeColumn();
            });

            table.Header(header =>
            {
                _ = header.Cell().Element(HeaderCell).Text("Metric");
                _ = header.Cell().Element(HeaderCell).Text("Count");
            });

            AddMetricRow(table, "Min PRs/Developer", min.ToString("0.##", CultureInfo.InvariantCulture));
            AddMetricRow(table, "Max PRs/Developer", max.ToString("0.##", CultureInfo.InvariantCulture));
            AddMetricRow(table, "Median", median.ToString("0.##", CultureInfo.InvariantCulture));
            AddMetricRow(table, "75P", p75.ToString("0.##", CultureInfo.InvariantCulture));
        });
    }

    private static void ComposeDeveloperSection(ColumnDescriptor column, ReportData reportData)
    {
        var showDeveloperUuidInStats = reportData.Parameters.ShowDeveloperUuidInStats;
        _ = column.Item().Text(
            string.Format(
                CultureInfo.InvariantCulture,
                "Developer Stats ({0})",
                reportData.Parameters.GetDateWindowLabel())).Bold().FontSize(SECTION_FONT_SIZE);

        var orderedDeveloperStats = reportData.DeveloperStats.Values
            .OrderByDescending(static stat => stat.PrsOpenedSince)
            .ThenBy(static stat => stat.DisplayName.Value, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (orderedDeveloperStats.Count == 0)
        {
            _ = column.Item().Text("No developer activity found in the report.");
            return;
        }

        column.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.ConstantColumn(INDEX_COLUMN_WIDTH);
                columns.RelativeColumn(IDENTITY_COLUMN_WEIGHT);
                if (showDeveloperUuidInStats)
                {
                    columns.RelativeColumn(IDENTITY_COLUMN_WEIGHT);
                }

                columns.RelativeColumn(1);
                columns.RelativeColumn(SECONDARY_COLUMN_WEIGHT);
                columns.ConstantColumn(COMPACT_COLUMN_WIDTH);
                columns.ConstantColumn(COMPACT_COLUMN_WIDTH);
                columns.ConstantColumn(COMPACT_COLUMN_WIDTH);
                columns.ConstantColumn(SIZE_COLUMN_WIDTH);
                columns.ConstantColumn(COMPACT_COLUMN_WIDTH);
                columns.ConstantColumn(COMPACT_COLUMN_WIDTH);
            });

            table.Header(header =>
            {
                _ = header.Cell().Element(HeaderCell).Text("#");
                _ = header.Cell().Element(HeaderCell).Text("Developer");
                if (showDeveloperUuidInStats)
                {
                    _ = header.Cell().Element(HeaderCell).Text("UUID");
                }

                _ = header.Cell().Element(HeaderCell).Text("Grade");
                _ = header.Cell().Element(HeaderCell).Text("Department");
                _ = header.Cell().Element(HeaderCell).Text("PRs Opened");
                _ = header.Cell().Element(HeaderCell).Text("PRs Merged");
                _ = header.Cell().Element(HeaderCell).Text("Comments");
                _ = header.Cell().Element(HeaderCell).Text("Peer Comments");
                _ = header.Cell().Element(HeaderCell).Text("Approvals");
                _ = header.Cell().Element(HeaderCell).Text("Corrections");
            });

            var index = 1;
            foreach (var stat in orderedDeveloperStats)
            {
                _ = table.Cell().Element(BodyCell).Text(index.ToString(CultureInfo.InvariantCulture));
                _ = table.Cell().Element(BodyCell).Text(stat.DisplayName.Value);
                if (showDeveloperUuidInStats)
                {
                    _ = table.Cell().Element(BodyCell).Text(stat.BitbucketUuid?.Value ?? DeveloperStats.NOT_AVAILABLE);
                }

                _ = table.Cell().Element(BodyCell).Text(stat.Grade);
                _ = table.Cell().Element(BodyCell).Text(stat.Department);
                _ = table.Cell().Element(BodyCell).Text(stat.PrsOpenedSince.ToString(CultureInfo.InvariantCulture));
                _ = table.Cell().Element(BodyCell).Text(stat.PrsMergedAfter.ToString(CultureInfo.InvariantCulture));
                _ = table.Cell().Element(BodyCell).Text(stat.CommentsAfter.ToString(CultureInfo.InvariantCulture));
                _ = table.Cell().Element(BodyCell).Text(stat.PeerCommentsAfter.ToString(CultureInfo.InvariantCulture));
                _ = table.Cell().Element(BodyCell).Text(stat.ApprovalsAfter.ToString(CultureInfo.InvariantCulture));
                var corrections = stat.Corrections.ToString(CultureInfo.InvariantCulture);
                _ = table.Cell().Element(BodyCell).Text(stat.HasCompleteCorrectionsData
                    ? corrections : $"{corrections} (partial)");
                index++;
            }
        });
    }

    private static void ComposeDeveloperDetailsSection(
        ColumnDescriptor column,
        ReportData reportData,
        string workspace)
    {
        var pullRequestSizeMode = reportData.Parameters.PullRequestSizeMode;
        var orderedDeveloperStats = reportData.DeveloperStats.Values
            .OrderByDescending(static stat => stat.PrsOpenedSince)
            .ThenBy(static stat => stat.DisplayName.Value, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (orderedDeveloperStats.Count == 0)
        {
            _ = column.Item().Text("Developer Details").Bold().FontSize(SECTION_FONT_SIZE);
            _ = column.Item().Text("No developer activity found in the report.");
            return;
        }

        _ = column.Item().Text("Developer Details").Bold().FontSize(SECTION_FONT_SIZE);
        foreach (var stat in orderedDeveloperStats)
        {
            _ = column.Item().PaddingTop(DEVELOPER_TOP_PADDING).Text(stat.DisplayName.Value).Bold().FontSize(SUMMARY_FONT_SIZE);
            ComposeAuthoredPullRequestDetails(column, stat, workspace, pullRequestSizeMode);
            ComposeCommentDetails(column, stat, workspace);
            ComposeApprovalDetails(column, stat, workspace);
            ComposeCommitDetails(column, stat, workspace, pullRequestSizeMode);
        }
    }

    private void ComposeWorstPullRequestsSection(
        ColumnDescriptor column,
        List<PullRequestReport> reports,
        string workspace,
        bool excludeWeekend,
        IReadOnlySet<DateOnly> excludedDays,
        IReadOnlySet<DateOnly> forcedIncludeDates,
        PullRequestSizeMode pullRequestSizeMode)
    {
        _ = column.Item().Text("Worst PRs by Metric").Bold().FontSize(SECTION_FONT_SIZE);
        if (reports.Count == 0)
        {
            _ = column.Item().Text("No pull requests available to calculate worst metrics.");
            return;
        }

        var selections = BuildWorstMetricSelections(reports, excludeWeekend, excludedDays, pullRequestSizeMode, forcedIncludeDates);
        column.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.ConstantColumn(DEVELOPER_COLUMN_WIDTH);
                columns.RelativeColumn(PRIMARY_COLUMN_WEIGHT);
                columns.ConstantColumn(COMPACT_COLUMN_WIDTH);
                columns.RelativeColumn(MESSAGE_COLUMN_WEIGHT);
                columns.ConstantColumn(COMMIT_COLUMN_WIDTH);
            });

            table.Header(header =>
            {
                _ = header.Cell().Element(HeaderCell).Text("Metric");
                _ = header.Cell().Element(HeaderCell).Text("Repository");
                _ = header.Cell().Element(HeaderCell).Text("PR ID");
                _ = header.Cell().Element(HeaderCell).Text("Author");
                _ = header.Cell().Element(HeaderCell).Text("Value");
            });

            foreach (var selection in selections)
            {
                _ = table.Cell().Element(BodyCell).Text(selection.MetricName);

                if (selection.Report is null || !selection.Value.HasValue)
                {
                    _ = table.Cell().Element(BodyCell).Text("-");
                    _ = table.Cell().Element(BodyCell).Text("-");
                    _ = table.Cell().Element(BodyCell).Text("-");
                    _ = table.Cell().Element(BodyCell).Text("-");
                    continue;
                }

                var report = selection.Report;
                var repositoryUrl = BuildRepositoryUrl(workspace, report.RepositorySlug);
                var pullRequestUrl = BuildPullRequestUrl(workspace, report.RepositorySlug, report.Id.Value);
                table.Cell().Element(BodyCell).Hyperlink(repositoryUrl).Text(text =>
                {
                    text.Span(report.Repository).FontColor(Colors.Blue.Medium).Underline();
                });
                table.Cell().Element(BodyCell).Hyperlink(pullRequestUrl).Text(text =>
                {
                    text.Span(report.Id.Value.ToString(CultureInfo.InvariantCulture)).FontColor(Colors.Blue.Medium).Underline();
                });
                _ = table.Cell().Element(BodyCell).Text(report.Author);
                _ = table.Cell().Element(BodyCell).Text(
                    selection.IsDuration
                        ? FormatDuration(selection.Value.Value)
                        : selection.IsPullRequestSize
                            ? FormatPullRequestSize(selection.Value.Value, pullRequestSizeMode)
                            : selection.Value.Value.ToString("0.##", CultureInfo.InvariantCulture));
            }
        });
    }

    private void ComposeCountSection(
        ColumnDescriptor column,
        string title,
        List<double> orderedValues,
        string minLabel,
        string maxLabel,
        string valueHeader = "Count")
    {
        _ = column.Item().Text(title).Bold().FontSize(SECTION_FONT_SIZE);
        if (orderedValues.Count == 0)
        {
            _ = column.Item().Text("No data available in the report.");
            return;
        }

        var min = orderedValues[0];
        var max = orderedValues[^1];
        var median = _statisticsCalculator.Percentile(orderedValues, MEDIAN_PERCENTILE);
        var p75 = _statisticsCalculator.Percentile(orderedValues, UPPER_QUARTILE_PERCENTILE);

        column.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn();
                columns.RelativeColumn();
            });

            table.Header(header =>
            {
                _ = header.Cell().Element(HeaderCell).Text("Metric");
                _ = header.Cell().Element(HeaderCell).Text(valueHeader);
            });

            AddMetricRow(table, minLabel, min.ToString("0.##", CultureInfo.InvariantCulture));
            AddMetricRow(table, maxLabel, max.ToString("0.##", CultureInfo.InvariantCulture));
            AddMetricRow(table, "Median", median.ToString("0.##", CultureInfo.InvariantCulture));
            AddMetricRow(table, "75P", p75.ToString("0.##", CultureInfo.InvariantCulture));
        });
    }

    private void ComposePeerCommentsSection(ColumnDescriptor column, ReportData reportData)
    {
        _ = column.Item().Text("Peer Comments Stats").Bold().FontSize(SECTION_FONT_SIZE);

        var peerCommentCounts = reportData.GetPeerCommentCountsPerDeveloper();
        if (peerCommentCounts.Count == 0)
        {
            _ = column.Item().Text("No peer comment data available in the report.");
            return;
        }

        var min = peerCommentCounts[0];
        var max = peerCommentCounts[^1];
        var median = _statisticsCalculator.Percentile(peerCommentCounts, MEDIAN_PERCENTILE);
        var p75 = _statisticsCalculator.Percentile(peerCommentCounts, UPPER_QUARTILE_PERCENTILE);

        column.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn();
                columns.RelativeColumn();
            });

            table.Header(header =>
            {
                _ = header.Cell().Element(HeaderCell).Text("Metric");
                _ = header.Cell().Element(HeaderCell).Text("Count");
            });

            AddMetricRow(table, "Min Peer Comments", min.ToString("0.##", CultureInfo.InvariantCulture));
            AddMetricRow(table, "Max Peer Comments", max.ToString("0.##", CultureInfo.InvariantCulture));
            AddMetricRow(table, "Median", median.ToString("0.##", CultureInfo.InvariantCulture));
            AddMetricRow(table, "75P", p75.ToString("0.##", CultureInfo.InvariantCulture));
        });
    }

    private static void AddMetricRow(TableDescriptor table, string metricName, string metricValue)
    {
        _ = table.Cell().Element(BodyCell).Text(metricName);
        _ = table.Cell().Element(BodyCell).Text(metricValue);
    }

    private static void AddBodyTextCell(TableDescriptor table, string value, bool highlight)
    {
        table.Cell().Element(BodyCell).Text(text =>
        {
            var span = text.Span(value);
            if (highlight)
            {
                span.FontColor(_activityOnlyHighlightColor);
            }
        });
    }

    private static void AddHyperlinkCell(TableDescriptor table, string url, string value, bool highlight)
    {
        table.Cell().Element(BodyCell).Hyperlink(url).Text(text =>
        {
            var span = text.Span(value);
            span.FontColor(highlight ? _activityOnlyHighlightColor : Colors.Blue.Medium).Underline();
        });
    }

    internal static IReadOnlyList<WorstMetricSelection> BuildWorstMetricSelections(
        List<PullRequestReport> reports,
        bool excludeWeekend,
        IReadOnlySet<DateOnly> excludedDays,
        PullRequestSizeMode pullRequestSizeMode = PullRequestSizeMode.Lines,
        IReadOnlySet<DateOnly>? forcedIncludeDates = null)
    {
        var mergeCandidates = reports
            .Where(static report => report.MergedOn.HasValue)
            .Select(report => new MetricCandidate(
                report,
                WorkDurationCalculator.Calculate(report.CreatedOn, report.MergedOn!.Value, excludeWeekend, excludedDays, forcedIncludeDates).TotalDays))
            .OrderByDescending(static candidate => candidate.Value)
            .ToList();

        var ttfrCandidates = reports
            .Where(static report => report.FirstReactionOn.HasValue)
            .Select(report => new MetricCandidate(
                report,
                WorkDurationCalculator.Calculate(report.CreatedOn, report.FirstReactionOn!.Value, excludeWeekend, excludedDays, forcedIncludeDates).TotalDays))
            .OrderByDescending(static candidate => candidate.Value)
            .ToList();

        var correctionCandidates = reports
            .Where(static report => report.HasCorrectionsData)
            .Select(static report => new MetricCandidate(report, report.Corrections))
            .OrderByDescending(static candidate => candidate.Value)
            .ToList();

        var commentCandidates = reports
            .Select(static report => new MetricCandidate(report, report.Comments))
            .OrderByDescending(static candidate => candidate.Value)
            .ToList();

        var sizeCandidates = reports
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

        return
        [
            CreateSelection("Longest Merge Time", longestMerge, isDuration: true, isPullRequestSize: false),
            CreateSelection("Longest TTFR", longestTtfr, isDuration: true, isPullRequestSize: false),
            CreateSelection("Most Comments", mostComments, isDuration: false, isPullRequestSize: false),
            CreateSelection("Most Corrections", mostCorrections, isDuration: false, isPullRequestSize: false),
            CreateSelection("Biggest PR", biggestPr, isDuration: false, isPullRequestSize: true)
        ];
    }

    private string FormatDuration(double totalDays) =>
        _dateDiffFormatter.Format(DateTimeOffset.MinValue, DateTimeOffset.MinValue.AddDays(totalDays));

    private static string GetPullRequestSizeMetricLabel(PullRequestSizeMode mode)
    {
        return mode switch
        {
            PullRequestSizeMode.Lines => "Churn",
            PullRequestSizeMode.Files => "Files",
            _ => "Churn"
        };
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

    private static string FormatPullRequestSize(double value, PullRequestSizeMode sizeMode)
    {
        var rounded = (int)System.Math.Round(value, MidpointRounding.AwayFromZero);
        return $"{rounded.ToString(CultureInfo.InvariantCulture)} ({PullRequestSizeClassifier.Classify(rounded, sizeMode)})";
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

    private static WorstMetricSelection CreateSelection(
        string metricName,
        MetricCandidate? candidate,
        bool isDuration,
        bool isPullRequestSize)
    {
        return candidate is null
            ? new WorstMetricSelection(metricName, null, null, isDuration, isPullRequestSize)
            : new WorstMetricSelection(metricName, candidate.Value.Report, candidate.Value.Value, isDuration, isPullRequestSize);
    }

    private static string BuildPrKey(PullRequestReport report) =>
        $"{report.RepositorySlug}:{report.Id.Value.ToString(CultureInfo.InvariantCulture)}";

    private static string BuildRepositoryUrl(string workspace, string repositorySlug) =>
        string.Format(
            CultureInfo.InvariantCulture,
            _repositoryUrlFormat,
            Uri.EscapeDataString(workspace),
            Uri.EscapeDataString(repositorySlug));

    private static string BuildPullRequestUrl(string workspace, string repositorySlug, int pullRequestId) =>
        string.Format(
            CultureInfo.InvariantCulture,
            _pullRequestUrlFormat,
            Uri.EscapeDataString(workspace),
            Uri.EscapeDataString(repositorySlug),
            pullRequestId.ToString(CultureInfo.InvariantCulture));

    private static string BuildCommitUrl(string workspace, string repositorySlug, string commitHash) =>
        string.Format(
            CultureInfo.InvariantCulture,
            _commitUrlFormat,
            Uri.EscapeDataString(workspace),
            Uri.EscapeDataString(repositorySlug),
            Uri.EscapeDataString(commitHash));

    private static string ShortCommitHash(string commitHash) =>
        commitHash.Length <= SHORT_COMMIT_HASH_LENGTH
            ? commitHash
            : commitHash[..SHORT_COMMIT_HASH_LENGTH];

    private static void ComposeAuthoredPullRequestDetails(
        ColumnDescriptor column,
        DeveloperStats stat,
        string workspace,
        PullRequestSizeMode pullRequestSizeMode)
    {
        _ = column.Item().Text("Authored PRs").Bold();
        if (stat.AuthoredPullRequests.Count == 0)
        {
            _ = column.Item().Text("No authored PRs.");
            return;
        }

        column.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(PRIMARY_COLUMN_WEIGHT);
                columns.ConstantColumn(COMPACT_COLUMN_WIDTH);
                columns.RelativeColumn(SECONDARY_COLUMN_WEIGHT);
                columns.ConstantColumn(TIMESTAMP_COLUMN_WIDTH);
                columns.ConstantColumn(TIMESTAMP_COLUMN_WIDTH);
                columns.ConstantColumn(TIMESTAMP_COLUMN_WIDTH);
                columns.ConstantColumn(STATE_COLUMN_WIDTH);
                columns.ConstantColumn(COMPACT_COLUMN_WIDTH);
                columns.ConstantColumn(TIMESTAMP_COLUMN_WIDTH);
            });

            table.Header(header =>
            {
                _ = header.Cell().Element(HeaderCell).Text("Repository");
                _ = header.Cell().Element(HeaderCell).Text("PR ID");
                _ = header.Cell().Element(HeaderCell).Text("Target");
                _ = header.Cell().Element(HeaderCell).Text("Created");
                _ = header.Cell().Element(HeaderCell).Text("State");
                _ = header.Cell().Element(HeaderCell).Text("Merged");
                _ = header.Cell().Element(HeaderCell).Text("Comments");
                _ = header.Cell().Element(HeaderCell).Text("Fixes");
                _ = header.Cell().Element(HeaderCell).Text(GetPullRequestSizeMetricLabel(pullRequestSizeMode));
            });

            foreach (var report in stat.AuthoredPullRequests
                .OrderByDescending(static report => report.CreatedOn))
            {
                AddHyperlinkCell(table, BuildRepositoryUrl(workspace, report.RepositorySlug), report.Repository, highlight: false);
                AddHyperlinkCell(table, BuildPullRequestUrl(workspace, report.RepositorySlug, report.Id.Value), report.Id.Value.ToString(CultureInfo.InvariantCulture), highlight: false);
                AddBodyTextCell(table, report.TargetBranch, highlight: false);
                AddBodyTextCell(table, report.CreatedOn.ToString(DATE_FORMAT, CultureInfo.InvariantCulture), highlight: false);
                AddBodyTextCell(table, report.State.ToString(), highlight: false);
                AddBodyTextCell(table, report.MergedOn?.ToString(DATE_FORMAT, CultureInfo.InvariantCulture) ?? "-", highlight: false);
                AddBodyTextCell(table, report.Comments.ToString(CultureInfo.InvariantCulture), highlight: false);
                AddBodyTextCell(table, report.HasCorrectionsData ? report.Corrections.ToString(CultureInfo.InvariantCulture) : "Unavailable", highlight: false);
                AddBodyTextCell(table, FormatPullRequestSize(report, pullRequestSizeMode), highlight: false);
            }
        });
    }

    private static void ComposeCommentDetails(
        ColumnDescriptor column,
        DeveloperStats stat,
        string workspace)
    {
        _ = column.Item().Text("Comments").Bold();
        if (stat.CommentActivities.Count == 0)
        {
            _ = column.Item().Text("No comments.");
            return;
        }

        column.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(PRIMARY_COLUMN_WEIGHT);
                columns.ConstantColumn(COMPACT_COLUMN_WIDTH);
                columns.RelativeColumn(MESSAGE_COLUMN_WEIGHT);
                columns.ConstantColumn(DATE_TIME_COLUMN_WIDTH);
            });

            table.Header(header =>
            {
                _ = header.Cell().Element(HeaderCell).Text("Repository");
                _ = header.Cell().Element(HeaderCell).Text("PR ID");
                _ = header.Cell().Element(HeaderCell).Text("PR Author");
                _ = header.Cell().Element(HeaderCell).Text("Date");
            });

            foreach (var activity in stat.CommentActivities
                .OrderByDescending(static activity => activity.Date))
            {
                AddHyperlinkCell(table, BuildRepositoryUrl(workspace, activity.RepositorySlug), activity.Repository, highlight: false);
                AddHyperlinkCell(table, BuildPullRequestUrl(workspace, activity.RepositorySlug, activity.PullRequestId.Value), activity.PullRequestId.Value.ToString(CultureInfo.InvariantCulture), highlight: false);
                AddBodyTextCell(table, activity.PullRequestAuthor, highlight: false);
                AddBodyTextCell(table, activity.Date.ToString(DATE_TIME_FORMAT, CultureInfo.InvariantCulture), highlight: false);
            }
        });
    }

    private static void ComposeApprovalDetails(
        ColumnDescriptor column,
        DeveloperStats stat,
        string workspace)
    {
        _ = column.Item().Text("Approvals").Bold();
        if (stat.ApprovalActivities.Count == 0)
        {
            _ = column.Item().Text("No approvals.");
            return;
        }

        column.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(PRIMARY_COLUMN_WEIGHT);
                columns.ConstantColumn(COMPACT_COLUMN_WIDTH);
                columns.RelativeColumn(MESSAGE_COLUMN_WEIGHT);
                columns.ConstantColumn(DATE_TIME_COLUMN_WIDTH);
            });

            table.Header(header =>
            {
                _ = header.Cell().Element(HeaderCell).Text("Repository");
                _ = header.Cell().Element(HeaderCell).Text("PR ID");
                _ = header.Cell().Element(HeaderCell).Text("PR Author");
                _ = header.Cell().Element(HeaderCell).Text("Date");
            });

            foreach (var activity in stat.ApprovalActivities
                .OrderByDescending(static activity => activity.Date))
            {
                AddHyperlinkCell(table, BuildRepositoryUrl(workspace, activity.RepositorySlug), activity.Repository, highlight: false);
                AddHyperlinkCell(table, BuildPullRequestUrl(workspace, activity.RepositorySlug, activity.PullRequestId.Value), activity.PullRequestId.Value.ToString(CultureInfo.InvariantCulture), highlight: false);
                AddBodyTextCell(table, activity.PullRequestAuthor, highlight: false);
                AddBodyTextCell(table, activity.Date.ToString(DATE_TIME_FORMAT, CultureInfo.InvariantCulture), highlight: false);
            }
        });
    }

    private static void ComposeCommitDetails(
        ColumnDescriptor column,
        DeveloperStats stat,
        string workspace,
        PullRequestSizeMode pullRequestSizeMode)
    {
        _ = column.Item().Text("Follow-up Commits").Bold();
        if (stat.CommitActivities.Count == 0)
        {
            _ = column.Item().Text("No follow-up commits.");
            return;
        }

        column.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(PRIMARY_COLUMN_WEIGHT);
                columns.ConstantColumn(COMPACT_COLUMN_WIDTH);
                columns.ConstantColumn(ACTIVITY_COLUMN_WIDTH);
                columns.RelativeColumn(DETAIL_COLUMN_WEIGHT);
                columns.ConstantColumn(COUNT_COLUMN_WIDTH);
                columns.ConstantColumn(DATE_TIME_COLUMN_WIDTH);
            });

            table.Header(header =>
            {
                _ = header.Cell().Element(HeaderCell).Text("Repository");
                _ = header.Cell().Element(HeaderCell).Text("PR ID");
                _ = header.Cell().Element(HeaderCell).Text("Commit");
                _ = header.Cell().Element(HeaderCell).Text("Message");
                _ = header.Cell().Element(HeaderCell).Text(GetPullRequestSizeMetricLabel(pullRequestSizeMode));
                _ = header.Cell().Element(HeaderCell).Text("Date");
            });

            foreach (var activity in stat.CommitActivities
                .OrderByDescending(static activity => activity.Date))
            {
                AddHyperlinkCell(table, BuildRepositoryUrl(workspace, activity.RepositorySlug), activity.Repository, highlight: false);
                AddHyperlinkCell(table, BuildPullRequestUrl(workspace, activity.RepositorySlug, activity.PullRequestId.Value), activity.PullRequestId.Value.ToString(CultureInfo.InvariantCulture), highlight: false);
                AddHyperlinkCell(table, BuildCommitUrl(workspace, activity.RepositorySlug, activity.CommitHash), ShortCommitHash(activity.CommitHash), highlight: false);
                AddBodyTextCell(table, TrimCommitMessage(activity.Message), highlight: false);
                AddBodyTextCell(table, FormatCommitActivitySize(activity, pullRequestSizeMode), highlight: false);
                AddBodyTextCell(table, activity.Date.ToString(DATE_TIME_FORMAT, CultureInfo.InvariantCulture), highlight: false);
            }
        });
    }

    private static string FormatCommitActivitySize(
        DeveloperCommitActivity activity,
        PullRequestSizeMode pullRequestSizeMode) =>
        activity.HasSizeDataForMode(pullRequestSizeMode)
            ? activity.GetSizeMetricValue(pullRequestSizeMode).ToString(CultureInfo.InvariantCulture)
            : "Unavailable";

    private static string TrimCommitMessage(string message) =>
        message
            .Replace("\r", " ", StringComparison.Ordinal)
            .Replace("\n", " ", StringComparison.Ordinal)
            .Trim();

    private static IContainer HeaderCell(IContainer container) =>
        container
            .Background(Colors.Grey.Lighten3)
            .BorderBottom(1)
            .BorderColor(Colors.Grey.Lighten1)
            .PaddingVertical(CELL_VERTICAL_PADDING)
            .PaddingHorizontal(CELL_HORIZONTAL_PADDING);

    private static IContainer BodyCell(IContainer container) =>
        container
            .BorderBottom(1)
            .BorderColor(Colors.Grey.Lighten2)
            .PaddingVertical(CELL_VERTICAL_PADDING)
            .PaddingHorizontal(CELL_HORIZONTAL_PADDING);

    /// <summary>
    /// The pull request selected for a worst-metric row and its display semantics.
    /// </summary>
    /// <param name="MetricName">Label displayed for the metric.</param>
    /// <param name="Report">Pull request selected for the metric.</param>
    /// <param name="Value">Measured metric value.</param>
    /// <param name="IsDuration">Whether the metric is expressed as elapsed time.</param>
    /// <param name="IsPullRequestSize">
    /// Whether the metric uses the selected PR size mode.
    /// </param>
    internal readonly record struct WorstMetricSelection(
        string MetricName,
        PullRequestReport? Report,
        double? Value,
        bool IsDuration,
        bool IsPullRequestSize);

    /// <summary>
    /// A pull request and its measured value for ranking report metrics.
    /// </summary>
    /// <param name="Report">Pull request selected for the metric.</param>
    /// <param name="Value">Measured metric value.</param>
    private readonly record struct MetricCandidate(PullRequestReport Report, double Value);
    private static readonly string _activityOnlyHighlightColor = Colors.Orange.Medium;

    private readonly IDateDiffFormatter _dateDiffFormatter;
    private readonly IStatisticsCalculator _statisticsCalculator;
    private readonly IPdfReportFileStore _pdfReportFileStore;
    private readonly PdfOptions _pdfOptions;

    private const int PAGE_MARGIN = 16;

    private const int BODY_FONT_SIZE = 9;

    private const int TIGHT_ROW_SPACING = 2;

    private const int TITLE_FONT_SIZE = 16;

    private static readonly CompositeFormat _generationTimeFormat = CompositeFormat.Parse("Generated: {0:yyyy-MM-dd HH:mm:ss zzz}");

    private const int CONTENT_TOP_PADDING = 8;

    private const int SECTION_SPACING = 8;

    private const int WARNING_PADDING = 6;

    private const int METRIC_ROW_SPACING = 3;

    private const int SECTION_FONT_SIZE = 12;

    private const int INDEX_COLUMN_WIDTH = 20;

    private const int PRIMARY_COLUMN_WEIGHT = 2;

    private const float SECONDARY_COLUMN_WEIGHT = 1.2f;

    private const int TIMESTAMP_COLUMN_WIDTH = 58;

    private const int COUNT_COLUMN_WIDTH = 50;

    private const int COMPACT_COLUMN_WIDTH = 45;

    private const int SMALL_COUNT_COLUMN_WIDTH = 35;

    private const string DATE_FORMAT = "yyyy-MM-dd";

    private const int TABLE_FONT_SIZE = 8;

    private const int MEDIAN_PERCENTILE = 50;

    private const int UPPER_QUARTILE_PERCENTILE = 75;

    private const float IDENTITY_COLUMN_WEIGHT = 1.8f;

    private const int SIZE_COLUMN_WIDTH = 60;

    private const int SUMMARY_FONT_SIZE = 11;

    private const int DEVELOPER_COLUMN_WIDTH = 130;

    private const float MESSAGE_COLUMN_WEIGHT = 1.5f;

    private const int COMMIT_COLUMN_WIDTH = 90;

    private static readonly CompositeFormat _repositoryUrlFormat = CompositeFormat.Parse("https://bitbucket.org/{0}/{1}/");

    private static readonly CompositeFormat _pullRequestUrlFormat = CompositeFormat.Parse("https://bitbucket.org/{0}/{1}/pull-requests/{2}");

    private static readonly CompositeFormat _commitUrlFormat = CompositeFormat.Parse("https://bitbucket.org/{0}/{1}/commits/{2}");

    private const int SHORT_COMMIT_HASH_LENGTH = 12;

    private const int STATE_COLUMN_WIDTH = 55;

    private const int DATE_TIME_COLUMN_WIDTH = 85;

    private const string DATE_TIME_FORMAT = "yyyy-MM-dd HH:mm";

    private const int ACTIVITY_COLUMN_WIDTH = 75;

    private const int DETAIL_COLUMN_WEIGHT = 3;

    private const int CELL_VERTICAL_PADDING = 2;

    private const int CELL_HORIZONTAL_PADDING = 3;
    private const int SUMMARY_PADDING = 8;
    private const int NOTE_TOP_PADDING = 2;
    private const int DEVELOPER_TOP_PADDING = 4;
}
