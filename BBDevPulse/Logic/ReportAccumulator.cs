using BBDevPulse.Models;

namespace BBDevPulse.Logic;

// Owns the mutable report during collection and publishes it exactly once.
/// <summary>
/// Collects mutable pull request contributions and publishes a detached report once.
/// </summary>
internal sealed class ReportAccumulator
{

    /// <summary>
    /// Creates a report accumulator with optional people enrichment and deferred
    /// analysis.
    /// </summary>
    /// <param name="parameters">Selection rules and calendar for the report.</param>
    /// <param name="peopleByDisplayName">
    /// Optional CSV metadata indexed by display name.
    /// </param>
    /// <param name="deferResults">
    /// Whether to apply results later in deterministic order.
    /// </param>
    public ReportAccumulator(ReportParameters parameters,
        IReadOnlyDictionary<DisplayName, PersonCsvRow>? peopleByDisplayName = null,
        bool deferResults = true)
    {
        _workingData = new ReportBuildState(parameters, peopleByDisplayName, deferResults);
    }

    internal static ReportAccumulator CreateImmediate(ReportParameters parameters,
        IReadOnlyDictionary<DisplayName, PersonCsvRow>? people = null) => new(parameters, people, false);

    public ReportBuildState WorkingData => _workingData ??
        throw new InvalidOperationException("The report has already been published.");

    /// <summary>
    /// Completes analysis and publishes a detached report, ending accumulation.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public ReportData Build(CancellationToken cancellationToken = default)
    {
        CompleteAnalysis(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        var report = WorkingData.CreatePublishedSnapshot();
        _workingData = null;
        return new ReportData(report);
    }

    internal IReadOnlyList<PullRequestReport> Reports => WorkingData.Reports;
    internal IReadOnlyDictionary<DeveloperKey, DeveloperStats> DeveloperStats => WorkingData.DeveloperStats;
    internal bool HasMissingUserUuid => WorkingData.HasMissingUserUuid;
    internal IReadOnlyList<(string Name, IReadOnlyList<string> Uuids)> GetIdentityCollisions() => WorkingData.GetIdentityCollisions();
    internal IReadOnlyList<IdentityCollisionNotice> GetIdentityCollisionNotices() => WorkingData.GetIdentityCollisionNotices();

    /// <summary>Registers an observed developer for report statistics.</summary>
    /// <param name="identity">Developer identity to match or register.</param>
    public void RegisterDeveloper(DeveloperIdentity identity) => WorkingData.GetOrAddDeveloper(identity);

    public ReportParameters Parameters => WorkingData.Parameters;
    /// <summary>
    /// Determines whether an identity belongs to the selected report team.
    /// </summary>
    /// <param name="identity">Developer identity to match or register.</param>
    public bool IsDeveloperIncluded(DeveloperIdentity identity) => WorkingData.IsDeveloperIncluded(identity);
    /// <summary>
    /// Accumulates one pull request contribution, rejecting duplicates or published
    /// reports.
    /// </summary>
    /// <param name="result">Detached pull request contribution to accumulate.</param>
    public void ApplyResult(PullRequestAnalysisResult result) => WorkingData.ApplyResult(result);

    /// <summary>
    /// Applies matching CSV grades and departments to observed developers.
    /// </summary>
    public void EnrichDevelopers()
    {
        foreach (var stat in WorkingData.DeveloperStats.Values)
        {
            if (WorkingData.TryGetPerson(new DeveloperIdentity(stat.BitbucketUuid, stat.DisplayName), out var person))
            {
                stat.Grade = person.Grade;
                stat.Department = person.Department;
            }
        }
    }

    /// <summary>Applies all pending contributions in deterministic order.</summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public void CompleteAnalysis(CancellationToken cancellationToken = default) =>
        WorkingData.CompleteAnalysis(cancellationToken);
    private ReportBuildState? _workingData;
}
