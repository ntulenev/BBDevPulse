using BBDevPulse.Models;

namespace BBDevPulse.Logic;

/// <summary>Builds team choices from departments in people metadata.</summary>
internal static class TeamFilterCatalog
{
    /// <summary>
    /// Groups people by department and orders the resulting team and member choices.
    /// </summary>
    /// <param name="peopleByName">People metadata indexed by display name.</param>
    public static List<TeamFilterOption> Create(IReadOnlyDictionary<DisplayName, PersonCsvRow> peopleByName) =>
        peopleByName
            .SelectMany(static entry => entry.Value.Rows.Select(row => (entry.Key, Value: row)))
            .Where(static entry => !string.IsNullOrWhiteSpace(entry.Value.Department) &&
                !string.Equals(entry.Value.Department.Trim(), DeveloperStats.NOT_AVAILABLE, StringComparison.OrdinalIgnoreCase))
            .GroupBy(static entry => entry.Value.Department.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(static group => new TeamFilterOption(
                group.Key,
                group.Select(static entry => new TeamMember(entry.Key.Value, entry.Value.Grade))
                    .OrderBy(static member => member.Name, StringComparer.OrdinalIgnoreCase)
                    .ToList()))
            .OrderBy(static team => team.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
}
