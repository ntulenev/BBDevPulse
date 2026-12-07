using System.Globalization;
using System.Text;

namespace BBDevPulse.Configuration;

/// <summary>
/// Resolves report filenames with a team prefix and local generation date.
/// </summary>
internal static class ReportOutputPath
{
    /// <summary>
    /// Resolves the report destination using a team prefix and local generation date.
    /// </summary>
    /// <param name="configuredPath">Optional configured report destination.</param>
    /// <param name="defaultPath">Fallback destination when no path is configured.</param>
    /// <param name="extension">Default extension for a destination without one.</param>
    /// <param name="teamFilter">
    /// Optional selected team used to prefix the report filename.
    /// </param>
    public static string Resolve(string? configuredPath, string defaultPath, string extension, string? teamFilter)
    {
        var candidatePath = string.IsNullOrWhiteSpace(configuredPath) ? defaultPath : configuredPath.Trim();
        var absolutePath = Path.GetFullPath(candidatePath);
        var directory = Path.GetDirectoryName(absolutePath)!;
        var fileExtension = Path.GetExtension(absolutePath);
        if (string.IsNullOrWhiteSpace(fileExtension))
        {
            fileExtension = extension;
        }

        var fileName = Path.GetFileNameWithoutExtension(absolutePath);
        var teamSlug = Slugify(teamFilter);
        if (teamSlug.Length > 0)
        {
            fileName = teamSlug + "-" + fileName;
        }

        var dateSuffix = DateTime.Now.ToString(GENERATION_DATE_FORMAT, CultureInfo.InvariantCulture);
        return Path.Combine(directory, fileName + "_" + dateSuffix + fileExtension);
    }

    private static string Slugify(string? team)
    {
        if (string.IsNullOrWhiteSpace(team))
        {
            return string.Empty;
        }

        var builder = new StringBuilder();
        var separatorPending = false;
        foreach (var character in team.Trim().Normalize(NormalizationForm.FormC))
        {
            if (char.IsLetterOrDigit(character))
            {
                if (separatorPending && builder.Length > 0)
                {
                    _ = builder.Append(TEAM_WORD_SEPARATOR);
                }

                _ = builder.Append(char.ToLowerInvariant(character));
                separatorPending = false;
            }
            else
            {
                separatorPending = true;
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    private const string GENERATION_DATE_FORMAT = "dd_MM_yyyy";

    private const char TEAM_WORD_SEPARATOR = '-';
}
