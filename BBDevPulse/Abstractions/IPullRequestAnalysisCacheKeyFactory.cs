using BBDevPulse.Models;

namespace BBDevPulse.Abstractions;

/// <summary>Builds fingerprints identifying cached pull request inputs.</summary>
public interface IPullRequestAnalysisCacheKeyFactory
{
    /// <summary>Builds a fingerprint for the report inputs used by cached data.</summary>
    /// <param name="parameters">Selection rules and calendar for the report.</param>
    string BuildParametersFingerprint(ReportParameters parameters);

    /// <summary>Builds a fingerprint for the current pull request.</summary>
    /// <param name="pullRequest">
    /// Pull request whose identity and revisions determine the fingerprint.
    /// </param>
    string BuildPullRequestFingerprint(PullRequest pullRequest);
}
