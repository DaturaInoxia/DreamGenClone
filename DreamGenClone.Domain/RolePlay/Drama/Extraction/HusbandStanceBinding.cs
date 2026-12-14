using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Domain.RolePlay.Drama.Extraction;

/// <summary>
/// THE HUSBAND-STANCE FACT BELONGS TO THE HUSBAND (2026-12-11, session `6b17084d` step 5). The extraction wrote
/// <c>husband-stance {a: Dean, stance: watches}</c> for the other man; the fact type's subject is the husband, and a
/// wrong-agent record silently claims the husband watched. The extraction keeps the fact only when its <c>a</c> is the
/// bound husband; a wrong-agent one is discarded by name instead of committed.
/// </summary>
public static class HusbandStanceBinding
{
    /// <summary>The fact whose <c>a</c> is the husband by definition.</summary>
    public const string FactTypeId = "husband-stance";

    /// <summary>
    /// The facts with every <c>husband-stance</c> that names an agent other than the bound husband removed. A caller with
    /// no husband binding keeps the facts unchanged (a fixture/preview that never assembled a husband role).
    /// </summary>
    public static IReadOnlyList<ExtractedFact> KeepForTheBoundHusband(
        IReadOnlyList<ExtractedFact> facts,
        IReadOnlyDictionary<string, string> bindings,
        List<ExtractionDiscard> discards)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(discards);

        if (!bindings.TryGetValue(DramaRoles.Husband, out var husband) || string.IsNullOrWhiteSpace(husband))
        {
            return facts;
        }

        var kept = new List<ExtractedFact>(facts.Count);
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, FactTypeId, StringComparison.Ordinal)
                && fact.Args.TryGetValue("a", out var agent)
                && agent is string named
                && !string.Equals(named, husband, StringComparison.Ordinal))
            {
                discards.Add(new ExtractionDiscard(
                    null,
                    fact.AgentId,
                    fact.FactTypeId,
                    $"the {FactTypeId} fact names '{named}', not the bound husband '{husband}'. The fact type's subject "
                    + "is the husband; a wrong-agent record would claim the husband took a stance another man took, so "
                    + "the claim is discarded (the prose still stands)."));
                continue;
            }

            kept.Add(fact);
        }

        return kept;
    }
}
