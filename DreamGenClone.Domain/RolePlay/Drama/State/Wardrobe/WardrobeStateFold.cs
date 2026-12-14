using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.State;

/// <summary>
/// D-135 section 3.1: folds the session's garment facts into each character's current wardrobe. Pure and deterministic
/// (no I/O, no clock): it reads the fact log exactly as committed, so a journal truncation (an edit) or a replay
/// produces the same answer with no extra store, and <see cref="DramaState"/> keeps its schema and hash.
/// <para>
/// The fold is order-sensitive and that is the point: a later fact about an article replaces the earlier one. An
/// <c>garment-adjusted</c> or <c>garment-removed</c> fact for an article the state never recorded is a documented
/// absence — it changes nothing, because the fold may never invent clothing the state does not have (D-135 rule 7).
/// </para>
/// <para>
/// When <paramref name="setup"/> is supplied and a garment names a linked wardrobe <c>assetId</c>, the item's authored
/// RP prose is resolved from the session's pinned cast snapshot into <see cref="WornGarment.Description"/> so both
/// prompt surfaces can quote what the clothing actually is (D-135 section 3.5).
/// </para>
/// </summary>
public static class WardrobeStateFold
{
    /// <summary>The folded wardrobe keyed by agent id.</summary>
    public static IReadOnlyDictionary<string, CharacterWardrobe> Build(
        IReadOnlyList<Fact> facts,
        ScenarioSetup? setup = null)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var prose = ProseIndex(setup);
        var perAgent = new SortedDictionary<string, SortedDictionary<string, WornGarment>>(StringComparer.Ordinal);

        foreach (var fact in facts)
        {
            if (!GarmentFactTypes.IsGarmentFact(fact.FactTypeId))
            {
                continue;
            }

            if (!TryText(fact, "agent", out var agentId) || !TryText(fact, "article", out var article))
            {
                continue;
            }

            if (!perAgent.TryGetValue(agentId, out var articles))
            {
                articles = new SortedDictionary<string, WornGarment>(StringComparer.Ordinal);
                perAgent[agentId] = articles;
            }

            switch (fact.FactTypeId)
            {
                case GarmentFactTypes.Worn:
                    SetWorn(articles, fact, agentId, article, Text(fact, "detail"), prose);
                    break;

                case GarmentFactTypes.Changed:
                    SetWorn(
                        articles,
                        fact,
                        agentId,
                        article,
                        Text(fact, "over"),
                        prose,
                        state: GarmentWearState.ChangedOver);
                    break;

                case GarmentFactTypes.Adjusted:
                    if (articles.TryGetValue(article, out var worn) && worn.IsActive)
                    {
                        articles[article] = worn with
                        {
                            State = GarmentWearState.Adjusted,
                            Detail = Text(fact, "detail"),
                            SinceStep = fact.StepIndex,
                            EvidenceSpan = fact.EvidenceSpan,
                        };
                    }

                    break;

                case GarmentFactTypes.Removed:
                    if (articles.TryGetValue(article, out var removed) && removed.IsActive)
                    {
                        // A REMOVED ARTICLE HAS NO CURRENT FIT (2026-12-08, session ad34b608 step 13): the adjusted detail
                        // ("shoved up around her waist", "pulled to one side") described the garment ON her; once it is
                        // off that detail is a stale worn state. Keeping it printed "dress — Evening Dress (shoved up
                        // around her waist) [taken off]" in the writer prompt, and the writer re-used "shoved up" as
                        // her current dress, which the verifier correctly rejected as a Removed-shown-worn regression
                        // three attempts in a row. The removal clears the detail; the record keeps the garment and the
                        // taken-off state.
                        articles[article] = removed with
                        {
                            State = GarmentWearState.Removed,
                            Detail = null,
                            SinceStep = fact.StepIndex,
                            EvidenceSpan = fact.EvidenceSpan,
                        };
                    }

                    break;
            }
        }

