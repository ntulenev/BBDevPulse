using BBDevPulse.Configuration;
using BBDevPulse.Models;

using FluentAssertions;

namespace BBDevPulse.Tests.Configuration;

public sealed class BitbucketOptionsValidatorTests
{
    [Fact(DisplayName = "Demo mode does not require Bitbucket credentials or report settings")]
    public void ValidateWhenDemoModeEnabledAcceptsEmptyBitbucketConfiguration()
    {
        var options = new BitbucketOptions
        {
            DemoMode = true,
            Workspace = "",
            PageLength = 0,
            Username = "",
            AppPassword = "",
            RepoNameFilter = "",
            RepoNameList = [],
            BranchNameList = [],
            RepoSearchMode = RepoSearchMode.SearchByFilter,
            PrTimeFilterMode = PrTimeFilterMode.CreatedOnOnly
        };

        new BitbucketOptionsValidator().Validate(null, options).Succeeded.Should().BeTrue();
    }

    [Fact(DisplayName = "Validate throws when options are null")]
    [Trait("Category", "Unit")]
    public void ValidateWhenOptionsAreNullThrowsArgumentNullException()
    {
        // Arrange
        var validator = new BitbucketOptionsValidator();
        BitbucketOptions options = null!;

        // Act
        Action act = () => _ = validator.Validate(name: null, options);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact(DisplayName = "Validate returns success for valid options")]
    [Trait("Category", "Unit")]
    public void ValidateWhenOptionsAreValidReturnsSuccess()
    {
        // Arrange
        var validator = new BitbucketOptionsValidator();
        var options = CreateValidOptions();

        // Act
        var result = validator.Validate(name: null, options);

        // Assert
        result.Succeeded.Should().BeTrue();
        result.Failed.Should().BeFalse();
    }

    [Fact(DisplayName = "Validate returns all expected failures for invalid options")]
    [Trait("Category", "Unit")]
    public void ValidateWhenOptionsAreInvalidReturnsAllValidationErrors()
    {
        // Arrange
        var validator = new BitbucketOptionsValidator();
        var options = new BitbucketOptions
        {
            Days = 0,
            Workspace = " ",
            PageLength = 0,
            PullRequestConcurrency = 0,
            RepositoryConcurrency = 0,
            MaxRetries = -1,
            RetryDelayStepSeconds = 0,
            MaxRetryDelaySeconds = 0,
            Username = "",
            AppPassword = " ",
            RepoNameFilter = string.Empty,
            RepoNameList = [],
            BranchNameList = [],
            RepoSearchMode = RepoSearchMode.FilterFromTheList,
            PrTimeFilterMode = PrTimeFilterMode.CreatedOnOnly,
            Pdf = new PdfOptions()
        };

        // Act
        var result = validator.Validate(name: "Bitbucket", options);

        // Assert
        result.Failed.Should().BeTrue();
        result.Failures.Should().Contain("Bitbucket:Days must be greater than 0 when Bitbucket:FromDate and Bitbucket:ToDate are not configured.");
        result.Failures.Should().Contain("Bitbucket:PageLength must be greater than 0.");
        result.Failures.Should().Contain("Bitbucket:PullRequestConcurrency must be greater than 0.");
        result.Failures.Should().Contain("Bitbucket:RepositoryConcurrency must be greater than 0.");
        result.Failures.Should().Contain("Bitbucket:MaxRetries must be greater than or equal to 0.");
        result.Failures.Should().Contain("Bitbucket:RetryDelayStepSeconds must be greater than 0.");
        result.Failures.Should().Contain("Bitbucket:MaxRetryDelaySeconds must be greater than 0.");
        result.Failures.Should().Contain("Bitbucket:Workspace is required.");
        result.Failures.Should().Contain("Bitbucket:Username is required.");
        result.Failures.Should().Contain("Bitbucket:AppPassword is required.");
    }

    [Fact(DisplayName = "Validate requires FromDate and ToDate together")]
    [Trait("Category", "Unit")]
    public void ValidateWhenOnlyOneDateRangeBoundConfiguredReturnsFailure()
    {
        // Arrange
        var validator = new BitbucketOptionsValidator();
        var options = new BitbucketOptions
        {
            Days = null,
            FromDate = "2026-02-01",
            Workspace = "workspace",
            PageLength = 25,
            PullRequestConcurrency = 2,
            RepositoryConcurrency = 2,
            Username = "user",
            AppPassword = "pass",
            RepoNameFilter = string.Empty,
            RepoNameList = [],
            BranchNameList = [],
            RepoSearchMode = RepoSearchMode.FilterFromTheList,
            PrTimeFilterMode = PrTimeFilterMode.CreatedOnOnly,
            PeopleCsvPath = "people.csv",
            Pdf = new PdfOptions()
        };

        // Act
        var result = validator.Validate(name: "Bitbucket", options);

        // Assert
        result.Failed.Should().BeTrue();
        result.Failures.Should().Contain("Bitbucket:FromDate and Bitbucket:ToDate must be configured together.");
    }

    [Theory]
    [InlineData("2026-02-30", "2026-03-01", null, null, 7, "FromDate")]
    [InlineData("2026-03-02", "2026-03-01", null, null, 7, "ToDate")]
    [InlineData("2026-03-02", "9999-12-31", null, null, 7, "ToDate")]
    [InlineData(null, null, "2026-02-30", null, 7, "excluded day")]
    [InlineData(null, null, null, "2026-02-30", 7, "forced include date")]
    [InlineData(null, null, null, null, int.MaxValue, "Days")]
    public void ValidateRejectsInvalidReportCalendar(
        string? from, string? to, string? excluded, string? included, int days,
        string expectedSetting)
    {
        var options = CreateValidOptions(from, to, excluded, included, days);

        var result = new BitbucketOptionsValidator().Validate(null, options);

        result.Failures.Should().ContainSingle().Which.Should().Contain(expectedSetting);
    }

    private static BitbucketOptions CreateValidOptions(
        string? from = null, string? to = null, string? excluded = null,
        string? included = null, int days = 7)
    {
        return new BitbucketOptions
        {
            Days = days,
            FromDate = from,
            ToDate = to,
            ExcludedDays = excluded is null ? [] : [excluded],
            ForcedIncludeDates = included is null ? [] : [included],
            Workspace = "workspace",
            PageLength = 25,
            PullRequestConcurrency = 2,
            RepositoryConcurrency = 2,
            Username = "user",
            AppPassword = "pass",
            RepoNameFilter = string.Empty,
            RepoNameList = [],
            BranchNameList = [],
            RepoSearchMode = RepoSearchMode.FilterFromTheList,
            PrTimeFilterMode = PrTimeFilterMode.CreatedOnOnly,
            PeopleCsvPath = "people.csv",
            Pdf = new PdfOptions()
        };
    }
}
