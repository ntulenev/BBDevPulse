namespace BBDevPulse.CsvUuidLookup;

/// <summary>A source CSV line and its parsed columns.</summary>
/// <param name="Line">One-based source line number.</param>
/// <param name="Fields">CSV columns in source order.</param>
internal sealed record CsvRow(int Line, string[] Fields);
/// <summary>
/// A row that needs manual identity resolution before report generation.
/// </summary>
/// <param name="Line">One-based source line number.</param>
/// <param name="Name">Display name associated with the row or member.</param>
/// <param name="Message">Explanation of the issue requiring manual review.</param>
internal sealed record CsvIssue(int Line, string Name, string Message);
/// <summary>
/// Resolved CSV output with unresolved rows and the number of filled UUIDs.
/// </summary>
/// <param name="Lines">CSV lines with safely resolved UUIDs.</param>
/// <param name="Issues">Rows requiring manual resolution.</param>
/// <param name="Filled">Number of previously empty UUID fields filled.</param>
internal sealed record CsvResult(IReadOnlyList<string> Lines, IReadOnlyList<CsvIssue> Issues, int Filled);

/// <summary>
/// Matches CSV names to unambiguous workspace identities without overwriting existing
/// UUIDs.
/// </summary>
internal static class CsvResolver
{

    /// <summary>
    /// Resolves missing UUIDs while preserving source rows and reporting conflicting
    /// identities.
    /// </summary>
    /// <param name="lines">Source CSV lines to resolve.</param>
    /// <param name="members">Workspace identities used for name matching.</param>
    public static CsvResult Resolve(IReadOnlyList<string> lines, IReadOnlyList<WorkspaceMember> members)
    {
        var rows = new List<CsvRow>();
        for (var i = 0; i < lines.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i]))
            {
                continue;
            }

            var trimmed = lines[i].Trim();
            if (i == 0 && (trimmed.Equals(HEADER, StringComparison.OrdinalIgnoreCase) ||
                           trimmed.Equals(HEADER + ";UUID", StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var fields = lines[i].Split(FIELD_SEPARATOR);
            if ((fields.Length != BASE_COLUMN_COUNT && fields.Length != UUID_COLUMN_COUNT) || string.IsNullOrWhiteSpace(fields[0]))
            {
                throw new InvalidDataException($"Invalid CSV at line {i + 1}: expected Name;Grade;Department with an optional UUID.");
            }

            rows.Add(new CsvRow(i + 1, fields));
        }

        var byName = members.GroupBy(member => member.Name.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.ToArray(), StringComparer.OrdinalIgnoreCase);
        var proposed = new Dictionary<int, string>();
        var issues = new List<CsvIssue>();
        foreach (var row in rows)
        {
            if (row.Fields.Length == UUID_COLUMN_COUNT && !string.IsNullOrWhiteSpace(row.Fields[UUID_COLUMN_INDEX]))
            {
                continue;
            }

            var name = row.Fields[0].Trim();
            if (!byName.TryGetValue(name, out var matches))
            {
                issues.Add(new CsvIssue(row.Line, name, "no workspace member with this display name"));
                continue;
            }
            var ids = matches.Where(member => member.Uuid is not null)
                .GroupBy(member => Normalize(member.Uuid!), StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First().Uuid!).ToArray();
            if (matches.Any(member => member.Uuid is null) || ids.Length != 1 || Normalize(ids[0]).Length == 0)
            {
                issues.Add(new CsvIssue(row.Line, name, $"ambiguous or missing UUID in Bitbucket ({matches.Length} matching member entries: {string.Join(", ", ids)})"));
                continue;
            }
            proposed.Add(row.Line, ids[0]);
        }
        var uses = rows.Select(row => (row, uuid: row.Fields.Length == UUID_COLUMN_COUNT && !string.IsNullOrWhiteSpace(row.Fields[UUID_COLUMN_INDEX])
                ? row.Fields[UUID_COLUMN_INDEX] : proposed.GetValueOrDefault(row.Line)))
            .Where(item => !string.IsNullOrWhiteSpace(item.uuid))
            .GroupBy(item => Normalize(item.uuid!), StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Key.Length == 0 || group.Count() > 1);
        foreach (var group in uses)
        {
            foreach (var item in group)
            {
                proposed.Remove(item.row.Line);
                issues.Add(new CsvIssue(item.row.Line, item.row.Fields[0].Trim(),
                    $"UUID is empty or would be duplicated in CSV (lines {string.Join(", ", group.Select(x => x.row.Line))})"));
            }
        }
        var output = lines.ToArray();
        if (output.Length > 0 && output[0].Trim().Equals(HEADER, StringComparison.OrdinalIgnoreCase))
        {
            output[0] += ";UUID";
        }

        foreach (var row in rows)
        {
            var uuid = row.Fields.Length == UUID_COLUMN_COUNT ? row.Fields[UUID_COLUMN_INDEX] : "";
            if (proposed.TryGetValue(row.Line, out var found))
            {
                uuid = found;
            }

            output[row.Line - 1] = string.Join(FIELD_SEPARATOR, row.Fields.Take(BASE_COLUMN_COUNT)) + FIELD_SEPARATOR + uuid;
        }
        return new CsvResult(output, issues.OrderBy(issue => issue.Line).ToArray(), proposed.Count);
    }

    private static string Normalize(string uuid) => uuid.Trim().Trim(UUID_OPEN_BRACE, UUID_CLOSE_BRACE);
    private const string HEADER = "Name;Grade;Department";

    private const char FIELD_SEPARATOR = ';';

    private const int BASE_COLUMN_COUNT = 3;
    private const int UUID_COLUMN_INDEX = BASE_COLUMN_COUNT;

    private const int UUID_COLUMN_COUNT = BASE_COLUMN_COUNT + 1;

    private const char UUID_OPEN_BRACE = '{';

    private const char UUID_CLOSE_BRACE = '}';
}
