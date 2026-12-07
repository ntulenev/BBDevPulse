using System.Net.Http.Headers;
using System.Text;

using BBDevPulse.Abstractions;
using BBDevPulse.API;
using BBDevPulse.Caching;
using BBDevPulse.Caching.Mappers;
using BBDevPulse.Configuration;
using BBDevPulse.Logic;
using BBDevPulse.Math;
using BBDevPulse.Presentation;
using BBDevPulse.Presentation.Formatters;
using BBDevPulse.Presentation.Html;
using BBDevPulse.Presentation.Pdf;
using BBDevPulse.Telemetry;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace BBDevPulse.Hosting;

/// <summary>
/// Registers report services and binds validated options at the composition boundary.
/// </summary>
internal static class ReportServiceRegistration
{
    /// <summary>
    /// Adds the report pipeline, Bitbucket client and output adapters to the host.
    /// </summary>
    /// <param name="services">Host services receiving the registrations.</param>
    /// <param name="configuration">
    /// Host configuration containing the Bitbucket section.
    /// </param>
    /// <returns>The supplied service collection.</returns>
    internal static IServiceCollection AddReportServices(
        this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        _ = services.AddOptions<BitbucketOptions>()
            .Bind(configuration.GetSection(BitbucketOptions.SECTION_NAME))
            .ValidateOnStart();
        _ = services.AddSingleton<IValidateOptions<BitbucketOptions>, BitbucketOptionsValidator>();

        _ = services.AddSingleton<IBitbucketMapper, BBDevPulse.API.Mappers.BitbucketMapper>();
        _ = services.AddSingleton<IBitbucketUriBuilder, BitbucketUriBuilder>();
        _ = services.AddSingleton<IRepositoriesUriBuilder, RepositoriesUriBuilder>();
        _ = services.AddSingleton<IPullRequestsUriBuilder, PullRequestsUriBuilder>();
        _ = services.AddSingleton<IPullRequestCommitRangeCache, PullRequestCommitRangeCache>();
        _ = services.AddSingleton<IPullRequestActivityMapper, BBDevPulse.API.Mappers.PullRequestActivityMapper>();
        _ = services.AddSingleton<IPaginatorHelper, PaginatorHelper>();
        _ = services.AddSingleton<IRetryPolicyHelper, RetryPolicyHelper>();
        _ = services.AddSingleton<IBitbucketTelemetryService, BitbucketTelemetryService>();

        _ = services.AddHttpClient<IBitbucketTransport, BitbucketTransport>((sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<BitbucketOptions>>().Value;
            client.BaseAddress = new Uri(API_BASE_ADDRESS);

            var authBytes = Encoding.ASCII.GetBytes($"{options.Username}:{options.AppPassword}");
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(BASIC_AUTHENTICATION_SCHEME, Convert.ToBase64String(authBytes));
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue(JSON_MEDIA_TYPE));
        });
        _ = services.AddTransient<BitbucketResponseReader>();
        _ = services.AddTransient<IBitbucketClient, BitbucketClient>();

        _ = services.AddSingleton<IReportPresenter, SpectreReportPresenter>();
        _ = services.AddSingleton<IAuthPresenter, SpectreAuthPresenter>();
        _ = services.AddSingleton<IRepositoryListPresenter, SpectreRepositoryListPresenter>();
        _ = services.AddSingleton<IRepositoryAnalysisPresenter, SpectreRepositoryAnalysisPresenter>();
        _ = services.AddSingleton<IBranchFilterPresenter, SpectreBranchFilterPresenter>();
        _ = services.AddSingleton<IPullRequestReportPresenter, SpectrePullRequestReportPresenter>();
        _ = services.AddSingleton<IStatisticsPresenter, SpectreStatisticsPresenter>();
        _ = services.AddSingleton<IStatisticsCalculator, StatisticsCalculator>();
        _ = services.AddSingleton<IDateDiffFormatter, DateDiffFormatter>();
        _ = services.AddSingleton<IHtmlReportFileStore, HtmlReportFileStore>();
        _ = services.AddSingleton<IHtmlContentComposer, HtmlContentComposer>();
        _ = services.AddSingleton<IHtmlReportLauncher, HtmlReportLauncher>();
        _ = services.AddSingleton<IHtmlReportRenderer, HtmlReportRenderer>();
        _ = services.AddSingleton<IPdfReportFileStore, PdfReportFileStore>();
        _ = services.AddSingleton<IPdfReportRenderer, QuestPdfReportRenderer>();
        _ = services.AddSingleton<IPullRequestAnalysisCacheKeyFactory, PullRequestAnalysisCacheKeyFactory>();
        _ = services.AddSingleton<IPullRequestAnalysisCacheMapper, PullRequestAnalysisCacheMapper>();
        _ = services.AddSingleton<IPullRequestAnalysisCache, FilePullRequestAnalysisCache>();
        _ = services.AddSingleton<IPeopleCsvProvider, PeopleCsvProvider>();
        _ = services.AddSingleton<IActivityAnalyzer, ActivityAnalyzer>();
        _ = services.AddSingleton<IPullRequestAnalyzer, PullRequestAnalyzer>();
        _ = services.AddSingleton<ReportFilePublisher>();
        _ = services.AddSingleton<ReportRunner>();
        _ = services.AddSingleton<DemoReportRunner>();
        _ = services.AddSingleton<IReportRunner>(sp =>
            sp.GetRequiredService<IOptions<BitbucketOptions>>().Value.DemoMode
                ? sp.GetRequiredService<DemoReportRunner>()
                : sp.GetRequiredService<ReportRunner>());
        return services;
    }

    private const string API_BASE_ADDRESS = "https://api.bitbucket.org/2.0/";
    private const string BASIC_AUTHENTICATION_SCHEME = "Basic";
    private const string JSON_MEDIA_TYPE = "application/json";
}
