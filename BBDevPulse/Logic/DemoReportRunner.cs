using BBDevPulse.Abstractions;
using BBDevPulse.Configuration;

using Microsoft.Extensions.Options;

namespace BBDevPulse.Logic;

/// <summary>
/// Renders the built-in synthetic report without resolving Bitbucket or CSV services.
/// </summary>
internal sealed class DemoReportRunner : IReportRunner
{
    /// <summary>
    /// Creates a runner for the interactive synthetic report.
    /// </summary>
    /// <param name="presenter">Displays settings, prompts, and report output.</param>
    /// <param name="publisher">Writes the demo report files.</param>
    /// <param name="options">Provides the configured developer detail setting.</param>
    public DemoReportRunner(
        IReportPresenter presenter,
        ReportFilePublisher publisher,
        IOptions<BitbucketOptions> options)
    {
        ArgumentNullException.ThrowIfNull(presenter);
        ArgumentNullException.ThrowIfNull(publisher);
        ArgumentNullException.ThrowIfNull(options);
        _options = options.Value;
        _presenter = presenter;
        _publisher = publisher;
    }

    /// <inheritdoc />
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var peopleByName = await DemoPeopleCsv.LoadAsync(cancellationToken).ConfigureAwait(false);
        var teams = TeamFilterCatalog.Create(peopleByName);
        var teamFilter = teams.Count == 0 ? null : _presenter.SelectTeamFilter(teams, peopleByName.Values.Sum(static row => row.Rows.Count()));
        var showDetails = _presenter.SelectDeveloperDetails(
            _options.ShowAllDetailsForDevelopers);
        var showMainMetrics = _presenter.SelectMainMetricsOnTop(_options.ShowMainMetricsOnTop);
        var reportData = DemoReportData.Create(peopleByName, teamFilter, showDetails, showMainMetrics);
        var htmlName = Path.GetFileName(DemoReportOptions.Html.ResolveOutputPath(teamFilter));
        var pdfName = Path.GetFileName(DemoReportOptions.Pdf.ResolveOutputPath(teamFilter));
        _presenter.RenderDemoSettings(reportData.Parameters, htmlName, pdfName);
        if (!_presenter.ConfirmDemoStart())
        {
            return;
        }

        cancellationToken.ThrowIfCancellationRequested();
        _presenter.RenderReport(reportData);
        await _publisher.PublishAsync(reportData, cancellationToken).ConfigureAwait(false);
    }

    private readonly IReportPresenter _presenter;
    private readonly ReportFilePublisher _publisher;
    private readonly BitbucketOptions _options;
}
