using BBDevPulse.Abstractions;
using BBDevPulse.Configuration;
using BBDevPulse.Logic;
using BBDevPulse.Models;

using FluentAssertions;

using Microsoft.Extensions.Options;

using Moq;

namespace BBDevPulse.Tests.Logic;

public sealed class ReportRunnerTests
{

    [Fact(DisplayName = "RunAsync stops before Bitbucket requests when startup is declined")]
    [Trait("Category", "Unit")]
    public async Task RunAsyncWhenStartupIsDeclinedDoesNotLoadBitbucketData()
    {
        var presenter = new Mock<IReportPresenter>(MockBehavior.Strict);
        var settingsShown = false;
        presenter.Setup(x => x.SelectDeveloperDetails(false)).Returns(false);
        presenter.Setup(x => x.SelectMainMetricsOnTop(false)).Returns(true);
        presenter.Setup(x => x.RenderRunSettings(It.IsAny<ReportParameters>(), "user", It.IsAny<string?>(), It.IsAny<string?>()))
            .Callback(() => settingsShown = true);
        presenter.Setup(x => x.ConfirmStart())
            .Returns(() =>
            {
                settingsShown.Should().BeTrue();
                return false;
            });

        var peopleCsvProvider = new Mock<IPeopleCsvProvider>(MockBehavior.Strict);
        peopleCsvProvider.Setup(x => x.GetPeopleByDisplayNameAsync(cancellationToken))
            .ReturnsAsync(new Dictionary<DisplayName, PersonCsvRow>());

        var client = new Mock<IBitbucketClient>(MockBehavior.Strict);
        var runner = new ReportRunner(
            client.Object,
            new Mock<IPullRequestAnalyzer>(MockBehavior.Strict).Object,
            presenter.Object,
            new ReportFilePublisher(new Mock<IHtmlReportRenderer>(MockBehavior.Strict).Object, new Mock<IPdfReportRenderer>(MockBehavior.Strict).Object),
            peopleCsvProvider.Object,
            new Mock<IBitbucketTelemetryService>(MockBehavior.Strict).Object,
            Options.Create(CreateOptions()));

        await runner.RunAsync(cancellationToken);

        presenter.Verify(x => x.ConfirmStart(), Times.Once);
        client.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "Constructor throws when client is null")]
    [Trait("Category", "Unit")]
    public void ConstructorWhenClientIsNullThrowsArgumentNullException()
    {
        // Arrange
        IBitbucketClient client = null!;

        // Act
        Action act = () => _ = new ReportRunner(
            client,
            new Mock<IPullRequestAnalyzer>(MockBehavior.Strict).Object,
            new Mock<IReportPresenter>(MockBehavior.Strict).Object,
            new ReportFilePublisher(new Mock<IHtmlReportRenderer>(MockBehavior.Strict).Object, new Mock<IPdfReportRenderer>(MockBehavior.Strict).Object),
            new Mock<IPeopleCsvProvider>(MockBehavior.Strict).Object,
            new Mock<IBitbucketTelemetryService>(MockBehavior.Strict).Object,
            Options.Create(CreateOptions()));

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact(DisplayName = "Constructor throws when analyzer is null")]
    [Trait("Category", "Unit")]
    public void ConstructorWhenAnalyzerIsNullThrowsArgumentNullException()
    {
        // Arrange
        IPullRequestAnalyzer analyzer = null!;

        // Act
        Action act = () => _ = new ReportRunner(
            new Mock<IBitbucketClient>(MockBehavior.Strict).Object,
            analyzer,
            new Mock<IReportPresenter>(MockBehavior.Strict).Object,
            new ReportFilePublisher(new Mock<IHtmlReportRenderer>(MockBehavior.Strict).Object, new Mock<IPdfReportRenderer>(MockBehavior.Strict).Object),
            new Mock<IPeopleCsvProvider>(MockBehavior.Strict).Object,
            new Mock<IBitbucketTelemetryService>(MockBehavior.Strict).Object,
            Options.Create(CreateOptions()));

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact(DisplayName = "Constructor throws when presenter is null")]
    [Trait("Category", "Unit")]
    public void ConstructorWhenPresenterIsNullThrowsArgumentNullException()
    {
        // Arrange
        IReportPresenter presenter = null!;

        // Act
        Action act = () => _ = new ReportRunner(
            new Mock<IBitbucketClient>(MockBehavior.Strict).Object,
            new Mock<IPullRequestAnalyzer>(MockBehavior.Strict).Object,
            presenter,
            new ReportFilePublisher(new Mock<IHtmlReportRenderer>(MockBehavior.Strict).Object, new Mock<IPdfReportRenderer>(MockBehavior.Strict).Object),
            new Mock<IPeopleCsvProvider>(MockBehavior.Strict).Object,
            new Mock<IBitbucketTelemetryService>(MockBehavior.Strict).Object,
            Options.Create(CreateOptions()));

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact(DisplayName = "Constructor throws when HTML renderer is null")]
    [Trait("Category", "Unit")]
    public void ConstructorWhenHtmlRendererIsNullThrowsArgumentNullException()
    {
        // Arrange
        IHtmlReportRenderer htmlReportRenderer = null!;

        // Act
        Action act = () => _ = new ReportRunner(
            new Mock<IBitbucketClient>(MockBehavior.Strict).Object,
            new Mock<IPullRequestAnalyzer>(MockBehavior.Strict).Object,
            new Mock<IReportPresenter>(MockBehavior.Strict).Object,
            new ReportFilePublisher(htmlReportRenderer, new Mock<IPdfReportRenderer>(MockBehavior.Strict).Object),
            new Mock<IPeopleCsvProvider>(MockBehavior.Strict).Object,
            new Mock<IBitbucketTelemetryService>(MockBehavior.Strict).Object,
            Options.Create(CreateOptions()));

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact(DisplayName = "Constructor throws when PDF renderer is null")]
    [Trait("Category", "Unit")]
    public void ConstructorWhenPdfRendererIsNullThrowsArgumentNullException()
    {
        // Arrange
        IPdfReportRenderer pdfReportRenderer = null!;

        // Act
        Action act = () => _ = new ReportRunner(
            new Mock<IBitbucketClient>(MockBehavior.Strict).Object,
            new Mock<IPullRequestAnalyzer>(MockBehavior.Strict).Object,
            new Mock<IReportPresenter>(MockBehavior.Strict).Object,
            new ReportFilePublisher(new Mock<IHtmlReportRenderer>(MockBehavior.Strict).Object, pdfReportRenderer),
            new Mock<IPeopleCsvProvider>(MockBehavior.Strict).Object,
            new Mock<IBitbucketTelemetryService>(MockBehavior.Strict).Object,
            Options.Create(CreateOptions()));

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact(DisplayName = "Constructor throws when people CSV provider is null")]
    [Trait("Category", "Unit")]
    public void ConstructorWhenPeopleCsvProviderIsNullThrowsArgumentNullException()
    {
        // Arrange
        IPeopleCsvProvider peopleCsvProvider = null!;

        // Act
        Action act = () => _ = new ReportRunner(
            new Mock<IBitbucketClient>(MockBehavior.Strict).Object,
            new Mock<IPullRequestAnalyzer>(MockBehavior.Strict).Object,
            new Mock<IReportPresenter>(MockBehavior.Strict).Object,
            new ReportFilePublisher(new Mock<IHtmlReportRenderer>(MockBehavior.Strict).Object, new Mock<IPdfReportRenderer>(MockBehavior.Strict).Object),
            peopleCsvProvider,
            new Mock<IBitbucketTelemetryService>(MockBehavior.Strict).Object,
            Options.Create(CreateOptions()));

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact(DisplayName = "Constructor throws when telemetry service is null")]
    [Trait("Category", "Unit")]
    public void ConstructorWhenTelemetryServiceIsNullThrowsArgumentNullException()
    {
        // Arrange
        IBitbucketTelemetryService telemetryService = null!;

        // Act
        Action act = () => _ = new ReportRunner(
            new Mock<IBitbucketClient>(MockBehavior.Strict).Object,
            new Mock<IPullRequestAnalyzer>(MockBehavior.Strict).Object,
            new Mock<IReportPresenter>(MockBehavior.Strict).Object,
            new ReportFilePublisher(new Mock<IHtmlReportRenderer>(MockBehavior.Strict).Object, new Mock<IPdfReportRenderer>(MockBehavior.Strict).Object),
            new Mock<IPeopleCsvProvider>(MockBehavior.Strict).Object,
            telemetryService,
            Options.Create(CreateOptions()));

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact(DisplayName = "Constructor throws when options are null")]
    [Trait("Category", "Unit")]
    public void ConstructorWhenOptionsAreNullThrowsArgumentNullException()
    {
        // Arrange
        IOptions<BitbucketOptions> options = null!;

        // Act
        Action act = () => _ = new ReportRunner(
            new Mock<IBitbucketClient>(MockBehavior.Strict).Object,
            new Mock<IPullRequestAnalyzer>(MockBehavior.Strict).Object,
            new Mock<IReportPresenter>(MockBehavior.Strict).Object,
            new ReportFilePublisher(new Mock<IHtmlReportRenderer>(MockBehavior.Strict).Object, new Mock<IPdfReportRenderer>(MockBehavior.Strict).Object),
            new Mock<IPeopleCsvProvider>(MockBehavior.Strict).Object,
            new Mock<IBitbucketTelemetryService>(MockBehavior.Strict).Object,
            options);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact(DisplayName = "RunAsync orchestrates auth, filtering, analysis, and rendering")]
    [Trait("Category", "Unit")]
    public async Task RunAsyncWhenRepositoriesAreFetchedFiltersAndAnalyzesMatchingRepositories()
    {
        // Arrange
        var options = CreateOptions(repoNameList: ["RepoA"]);
        var repoA = new Repository(new RepoName("RepoA"), new RepoSlug("repo-a"));
        var repoB = new Repository(new RepoName("RepoB"), new RepoSlug("repo-b"));
        var fetchedRepositories = new List<Repository>();
        var analyzedRepositories = new List<Repository>();
        var renderedRepositories = new List<Repository>();
        var authRequests = 0;
        var repositoryRequests = 0;
        var announceAuthCalls = 0;
        var fetchRepositoriesCalls = 0;
        var renderRepositoryTableCalls = 0;
        var renderBranchFilterInfoCalls = 0;
        var analyzeRepositoriesCalls = 0;
        var renderReportCalls = 0;
        var renderTelemetryCalls = 0;
        var renderHtmlCalls = 0;
        var renderPdfCalls = 0;

        var client = new Mock<IBitbucketClient>(MockBehavior.Strict);
        client.Setup(x => x.GetCurrentUserAsync(It.Is<CancellationToken>(token => token == cancellationToken)))
            .Callback(() => authRequests++)
            .ReturnsAsync(new AuthUser(new DisplayName("Tester"), new Username("tester"), new UserUuid("{tester-1}")));
        client.Setup(x => x.GetRepositoriesAsync(
                It.Is<Workspace>(workspace => workspace.Value == "workspace"),
                It.Is<Action<int>>(onPage => onPage != null),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Callback(() => repositoryRequests++)
            .Returns((Workspace workspace, Action<int>? onPage, CancellationToken token) =>
            {
                workspace.Value.Should().Be("workspace");
                onPage?.Invoke(1);
                return ToAsyncEnumerable([repoA, repoB], token);
            });

        var analyzer = new Mock<IPullRequestAnalyzer>(MockBehavior.Strict);
        analyzer.Setup(x => x.AnalyzeAsync(
                repoA,
                It.Is<ReportAccumulator>(data => data.Parameters.Workspace.Value == "workspace"),
                It.IsAny<CancellationToken>()))
            .Callback<Repository, ReportAccumulator, CancellationToken>((repository, reportData, _) =>
            {
                analyzedRepositories.Add(repository);
                reportData.WorkingData.MutableReports.Add(new PullRequestReport(
                    repository.DisplayName,
                    repository.Slug.Value,
                    "Alice",
                    "develop",
                    new DateTimeOffset(2026, 2, 20, 0, 0, 0, TimeSpan.Zero),
                    new DateTimeOffset(2026, 2, 21, 0, 0, 0, TimeSpan.Zero),
                    mergedOn: null,
                    rejectedOn: null,
                    PullRequestState.Open,
                    new PullRequestId(1),
                    comments: 0,
                    firstReactionOn: null));
            })
            .Returns(Task.CompletedTask);

        var presenter = new Mock<IReportPresenter>(MockBehavior.Strict);
        presenter.Setup(x => x.RenderRunSettings(It.IsAny<ReportParameters>(), "user", It.IsAny<string?>(), It.IsAny<string?>()))
            .Callback<ReportParameters, string, string?, string?>((parameters, _, _, _) =>
            {
                parameters.ShowAllDetailsForDevelopers.Should().BeTrue();
                parameters.ShowMainMetricsOnTop.Should().BeTrue();
                authRequests.Should().Be(0);
            });
        presenter.Setup(x => x.SelectDeveloperDetails(false)).Returns(true);
        presenter.Setup(x => x.SelectMainMetricsOnTop(false)).Returns(true);
        presenter.Setup(x => x.ConfirmStart()).Returns(true);
        presenter.Setup(x => x.AnnounceAuthAsync(
                It.Is<Func<CancellationToken, Task<AuthUser>>>(fetchUser => fetchUser != null),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Callback(() => announceAuthCalls++)
            .Returns(async (Func<CancellationToken, Task<AuthUser>> fetchUser, CancellationToken token) =>
            {
                _ = await fetchUser(token);
            });
        presenter.Setup(x => x.FetchRepositoriesAsync(
                It.Is<Func<Action<int>, CancellationToken, IAsyncEnumerable<Repository>>>(fetch => fetch != null),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Callback(() => fetchRepositoriesCalls++)
            .Returns(async (Func<Action<int>, CancellationToken, IAsyncEnumerable<Repository>> fetch, CancellationToken token) =>
            {
                var result = new List<Repository>();
                await foreach (var repository in fetch(_ => { }, token))
                {
                    fetchedRepositories.Add(repository);
                    result.Add(repository);
                }

                return result;
            });
        presenter.Setup(x => x.RenderRepositoryTable(
                It.Is<IReadOnlyCollection<Repository>>(repositories =>
                    repositories.Count == 1 &&
                    repositories.Single().Slug.Value == "repo-a"),
                It.Is<ReportParameters>(parameters =>
                    parameters.Workspace.Value == "workspace")))
            .Callback<IReadOnlyCollection<Repository>, ReportParameters>((repositories, _) =>
            {
                renderRepositoryTableCalls++;
                renderedRepositories.AddRange(repositories);
            });
        presenter.Setup(x => x.RenderBranchFilterInfo(
                It.Is<ReportParameters>(parameters => parameters.Workspace.Value == "workspace")))
            .Callback(() => renderBranchFilterInfoCalls++);
        presenter.Setup(x => x.RunWithRepositoryProgressAsync(
                1,
                It.IsAny<Func<Action<RepositoryAnalysisProgress>, CancellationToken, Task>>(),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Callback(() => analyzeRepositoriesCalls++)
            .Returns((int _, Func<Action<RepositoryAnalysisProgress>, CancellationToken, Task> run, CancellationToken token) =>
                run(_ => { }, token));
        presenter.Setup(x => x.RenderReport(
                It.Is<ReportData>(data => data.Parameters.Workspace.Value == "workspace" &&
                    data.Parameters.ShowAllDetailsForDevelopers)))
            .Callback(() => renderReportCalls++);
        presenter.Setup(x => x.RenderTelemetrySummary(
                It.Is<BitbucketTelemetrySnapshot>(snapshot => snapshot.IsEnabled)))
            .Callback(() => renderTelemetryCalls++);

        var htmlRenderer = new Mock<IHtmlReportRenderer>(MockBehavior.Strict);
        htmlRenderer.Setup(x => x.RenderReportAsync(
                It.Is<ReportData>(data => data.Parameters.Workspace.Value == "workspace"),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Callback(() => renderHtmlCalls++)
            .Returns(Task.CompletedTask);

        var pdfRenderer = new Mock<IPdfReportRenderer>(MockBehavior.Strict);
        pdfRenderer.Setup(x => x.RenderReportAsync(
                It.Is<ReportData>(data => data.Parameters.Workspace.Value == "workspace"),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Callback(() => renderPdfCalls++)
            .Returns(Task.CompletedTask);

        var peopleCsvProvider = new Mock<IPeopleCsvProvider>(MockBehavior.Strict);
        peopleCsvProvider.Setup(x => x.GetPeopleByDisplayNameAsync(It.Is<CancellationToken>(token => token == cancellationToken)))
            .ReturnsAsync(new Dictionary<DisplayName, PersonCsvRow>());

        var telemetryService = new Mock<IBitbucketTelemetryService>(MockBehavior.Strict);
        telemetryService.Setup(x => x.GetSnapshot())
            .Returns(new BitbucketTelemetrySnapshot(true, 5, 2, 3, 1, 4, []));

        var runner = new ReportRunner(
            client.Object,
            analyzer.Object,
            presenter.Object,
            new ReportFilePublisher(htmlRenderer.Object, pdfRenderer.Object),
            peopleCsvProvider.Object,
            telemetryService.Object,
            Options.Create(options));

        // Act
        await runner.RunAsync(cancellationToken);

        // Assert
        fetchedRepositories.Select(repository => repository.Slug.Value).Should().Equal("repo-a", "repo-b");
        renderedRepositories.Select(repository => repository.Slug.Value).Should().Equal("repo-a");
        analyzedRepositories.Select(repository => repository.Slug.Value).Should().Equal("repo-a");
        authRequests.Should().Be(1);
        repositoryRequests.Should().Be(1);
        announceAuthCalls.Should().Be(1);
        fetchRepositoriesCalls.Should().Be(1);
        renderRepositoryTableCalls.Should().Be(1);
        renderBranchFilterInfoCalls.Should().Be(1);
        analyzeRepositoriesCalls.Should().Be(1);
        renderReportCalls.Should().Be(1);
        renderTelemetryCalls.Should().Be(1);
        renderHtmlCalls.Should().Be(1);
        renderPdfCalls.Should().Be(1);
    }

    [Fact(DisplayName = "RunAsync still renders outputs when no repositories match filter")]
    [Trait("Category", "Unit")]
    public async Task RunAsyncWhenNoRepositoriesMatchStillRendersReportAndPdf()
    {
        // Arrange
        var options = CreateOptions(repoNameList: ["NotFound"]);
        var repository = new Repository(new RepoName("RepoA"), new RepoSlug("repo-a"));
        var analyzedAnyRepository = false;
        var authRequests = 0;
        var repositoryRequests = 0;
        var announceAuthCalls = 0;
        var fetchRepositoriesCalls = 0;
        var renderRepositoryTableCalls = 0;
        var renderBranchFilterInfoCalls = 0;
        var analyzeRepositoriesCalls = 0;
        var renderReportCalls = 0;
        var renderTelemetryCalls = 0;
        var renderHtmlCalls = 0;
        var renderPdfCalls = 0;

        var client = new Mock<IBitbucketClient>(MockBehavior.Strict);
        client.Setup(x => x.GetCurrentUserAsync(It.Is<CancellationToken>(token => token == cancellationToken)))
            .Callback(() => authRequests++)
            .ReturnsAsync(new AuthUser(new DisplayName("Tester"), new Username("tester"), new UserUuid("{tester-1}")));
        client.Setup(x => x.GetRepositoriesAsync(
                It.Is<Workspace>(workspace => workspace.Value == "workspace"),
                It.Is<Action<int>>(onPage => onPage != null),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Callback(() => repositoryRequests++)
            .Returns((Workspace _, Action<int>? __, CancellationToken token) =>
                ToAsyncEnumerable([repository], token));

        var analyzer = new Mock<IPullRequestAnalyzer>(MockBehavior.Strict);
        analyzer.Setup(x => x.AnalyzeAsync(
                It.Is<Repository>(value => value.Slug.Value == "repo-a"),
                It.Is<ReportAccumulator>(data => data.Parameters.Workspace.Value == "workspace"),
                It.IsAny<CancellationToken>()))
            .Callback(() => analyzedAnyRepository = true)
            .Returns(Task.CompletedTask);

        var presenter = new Mock<IReportPresenter>(MockBehavior.Strict);
        presenter.Setup(x => x.RenderRunSettings(It.IsAny<ReportParameters>(), "user", It.IsAny<string?>(), It.IsAny<string?>()));
        presenter.Setup(x => x.SelectDeveloperDetails(false)).Returns(false);
        presenter.Setup(x => x.SelectMainMetricsOnTop(false)).Returns(true);
        presenter.Setup(x => x.ConfirmStart()).Returns(true);
        presenter.Setup(x => x.AnnounceAuthAsync(
                It.Is<Func<CancellationToken, Task<AuthUser>>>(fetchUser => fetchUser != null),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Callback(() => announceAuthCalls++)
            .Returns(async (Func<CancellationToken, Task<AuthUser>> fetchUser, CancellationToken token) =>
            {
                _ = await fetchUser(token);
            });
        presenter.Setup(x => x.FetchRepositoriesAsync(
                It.Is<Func<Action<int>, CancellationToken, IAsyncEnumerable<Repository>>>(fetch => fetch != null),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Callback(() => fetchRepositoriesCalls++)
            .Returns((Func<Action<int>, CancellationToken, IAsyncEnumerable<Repository>> fetch, CancellationToken token) =>
                ReadAllAsync(fetch(_ => { }, token)));
        presenter.Setup(x => x.RenderRepositoryTable(
                It.Is<IReadOnlyCollection<Repository>>(repositories => repositories.Count == 0),
                It.Is<ReportParameters>(parameters => parameters.Workspace.Value == "workspace")))
            .Callback(() => renderRepositoryTableCalls++);
        presenter.Setup(x => x.RenderBranchFilterInfo(
                It.Is<ReportParameters>(parameters => parameters.Workspace.Value == "workspace")))
            .Callback(() => renderBranchFilterInfoCalls++);
        presenter.Setup(x => x.RunWithRepositoryProgressAsync(
                0,
                It.IsAny<Func<Action<RepositoryAnalysisProgress>, CancellationToken, Task>>(),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Callback(() => analyzeRepositoriesCalls++)
            .Returns((int _, Func<Action<RepositoryAnalysisProgress>, CancellationToken, Task> run, CancellationToken token) =>
                run(_ => { }, token));
        presenter.Setup(x => x.RenderReport(
                It.Is<ReportData>(data => data.Parameters.Workspace.Value == "workspace")))
            .Callback(() => renderReportCalls++);
        presenter.Setup(x => x.RenderTelemetrySummary(
                It.Is<BitbucketTelemetrySnapshot>(snapshot => snapshot.IsEnabled)))
            .Callback(() => renderTelemetryCalls++);

        var htmlRenderer = new Mock<IHtmlReportRenderer>(MockBehavior.Strict);
        htmlRenderer.Setup(x => x.RenderReportAsync(
                It.Is<ReportData>(data => data.Parameters.Workspace.Value == "workspace"),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Callback(() => renderHtmlCalls++)
            .Returns(Task.CompletedTask);

        var pdfRenderer = new Mock<IPdfReportRenderer>(MockBehavior.Strict);
        pdfRenderer.Setup(x => x.RenderReportAsync(
                It.Is<ReportData>(data => data.Parameters.Workspace.Value == "workspace"),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Callback(() => renderPdfCalls++)
            .Returns(Task.CompletedTask);

        var peopleCsvProvider = new Mock<IPeopleCsvProvider>(MockBehavior.Strict);
        peopleCsvProvider.Setup(x => x.GetPeopleByDisplayNameAsync(It.Is<CancellationToken>(token => token == cancellationToken)))
            .ReturnsAsync(new Dictionary<DisplayName, PersonCsvRow>());

        var telemetryService = new Mock<IBitbucketTelemetryService>(MockBehavior.Strict);
        telemetryService.Setup(x => x.GetSnapshot())
            .Returns(new BitbucketTelemetrySnapshot(true, 1, 0, 1, 0, 0, []));

        var runner = new ReportRunner(
            client.Object,
            analyzer.Object,
            presenter.Object,
            new ReportFilePublisher(htmlRenderer.Object, pdfRenderer.Object),
            peopleCsvProvider.Object,
            telemetryService.Object,
            Options.Create(options));

        // Act
        await runner.RunAsync(cancellationToken);

        // Assert
        analyzedAnyRepository.Should().BeFalse();
        authRequests.Should().Be(1);
        repositoryRequests.Should().Be(1);
        announceAuthCalls.Should().Be(1);
        fetchRepositoriesCalls.Should().Be(1);
        renderRepositoryTableCalls.Should().Be(1);
        renderBranchFilterInfoCalls.Should().Be(1);
        analyzeRepositoriesCalls.Should().Be(1);
        renderReportCalls.Should().Be(1);
        renderTelemetryCalls.Should().Be(1);
        renderHtmlCalls.Should().Be(1);
        renderPdfCalls.Should().Be(1);
    }

    [Fact(DisplayName = "RunAsync enriches developer stats from people CSV when configured")]
    [Trait("Category", "Unit")]
    public async Task RunAsyncWhenPeopleCsvPathIsConfiguredEnrichesDeveloperStatsByExactName()
    {
        // Arrange
        var options = CreateOptions(repoNameList: ["RepoA"], peopleCsvPath: "people.csv");
        var repository = new Repository(new RepoName("RepoA"), new RepoSlug("repo-a"));
        ReportData? capturedReportData = null;

        var client = new Mock<IBitbucketClient>(MockBehavior.Strict);
        client.Setup(x => x.GetCurrentUserAsync(It.Is<CancellationToken>(token => token == cancellationToken)))
            .ReturnsAsync(new AuthUser(new DisplayName("Tester"), new Username("tester"), new UserUuid("{tester-1}")));
        client.Setup(x => x.GetRepositoriesAsync(
                It.Is<Workspace>(workspace => workspace.Value == "workspace"),
                It.Is<Action<int>>(onPage => onPage != null),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Returns((Workspace _, Action<int>? __, CancellationToken token) =>
                ToAsyncEnumerable([repository], token));

        var analyzer = new Mock<IPullRequestAnalyzer>(MockBehavior.Strict);
        analyzer.Setup(x => x.AnalyzeAsync(
                repository,
                It.Is<ReportAccumulator>(data => data.Parameters.Workspace.Value == "workspace"),
                It.IsAny<CancellationToken>()))
            .Callback<Repository, ReportAccumulator, CancellationToken>((_, reportData, _) =>
            {
                _ = reportData.WorkingData.GetOrAddDeveloper(new DeveloperIdentity(new UserUuid("{alice-1}"), new DisplayName("Alice")));
                _ = reportData.WorkingData.GetOrAddDeveloper(new DeveloperIdentity(new UserUuid("{bob-1}"), new DisplayName("Bob")));
            })
            .Returns(Task.CompletedTask);

        var presenter = new Mock<IReportPresenter>(MockBehavior.Strict);
        presenter.Setup(x => x.RenderRunSettings(It.IsAny<ReportParameters>(), "user", It.IsAny<string?>(), It.IsAny<string?>()));
        presenter.Setup(x => x.ConfirmStart()).Returns(true);
        presenter.Setup(x => x.SelectDeveloperDetails(false)).Returns(false);
        presenter.Setup(x => x.SelectMainMetricsOnTop(false)).Returns(true);
        presenter.Setup(x => x.SelectTeamFilter(It.Is<IReadOnlyList<TeamFilterOption>>(teams =>
                teams.Count == 1 && teams[0].Name == "Core Platform" &&
                teams[0].Members.Count == 1 && teams[0].Members[0].Name == "Alice" &&
                teams[0].Members[0].Grade == "Senior"), 1))
            .Returns((string?)null);
        presenter.Setup(x => x.AnnounceAuthAsync(
                It.Is<Func<CancellationToken, Task<AuthUser>>>(fetchUser => fetchUser != null),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Returns(async (Func<CancellationToken, Task<AuthUser>> fetchUser, CancellationToken token) =>
            {
                _ = await fetchUser(token);
            });
        presenter.Setup(x => x.FetchRepositoriesAsync(
                It.Is<Func<Action<int>, CancellationToken, IAsyncEnumerable<Repository>>>(fetch => fetch != null),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Returns((Func<Action<int>, CancellationToken, IAsyncEnumerable<Repository>> fetch, CancellationToken token) =>
                ReadAllAsync(fetch(_ => { }, token)));
        presenter.Setup(x => x.RenderRepositoryTable(
            It.Is<IReadOnlyCollection<Repository>>(repositories =>
                repositories.Count == 1 &&
                repositories.Single().Slug.Value == "repo-a"),
            It.Is<ReportParameters>(parameters => parameters.Workspace.Value == "workspace")));
        presenter.Setup(x => x.RenderBranchFilterInfo(
            It.Is<ReportParameters>(parameters => parameters.Workspace.Value == "workspace")));
        presenter.Setup(x => x.RunWithRepositoryProgressAsync(
                1,
                It.IsAny<Func<Action<RepositoryAnalysisProgress>, CancellationToken, Task>>(),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Returns((int _, Func<Action<RepositoryAnalysisProgress>, CancellationToken, Task> run, CancellationToken token) =>
                run(_ => { }, token));
        presenter.Setup(x => x.RenderReport(
                It.Is<ReportData>(data => data.Parameters.Workspace.Value == "workspace")))
            .Callback<ReportData>(reportData => capturedReportData = reportData);
        presenter.Setup(x => x.RenderTelemetrySummary(It.IsAny<BitbucketTelemetrySnapshot>()));

        var htmlRenderer = new Mock<IHtmlReportRenderer>(MockBehavior.Strict);
        htmlRenderer.Setup(x => x.RenderReportAsync(
                It.Is<ReportData>(data => data.Parameters.Workspace.Value == "workspace"),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Returns(Task.CompletedTask);

        var pdfRenderer = new Mock<IPdfReportRenderer>(MockBehavior.Strict);
        pdfRenderer.Setup(x => x.RenderReportAsync(
                It.Is<ReportData>(data => data.Parameters.Workspace.Value == "workspace"),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Returns(Task.CompletedTask);

        var peopleCsvProvider = new Mock<IPeopleCsvProvider>(MockBehavior.Strict);
        peopleCsvProvider.Setup(x => x.GetPeopleByDisplayNameAsync(It.Is<CancellationToken>(token => token == cancellationToken)))
            .ReturnsAsync(new Dictionary<DisplayName, PersonCsvRow>
            {
                [new DisplayName("Alice")] = new PersonCsvRow("Senior", "Core Platform", "{alice-1}")
            });

        var telemetryService = new Mock<IBitbucketTelemetryService>(MockBehavior.Strict);
        telemetryService.Setup(x => x.GetSnapshot())
            .Returns(new BitbucketTelemetrySnapshot(true, 1, 0, 1, 0, 0, []));

        var runner = new ReportRunner(
            client.Object,
            analyzer.Object,
            presenter.Object,
            new ReportFilePublisher(htmlRenderer.Object, pdfRenderer.Object),
            peopleCsvProvider.Object,
            telemetryService.Object,
            Options.Create(options));

        // Act
        await runner.RunAsync(cancellationToken);

        // Assert
        capturedReportData.Should().NotBeNull();
        var statsByName = capturedReportData!.DeveloperStats.Values
            .ToDictionary(stat => stat.DisplayName.Value, StringComparer.Ordinal);
        statsByName["Alice"].Grade.Should().Be("Senior");
        statsByName["Alice"].Department.Should().Be("Core Platform");
        statsByName["Bob"].Grade.Should().Be(DeveloperStats.NOT_AVAILABLE);
        statsByName["Bob"].Department.Should().Be(DeveloperStats.NOT_AVAILABLE);
    }

    [Fact(DisplayName = "RunAsync loads people CSV before analysis when team filter is configured")]
    [Trait("Category", "Unit")]
    public async Task RunAsyncWhenTeamFilterConfiguredMakesPeopleAvailableDuringAnalysis()
    {
        // Arrange
        var options = CreateOptions(repoNameList: ["RepoA"], peopleCsvPath: "people.csv");
        var repository = new Repository(new RepoName("RepoA"), new RepoSlug("repo-a"));
        var peopleLoadedBeforeAnalyze = false;

        var client = new Mock<IBitbucketClient>(MockBehavior.Strict);
        client.Setup(x => x.GetCurrentUserAsync(It.Is<CancellationToken>(token => token == cancellationToken)))
            .ReturnsAsync(new AuthUser(new DisplayName("Tester"), new Username("tester"), new UserUuid("{tester-1}")));
        client.Setup(x => x.GetRepositoriesAsync(
                It.Is<Workspace>(workspace => workspace.Value == "workspace"),
                It.Is<Action<int>>(onPage => onPage != null),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Returns((Workspace _, Action<int>? __, CancellationToken token) =>
                ToAsyncEnumerable([repository], token));

        var analyzer = new Mock<IPullRequestAnalyzer>(MockBehavior.Strict);
        analyzer.Setup(x => x.AnalyzeAsync(
                repository,
                It.Is<ReportAccumulator>(data => data.Parameters.TeamFilter == "Core"),
                It.IsAny<CancellationToken>()))
            .Callback<Repository, ReportAccumulator, CancellationToken>((_, reportData, _) =>
            {
                peopleLoadedBeforeAnalyze = reportData.IsDeveloperIncluded(
                    new DeveloperIdentity(new UserUuid("alice"), new DisplayName("Alice")));
            })
            .Returns(Task.CompletedTask);

        var presenter = new Mock<IReportPresenter>(MockBehavior.Strict);
        presenter.Setup(x => x.SelectDeveloperDetails(false)).Returns(false);
        presenter.Setup(x => x.SelectMainMetricsOnTop(false)).Returns(true);
        presenter.Setup(x => x.RenderRunSettings(
            It.Is<ReportParameters>(parameters => parameters.TeamFilter == "Core"),
            "user",
            It.Is<string>(name => name.StartsWith("core-bbdevpulse-report_", StringComparison.Ordinal) &&
                name.EndsWith(".html", StringComparison.Ordinal) && Path.GetFileName(name) == name),
            It.Is<string>(name => name.StartsWith("core-bbdevpulse-report_", StringComparison.Ordinal) &&
                name.EndsWith(".pdf", StringComparison.Ordinal) && Path.GetFileName(name) == name)));
        presenter.Setup(x => x.ConfirmStart()).Returns(true);
        presenter.Setup(x => x.SelectTeamFilter(It.Is<IReadOnlyList<TeamFilterOption>>(teams =>
                teams.Count == 2 && teams[0].Name == "Core" && teams[1].Name == "Other" &&
                teams[0].Members.Count == 2 && teams[0].Members[0].Name == "Alice" &&
                teams[0].Members[0].Grade == "Senior" && teams[0].Members[1].Name == "Bob" &&
                teams[1].Members.Count == 1 && teams[1].Members[0].Name == "Carol"), 3))
            .Returns("Core");
        presenter.Setup(x => x.AnnounceAuthAsync(
                It.Is<Func<CancellationToken, Task<AuthUser>>>(fetchUser => fetchUser != null),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Returns(async (Func<CancellationToken, Task<AuthUser>> fetchUser, CancellationToken token) =>
            {
                _ = await fetchUser(token);
            });
        presenter.Setup(x => x.FetchRepositoriesAsync(
                It.Is<Func<Action<int>, CancellationToken, IAsyncEnumerable<Repository>>>(fetch => fetch != null),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Returns((Func<Action<int>, CancellationToken, IAsyncEnumerable<Repository>> fetch, CancellationToken token) =>
                ReadAllAsync(fetch(_ => { }, token)));
        presenter.Setup(x => x.RenderRepositoryTable(
            It.Is<IReadOnlyCollection<Repository>>(repositories =>
                repositories.Count == 1 &&
                repositories.Single().Slug.Value == "repo-a"),
            It.Is<ReportParameters>(parameters => parameters.Workspace.Value == "workspace")));
        presenter.Setup(x => x.RenderBranchFilterInfo(
            It.Is<ReportParameters>(parameters => parameters.Workspace.Value == "workspace")));
        presenter.Setup(x => x.RunWithRepositoryProgressAsync(
                1,
                It.IsAny<Func<Action<RepositoryAnalysisProgress>, CancellationToken, Task>>(),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Returns((int _, Func<Action<RepositoryAnalysisProgress>, CancellationToken, Task> run, CancellationToken token) =>
                run(_ => { }, token));
        presenter.Setup(x => x.RenderReport(
                It.Is<ReportData>(data => data.Parameters.TeamFilter == "Core")));
        presenter.Setup(x => x.RenderTelemetrySummary(It.IsAny<BitbucketTelemetrySnapshot>()));

        var htmlRenderer = new Mock<IHtmlReportRenderer>(MockBehavior.Strict);
        htmlRenderer.Setup(x => x.RenderReportAsync(
                It.Is<ReportData>(data => data.Parameters.TeamFilter == "Core"),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Returns(Task.CompletedTask);

        var pdfRenderer = new Mock<IPdfReportRenderer>(MockBehavior.Strict);
        pdfRenderer.Setup(x => x.RenderReportAsync(
                It.Is<ReportData>(data => data.Parameters.TeamFilter == "Core"),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Returns(Task.CompletedTask);

        var peopleCsvProvider = new Mock<IPeopleCsvProvider>(MockBehavior.Strict);
        peopleCsvProvider.Setup(x => x.GetPeopleByDisplayNameAsync(It.Is<CancellationToken>(token => token == cancellationToken)))
            .ReturnsAsync(new Dictionary<DisplayName, PersonCsvRow>
            {
                [new DisplayName("Alice")] = new PersonCsvRow("Senior", "Core", "alice"),
                [new DisplayName("Bob")] = new PersonCsvRow("Senior", "core"),
                [new DisplayName("Carol")] = new PersonCsvRow("Senior", "Other")
            });

        var telemetryService = new Mock<IBitbucketTelemetryService>(MockBehavior.Strict);
        telemetryService.Setup(x => x.GetSnapshot())
            .Returns(new BitbucketTelemetrySnapshot(true, 1, 0, 1, 0, 0, []));

        var runner = new ReportRunner(
            client.Object,
            analyzer.Object,
            presenter.Object,
            new ReportFilePublisher(htmlRenderer.Object, pdfRenderer.Object),
            peopleCsvProvider.Object,
            telemetryService.Object,
            Options.Create(options));

        // Act
        await runner.RunAsync(cancellationToken);

        // Assert
        peopleLoadedBeforeAnalyze.Should().BeTrue();
    }

    private static BitbucketOptions CreateOptions(
        IReadOnlyList<string>? repoNameList = null,
        string? peopleCsvPath = null)
    {
        return new BitbucketOptions
        {
            Days = 7,
            Workspace = "workspace",
            PageLength = 25,
            Username = "user",
            AppPassword = "pass",
            RepoNameFilter = string.Empty,
            RepoNameList = repoNameList?.ToArray() ?? [],
            BranchNameList = [],
            RepoSearchMode = RepoSearchMode.FilterFromTheList,
            PrTimeFilterMode = PrTimeFilterMode.CreatedOnOnly,
            PeopleCsvPath = peopleCsvPath,
            Html = new HtmlOptions(),
            Pdf = new PdfOptions()
        };
    }

    private static async IAsyncEnumerable<Repository> ToAsyncEnumerable(
        IReadOnlyList<Repository> values,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        foreach (var value in values)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return value;
            await Task.Yield();
        }
    }

    private static async Task<IReadOnlyList<Repository>> ReadAllAsync(IAsyncEnumerable<Repository> source)
    {
        var result = new List<Repository>();
        await foreach (var repository in source)
        {
            result.Add(repository);
        }

        return result;
    }
    private readonly CancellationToken cancellationToken = new CancellationTokenSource().Token;
}

