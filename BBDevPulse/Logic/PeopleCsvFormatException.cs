namespace BBDevPulse.Logic;

/// <summary>Indicates an invalid people CSV input.</summary>
internal sealed class PeopleCsvFormatException : FormatException
{
    /// <summary>Creates an exception describing invalid people metadata.</summary>
    /// <param name="message">Explanation of the invalid CSV format.</param>
    public PeopleCsvFormatException(string message) : base(message)
    {
    }
}
