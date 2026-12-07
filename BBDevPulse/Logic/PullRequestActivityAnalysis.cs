using BBDevPulse.Abstractions;
using BBDevPulse.Models;

namespace BBDevPulse.Logic;

// Processes an already-loaded snapshot without accessing the network or cache.
/// <summary>
/// Analyzes a loaded activity snapshot without network or cache access.
/// </summary>
internal static class PullRequestActivityAnalysis
{
    /// <summary>
    /// Builds activity statistics and optional developer details for one pull request.
    /// </summary>
    /// <param name="pr">Pull request being analyzed.</param>
    /// <param name="snapshot">Loaded activities, commits and size measurements.</param>
    /// <param name="parameters">Selection rules and calendar for the report.</param>
    /// <param name="authorIdentity">Optional pull request author identity.</param>
    /// <param name="isDeveloperIncluded">
    /// Predicate testing membership in the selected team.
    /// </param>
    /// <param name="activityAnalyzer">Policy that updates activity statistics.</param>
    public static Result Analyze(
        PullRequest pr,
        PullRequestAnalysisSnapshot snapshot,
        ReportParameters parameters,
        DeveloperIdentity? authorIdentity,
        Func<DeveloperIdentity, bool> isDeveloperIncluded,
        IActivityAnalyzer activityAnalyzer)
    {
        var collectDeveloperDetails = parameters.ShowAllDetailsForDevelopers;
        var observedIdentities = new List<DeveloperIdentity>();
        var analysis = new ActivityAnalysisState(
            pr.CreatedOn,
            authorIdentity,
            pr.IsCreatedInRange(parameters));
        var detailedComments = collectDeveloperDetails
            ? new List<(DeveloperIdentity User, DateTimeOffset Date)>()
            : null;
        var detailedApprovals = collectDeveloperDetails
            ? new List<(DeveloperIdentity User, DateTimeOffset Date)>()
            : null;

        // A stable order also chooses a reproducible display name when one UUID has aliases.
        var orderedActivities = snapshot.Activities
            .OrderBy(static activity => activity.ActivityDate ?? DateTimeOffset.MaxValue)
            .ThenBy(static activity => activity.MergeDate ?? DateTimeOffset.MaxValue)
            .ThenBy(static activity => activity.Actor?.Uuid?.Value, StringComparer.Ordinal)
            .ThenBy(static activity => activity.Actor?.DisplayName.Value, StringComparer.Ordinal)
            .ThenBy(static activity => activity.Comment?.Date ?? DateTimeOffset.MaxValue)
            .ThenBy(static activity => activity.Comment?.User.Uuid?.Value, StringComparer.Ordinal)
            .ThenBy(static activity => activity.Comment?.User.DisplayName.Value, StringComparer.Ordinal)
            .ThenBy(static activity => activity.Approval?.Date ?? DateTimeOffset.MaxValue)
            .ThenBy(static activity => activity.Approval?.User.Uuid?.Value, StringComparer.Ordinal)
            .ThenBy(static activity => activity.Approval?.User.DisplayName.Value, StringComparer.Ordinal);
        foreach (var activity in orderedActivities)
        {
            if (activity.Actor.HasValue)
            {
                observedIdentities.Add(activity.Actor.Value);
            }
            if (activity.Comment is not null)
            {
                observedIdentities.Add(activity.Comment.User);
            }
            if (activity.Approval is not null)
            {
                observedIdentities.Add(activity.Approval.User);
            }
            if ((activity.Comment is not null && activity.Comment.User.Uuid is null) ||
                (activity.Approval is not null && activity.Approval.User.Uuid is null) ||
                (activity.Actor.HasValue && activity.Actor.Value.Uuid is null &&
                 activity.Comment is null && activity.Approval is null))
            {
                continue;
            }
            if (parameters.HasTeamFilter &&
                parameters.IsInRange(activity.ActivityDate) &&
                HasIncludedTeamActivity(activity, isDeveloperIncluded))
            {
                analysis.HasIncludedTeamActivity = true;
            }

            activityAnalyzer.Analyze(analysis, activity, parameters);

            if (collectDeveloperDetails)
            {
                if (activity.Comment is not null && activity.Comment.User.Uuid is not null && parameters.IsInRange(activity.Comment.Date))
                {
                    detailedComments!.Add((activity.Comment.User, activity.Comment.Date));
                }

                if (activity.Approval is not null && activity.Approval.User.Uuid is not null && parameters.IsInRange(activity.Approval.Date))
                {
                    detailedApprovals!.Add((activity.Approval.User, activity.Approval.Date));
                }
            }
        }

        return new Result(analysis, observedIdentities, detailedComments, detailedApprovals);
    }

    private static bool HasIncludedTeamActivity(PullRequestActivity activity, Func<DeveloperIdentity, bool> isDeveloperIncluded)
    {
        if (activity.Actor.HasValue && isDeveloperIncluded(activity.Actor.Value))
        {
            return true;
        }

        if (activity.Comment is not null && isDeveloperIncluded(activity.Comment.User))
        {
            return true;
        }

        return activity.Approval is not null && isDeveloperIncluded(activity.Approval.User);
    }

    /// <summary>
    /// Activity statistics, observed identities and optional comment and approval
    /// details.
    /// </summary>
    /// <param name="Analysis">Accumulated activity statistics.</param>
    /// <param name="ObservedIdentities">
    /// Developer identities encountered in the loaded activities.
    /// </param>
    /// <param name="DetailedComments">Optional developer comment details.</param>
    /// <param name="DetailedApprovals">Optional developer approval details.</param>
    internal sealed record Result(
        ActivityAnalysisState Analysis,
        List<DeveloperIdentity> ObservedIdentities,
        List<(DeveloperIdentity User, DateTimeOffset Date)>? DetailedComments,
        List<(DeveloperIdentity User, DateTimeOffset Date)>? DetailedApprovals);
}
