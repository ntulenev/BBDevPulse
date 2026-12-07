using BBDevPulse.Abstractions;
using BBDevPulse.Models;
using BBDevPulse.Presentation.Formatters;

using Spectre.Console;

namespace BBDevPulse.Presentation;

/// <summary>
/// Spectre.Console implementation of the report presenter.
/// </summary>
public sealed class SpectreReportPresenter : IReportPresenter
{
    /// <inheritdoc />
    public void RenderRunSettings(ReportParameters parameters, string username, string? htmlFileName, string? pdfFileName) =>
        SpectreRunSettingsPresenter.Render(parameters, username, htmlFileName, pdfFileName);

    /// <inheritdoc />
    public void RenderDemoSettings(ReportParameters parameters, string htmlFileName, string pdfFileName) =>
        SpectreRunSettingsPresenter.Render(parameters, "synthetic-user", htmlFileName, pdfFileName, demoMode: true);

    /// <inheritdoc />
    public bool ConfirmDemoStart() => AnsiConsole.Confirm("Render the synthetic demo report?", defaultValue: false);

    /// <inheritdoc />
    public bool ConfirmStart() => AnsiConsole.Confirm("Start loading data from Bitbucket?", defaultValue: false);

    /// <inheritdoc />
    public bool SelectDeveloperDetails(bool configuredValue) =>
        PromptForSetting("ShowAllDetailsForDevelopers", configuredValue,
            "include per-developer details", "skip per-developer details");

    /// <inheritdoc />
    public bool SelectMainMetricsOnTop(bool configuredValue) =>
        PromptForSetting("ShowMainMetricsOnTop", configuredValue,
            "show main metrics on top", "skip the main metrics summary");

    private static bool PromptForSetting(
        string setting, bool configuredValue, string enableAction, string disableAction)
    {
        var current = configuredValue ? "true" : "false";
        var alternative = configuredValue
            ? $"[bold]false[/] to {disableAction}"
            : $"[bold]true[/] to {enableAction}";
        var prompt = new TextPrompt<bool>(
            $"[bold deepskyblue1]{setting}[/] is [bold]{current}[/].\n" +
            $"Press [bold]Enter[/] to keep it, or type {alternative}.")
            .DefaultValue(configuredValue)
            .HideDefaultValue()
            .ValidationErrorMessage("Please enter true or false.");
        var selected = AnsiConsole.Prompt(prompt);
        var mode = selected ? enableAction : disableAction;
        var value = selected ? "[bold green]true[/]" : "[bold yellow]false[/]";
        AnsiConsole.MarkupLine($"Selected for this run: {mode} ({value}).");
        AnsiConsole.WriteLine();
        return selected;
    }

    /// <inheritdoc />
    public string? SelectTeamFilter(IReadOnlyList<TeamFilterOption> teams, int totalPeople) =>
        SpectreTeamSelector.SelectTeamFilter(teams, totalPeople);

    /// <summary>
    /// Initializes a new instance of the <see cref="SpectreReportPresenter"/> class.
    /// </summary>
    /// <param name="authPresenter">Authentication presenter.</param>
    /// <param name="repositoryListPresenter">Repository list presenter.</param>
    /// <param name="repositoryAnalysisPresenter">Repository analysis presenter.</param>
    /// <param name="branchFilterPresenter">Branch filter presenter.</param>
    /// <param name="pullRequestReportPresenter">Pull request report presenter.</param>
    /// <param name="statisticsPresenter">Statistics presenter.</param>
    public SpectreReportPresenter(
        IAuthPresenter authPresenter,
        IRepositoryListPresenter repositoryListPresenter,
        IRepositoryAnalysisPresenter repositoryAnalysisPresenter,
        IBranchFilterPresenter branchFilterPresenter,
        IPullRequestReportPresenter pullRequestReportPresenter,
        IStatisticsPresenter statisticsPresenter)
    {
        ArgumentNullException.ThrowIfNull(authPresenter);
        ArgumentNullException.ThrowIfNull(repositoryListPresenter);
        ArgumentNullException.ThrowIfNull(repositoryAnalysisPresenter);
        ArgumentNullException.ThrowIfNull(branchFilterPresenter);
        ArgumentNullException.ThrowIfNull(pullRequestReportPresenter);
        ArgumentNullException.ThrowIfNull(statisticsPresenter);
        _authPresenter = authPresenter;
        _repositoryListPresenter = repositoryListPresenter;
        _repositoryAnalysisPresenter = repositoryAnalysisPresenter;
        _branchFilterPresenter = branchFilterPresenter;
        _pullRequestReportPresenter = pullRequestReportPresenter;
        _statisticsPresenter = statisticsPresenter;
    }

