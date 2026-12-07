using System.Globalization;
using System.Net;
using System.Text;

namespace BBDevPulse.Presentation.Html;

/// <summary>
/// Helper methods for HTML report rendering.
/// </summary>
internal static class HtmlPresentationHelpers
{
    /// <summary>Encodes plain text for safe inclusion in HTML content.</summary>
    /// <param name="value">Text or timestamp to encode or format.</param>
    public static string Encode(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);

    /// <summary>
    /// Encodes plain text for safe inclusion in quoted HTML attributes.
    /// </summary>
    /// <param name="value">Text or timestamp to encode or format.</param>
    public static string EncodeAttribute(string? value) =>
        WebUtility.HtmlEncode(value ?? string.Empty).Replace("'", "&#39;", StringComparison.Ordinal);

    /// <summary>Formats a report timestamp as an invariant calendar date.</summary>
    /// <param name="value">Text or timestamp to encode or format.</param>
    public static string FormatDate(DateTimeOffset value) =>
        value.ToString(DATE_FORMAT, CultureInfo.InvariantCulture);

    /// <summary>
    /// Formats a report timestamp with minute precision or a missing-value marker.
    /// </summary>
    /// <param name="value">Text or timestamp to encode or format.</param>
    public static string FormatDateTime(DateTimeOffset value) =>
        value.ToString(DATE_TIME_FORMAT, CultureInfo.InvariantCulture);

    /// <summary>
    /// Formats a report timestamp with minute precision or a missing-value marker.
    /// </summary>
    /// <param name="value">Text or timestamp to encode or format.</param>
    public static string FormatDateTime(DateTimeOffset? value) =>
        value.HasValue ? FormatDateTime(value.Value) : "-";

    /// <summary>Builds an escaped Bitbucket repository URL.</summary>
    /// <param name="workspace">
    /// Bitbucket workspace containing the repositories or members.
    /// </param>
    /// <param name="repositorySlug">Repository slug to escape in the URL.</param>
    public static string BuildRepositoryUrl(string workspace, string repositorySlug) =>
        string.Format(
            CultureInfo.InvariantCulture,
            _repositoryUrlFormat,
            Uri.EscapeDataString(workspace),
            Uri.EscapeDataString(repositorySlug));

    /// <summary>Builds an escaped Bitbucket pull request URL.</summary>
    /// <param name="workspace">
    /// Bitbucket workspace containing the repositories or members.
    /// </param>
    /// <param name="repositorySlug">Repository slug to escape in the URL.</param>
    /// <param name="pullRequestId">Pull request number within the repository.</param>
    public static string BuildPullRequestUrl(string workspace, string repositorySlug, int pullRequestId) =>
        string.Format(
            CultureInfo.InvariantCulture,
            _pullRequestUrlFormat,
            Uri.EscapeDataString(workspace),
            Uri.EscapeDataString(repositorySlug),
            pullRequestId.ToString(CultureInfo.InvariantCulture));

    /// <summary>Builds an escaped Bitbucket commit URL.</summary>
    /// <param name="workspace">
    /// Bitbucket workspace containing the repositories or members.
    /// </param>
    /// <param name="repositorySlug">Repository slug to escape in the URL.</param>
    /// <param name="commitHash">Commit revision to display or link.</param>
    public static string BuildCommitUrl(string workspace, string repositorySlug, string commitHash) =>
        string.Format(
            CultureInfo.InvariantCulture,
            _commitUrlFormat,
            Uri.EscapeDataString(workspace),
            Uri.EscapeDataString(repositorySlug),
            Uri.EscapeDataString(commitHash));

    /// <summary>Limits a commit hash to the prefix displayed in reports.</summary>
    /// <param name="commitHash">Commit revision to display or link.</param>
    public static string ShortCommitHash(string commitHash) =>
        commitHash.Length <= SHORT_COMMIT_HASH_LENGTH
            ? commitHash
            : commitHash[..SHORT_COMMIT_HASH_LENGTH];

    /// <summary>
    /// Normalizes a commit message to trimmed, single-line report text.
    /// </summary>
    /// <param name="message">Commit message to normalize for display.</param>
    public static string TrimCommitMessage(string message) =>
        message
            .Replace("\r", " ", StringComparison.Ordinal)
            .Replace("\n", " ", StringComparison.Ordinal)
            .Trim();

    private const string DATE_FORMAT = "yyyy-MM-dd";

    private const string DATE_TIME_FORMAT = "yyyy-MM-dd HH:mm";

    private static readonly CompositeFormat _repositoryUrlFormat = CompositeFormat.Parse("https://bitbucket.org/{0}/{1}/");

    private static readonly CompositeFormat _pullRequestUrlFormat = CompositeFormat.Parse("https://bitbucket.org/{0}/{1}/pull-requests/{2}");

    private static readonly CompositeFormat _commitUrlFormat = CompositeFormat.Parse("https://bitbucket.org/{0}/{1}/commits/{2}");

    private const int SHORT_COMMIT_HASH_LENGTH = 12;
}
