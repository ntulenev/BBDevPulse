using BBDevPulse.Models;

namespace BBDevPulse.Logic;

/// <summary>Loads the embedded synthetic people data for demonstration reports.</summary>
internal static class DemoPeopleCsv
{
    /// <summary>Reads demo people metadata from the embedded CSV resource.</summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public static async Task<Dictionary<DisplayName, PersonCsvRow>> LoadAsync(CancellationToken cancellationToken)
    {
        await using var stream = typeof(DemoPeopleCsv).Assembly.GetManifestResourceStream("BBDevPulse.Demo.people.csv")
            ?? throw new InvalidOperationException("The built-in demo people CSV is missing.");
        return await PeopleCsvProvider.ReadPeopleAsync(stream, cancellationToken).ConfigureAwait(false);
    }
}
