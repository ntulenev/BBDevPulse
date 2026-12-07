using BBDevPulse.Abstractions;
using BBDevPulse.Models;
using BBDevPulse.Transport;

namespace BBDevPulse.API;

/// <summary>
/// Creates a response reader using the configured transport and pagination policy.
/// </summary>
internal sealed class BitbucketResponseReader
{

    /// <summary>
    /// Creates a response reader using the configured transport and pagination policy.
    /// </summary>
    /// <param name="transport">Configured transport for Bitbucket requests.</param>
    /// <param name="paginatorHelper">Policy for enumerating paginated responses.</param>
    public BitbucketResponseReader(IBitbucketTransport transport, IPaginatorHelper paginatorHelper)
    {
        ArgumentNullException.ThrowIfNull(transport);
        ArgumentNullException.ThrowIfNull(paginatorHelper);
        _transport = transport;
        _paginator = paginatorHelper;
    }

    /// <summary>Reads a typed response from the supplied API URI.</summary>
    /// <param name="uri">API request URI.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public Task<T> GetAsync<T>(Uri uri, CancellationToken cancellationToken) =>
        _transport.GetAsync<T>(uri, cancellationToken);

    /// <summary>Enumerates all items from a paginated API response.</summary>
    /// <param name="firstPage">URI of the first page to enumerate.</param>
    /// <param name="onPage">
    /// Optional callback receiving each requested page number.
    /// </param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public IAsyncEnumerable<T> ReadAllAsync<T>(Uri firstPage, Action<int>? onPage, CancellationToken cancellationToken) =>
        _paginator.ReadAllAsync(firstPage, ReadPageAsync<T>, onPage, cancellationToken);

    private async Task<PaginatedResult<T>> ReadPageAsync<T>(Uri uri, CancellationToken cancellationToken)
    {
        var page = await GetAsync<PaginatedResponse<T>>(uri, cancellationToken).ConfigureAwait(false);
        var next = string.IsNullOrWhiteSpace(page.Next) ? null : new Uri(page.Next, UriKind.RelativeOrAbsolute);
        return new PaginatedResult<T>(page.Values ?? throw new InvalidDataException(
            "Bitbucket paginated response is missing the values array."), next);
    }
    private readonly IBitbucketTransport _transport;
    private readonly IPaginatorHelper _paginator;
}
