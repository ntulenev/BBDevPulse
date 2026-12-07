using BBDevPulse.Models;

namespace BBDevPulse.Logic;

// A completed, per-PR contribution. Its collections are detached from the analysis process.
/// <summary>
/// Captures an analyzed pull request and copies its developer contributions.
/// </summary>
internal sealed class PullRequestAnalysisResult
{
    private PullRequestAnalysisResult(Workspace workspace, RepoSlug repository, PullRequestId id,
        IReadOnlyList<DeveloperIdentity> observedIdentities)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(observedIdentities);
        Workspace = workspace;
        Repository = repository;
        Id = id;
        ObservedIdentities = Array.AsReadOnly(observedIdentities.ToArray());
    }

    /// <summary>
    /// Captures an analyzed pull request and copies its developer contributions.
    /// </summary>
    /// <param name="workspace">
    /// Bitbucket workspace containing the repositories or members.
    /// </param>
    /// <param name="repository">Repository containing the pull request.</param>
    /// <param name="pr">Pull request being analyzed.</param>
    /// <param name="observedIdentities">
    /// Identities observed even when the pull request is excluded.
    /// </param>
    /// <param name="author">Optional author identity.</param>
    /// <param name="includeAuthoredPullRequest">
    /// Whether authored PR metrics count toward the selected team.
    /// </param>
    /// <param name="report">Report data to publish or accumulate.</param>
    /// <param name="mergedOn">
    /// Merge timestamp inside the report window, when available.
    /// </param>
    /// <param name="corrections">Number of measured follow-up commits.</param>
    /// <param name="hasCommits">Whether commit data was loaded successfully.</param>
    /// <param name="analysis">Accumulated activity statistics.</param>
    /// <param name="commits">Detailed follow-up commit activities.</param>
    /// <param name="comments">Optional detailed comment activities.</param>
    /// <param name="approvals">Optional detailed approval activities.</param>
    public PullRequestAnalysisResult(
        Workspace workspace, Repository repository, PullRequest pr,
        IReadOnlyList<DeveloperIdentity> observedIdentities, DeveloperIdentity? author,
        bool includeAuthoredPullRequest, PullRequestReport report, DateTimeOffset? mergedOn,
        int corrections, bool hasCommits, ActivityAnalysisState analysis,
        IReadOnlyList<DeveloperCommitActivity> commits,
        IReadOnlyList<(DeveloperIdentity User, DateTimeOffset Date)>? comments,
        IReadOnlyList<(DeveloperIdentity User, DateTimeOffset Date)>? approvals)
        : this(workspace, repository.Slug, pr.Id, observedIdentities)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(analysis);
        ArgumentNullException.ThrowIfNull(commits);
        if ((comments is null) != (approvals is null))
        {
            throw new ArgumentException("Comment and approval details must have the same availability.");
        }
        Author = author;
        IncludeAuthoredPullRequest = includeAuthoredPullRequest;
        Report = report;
        CreatedOn = pr.CreatedOn;
        MergedOn = mergedOn;
        Corrections = corrections;
        HasCommits = hasCommits;
        Participants = new System.Collections.ObjectModel.ReadOnlyDictionary<string, DeveloperIdentity>(
            new Dictionary<string, DeveloperIdentity>(analysis.Participants, StringComparer.OrdinalIgnoreCase));
        CommentCounts = new System.Collections.ObjectModel.ReadOnlyDictionary<string, int>(
            new Dictionary<string, int>(analysis.CommentCounts, StringComparer.OrdinalIgnoreCase));
        ApprovalCounts = new System.Collections.ObjectModel.ReadOnlyDictionary<string, int>(
            new Dictionary<string, int>(analysis.ApprovalCounts, StringComparer.OrdinalIgnoreCase));
        Commits = Array.AsReadOnly(commits.ToArray());
        Comments = comments is null ? null : Array.AsReadOnly(comments.ToArray());
        Approvals = approvals is null ? null : Array.AsReadOnly(approvals.ToArray());
    }

    /// <summary>
    /// Records observed identities for a pull request excluded from report metrics.
    /// </summary>
    /// <param name="workspace">
    /// Bitbucket workspace containing the repositories or members.
    /// </param>
    /// <param name="repository">Repository containing the pull request.</param>
    /// <param name="id">Pull request identifier within its repository.</param>
    /// <param name="observedIdentities">
    /// Identities observed even when the pull request is excluded.
    /// </param>
    public static PullRequestAnalysisResult Skipped(Workspace workspace, RepoSlug repository,
        PullRequestId id, IReadOnlyList<DeveloperIdentity> observedIdentities) =>
        new(workspace, repository, id, observedIdentities);

    public Workspace Workspace { get; }
    public RepoSlug Repository { get; }
    public PullRequestId Id { get; }
    public IReadOnlyList<DeveloperIdentity> ObservedIdentities { get; }
    public DeveloperIdentity? Author { get; }
    public bool IncludeAuthoredPullRequest { get; }
    public PullRequestReport? Report { get; }
    public DateTimeOffset CreatedOn { get; }
    public DateTimeOffset? MergedOn { get; }
    public int Corrections { get; }
    public bool HasCommits { get; }
    public IReadOnlyDictionary<string, DeveloperIdentity> Participants { get; } = new Dictionary<string, DeveloperIdentity>();
    public IReadOnlyDictionary<string, int> CommentCounts { get; } = new Dictionary<string, int>();
    public IReadOnlyDictionary<string, int> ApprovalCounts { get; } = new Dictionary<string, int>();
    public IReadOnlyList<DeveloperCommitActivity> Commits { get; } = [];
    public IReadOnlyList<(DeveloperIdentity User, DateTimeOffset Date)>? Comments { get; }
    public IReadOnlyList<(DeveloperIdentity User, DateTimeOffset Date)>? Approvals { get; }
}
