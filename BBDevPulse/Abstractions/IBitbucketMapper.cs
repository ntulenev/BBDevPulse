using System.Text.Json;

using BBDevPulse.Models;
using BBDevPulse.Transport;

namespace BBDevPulse.Abstractions;

/// <summary>
/// Maps Bitbucket DTOs into domain models.
/// </summary>
internal interface IBitbucketMapper
{
    /// <summary>
    /// Maps authenticated user payload.
    /// </summary>
    /// <param name="dto">Bitbucket response to map into the domain model.</param>
    AuthUser Map(AuthUserDto dto);

    /// <summary>
    /// Maps repository payload.
    /// </summary>
    /// <param name="dto">Bitbucket response to map into the domain model.</param>
    Repository Map(RepositoryDto dto);

    /// <summary>
    /// Maps pull request payload.
    /// </summary>
    /// <param name="dto">Bitbucket response to map into the domain model.</param>
    PullRequest Map(PullRequestDto dto);

    /// <summary>
    /// Maps pull request activity payload.
    /// </summary>
    /// <param name="activity">Activity response to map.</param>
    PullRequestActivity Map(JsonElement activity);
}
