using System.Runtime.ExceptionServices;

using BBDevPulse.Models;

namespace BBDevPulse.Logic;

// Owns repository scheduling and drains all started work before returning.
/// <summary>
/// Schedules repository analysis and drains started work before completion.
/// </summary>
internal sealed class RepositoryAnalysisCoordinator
{
    /// <summary>
    /// Creates a scheduler with the supplied repository concurrency limit.
    /// </summary>
    /// <param name="concurrency">Maximum simultaneous repository analyses.</param>
    public RepositoryAnalysisCoordinator(int concurrency)
    {
        _concurrency = concurrency;
    }
    /// <summary>
    /// Analyzes repositories with bounded concurrency, progress reporting and
    /// cancellation.
    /// </summary>
    /// <param name="repositories">Repositories selected for analysis.</param>
    /// <param name="analyze">Operation that analyzes a repository.</param>
    /// <param name="progress">Callback receiving repository scheduling progress.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task RunAsync(IReadOnlyList<Repository> repositories,
        Func<Repository, CancellationToken, Task> analyze, Action<RepositoryAnalysisProgress> progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(repositories);
        ArgumentNullException.ThrowIfNull(analyze);
        ArgumentNullException.ThrowIfNull(progress);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(_concurrency);
        using var semaphore = new SemaphoreSlim(_concurrency, _concurrency);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var tasks = new List<Task>(repositories.Count);
        var sync = new object();
        var completed = 0;
        var active = 0;
        Exception? firstError = null;
        Exception? sourceError = null;

        void RecordError(Exception error)
        {
            Interlocked.CompareExchange(ref firstError, error, null);
            stop.Cancel();
        }

        void Notify(string? repository, bool start)
        {
            lock (sync)
            {
                if (start)
                {
                    active++;
                }
                else
                {
                    completed++;
                    active--;
                }
                progress(new RepositoryAnalysisProgress(repository, completed, active, repositories.Count));
            }
        }

        async Task ExecuteAsync(Repository repository)
        {
            try
            {
                await analyze(repository, stop.Token).ConfigureAwait(false);
            }
            catch (Exception exception) when (!stop.IsCancellationRequested)
            {
                RecordError(exception);
                throw;
            }
            finally
            {
                try
                {
                    Notify(null, false);
                }
                catch (Exception exception)
                {
                    RecordError(exception);
                }
                finally
                {
                    semaphore.Release();
                }
            }
        }

        try
        {
            foreach (var repository in repositories)
            {
                await semaphore.WaitAsync(stop.Token).ConfigureAwait(false);
                try
                {
                    Notify(repository.DisplayName, true);
                }
                catch
                {
                    semaphore.Release();
                    throw;
                }
                tasks.Add(ExecuteAsync(repository));
            }
        }
        catch (Exception exception)
        {
            sourceError = exception is OperationCanceledException &&
                !cancellationToken.IsCancellationRequested && firstError is not null ? firstError : exception;
            await stop.CancelAsync().ConfigureAwait(false);
        }
        finally
        {
            try
            {
                await Task.WhenAll(tasks).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                sourceError ??= firstError ?? exception;
            }
        }
        sourceError ??= firstError;
        if (sourceError is not null)
        {
            ExceptionDispatchInfo.Capture(sourceError).Throw();
        }
        cancellationToken.ThrowIfCancellationRequested();
    }
    private readonly int _concurrency;
}
