namespace BBDevPulse.Models;

/// <summary>
/// Converts pull request size metric into a T-shirt size label.
/// </summary>
public static class PullRequestSizeClassifier
{
    /// <summary>
    /// Classifies pull request size.
    /// </summary>
    /// <param name="value">Metric value used by selected mode.</param>
    /// <param name="mode">Pull request size mode.</param>
    /// <returns>T-shirt size label.</returns>
    public static string Classify(int value, PullRequestSizeMode mode = PullRequestSizeMode.Lines)
    {
        return mode switch
        {
            PullRequestSizeMode.Lines => ClassifyByLines(value),
            PullRequestSizeMode.Files => ClassifyByFiles(value),
            _ => ClassifyByLines(value)
        };
    }

    private static string ClassifyByLines(int lineChurn)
    {
        if (lineChurn <= EXTRA_SMALL_LINE_LIMIT)
        {
            return "XS";
        }

        if (lineChurn <= SMALL_LINE_LIMIT)
        {
            return "S";
        }

        if (lineChurn <= MEDIUM_LINE_LIMIT)
        {
            return "M";
        }

        if (lineChurn <= LARGE_LINE_LIMIT)
        {
            return "L";
        }

        return "XL";
    }

    private static string ClassifyByFiles(int filesChanged)
    {
        if (filesChanged <= EXTRA_SMALL_FILE_LIMIT)
        {
            return "XS";
        }

        if (filesChanged <= SMALL_FILE_LIMIT)
        {
            return "S";
        }

        if (filesChanged <= MEDIUM_FILE_LIMIT)
        {
            return "M";
        }

        if (filesChanged <= LARGE_FILE_LIMIT)
        {
            return "L";
        }

        return "XL";
    }

    private const int EXTRA_SMALL_LINE_LIMIT = 100;

    private const int SMALL_LINE_LIMIT = 300;

    private const int MEDIUM_LINE_LIMIT = 700;

    private const int LARGE_LINE_LIMIT = 1200;

    private const int EXTRA_SMALL_FILE_LIMIT = 2;

    private const int SMALL_FILE_LIMIT = 5;

    private const int MEDIUM_FILE_LIMIT = 10;

    private const int LARGE_FILE_LIMIT = 20;
}
