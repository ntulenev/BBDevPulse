namespace BBDevPulse.Abstractions;

/// <summary>
/// Wraps Bitbucket HTTP transport.
/// </summary>
internal interface IBitbucketTransport
{
    /// <summary>
    /// Sends a GET request and deserializes JSON into the requested type.
    /// </summary>
    /// <param name="url">API request URL.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task<T> GetAsync<T>(Uri url, CancellationToken cancellationToken);
}
