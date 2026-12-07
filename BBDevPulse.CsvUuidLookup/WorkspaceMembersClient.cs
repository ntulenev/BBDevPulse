using System.Net.Http.Headers;
using System.Text.Json;

namespace BBDevPulse.CsvUuidLookup;

/// <summary>A Bitbucket workspace member's display name and optional UUID.</summary>
/// <param name="Name">Display name associated with the row or member.</param>
/// <param name="Uuid">Optional Bitbucket user UUID.</param>
internal sealed record WorkspaceMember(string Name, string? Uuid);

/// <summary>
/// Reads paginated workspace members while rejecting unsafe pagination URLs.
/// </summary>
internal sealed class WorkspaceMembersClient
{
    /// <summary>
    /// Creates a member reader using the configured authenticated HTTP client.
    /// </summary>
    /// <param name="client">HTTP client configured with Bitbucket credentials.</param>
    public WorkspaceMembersClient(HttpClient client)
    {
        ArgumentNullException.ThrowIfNull(client);
        _client = client;
    }

    /// <summary>
    /// Loads all workspace members with cancellation and pagination validation.
    /// </summary>
    /// <param name="workspace">
    /// Bitbucket workspace containing the repositories or members.
    /// </param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task<IReadOnlyList<WorkspaceMember>> GetMembersAsync(string workspace, CancellationToken cancellationToken)
    {
        var url = new Uri($"https://{API_HOST}/2.0/workspaces/{Uri.EscapeDataString(workspace)}/members?pagelen=100");
        var visited = new HashSet<string>(StringComparer.Ordinal);
        var members = new List<WorkspaceMember>();
        while (url is not null)
        {
            if (url.Scheme != Uri.UriSchemeHttps || !url.Host.Equals(API_HOST, StringComparison.OrdinalIgnoreCase) ||
                url.Port != HTTPS_PORT || !string.IsNullOrEmpty(url.UserInfo) || !visited.Add(url.AbsoluteUri))
            {
                throw new InvalidDataException("Bitbucket returned an invalid or repeated pagination URL.");
            }
            using var response = await _client.GetAsync(url, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException($"Bitbucket member request failed (HTTP {(int)response.StatusCode}). Check workspace access and token permissions.");
            }
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
            var root = document.RootElement;
            if (!root.TryGetProperty("values", out var values) || values.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidDataException("Bitbucket member response has no values array.");
            }

            foreach (var membership in values.EnumerateArray())
            {
                if (!membership.TryGetProperty("user", out var user) || user.ValueKind != JsonValueKind.Object ||
                    !user.TryGetProperty("display_name", out var name) || name.ValueKind != JsonValueKind.String ||
                    string.IsNullOrWhiteSpace(name.GetString()))
                {
                    throw new InvalidDataException("Bitbucket returned a member without a display name; name matching would be unsafe.");
                }

                string? uuid = null;
                if (user.TryGetProperty("uuid", out var id) && id.ValueKind == JsonValueKind.String)
                {
                    uuid = id.GetString();
                }

                members.Add(new WorkspaceMember(name.GetString()!.Trim(), string.IsNullOrWhiteSpace(uuid) ? null : uuid.Trim()));
            }
            if (!root.TryGetProperty("next", out var next) || next.ValueKind == JsonValueKind.Null)
            {
                url = null;
            }
            else if (next.ValueKind != JsonValueKind.String || !Uri.TryCreate(next.GetString(), UriKind.Absolute, out url))
            {
                throw new InvalidDataException("Bitbucket returned an invalid pagination URL.");
            }
        }
        return members;
    }
    private const string API_HOST = "api.bitbucket.org";

    private const int HTTPS_PORT = 443;
    private readonly HttpClient _client;
}
