using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>The sole D-527 policy selection path; content availability is not policy coverage.</summary>
public sealed class EncounterPolicyResolver
{
    private readonly IReadOnlyList<EncounterPolicy> _policies;

    public EncounterPolicyResolver(IReadOnlyList<EncounterPolicy> policies, EncounterSettings settings)
    {
        ArgumentNullException.ThrowIfNull(policies);
        ArgumentNullException.ThrowIfNull(settings);
        if (settings.MaxActBudget < 1)
            throw Invalid("EngineSettings.encounter.maxActBudget must be positive.");
        foreach (var row in policies)
        {
            ValidateRow(row);
            if (row.ActBudget > settings.MaxActBudget)
                throw Invalid($"EncounterPolicy '{row.Id}' actBudget {row.ActBudget} exceeds configured encounter.maxActBudget {settings.MaxActBudget}.");
        }
        if (policies.Select(row => row.Id).Distinct(StringComparer.Ordinal).Count() != policies.Count)
            throw Invalid("EncounterPolicy contains duplicate ids.");
        _policies = policies;
    }

    public EncounterPolicy Resolve(EncounterAxes axes)
    {
        var matches = _policies.Where(row => row.Active && row.Match.Matches(axes)).ToList();
        if (matches.Count == 0)
            throw Invalid($"EncounterPolicy missing for '{axes}'; matched policy ids: [].");
        var priority = matches.Max(row => row.Priority);
        var highest = matches.Where(row => row.Priority == priority).ToList();
        if (highest.Count != 1)
            throw new DramaConfigurationException("DRAMA-CFG-003",
                $"EncounterPolicy ambiguous for '{axes}' at priority {priority}; matched policy ids: [{string.Join(", ", highest.Select(row => row.Id))}].");
        return highest[0];
    }

    public int ValidateCoverage()
    {
        var count = 0;
        foreach (var axes in EncounterAxes.Reachable())
        {
            try { Resolve(axes); }
            catch (DramaConfigurationException error)
            {
                throw new DramaConfigurationException(error.Code, $"V-015: {error.Message}");
            }
            count++;
        }
        return count;
    }

    public static void ValidateRow(EncounterPolicy row)
    {
        if (string.IsNullOrWhiteSpace(row.Id) || row.Match is null || row.ActBudget < 0
            || row.PrivacyFloor < 0m || row.PrivacyFloor > 100m
            || !Enum.IsDefined(row.Disposition) || !Enum.IsDefined(row.FinishPolicy)
            || !Enum.IsDefined(row.LocationPolicy)
            || (row.FinishAllowed && row.ActBudget < 1)
            || (row.Disposition == EncounterDisposition.RouteOrBlock && (row.ActBudget != 0 || row.FinishAllowed)))
            throw Invalid($"EncounterPolicy '{row.Id}' has invalid budget, finish, route or disposition.");
        var match = row.Match;
        Require(match.HusbandRoles, row.Id, "husbandRoles");
        Require(match.Times, row.Id, "times");
        Require(match.Origins, row.Id, "origins");
        Require(match.OtherManBands, row.Id, "otherManBands");
        foreach (var husband in match.HusbandRoles)
        foreach (var time in match.Times)
        foreach (var origin in match.Origins)
        foreach (var men in match.OtherManBands)
            _ = new EncounterAxes(match.Setting, match.Exposure, husband, time, origin, men);
    }

    private static void Require<T>(IReadOnlyList<T> values, string id, string field) where T : struct, Enum
    {
        if (values is null || values.Count == 0 || values.Distinct().Count() != values.Count
            || values.Any(value => !Enum.IsDefined(value)))
            throw Invalid($"EncounterPolicy '{id}' match.{field} requires distinct, valid values.");
    }

    private static DramaConfigurationException Invalid(string message) => new("DRAMA-CFG-002", message);
}
