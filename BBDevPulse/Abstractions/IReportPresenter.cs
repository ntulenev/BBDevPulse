using BBDevPulse.Models;

namespace BBDevPulse.Abstractions;

/// <summary>
/// Defines presentation responsibilities for reporting output.
/// </summary>
public interface IReportPresenter
{
    /// <summary>
    /// Shows the effective report settings before data collection starts.
    /// </summary>
    /// <param name="parameters">Resolved report parameters.</param>
    /// <param name="username">Bitbucket account used for the run.</param>
    /// <param name="htmlFileName">Planned HTML file name, or null when disabled.</param>
    /// <param name="pdfFileName">Planned PDF file name, or null when disabled.</param>
    void RenderRunSettings(ReportParameters parameters, string username, string? htmlFileName, string? pdfFileName);

    /// <summary>
    /// Shows the settings for a synthetic demo report.
    /// </summary>
    /// <param name="parameters">Resolved demo report parameters.</param>
    /// <param name="htmlFileName">Planned HTML file name.</param>
    /// <param name="pdfFileName">Planned PDF file name.</param>
    void RenderDemoSettings(ReportParameters parameters, string htmlFileName, string pdfFileName);

    /// <summary>
    /// Waits for the user to confirm rendering the synthetic demo.
    /// </summary>
    /// <returns>True when the user confirms.</returns>
    bool ConfirmDemoStart();

    /// <summary>
    /// Waits for the user to approve starting Bitbucket data collection.
    /// </summary>
    /// <returns>True when the user confirms the run.</returns>
    bool ConfirmStart();

    /// <summary>
    /// Prompts for the per-developer detail setting for this run.
    /// </summary>
    /// <param name="configuredValue">The value from the report configuration.</param>
    /// <returns>Whether to include detailed per-developer activity.</returns>
    bool SelectDeveloperDetails(bool configuredValue);

    /// <summary>
    /// Selects whether the report opens with its main metrics.
    /// </summary>
    /// <param name="configuredValue">The configured default for this run.</param>
    /// <returns>Whether to display the summary.</returns>
    bool SelectMainMetricsOnTop(bool configuredValue);

    /// <summary>
    /// Lets the user choose one of the teams found in the people CSV, or all teams.
    /// </summary>
    /// <param name="teams">Distinct teams and their members.</param>
    /// <param name="totalPeople">
    /// Total number of people in the CSV, including those without a team.
    /// </param>
    /// <returns>The selected team, or null for no filter.</returns>
    string? SelectTeamFilter(IReadOnlyList<TeamFilterOption> teams, int totalPeople);

    /// <summary>
    /// Displays authentication status using the provided user fetcher.
    /// </summary>
    /// <param name="fetchUser">Function to retrieve the authenticated user.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task AnnounceAuthAsync(Func<CancellationToken, Task<AuthUser>> fetchUser, CancellationToken cancellationToken);

    /// <summary>
    /// Fetches repositories while showing progress UI.
    /// </summary>
    /// <param name="fetchRepositories">
    /// Function to retrieve repositories with a per-page callback.
    /// </param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Repository list.</returns>
    Task<IReadOnlyList<Repository>> FetchRepositoriesAsync(
        Func<Action<int>, CancellationToken, IAsyncEnumerable<Repository>> fetchRepositories,
        CancellationToken cancellationToken);

    /// <summary>
    /// Displays progress while the application runs repository analysis.
    /// </summary>
    /// <param name="total">Number of repositories.</param>
    /// <param name="run">
    /// Application operation receiving a progress callback and cancellation token.
    /// </param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task RunWithRepositoryProgressAsync(int total,
        Func<Action<RepositoryAnalysisProgress>, CancellationToken, Task> run,
        CancellationToken cancellationToken);


    /// <summary>
    /// Renders the repository filter result table.
    /// </summary>
    /// <param name="repositories">Filtered repositories.</param>
    /// <param name="parameters">Report parameters.</param>
    void RenderRepositoryTable(
        IReadOnlyCollection<Repository> repositories,
        ReportParameters parameters);

    /// <summary>
    /// Renders branch filter information.
    /// </summary>
    /// <param name="parameters">Report parameters.</param>
    void RenderBranchFilterInfo(ReportParameters parameters);

    /// <summary>
    /// Renders the full report output.
    /// </summary>
    /// <param name="reportData">Report data.</param>
    void RenderReport(ReportData reportData);

    /// <summary>
    /// Renders Bitbucket telemetry summary.
    /// </summary>
    /// <param name="telemetrySnapshot">Telemetry snapshot.</param>
    void RenderTelemetrySummary(BitbucketTelemetrySnapshot telemetrySnapshot);
}
