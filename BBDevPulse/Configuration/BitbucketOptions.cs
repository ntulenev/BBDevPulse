namespace BBDevPulse.Configuration;

/// <summary>
/// Bitbucket configuration settings bound from appsettings.json.
/// </summary>
public sealed class BitbucketOptions
{
    /// <summary>
    /// Uses the built-in synthetic report instead of Bitbucket and people CSV data.
    /// </summary>
    public bool DemoMode { get; init; }

    /// <summary>
    /// Lookback window in days.
    /// </summary>
    public int? Days { get; init; }

    /// <summary>
    /// Bitbucket workspace key.
    /// </summary>
    public required string Workspace { get; init; }

    /// <summary>
    /// Optional inclusive start date for report range in dd.MM.yyyy or yyyy-MM-dd format.
    /// </summary>
    public string? FromDate { get; init; }

    /// <summary>
    /// Optional inclusive end date for report range in dd.MM.yyyy or yyyy-MM-dd format.
    /// </summary>
    public string? ToDate { get; init; }

    /// <summary>
    /// Page size for Bitbucket API requests.
    /// </summary>
    public required int PageLength { get; init; }

    /// <summary>
    /// Maximum number of pull requests to analyze concurrently per repository.
    /// </summary>
    public int PullRequestConcurrency { get; init; } = 1;

    /// <summary>
    /// Maximum number of repositories to analyze concurrently.
    /// </summary>
    public int RepositoryConcurrency { get; init; } = 1;

    /// <summary>
    /// Maximum number of retries for retryable Bitbucket API requests.
    /// </summary>
    public int MaxRetries { get; init; } = 5;

    /// <summary>
    /// Step in seconds used to increase retry delays.
    /// </summary>
    public int RetryDelayStepSeconds { get; init; } = 1;

    /// <summary>
    /// Maximum retry delay in seconds for Bitbucket API request backoff.
    /// </summary>
    public int MaxRetryDelaySeconds { get; init; } = 30;

    /// <summary>
    /// Bitbucket username.
    /// </summary>
    public required string Username { get; init; }

    /// <summary>
    /// Bitbucket app password.
    /// </summary>
    public required string AppPassword { get; init; }

    /// <summary>
    /// Repository name filter.
    /// </summary>
    public required string RepoNameFilter { get; init; }

    /// <summary>
    /// Repository list filter.
    /// </summary>
    public required string[] RepoNameList { get; init; }

    /// <summary>
    /// Target branch filter list.
    /// </summary>
    public required string[] BranchNameList { get; init; }

    /// <summary>
    /// Repository search mode.
    /// </summary>
    public required Models.RepoSearchMode RepoSearchMode { get; init; }

    /// <summary>
    /// Pull request time filter mode.
    /// </summary>
    public required Models.PrTimeFilterMode PrTimeFilterMode { get; init; }

    /// <summary>
    /// Pull request size mode (lines or files).
    /// </summary>
    public Models.PullRequestSizeMode PullRequestSizeMode { get; init; } = Models.PullRequestSizeMode.Lines;

    /// <summary>
    /// Whether to exclude weekends from duration-based metrics.
    /// </summary>
    public bool ExcludeWeekend { get; init; }

    /// <summary>
    /// Optional list of excluded days in dd.MM.yyyy or yyyy-MM-dd format.
    /// </summary>
    public IReadOnlyList<string>? ExcludedDays { get; init; }

    /// <summary>
    /// Optional dates that count as working days even when weekends or excluded days
    /// would remove them.
    /// </summary>
    public IReadOnlyList<string>? ForcedIncludeDates { get; init; }

    /// <summary>
    /// Optional path to a CSV file with people metadata (Name;Grade;Department).
    /// </summary>
    public string? PeopleCsvPath { get; init; }

    /// <summary>
    /// Whether to show Bitbucket UUIDs in developer stats.
    /// </summary>
    public bool ShowDeveloperUuidInStats { get; init; }

    /// <summary>
    /// Whether to append detailed per-developer activity sections after the summary
    /// reports.
    /// </summary>
    public bool ShowAllDetailsForDevelopers { get; init; }

    /// <summary>
    /// Shows a summary of the main metrics at the top of the report.
    /// </summary>
    public bool ShowMainMetricsOnTop { get; init; }

    /// <summary>
    /// HTML report output options.
    /// </summary>
    public HtmlOptions Html { get; init; } = new();

    /// <summary>
    /// PDF report output options.
    /// </summary>
    public PdfOptions Pdf { get; init; } = new();

    /// <summary>
    /// Bitbucket telemetry options.
    /// </summary>
    public BitbucketTelemetryOptions Telemetry { get; init; } = new();

    /// <summary>
    /// Builds report parameters from the current options.
    /// </summary>
    /// <param name="teamFilter">Team selected from the people CSV.</param>
    /// <returns>Parameters for the report.</returns>
    public Models.ReportParameters CreateReportParameters(string? teamFilter = null) =>
        CreateReportParameters(teamFilter, ShowAllDetailsForDevelopers, ShowMainMetricsOnTop);

    /// <summary>
    /// Builds report parameters using the detail level selected at startup.
    /// </summary>
    /// <param name="teamFilter">Team selected from the people CSV.</param>
    /// <param name="showDeveloperDetails">Whether to include developer details.</param>
    /// <param name="showMainMetricsOnTop">Whether to show the main metrics first.</param>
    /// <returns>Parameters for this run.</returns>
    internal Models.ReportParameters CreateReportParameters(
        string? teamFilter, bool showDeveloperDetails, bool showMainMetricsOnTop)
    {
        var calendar = ReportCalendar.FromOptions(this);
        var workspace = new Models.Workspace(Workspace);
        var repoNameFilter = new Models.RepoNameFilter(RepoNameFilter);
        var repoNameList = (RepoNameList ?? [])
            .Where(entry => !string.IsNullOrWhiteSpace(entry))
            .Select(entry => new Models.RepoName(entry))
            .ToList();
        var branchNameList = (BranchNameList ?? [])
            .Where(entry => !string.IsNullOrWhiteSpace(entry))
            .Select(entry => new Models.BranchName(entry))
            .ToList();
        return new Models.ReportParameters(
            calendar.From,
            workspace,
            repoNameFilter,
            repoNameList,
            RepoSearchMode,
            PrTimeFilterMode,
            branchNameList,
            ExcludeWeekend,
            calendar.ExcludedDays,
            PullRequestSizeMode,
            teamFilter,
            ShowDeveloperUuidInStats,
            showDeveloperDetails,
            calendar.ToExclusive,
            forcedIncludeDates: calendar.ForcedIncludeDates,
            showMainMetricsOnTop: showMainMetricsOnTop);
    }

    /// <summary>
    /// Configuration section name.
    /// </summary>
#pragma warning disable CA1707 // Identifiers should not contain underscores
    public const string SECTION_NAME = "Bitbucket";
#pragma warning restore CA1707 // Identifiers should not contain underscores
}