    /// <inheritdoc />
    public Task AnnounceAuthAsync(Func<CancellationToken, Task<AuthUser>> fetchUser, CancellationToken cancellationToken) =>
        _authPresenter.AnnounceAuthAsync(fetchUser, cancellationToken);

    /// <inheritdoc />
    public Task<IReadOnlyList<Repository>> FetchRepositoriesAsync(
        Func<Action<int>, CancellationToken, IAsyncEnumerable<Repository>> fetchRepositories,
        CancellationToken cancellationToken) =>
        _repositoryListPresenter.FetchRepositoriesAsync(fetchRepositories, cancellationToken);

    /// <inheritdoc />
    public Task RunWithRepositoryProgressAsync(int total,
        Func<Action<RepositoryAnalysisProgress>, CancellationToken, Task> run,
        CancellationToken cancellationToken) =>
        _repositoryAnalysisPresenter.RunWithRepositoryProgressAsync(total, run, cancellationToken);

    /// <inheritdoc />
    public void RenderRepositoryTable(
        IReadOnlyCollection<Repository> repositories,
        ReportParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        _repositoryListPresenter.RenderRepositoryTable(
            repositories,
            parameters.RepoSearchMode,
            parameters.RepoNameFilter,
            parameters.RepoNameList);
    }

    /// <inheritdoc />
    public void RenderBranchFilterInfo(ReportParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        _branchFilterPresenter.RenderBranchFilterInfo(parameters.BranchNameList);
    }

    /// <inheritdoc />
    public void RenderReport(ReportData reportData)
    {
        ArgumentNullException.ThrowIfNull(reportData);

        if (reportData.Parameters.ShowMainMetricsOnTop)
        {
            _statisticsPresenter.RenderMainMetrics(reportData);
        }

        if (reportData.HasMissingUserUuid)
        {
            AnsiConsole.MarkupLine("[bold red]" + Markup.Escape(ReportData.MissingUserUuidWarning) + "[/]");
        }

        foreach (var mismatch in reportData.GetNameMismatches())
        {
            AnsiConsole.MarkupLine("[yellow]" + Markup.Escape(NameMismatchFormatter.Format(mismatch)) + "[/]");
        }

        foreach (var collision in reportData.GetIdentityCollisionNotices())
        {
            var color = collision.IsError ? "red" : "yellow";
            AnsiConsole.MarkupLine("[bold " + color + "]" + Markup.Escape(ReportData.IdentityCollisionWarning) + "[/]");
            AnsiConsole.MarkupLine("[" + color + "]" + Markup.Escape(collision.Name + ": " + string.Join(", ", collision.Uuids)) + "[/]");
            AnsiConsole.MarkupLine("[" + color + "]" + Markup.Escape(collision.Message) + "[/]");
        }

        _pullRequestReportPresenter.RenderPullRequestTable(reportData, reportData.Parameters.FilterDate);
        _statisticsPresenter.RenderMergeTimeStats(reportData);
        _statisticsPresenter.RenderTtfrStats(reportData);
        _statisticsPresenter.RenderCorrectionsStats(reportData);
        _statisticsPresenter.RenderPullRequestSizeStats(reportData);
        _statisticsPresenter.RenderPrThroughputStats(reportData);
        _statisticsPresenter.RenderPrsPerDeveloperStats(reportData);
        _statisticsPresenter.RenderCommentsStats(reportData);
        _statisticsPresenter.RenderPeerCommentsStats(reportData);
        _statisticsPresenter.RenderWorstPullRequestsTable(reportData);
        _statisticsPresenter.RenderDeveloperStatsTable(reportData);
        if (reportData.Parameters.ShowAllDetailsForDevelopers)
        {
            _statisticsPresenter.RenderDeveloperDetails(reportData);
        }
    }

    /// <inheritdoc />
    public void RenderTelemetrySummary(BitbucketTelemetrySnapshot telemetrySnapshot)
    {
        ArgumentNullException.ThrowIfNull(telemetrySnapshot);
        _statisticsPresenter.RenderBitbucketTelemetry(telemetrySnapshot);
    }

    private readonly IAuthPresenter _authPresenter;
    private readonly IRepositoryListPresenter _repositoryListPresenter;
    private readonly IRepositoryAnalysisPresenter _repositoryAnalysisPresenter;
    private readonly IBranchFilterPresenter _branchFilterPresenter;
    private readonly IPullRequestReportPresenter _pullRequestReportPresenter;
    private readonly IStatisticsPresenter _statisticsPresenter;

}
