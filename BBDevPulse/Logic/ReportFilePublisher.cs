using BBDevPulse.Abstractions;
using BBDevPulse.Models;

namespace BBDevPulse.Logic;

/// <summary>Writes the configured report files in publication order.</summary>
internal sealed class ReportFilePublisher
{

    /// <summary>Creates a publisher using the HTML and PDF output renderers.</summary>
    /// <param name="html">Renderer for enabled HTML report output.</param>
    /// <param name="pdf">Renderer for enabled PDF report output.</param>
    public ReportFilePublisher(IHtmlReportRenderer html, IPdfReportRenderer pdf)
    {
        ArgumentNullException.ThrowIfNull(html);
        ArgumentNullException.ThrowIfNull(pdf);
        _html = html;
        _pdf = pdf;
    }

    /// <summary>Writes enabled HTML and PDF reports in publication order.</summary>
    /// <param name="report">Report data to publish or accumulate.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task PublishAsync(ReportData report, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(report);
        await _html.RenderReportAsync(report, cancellationToken).ConfigureAwait(false);
        await _pdf.RenderReportAsync(report, cancellationToken).ConfigureAwait(false);
    }
    private readonly IHtmlReportRenderer _html;
    private readonly IPdfReportRenderer _pdf;
}
