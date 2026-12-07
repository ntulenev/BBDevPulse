using Microsoft.Extensions.Options;

namespace BBDevPulse.Configuration;

/// <summary>
/// Validates <see cref="BitbucketOptions"/> .
/// </summary>
internal sealed class BitbucketOptionsValidator : IValidateOptions<BitbucketOptions>
{
    /// <summary>
    /// Validates the provided options instance.
    /// </summary>
    /// <param name="name">Options name.</param>
    /// <param name="options">Options instance.</param>
    /// <returns>Validation result.</returns>
    public ValidateOptionsResult Validate(string? name, BitbucketOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.DemoMode)
        {
            return ValidateOptionsResult.Success;
        }

        var errors = new List<string>();

        try
        {
            _ = ReportCalendar.FromOptions(options);
        }
        catch (FormatException exception)
        {
            errors.Add(exception.Message);
        }

        if (options.PageLength <= 0)
        {
            errors.Add("Bitbucket:PageLength must be greater than 0.");
        }

        if (options.PullRequestConcurrency <= 0)
        {
            errors.Add("Bitbucket:PullRequestConcurrency must be greater than 0.");
        }

        if (options.RepositoryConcurrency <= 0)
        {
            errors.Add("Bitbucket:RepositoryConcurrency must be greater than 0.");
        }

        if (options.MaxRetries < 0)
        {
            errors.Add("Bitbucket:MaxRetries must be greater than or equal to 0.");
        }

        if (options.RetryDelayStepSeconds <= 0)
        {
            errors.Add("Bitbucket:RetryDelayStepSeconds must be greater than 0.");
        }

        if (options.MaxRetryDelaySeconds <= 0)
        {
            errors.Add("Bitbucket:MaxRetryDelaySeconds must be greater than 0.");
        }

        if (string.IsNullOrWhiteSpace(options.Workspace))
        {
            errors.Add("Bitbucket:Workspace is required.");
        }

        if (string.IsNullOrWhiteSpace(options.Username))
        {
            errors.Add("Bitbucket:Username is required.");
        }

        if (string.IsNullOrWhiteSpace(options.AppPassword))
        {
            errors.Add("Bitbucket:AppPassword is required.");
        }

        return errors.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(errors);
    }
}