        var result = new SortedDictionary<string, CharacterWardrobe>(StringComparer.Ordinal);
        foreach (var pair in perAgent)
        {
            if (pair.Value.Count == 0)
            {
                // An adjusted/removed fact for an article the state never recorded leaves nothing behind: the fold never
                // invents clothing, so an agent with no surviving article is simply absent from the wardrobe.
                continue;
            }

            var ordered = new List<WornGarment>(pair.Value.Count);
            foreach (var article in pair.Value)
            {
                ordered.Add(article.Value);
            }

            result[pair.Key] = new CharacterWardrobe(pair.Key, ordered);
        }

        return result;
    }

    /// <summary>The fold's answer for one agent (empty when the state records no garment for them).</summary>
    public static CharacterWardrobe For(
        IReadOnlyDictionary<string, CharacterWardrobe> wardrobe,
        string agentId)
    {
        ArgumentNullException.ThrowIfNull(wardrobe);
        ArgumentNullException.ThrowIfNull(agentId);

        return wardrobe.TryGetValue(agentId, out var character)
            ? character
            : CharacterWardrobe.Empty(agentId);
    }

    private static void SetWorn(
        SortedDictionary<string, WornGarment> articles,
        Fact fact,
        string agentId,
        string article,
        string detail,
        IReadOnlyDictionary<string, string?> prose,
        GarmentWearState state = GarmentWearState.Worn)
    {
        var assetId = Text(fact, "assetId");
        var garment = Text(fact, "garment");
        if (string.IsNullOrWhiteSpace(garment))
        {
            // A worn fact without a descriptive name is unusable; no garment is invented from its absence.
            return;
        }

        // D-167 (2026-12-03): a "worn" fact for a slot the state already holds is the SAME garment continuing, so it
        // must not erase the wardrobe link. Prose that restates what a character has on ("the black one, semi-formal")
        // used to replace the record without an assetId, which dropped the item's authored RP prose from the prompt and
        // left the production studio with nothing to bind from the next step onward (observed in session 5f370443).
        // A genuinely DIFFERENT garment in that slot is garment-changed, and a changeover must name its own id.
        if (string.IsNullOrWhiteSpace(assetId)
            && state == GarmentWearState.Worn
            && articles.TryGetValue(article, out var held)
            && held.IsActive
            && !string.IsNullOrWhiteSpace(held.AssetId))
        {
            assetId = held.AssetId;
        }

        string? description = null;
        if (!string.IsNullOrWhiteSpace(assetId) && prose.TryGetValue(assetId, out var authored))
        {
            description = authored;
        }

        articles[article] = new WornGarment(
            agentId,
            article,
            garment,
            string.IsNullOrWhiteSpace(assetId) ? null : assetId,
            state,
            detail,
            fact.StepIndex,
            fact.EvidenceSpan,
            description);
    }

    private static IReadOnlyDictionary<string, string?> ProseIndex(ScenarioSetup? setup)
    {
        var index = new SortedDictionary<string, string?>(StringComparer.Ordinal);
        if (setup is null)
        {
            return index;
        }

        foreach (var member in setup.Cast)
        {
            if (member.Wardrobe is null)
            {
                continue;
            }

            foreach (var garment in member.Wardrobe.Catalogue)
            {
                if (!string.IsNullOrWhiteSpace(garment.AssetId))
                {
                    index[garment.AssetId] = garment.Prose;
                }
            }
        }

        return index;
    }

    private static bool TryText(Fact fact, string name, out string value)
    {
        value = Text(fact, name);
        return value.Length > 0;
    }

    private static string Text(Fact fact, string name)
    {
        if (!fact.Args.TryGetValue(name, out var raw) || raw is null)
        {
            return string.Empty;
        }

        if (raw is string text)
        {
            return text;
        }

        // Convert.ToString returns null only for a null value, which the guard above excludes.
        return Convert.ToString(raw, System.Globalization.CultureInfo.InvariantCulture)!;
    }
}
