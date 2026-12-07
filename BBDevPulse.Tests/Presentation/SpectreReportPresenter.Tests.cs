using BBDevPulse.Abstractions;
using BBDevPulse.Models;
using BBDevPulse.Presentation;
using BBDevPulse.Tests.TestInfrastructure;

using FluentAssertions;

using Moq;

using Spectre.Console.Testing;

namespace BBDevPulse.Tests.Presentation;

public sealed class SpectreReportPresenterTests
{

    [Fact]
    public void RenderReportShowsCollisionBeforeStatistics()
    {
        var data = new ReportData(CreateReportParameters());
        data.ObserveDeveloperIdentity(new DeveloperIdentity(new UserUuid("{a}"), new DisplayName("Alice [team]")));
        data.ObserveDeveloperIdentity(new DeveloperIdentity(new UserUuid("{b}"), new DisplayName("Alice [team]")));
        var presenter = CreateSut(pullRequestReportPresenter: new Mock<IPullRequestReportPresenter>().Object,
            statisticsPresenter: new Mock<IStatisticsPresenter>().Object);
        var output = TestConsoleRunner.Run(_ => presenter.RenderReport(data));
        output.Should().Contain("Different Bitbucket users share the same display name.");
        output.Should().Contain("Alice [team]: {a}, {b}");
        var normalized = string.Join(" ", output.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        normalized.Should().Contain(ReportData.IdentityCollisionWarning);
    }

    [Theory]
    [InlineData("Other", null, "not in the selected team")]
    [InlineData("Core", null, "without a UUID")]
    [InlineData("Core", "{a}", "with UUIDs")]
    public void RenderReportExplainsCollisionForSelectedTeam(string department, string? uuid, string explanation)
    {
        var parameters = new ReportParameters(DateTimeOffset.UnixEpoch, new Workspace("workspace"),
            new RepoNameFilter(""), [], RepoSearchMode.SearchByFilter, PrTimeFilterMode.CreatedOnOnly, [], teamFilter: "Core");
        var people = new Dictionary<DisplayName, PersonCsvRow>
        {
            [new DisplayName("Alice")] = new("Senior", department, uuid)
        };
        var data = new ReportData(parameters, people);
        data.ObserveDeveloperIdentity(new DeveloperIdentity(new UserUuid("{a}"), new DisplayName("Alice")));
        data.ObserveDeveloperIdentity(new DeveloperIdentity(new UserUuid("{b}"), new DisplayName("Alice")));
        var presenter = CreateSut(pullRequestReportPresenter: new Mock<IPullRequestReportPresenter>().Object,
            statisticsPresenter: new Mock<IStatisticsPresenter>().Object);
        var output = string.Join(" ", TestConsoleRunner.Run(_ => presenter.RenderReport(data))
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        output.Should().Contain(explanation).And.Contain("Alice: {a}, {b}");
    }

    [Fact]
    public void RenderReportShowsBothNamesAndUuidForMismatch()
    {
        var people = new Dictionary<DisplayName, PersonCsvRow> { [new DisplayName("Alice [CSV]")] = new("Senior", "Core", "a") };
        var data = new ReportData(CreateReportParameters(), people);
        data.ObserveDeveloperIdentity(new DeveloperIdentity(new UserUuid("{a}"), new DisplayName("Alice [BB]")));
        var presenter = CreateSut(pullRequestReportPresenter: new Mock<IPullRequestReportPresenter>().Object,
            statisticsPresenter: new Mock<IStatisticsPresenter>().Object);
        var output = string.Join(" ", TestConsoleRunner.Run(_ => presenter.RenderReport(data))
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        output.Should().Contain("CSV name mismatch (UUID: {a}): Bitbucket: Alice [BB]; CSV: Alice [CSV]");
    }

    [Fact]
    public void RenderReportShowsMissingUuidWarning()
    {
        var data = new ReportData(CreateReportParameters());
        data.ObserveDeveloperIdentity(new DeveloperIdentity(null, new DisplayName("Alice")));
        var presenter = CreateSut(pullRequestReportPresenter: new Mock<IPullRequestReportPresenter>().Object,
            statisticsPresenter: new Mock<IStatisticsPresenter>().Object);
        TestConsoleRunner.Run(_ => presenter.RenderReport(data)).Replace("\n", " ").Replace("\r", "").Replace("  ", " ").Should().Contain(ReportData.MissingUserUuidWarning);
    }

    [Theory]
    [InlineData(true, "", true)]
    [InlineData(false, "", false)]
    [InlineData(true, "false", false)]
    [InlineData(false, "true", true)]
    public void SelectDeveloperDetailsUsesConfiguredValueOrOverride(
        bool configured, string input, bool expected)
    {
        var presenter = CreateSut();
        var output = TestConsoleRunner.Run(console =>
        {
            _ = console.Interactive();
            console.Input.PushTextWithEnter(input);
            presenter.SelectDeveloperDetails(configured).Should().Be(expected);
        });

        output.Should().Contain(configured
            ? "ShowAllDetailsForDevelopers is true"
            : "ShowAllDetailsForDevelopers is false");
        output.Should().Contain(configured ? "type false" : "type true");
        output.Should().Contain(expected
            ? "Selected for this run: include per-developer details (true)."
            : "Selected for this run: skip per-developer details (false).");
    }

    [Fact]
    public void SelectDeveloperDetailsRetriesInvalidInput()
    {
        var presenter = CreateSut();
        var output = TestConsoleRunner.Run(console =>
        {
            _ = console.Interactive();
            console.Input.PushTextWithEnter("maybe");
            console.Input.PushTextWithEnter("false");
            presenter.SelectDeveloperDetails(true).Should().BeFalse();
        });

        output.Should().Contain("Please enter true or false.");
        output.Should().Contain("Selected for this run:", Exactly.Once())
            .And.Contain("skip per-developer details (false).");
    }

    [Theory]
    [InlineData(false, "", false)]
    [InlineData(true, "", true)]
    [InlineData(false, "true", true)]
    [InlineData(true, "false", false)]
    public void SelectMainMetricsOnTopUsesConfiguredValueOrOverride(
        bool configured, string input, bool expected)
    {
        var presenter = CreateSut();
        var output = TestConsoleRunner.Run(console =>
        {
            _ = console.Interactive();
            console.Input.PushTextWithEnter(input);
            presenter.SelectMainMetricsOnTop(configured).Should().Be(expected);
        });

        output.Should().Contain(configured
            ? "ShowMainMetricsOnTop is true" : "ShowMainMetricsOnTop is false");
        output.Should().Contain(expected
            ? "Selected for this run: show main metrics on top (true)."
            : "Selected for this run: skip the main metrics summary (false).");
    }

    [Fact(DisplayName = "Team menu shows counts and selected team members with grades")]
    public void SelectTeamFilterWhenTeamChosenShowsMembers()
    {
        var presenter = CreateSut();
        var team = new TeamFilterOption("Core", [
            new TeamMember("Alice", "Senior"),
            new TeamMember("Bob", "Middle")
        ]);
        string? selected = null;

        var output = TestConsoleRunner.Run(console =>
        {
            _ = console.Interactive();
            console.Input.PushKey(ConsoleKey.DownArrow);
            console.Input.PushKey(ConsoleKey.Enter);
            selected = presenter.SelectTeamFilter([team], totalPeople: 3);
        });

        selected.Should().Be("Core");
        output.Should().Contain("Do not apply team filter");
        output.Should().NotContain("3 people");
        output.Should().Contain("Core (2 people)");
        output.Should().Contain("Alice");
        output.Should().Contain("Senior");
        output.Should().Contain("Bob");
        output.Should().Contain("Middle");
    }

    [Fact(DisplayName = "No team filter option does not show the member preview")]
    public void SelectTeamFilterWhenAllChosenSkipsMembers()
    {
        var presenter = CreateSut();
        string? selected = "not-null";

        var output = TestConsoleRunner.Run(console =>
        {
            _ = console.Interactive();
            console.Input.PushKey(ConsoleKey.Enter);
            selected = presenter.SelectTeamFilter([
                new TeamFilterOption("Core", [new TeamMember("Alice", "Senior")])
            ], totalPeople: 2);
        });

        selected.Should().BeNull();
        output.Should().Contain("Do not apply team filter");
        output.Should().NotContain("2 people");
        output.Should().NotContain("Senior");
    }

    [Fact(DisplayName = "Long team list can be reviewed page by page")]
    public void SelectTeamFilterWhenManyMembersAllowsNextPage()
    {
        var presenter = CreateSut();
        var members = Enumerable.Range(1, 15)
            .Select(index => new TeamMember($"Person {index:00}", "Middle"))
            .ToList();
        string? selected = null;

        var output = TestConsoleRunner.Run(console =>
        {
            _ = console.Interactive();
            console.Input.PushKey(ConsoleKey.DownArrow);
            console.Input.PushKey(ConsoleKey.Enter);
            console.Input.PushKey(ConsoleKey.Enter); // Next page
            console.Input.PushKey(ConsoleKey.DownArrow);
            console.Input.PushKey(ConsoleKey.Enter); // Done reviewing
            selected = presenter.SelectTeamFilter([new TeamFilterOption("Core", members)], totalPeople: 15);
        });

        selected.Should().Be("Core");
        output.Should().Contain("page 1 of 2");
        output.Should().Contain("page 2 of 2");
        output.Should().Contain("Person 15");
    }

    [Fact(DisplayName = "Constructor throws when auth presenter is null")]
    [Trait("Category", "Unit")]
    public void ConstructorWhenAuthPresenterIsNullThrowsArgumentNullException()
    {
        // Arrange
        IAuthPresenter authPresenter = null!;

        // Act
        Action act = () => _ = new SpectreReportPresenter(
            authPresenter,
            new Mock<IRepositoryListPresenter>(MockBehavior.Strict).Object,
            new Mock<IRepositoryAnalysisPresenter>(MockBehavior.Strict).Object,
            new Mock<IBranchFilterPresenter>(MockBehavior.Strict).Object,
            new Mock<IPullRequestReportPresenter>(MockBehavior.Strict).Object,
            new Mock<IStatisticsPresenter>(MockBehavior.Strict).Object);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact(DisplayName = "Constructor throws when repository list presenter is null")]
    [Trait("Category", "Unit")]
    public void ConstructorWhenRepositoryListPresenterIsNullThrowsArgumentNullException()
    {
        // Arrange
        IRepositoryListPresenter repositoryListPresenter = null!;

        // Act
        Action act = () => _ = new SpectreReportPresenter(
            new Mock<IAuthPresenter>(MockBehavior.Strict).Object,
            repositoryListPresenter,
            new Mock<IRepositoryAnalysisPresenter>(MockBehavior.Strict).Object,
            new Mock<IBranchFilterPresenter>(MockBehavior.Strict).Object,
            new Mock<IPullRequestReportPresenter>(MockBehavior.Strict).Object,
            new Mock<IStatisticsPresenter>(MockBehavior.Strict).Object);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact(DisplayName = "Constructor throws when repository analysis presenter is null")]
    [Trait("Category", "Unit")]
    public void ConstructorWhenRepositoryAnalysisPresenterIsNullThrowsArgumentNullException()
    {
        // Arrange
        IRepositoryAnalysisPresenter repositoryAnalysisPresenter = null!;

        // Act
        Action act = () => _ = new SpectreReportPresenter(
            new Mock<IAuthPresenter>(MockBehavior.Strict).Object,
            new Mock<IRepositoryListPresenter>(MockBehavior.Strict).Object,
            repositoryAnalysisPresenter,
            new Mock<IBranchFilterPresenter>(MockBehavior.Strict).Object,
            new Mock<IPullRequestReportPresenter>(MockBehavior.Strict).Object,
            new Mock<IStatisticsPresenter>(MockBehavior.Strict).Object);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact(DisplayName = "Constructor throws when branch filter presenter is null")]
    [Trait("Category", "Unit")]
    public void ConstructorWhenBranchFilterPresenterIsNullThrowsArgumentNullException()
    {
        // Arrange
        IBranchFilterPresenter branchFilterPresenter = null!;

        // Act
        Action act = () => _ = new SpectreReportPresenter(
            new Mock<IAuthPresenter>(MockBehavior.Strict).Object,
            new Mock<IRepositoryListPresenter>(MockBehavior.Strict).Object,
            new Mock<IRepositoryAnalysisPresenter>(MockBehavior.Strict).Object,
            branchFilterPresenter,
            new Mock<IPullRequestReportPresenter>(MockBehavior.Strict).Object,
            new Mock<IStatisticsPresenter>(MockBehavior.Strict).Object);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact(DisplayName = "Constructor throws when pull request report presenter is null")]
    [Trait("Category", "Unit")]
    public void ConstructorWhenPullRequestReportPresenterIsNullThrowsArgumentNullException()
    {
        // Arrange
        IPullRequestReportPresenter pullRequestReportPresenter = null!;

        // Act
        Action act = () => _ = new SpectreReportPresenter(
            new Mock<IAuthPresenter>(MockBehavior.Strict).Object,
            new Mock<IRepositoryListPresenter>(MockBehavior.Strict).Object,
            new Mock<IRepositoryAnalysisPresenter>(MockBehavior.Strict).Object,
            new Mock<IBranchFilterPresenter>(MockBehavior.Strict).Object,
            pullRequestReportPresenter,
            new Mock<IStatisticsPresenter>(MockBehavior.Strict).Object);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact(DisplayName = "Constructor throws when statistics presenter is null")]
    [Trait("Category", "Unit")]
    public void ConstructorWhenStatisticsPresenterIsNullThrowsArgumentNullException()
    {
        // Arrange
        IStatisticsPresenter statisticsPresenter = null!;

        // Act
        Action act = () => _ = new SpectreReportPresenter(
            new Mock<IAuthPresenter>(MockBehavior.Strict).Object,
            new Mock<IRepositoryListPresenter>(MockBehavior.Strict).Object,
            new Mock<IRepositoryAnalysisPresenter>(MockBehavior.Strict).Object,
            new Mock<IBranchFilterPresenter>(MockBehavior.Strict).Object,
            new Mock<IPullRequestReportPresenter>(MockBehavior.Strict).Object,
            statisticsPresenter);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact(DisplayName = "AnnounceAuthAsync delegates to auth presenter")]
    [Trait("Category", "Unit")]
    public async Task AnnounceAuthAsyncWhenCalledDelegatesToAuthPresenter()
    {
        // Arrange
        var authPresenter = new Mock<IAuthPresenter>(MockBehavior.Strict);
        var announceCalls = 0;
        authPresenter.Setup(x => x.AnnounceAuthAsync(
                It.Is<Func<CancellationToken, Task<AuthUser>>>(fetchUser => fetchUser != null),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Callback(() => announceCalls++)
            .Returns(Task.CompletedTask);
        var sut = CreateSut(authPresenter: authPresenter.Object);

        // Act
        await sut.AnnounceAuthAsync(
            _ => Task.FromResult(new AuthUser(new DisplayName("Alice"), new Username("alice"), new UserUuid("{uuid}"))),
            cancellationToken);

        // Assert
        announceCalls.Should().Be(1);
    }

    [Fact(DisplayName = "FetchRepositoriesAsync delegates to repository list presenter")]
    [Trait("Category", "Unit")]
    public async Task FetchRepositoriesAsyncWhenCalledDelegatesToRepositoryListPresenter()
    {
        // Arrange
        var expected = (IReadOnlyList<Repository>)new List<Repository> { CreateRepository("RepoA", "repoa") };
        var repositoryListPresenter = new Mock<IRepositoryListPresenter>(MockBehavior.Strict);
        var fetchCalls = 0;
        repositoryListPresenter.Setup(x => x.FetchRepositoriesAsync(
                It.Is<Func<Action<int>, CancellationToken, IAsyncEnumerable<Repository>>>(fetch => fetch != null),
                It.Is<CancellationToken>(token => token == cancellationToken)))
            .Callback(() => fetchCalls++)
            .ReturnsAsync(expected);
        var sut = CreateSut(repositoryListPresenter: repositoryListPresenter.Object);

        // Act
        var result = await sut.FetchRepositoriesAsync((_, _) => AsyncEmpty(), cancellationToken);

        // Assert
        result.Should().BeSameAs(expected);
        fetchCalls.Should().Be(1);
    }

    [Fact]
    public async Task RepositoryProgressDelegatesToPresenter()
    {
        var repositoryPresenter = new Mock<IRepositoryAnalysisPresenter>(MockBehavior.Strict);
        repositoryPresenter.Setup(x => x.RunWithRepositoryProgressAsync(1,
                It.IsAny<Func<Action<RepositoryAnalysisProgress>, CancellationToken, Task>>(), cancellationToken))
            .Returns(Task.CompletedTask).Verifiable();
        var sut = CreateSut(repositoryAnalysisPresenter: repositoryPresenter.Object);
        await sut.RunWithRepositoryProgressAsync(1, (_, _) => Task.CompletedTask, cancellationToken);
        repositoryPresenter.Verify();
    }

    [Fact(DisplayName = "RenderRepositoryTable throws when parameters are null")]
    [Trait("Category", "Unit")]
    public void RenderRepositoryTableWhenParametersAreNullThrowsArgumentNullException()
    {
        // Arrange
        var sut = CreateSut();
        ReportParameters parameters = null!;

        // Act
        Action act = () => sut.RenderRepositoryTable([], parameters);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact(DisplayName = "RenderRepositoryTable delegates using parameters breakdown")]
    [Trait("Category", "Unit")]
    public void RenderRepositoryTableWhenCalledDelegatesToRepositoryListPresenter()
    {
        // Arrange
        var repositories = (IReadOnlyCollection<Repository>)new List<Repository> { CreateRepository("RepoA", "repoa") };
        var parameters = CreateReportParameters();
        var repositoryListPresenter = new Mock<IRepositoryListPresenter>(MockBehavior.Strict);
        var renderCalls = 0;
        repositoryListPresenter.Setup(x => x.RenderRepositoryTable(
                repositories,
                parameters.RepoSearchMode,
                parameters.RepoNameFilter,
                parameters.RepoNameList))
            .Callback(() => renderCalls++);
        var sut = CreateSut(repositoryListPresenter: repositoryListPresenter.Object);

        // Act
        sut.RenderRepositoryTable(repositories, parameters);

        // Assert
        renderCalls.Should().Be(1);
    }

    [Fact(DisplayName = "RenderBranchFilterInfo throws when parameters are null")]
    [Trait("Category", "Unit")]
    public void RenderBranchFilterInfoWhenParametersAreNullThrowsArgumentNullException()
    {
        // Arrange
        var sut = CreateSut();
        ReportParameters parameters = null!;

        // Act
        Action act = () => sut.RenderBranchFilterInfo(parameters);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact(DisplayName = "RenderBranchFilterInfo delegates branch list to branch filter presenter")]
    [Trait("Category", "Unit")]
    public void RenderBranchFilterInfoWhenCalledDelegatesToBranchFilterPresenter()
    {
        // Arrange
        var parameters = CreateReportParameters();
        var branchFilterPresenter = new Mock<IBranchFilterPresenter>(MockBehavior.Strict);
        var renderCalls = 0;
        branchFilterPresenter.Setup(x => x.RenderBranchFilterInfo(parameters.BranchNameList))
            .Callback(() => renderCalls++);
        var sut = CreateSut(branchFilterPresenter: branchFilterPresenter.Object);

        // Act
        sut.RenderBranchFilterInfo(parameters);

        // Assert
        renderCalls.Should().Be(1);
    }

    [Fact(DisplayName = "RenderReport throws when report data is null")]
    [Trait("Category", "Unit")]
    public void RenderReportWhenReportDataIsNullThrowsArgumentNullException()
    {
        // Arrange
        var sut = CreateSut();
        ReportData reportData = null!;

        // Act
        Action act = () => sut.RenderReport(reportData);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact(DisplayName = "RenderReport sorts reports and delegates to pull request and statistics presenters")]
    [Trait("Category", "Unit")]
    public void RenderReportPreservesInputOrderAndDelegates()
    {
        // Arrange
        var parameters = CreateReportParameters();
        var reportData = new ReportData(parameters);
        reportData.MutableReports.Add(CreateReport(2, new DateTimeOffset(2026, 2, 21, 0, 0, 0, TimeSpan.Zero)));
        reportData.MutableReports.Add(CreateReport(1, new DateTimeOffset(2026, 2, 20, 0, 0, 0, TimeSpan.Zero)));

        var pullRequestReportPresenter = new Mock<IPullRequestReportPresenter>(MockBehavior.Strict);
        var renderPullRequestCalls = 0;
        pullRequestReportPresenter.Setup(x => x.RenderPullRequestTable(reportData, parameters.FilterDate))
            .Callback(() => renderPullRequestCalls++);

        var statisticsPresenter = new Mock<IStatisticsPresenter>(MockBehavior.Strict);
        var renderPrThroughputStatsCalls = 0;
        var renderPrsPerDeveloperStatsCalls = 0;
        var renderCommentsStatsCalls = 0;
        var renderPeerCommentsStatsCalls = 0;
        var renderMergeTimeStatsCalls = 0;
        var renderTtfrStatsCalls = 0;
        var renderCorrectionsStatsCalls = 0;
        var renderPullRequestSizeStatsCalls = 0;
        var renderWorstPullRequestsCalls = 0;
        var renderDeveloperStatsCalls = 0;
        statisticsPresenter.Setup(x => x.RenderPrThroughputStats(reportData))
            .Callback(() => renderPrThroughputStatsCalls++);
        statisticsPresenter.Setup(x => x.RenderPrsPerDeveloperStats(reportData))
            .Callback(() => renderPrsPerDeveloperStatsCalls++);
        statisticsPresenter.Setup(x => x.RenderCommentsStats(reportData))
            .Callback(() => renderCommentsStatsCalls++);
        statisticsPresenter.Setup(x => x.RenderPeerCommentsStats(reportData))
            .Callback(() => renderPeerCommentsStatsCalls++);
        statisticsPresenter.Setup(x => x.RenderMergeTimeStats(reportData))
            .Callback(() => renderMergeTimeStatsCalls++);
        statisticsPresenter.Setup(x => x.RenderTtfrStats(reportData))
            .Callback(() => renderTtfrStatsCalls++);
        statisticsPresenter.Setup(x => x.RenderCorrectionsStats(reportData))
            .Callback(() => renderCorrectionsStatsCalls++);
        statisticsPresenter.Setup(x => x.RenderPullRequestSizeStats(reportData))
            .Callback(() => renderPullRequestSizeStatsCalls++);
        statisticsPresenter.Setup(x => x.RenderWorstPullRequestsTable(reportData))
            .Callback(() => renderWorstPullRequestsCalls++);
        statisticsPresenter.Setup(x => x.RenderDeveloperStatsTable(reportData))
            .Callback(() => renderDeveloperStatsCalls++);

        var sut = CreateSut(
            pullRequestReportPresenter: pullRequestReportPresenter.Object,
            statisticsPresenter: statisticsPresenter.Object);

        // Act
        sut.RenderReport(reportData);

        // Assert
        reportData.Reports.Select(report => report.Id.Value).Should().Equal(2, 1);
        renderPullRequestCalls.Should().Be(1);
        renderPrThroughputStatsCalls.Should().Be(1);
        renderPrsPerDeveloperStatsCalls.Should().Be(1);
        renderCommentsStatsCalls.Should().Be(1);
        renderPeerCommentsStatsCalls.Should().Be(1);
        renderMergeTimeStatsCalls.Should().Be(1);
        renderTtfrStatsCalls.Should().Be(1);
        renderCorrectionsStatsCalls.Should().Be(1);
        renderPullRequestSizeStatsCalls.Should().Be(1);
        renderWorstPullRequestsCalls.Should().Be(1);
        renderDeveloperStatsCalls.Should().Be(1);
    }

    [Fact(DisplayName = "RenderReport renders developer details when the option is enabled")]
    [Trait("Category", "Unit")]
    public void RenderReportWhenDetailedDeveloperOptionEnabledDelegatesDeveloperDetails()
    {
        // Arrange
        var parameters = new ReportParameters(
            filterDate: new DateTimeOffset(2026, 2, 20, 0, 0, 0, TimeSpan.Zero),
            workspace: new Workspace("workspace"),
            repoNameFilter: new RepoNameFilter("filter"),
            repoNameList: [new RepoName("RepoA")],
            repoSearchMode: RepoSearchMode.FilterFromTheList,
            prTimeFilterMode: PrTimeFilterMode.CreatedOnOnly,
            branchNameList: [new BranchName("develop")],
            showAllDetailsForDevelopers: true);
        var reportData = new ReportData(parameters);

        var pullRequestReportPresenter = new Mock<IPullRequestReportPresenter>(MockBehavior.Strict);
        pullRequestReportPresenter.Setup(x => x.RenderPullRequestTable(reportData, parameters.FilterDate));

        var statisticsPresenter = new Mock<IStatisticsPresenter>(MockBehavior.Strict);
        statisticsPresenter.Setup(x => x.RenderPrThroughputStats(reportData));
        statisticsPresenter.Setup(x => x.RenderPrsPerDeveloperStats(reportData));
        statisticsPresenter.Setup(x => x.RenderCommentsStats(reportData));
        statisticsPresenter.Setup(x => x.RenderPeerCommentsStats(reportData));
        statisticsPresenter.Setup(x => x.RenderMergeTimeStats(reportData));
        statisticsPresenter.Setup(x => x.RenderTtfrStats(reportData));
        statisticsPresenter.Setup(x => x.RenderCorrectionsStats(reportData));
        statisticsPresenter.Setup(x => x.RenderPullRequestSizeStats(reportData));
        statisticsPresenter.Setup(x => x.RenderWorstPullRequestsTable(reportData));
        statisticsPresenter.Setup(x => x.RenderDeveloperStatsTable(reportData));
        statisticsPresenter.Setup(x => x.RenderDeveloperDetails(reportData));

        var sut = CreateSut(
            pullRequestReportPresenter: pullRequestReportPresenter.Object,
            statisticsPresenter: statisticsPresenter.Object);

        // Act
        sut.RenderReport(reportData);
    }

    [Fact(DisplayName = "RenderTelemetrySummary delegates to statistics presenter")]
    [Trait("Category", "Unit")]
    public void RenderTelemetrySummaryWhenCalledDelegatesToStatisticsPresenter()
    {
        // Arrange
        var telemetrySnapshot = new BitbucketTelemetrySnapshot(true, 10, 2, 3, 1, 6, []);
        var statisticsPresenter = new Mock<IStatisticsPresenter>(MockBehavior.Strict);
        statisticsPresenter.Setup(x => x.RenderBitbucketTelemetry(telemetrySnapshot));

        var sut = CreateSut(statisticsPresenter: statisticsPresenter.Object);

        // Act
        sut.RenderTelemetrySummary(telemetrySnapshot);
    }

    private static SpectreReportPresenter CreateSut(
        IAuthPresenter? authPresenter = null,
        IRepositoryListPresenter? repositoryListPresenter = null,
        IRepositoryAnalysisPresenter? repositoryAnalysisPresenter = null,
        IBranchFilterPresenter? branchFilterPresenter = null,
        IPullRequestReportPresenter? pullRequestReportPresenter = null,
        IStatisticsPresenter? statisticsPresenter = null)
    {
        return new SpectreReportPresenter(
            authPresenter ?? new Mock<IAuthPresenter>(MockBehavior.Strict).Object,
            repositoryListPresenter ?? new Mock<IRepositoryListPresenter>(MockBehavior.Strict).Object,
            repositoryAnalysisPresenter ?? new Mock<IRepositoryAnalysisPresenter>(MockBehavior.Strict).Object,
            branchFilterPresenter ?? new Mock<IBranchFilterPresenter>(MockBehavior.Strict).Object,
            pullRequestReportPresenter ?? new Mock<IPullRequestReportPresenter>(MockBehavior.Strict).Object,
            statisticsPresenter ?? new Mock<IStatisticsPresenter>(MockBehavior.Strict).Object);
    }

    private static ReportParameters CreateReportParameters()
    {
        return new ReportParameters(
            filterDate: new DateTimeOffset(2026, 2, 20, 0, 0, 0, TimeSpan.Zero),
            workspace: new Workspace("workspace"),
            repoNameFilter: new RepoNameFilter("filter"),
            repoNameList: [new RepoName("RepoA")],
            repoSearchMode: RepoSearchMode.FilterFromTheList,
            prTimeFilterMode: PrTimeFilterMode.CreatedOnOnly,
            branchNameList: [new BranchName("develop")]);
    }

    private static PullRequestReport CreateReport(int id, DateTimeOffset createdOn)
    {
        return new PullRequestReport(
            repository: "RepoA",
            repositorySlug: "repoa",
            author: "Alice",
            targetBranch: "develop",
            createdOn: createdOn,
            lastActivity: createdOn,
            mergedOn: null,
            rejectedOn: null,
            state: PullRequestState.Open,
            id: new PullRequestId(id),
            comments: 0,
            firstReactionOn: null);
    }

    private static async IAsyncEnumerable<Repository> AsyncEmpty()
    {
        await Task.Yield();
        yield break;
    }

    private static Repository CreateRepository(string name, string slug)
    {
        return new Repository(new RepoName(name), new RepoSlug(slug));
    }
    private readonly CancellationToken cancellationToken = new CancellationTokenSource().Token;
}

