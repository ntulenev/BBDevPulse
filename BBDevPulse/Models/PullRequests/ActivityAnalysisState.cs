namespace BBDevPulse.Models;

/// <summary>
/// Holds mutable state while analyzing pull request activities.
/// </summary>
internal sealed class ActivityAnalysisState
{
    /// <summary>
    /// Initializes activity analysis with the pull request author and creation timestamp.
    /// </summary>
    /// <param name="createdOn">Pull request creation timestamp.</param>
    /// <param name="authorIdentity">Optional pull request author identity.</param>
    /// <param name="shouldCalculateTtfr">
    /// Whether first-reaction time contributes to the report.
    /// </param>
    public ActivityAnalysisState(
        DateTimeOffset createdOn,
        DeveloperIdentity? authorIdentity,
        bool shouldCalculateTtfr)
    {
        CreatedOn = createdOn;
        LastActivity = createdOn;
        AuthorIdentity = authorIdentity;
        ShouldCalculateTtfr = shouldCalculateTtfr;
    }

    public DateTimeOffset CreatedOn { get; }

    public DateTimeOffset LastActivity { get; set; }

    public DateTimeOffset? MergedOnFromActivity { get; set; }

    public DateTimeOffset? FirstReactionOn { get; set; }

    public DeveloperIdentity? AuthorIdentity { get; }

    public bool ShouldCalculateTtfr { get; }

    public bool HasActivityInRange { get; set; }

    public bool HasIncludedTeamActivity { get; set; }

    public Dictionary<string, DeveloperIdentity> Participants { get; } =
        new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, int> CommentCounts { get; } =
        new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, int> ApprovalCounts { get; } =
        new(StringComparer.OrdinalIgnoreCase);

    public int TotalComments { get; set; }

    /// <summary>Registers the first observed identity for a participant UUID.</summary>
    /// <param name="identity">Developer identity to match or register.</param>
    public void AddParticipant(DeveloperIdentity identity)
    {
        var key = identity.ToKey();
        if (!Participants.ContainsKey(key))
        {
            Participants[key] = identity;
        }
    }
}
