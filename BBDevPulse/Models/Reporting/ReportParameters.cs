using System.Collections.Frozen;

namespace BBDevPulse.Models;

/// <summary>
/// Aggregates report creation inputs derived from configuration.
/// </summary>
public sealed class ReportParameters
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ReportParameters"/> class.
    /// </summary>
    /// <param name="filterDate">Filter date for pull requests.</param>
    /// <param name="workspace">Bitbucket workspace.</param>
    /// <param name="repoNameFilter">Repository name filter.</param>
    /// <param name="repoNameList">Repository list filter.</param>
    /// <param name="repoSearchMode">Repository search mode.</param>
    /// <param name="prTimeFilterMode">Pull request time filter mode.</param>
    /// <param name="branchNameList">Target branch filter list.</param>
    /// <param name="excludeWeekend">
    /// Whether to exclude weekends in duration calculations.
    /// </param>
    /// <param name="excludedDays">Optional list of excluded days.</param>
    /// <param name="pullRequestSizeMode">Pull request size mode.</param>
    /// <param name="teamFilter">Optional team filter resolved from people CSV.</param>
    /// <param name="showDeveloperUuidInStats">
    /// Whether to show Bitbucket UUIDs in developer stats.
    /// </param>
    /// <param name="showAllDetailsForDevelopers">
    /// Whether to append detailed per-developer activity sections after summary reports.
    /// </param>
    /// <param name="toDateExclusive">
    /// Optional exclusive upper bound for the report range.
    /// </param>
    /// <param name="forcedIncludeDates">
    /// Dates counted as working days regardless of weekend or exclusion rules.
    /// </param>
    /// <param name="isDemo">Whether the report uses built-in synthetic data.</param>
    /// <param name="showMainMetricsOnTop">Whether to show the main metrics first.</param>
    public ReportParameters(
        DateTimeOffset filterDate,
        Workspace workspace,
        RepoNameFilter repoNameFilter,
        IReadOnlyList<RepoName> repoNameList,
        RepoSearchMode repoSearchMode,
        PrTimeFilterMode prTimeFilterMode,
        IReadOnlyList<BranchName> branchNameList,
        bool excludeWeekend = false,
        IReadOnlyList<DateOnly>? excludedDays = null,
        PullRequestSizeMode pullRequestSizeMode = PullRequestSizeMode.Lines,
        string? teamFilter = null,
        bool showDeveloperUuidInStats = false,
        bool showAllDetailsForDevelopers = false,
        DateTimeOffset? toDateExclusive = null,
        bool isDemo = false,
        IReadOnlyList<DateOnly>? forcedIncludeDates = null,
        bool showMainMetricsOnTop = false)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(repoNameFilter);
        ArgumentNullException.ThrowIfNull(repoNameList);
        ArgumentNullException.ThrowIfNull(branchNameList);
        if (toDateExclusive.HasValue && toDateExclusive.Value <= filterDate)
        {
            throw new ArgumentOutOfRangeException(nameof(toDateExclusive));
        }

        if (!Enum.IsDefined(repoSearchMode))
        {
            throw new ArgumentOutOfRangeException(nameof(repoSearchMode));
        }

        if (!Enum.IsDefined(prTimeFilterMode))
        {
            throw new ArgumentOutOfRangeException(nameof(prTimeFilterMode));
        }

        if (!Enum.IsDefined(pullRequestSizeMode))
        {
            throw new ArgumentOutOfRangeException(nameof(pullRequestSizeMode));
        }

        if (repoNameList.Any(static name => name is null))
        {
            throw new ArgumentException("Repository filter contains a null name.", nameof(repoNameList));
        }

        if (branchNameList.Any(static name => name is null))
        {
            throw new ArgumentException("Branch filter contains a null name.", nameof(branchNameList));
        }

        FilterDate = filterDate;
        Workspace = workspace;
        RepoNameFilter = repoNameFilter;
        RepoNameList = Array.AsReadOnly(repoNameList.ToArray());
        RepoSearchMode = repoSearchMode;
        PrTimeFilterMode = prTimeFilterMode;
        BranchNameList = Array.AsReadOnly(branchNameList.ToArray());
        ExcludeWeekend = excludeWeekend;
        PullRequestSizeMode = pullRequestSizeMode;
        TeamFilter = string.IsNullOrWhiteSpace(teamFilter)
            ? null
            : teamFilter.Trim();
        ShowDeveloperUuidInStats = showDeveloperUuidInStats;
        ShowAllDetailsForDevelopers = showAllDetailsForDevelopers;
        ToDateExclusive = toDateExclusive;
        IsDemo = isDemo;
        ShowMainMetricsOnTop = showMainMetricsOnTop;
        ExcludedDays = excludedDays?.ToFrozenSet() ?? FrozenSet<DateOnly>.Empty;
        ForcedIncludeDates = forcedIncludeDates?.ToFrozenSet() ?? FrozenSet<DateOnly>.Empty;
    }

    /// <summary>
    /// Gets the pull request filter date.
    /// </summary>
    public DateTimeOffset FilterDate { get; }

    /// <summary>
    /// Gets the Bitbucket workspace.
    /// </summary>
    public Workspace Workspace { get; }

    /// <summary>
    /// Gets the repository name filter.
    /// </summary>
    public RepoNameFilter RepoNameFilter { get; }

    /// <summary>
    /// Gets the repository list filter.
    /// </summary>
    public IReadOnlyList<RepoName> RepoNameList { get; }

    /// <summary>
    /// Gets the repository search mode.
    /// </summary>
    public RepoSearchMode RepoSearchMode { get; }

    /// <summary>
    /// Gets the pull request time filter mode.
    /// </summary>
    public PrTimeFilterMode PrTimeFilterMode { get; }

    /// <summary>
    /// Gets the target branch filter list.
    /// </summary>
    public IReadOnlyList<BranchName> BranchNameList { get; }

    /// <summary>
    /// Gets whether to exclude weekends in duration calculations.
    /// </summary>
    public bool ExcludeWeekend { get; }

    /// <summary>
    /// Gets pull request size mode.
    /// </summary>
    public PullRequestSizeMode PullRequestSizeMode { get; }

    /// <summary>
    /// Gets optional team filter resolved from people CSV.
    /// </summary>
    public string? TeamFilter { get; }

    /// <summary>
    /// Gets a value indicating whether a team filter is active.
    /// </summary>
    public bool HasTeamFilter => !string.IsNullOrWhiteSpace(TeamFilter);

    /// <summary>
    /// Gets a value indicating whether Bitbucket UUIDs should be shown in developer
    /// stats.
    /// </summary>
    public bool ShowDeveloperUuidInStats { get; }

    /// <summary>
    /// Gets a value indicating whether detailed per-developer activity sections should be
    /// rendered.
    /// </summary>
    public bool ShowAllDetailsForDevelopers { get; }

    /// <summary>
    /// Gets optional exclusive upper bound for the report range.
    /// </summary>
    public DateTimeOffset? ToDateExclusive { get; }

    /// <summary>
    /// Gets whether the report starts with a main metrics summary.
    /// </summary>
    public bool ShowMainMetricsOnTop { get; }

    /// <summary>
    /// Indicates that this report contains only built-in synthetic data.
    /// </summary>
    public bool IsDemo { get; }

    /// <summary>
    /// Gets a value indicating whether the report uses a bounded date range.
    /// </summary>
    public bool HasUpperBound => ToDateExclusive.HasValue;

    /// <summary>
    /// Determines whether the provided timestamp is inside the configured report range.
    /// </summary>
    /// <param name="timestamp">Timestamp to test.</param>
    /// <returns>True when the timestamp is in range.</returns>
    public bool IsInRange(DateTimeOffset timestamp) =>
        timestamp >= FilterDate &&
        (!ToDateExclusive.HasValue || timestamp < ToDateExclusive.Value);

    /// <summary>
    /// Determines whether the provided timestamp is inside the configured report range.
    /// </summary>
    /// <param name="timestamp">Timestamp to test.</param>
    /// <returns>True when the timestamp is in range.</returns>
    public bool IsInRange(DateTimeOffset? timestamp) =>
        timestamp.HasValue && IsInRange(timestamp.Value);

    /// <summary>
    /// Formats the report date window for display.
    /// </summary>
    /// <returns>Human readable date window.</returns>
    public string GetDateWindowLabel() =>
        ToDateExclusive.HasValue
            ? $"{FilterDate:yyyy-MM-dd} to {ToDateExclusive.Value.AddDays(-1):yyyy-MM-dd}"
            : $"since {FilterDate:yyyy-MM-dd}";

    /// <summary>
    /// Gets optional list of excluded days.
    /// </summary>
    public IReadOnlySet<DateOnly> ExcludedDays { get; }

    /// <summary>
    /// Gets dates that count as working days even if they are weekends or explicitly
    /// excluded.
    /// </summary>
    public IReadOnlySet<DateOnly> ForcedIncludeDates { get; }
}
