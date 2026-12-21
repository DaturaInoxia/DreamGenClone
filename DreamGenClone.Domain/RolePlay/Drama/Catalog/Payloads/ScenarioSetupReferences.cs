namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>
/// One reference inside a <see cref="ScenarioSetup"/> that names an agent the setup does not cast.
/// <see cref="Section"/> is the list it lives in (<c>pairs</c>, <c>couples</c>, <c>startPresence</c>),
/// <see cref="Index"/> its row, and <see cref="Field"/> the exact payload path a message can name
/// (<c>pairs[2].b</c>, <c>startPresence[3].agentId</c>).
/// </summary>
public sealed record ScenarioSetupDanglingReference(string Section, int Index, string Field, string AgentId);

/// <summary>
/// The cast cross-reference rule of B-170 DATA-MODEL 3.2: a setup's relationships, marriages and start presence are
/// about its OWN cast, so every agent they name must be a cast member.
/// <para>
/// Removing a cast row used to leave those rows behind. The setup still looked valid to the schema validator (each row
/// is well typed) and only failed much later, inside genesis (<c>GEN-011</c>), naming raw agent ids and no section — so
/// the operator who had just removed a character could not tell what to fix, and the session they had just created
/// could never start. The rule belongs to the payload, so it is stated once, here, and both the payload validator and
/// the scenario editor read it.
/// </para>
/// <para>
/// Ordinal comparison, deliberately: it is the comparison genesis uses to look a cast member up
/// (<c>GenesisDraftBuilder</c> builds its agent map with <see cref="StringComparer.Ordinal"/>), so a reference this
/// check accepts is one genesis can resolve.
/// </para>
/// </summary>
public static class ScenarioSetupReferences
{
    /// <summary>Every reference that names an agent outside <see cref="ScenarioSetup.Cast"/>, in payload order.</summary>
    public static IReadOnlyList<ScenarioSetupDanglingReference> FindDanglingReferences(ScenarioSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);

        var cast = new HashSet<string>(StringComparer.Ordinal);
        foreach (var member in setup.Cast)
        {
            if (!string.IsNullOrWhiteSpace(member.AgentId))
            {
                cast.Add(member.AgentId);
            }
        }

        var dangling = new List<ScenarioSetupDanglingReference>();
        for (var i = 0; i < setup.Pairs.Count; i++)
        {
            var pair = setup.Pairs[i];
            AddIfUncast(dangling, "pairs", i, "pairs[" + i + "].a", pair.A, cast);
            AddIfUncast(dangling, "pairs", i, "pairs[" + i + "].b", pair.B, cast);
        }

        for (var i = 0; i < setup.Couples.Count; i++)
        {
            var couple = setup.Couples[i];
            AddIfUncast(dangling, "couples", i, "couples[" + i + "].a", couple.A, cast);
            AddIfUncast(dangling, "couples", i, "couples[" + i + "].b", couple.B, cast);
        }

        for (var i = 0; i < setup.StartPresence.Count; i++)
        {
            AddIfUncast(
                dangling,
                "startPresence",
                i,
                "startPresence[" + i + "].agentId",
                setup.StartPresence[i].AgentId,
                cast);
        }

        return dangling;
    }

    /// <summary>
    /// The one-line reason a payload validator shows for <paramref name="dangling"/>: the agent named, the number of cast
    /// members it is not among, and every offending field (so a setup with several stale rows is fixed in one pass).
    /// </summary>
    public static string Describe(ScenarioSetup setup, IReadOnlyList<ScenarioSetupDanglingReference> dangling)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(dangling);
        if (dangling.Count == 0)
        {
            throw new ArgumentException("There is nothing to describe: no reference names an agent outside the cast.", nameof(dangling));
        }

        var fields = new List<string>(dangling.Count);
        foreach (var reference in dangling)
        {
            fields.Add(reference.Field + "='" + reference.AgentId + "'");
        }

        return $"names an agent that is not in the cast (the cast has {setup.Cast.Count} member(s)); "
            + "a relationship, a marriage and a start presence may only name a cast member: "
            + string.Join(", ", fields) + ".";
    }

    private static void AddIfUncast(
        List<ScenarioSetupDanglingReference> dangling,
        string section,
        int index,
        string field,
        string agentId,
        HashSet<string> cast)
    {
        if (string.IsNullOrWhiteSpace(agentId) || !cast.Contains(agentId))
        {
            dangling.Add(new ScenarioSetupDanglingReference(section, index, field, agentId));
        }
    }
}
