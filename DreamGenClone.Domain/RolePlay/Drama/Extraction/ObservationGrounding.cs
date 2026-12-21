using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Extraction;

/// <summary>
/// The deterministic guard against an OBSERVATION fact canonising an incidental physical detail (2026-11-20).
/// <para>
/// <b>The measured defect.</b> Session <c>4c4cf8b1</c> beat 7 was an empty-contract <c>wife.socialize</c> beat whose
/// prose invented "the red scrape across the knuckles … a dark bloom of bruise". The extraction reported
/// <c>noticed(Becky → Dean)</c> with that sentence as its evidence, so the injury entered the committed state as the
/// fact's evidence and the night then built a secret, an alibi and a monologue on it. Nothing had asked for an injury and
/// nothing could ever remove it: an observation fact names WHO perceived WHOM, it has no argument that can carry a
/// condition, and the pack has no state for a wound.
/// </para>
/// <para>
/// <b>The rule.</b> A Perception fact may not introduce a physical condition that is not already in committed state. An
/// observation is about state that exists: a present agent, a known fact, an action in this beat. Incidental description
/// ("the scrape of the door", "a bruise-coloured sky") stays prose and is not refused; what is refused is the CLAIM that
/// such a detail was noticed when no state carries it. A condition that an earlier committed fact's evidence already
/// names is allowed, because then it is state the observation can be about.
/// </para>
/// <para>
/// <b>Why the evidence span and not an argument.</b> The injury detail lives only in the prose, and the fact's only
/// free-text field is <see cref="ExtractedFact.EvidenceSpan"/>. Checking the span is therefore the one place the engine
/// can see the difference between "she noticed him" and "she noticed the bruise on his knuckles". The guard runs before
/// the adjudicator call, so it costs no model call and cannot be talked out of the rule by an LLM verdict.
/// </para>
/// </summary>
public static class ObservationGrounding
{
    /// <summary>
    /// The Perception fact types whose meaning is "a character perceived a sign". They name only agents, so a physical
    /// condition in their evidence is incidental unless state already carries it. <c>evidence-found</c> is included:
    /// it is the family's other way an object or a mark enters the record, and an invented one is the same defect.
    /// </summary>
    private static readonly IReadOnlySet<string> ObservationFactTypes = new HashSet<string>(StringComparer.Ordinal)
    {
        "noticed",
        "suspected",
        "hides-knows",
        "discovered",
        "evidence-found",
        // HUSBAND-KNOWLEDGE (2026-11-23): a hidden sighting is an observation too; an invented injury detail in its
        // evidence is the same defect the guard exists for.
        "watched",
        "alibi-believed",
        "alibi-doubted",
    };

    /// <summary>
    /// The physical-condition vocabulary the guard refuses when it is new. Deliberately a closed list of injury and
    /// wound words, not a general noun list: "a mark" is a legitimate sign the pack's own hint names, so a broad noun
    /// would refuse the very observation content the pack wants. "Red mark" is included because the measured invented
    /// detail was exactly a mark on the skin.
    /// </summary>
    private static readonly IReadOnlyList<string> PhysicalConditionTerms =
    [
        "abrasion",
        "bandage",
        "bandaged",
        "black eye",
        "bled",
        "bleed",
        "bleeding",
        "blister",
        "blood",
        "bruise",
        "bruised",
        "bruises",
        "burn",
        "burned",
        "burnt",
        "cut",
        "cuts",
        "fracture",
        "fractured",
        "gash",
        "injury",
        "injured",
        "laceration",
        "limp",
        "limping",
        "red mark",
        "scar",
        "scarred",
        "scars",
        "scrape",
        "scraped",
        "scrapes",
        "sling",
        "sprain",
        "sprained",
        "split lip",
        "stitches",
        "swelling",
        "swollen",
        "welt",
        "wound",
        "wounded",
    ];

    /// <summary>
    /// The first new physical-condition term the claim introduces, or null when the claim is grounded. Only an
    /// observation-class fact is checked; a fact type whose payload cannot be found is left to the parser, which
    /// already refuses unknown types.
    /// </summary>
    public static string? NewPhysicalCondition(
        ExtractedFact fact,
        IReadOnlyList<FactTypeEntry> factTypes,
        IReadOnlyList<string>? establishedDetails)
    {
        ArgumentNullException.ThrowIfNull(fact);
        ArgumentNullException.ThrowIfNull(factTypes);

        if (!ObservationFactTypes.Contains(fact.FactTypeId))
        {
            return null;
        }

        FactType? type = null;
        foreach (var entry in factTypes)
        {
            if (string.Equals(entry.Id, fact.FactTypeId, StringComparison.Ordinal))
            {
                type = entry.Payload;
                break;
            }
        }

        if (type?.OutcomeClass != OutcomeClass.Perception)
        {
            return null;
        }

        foreach (var term in PhysicalConditionTerms)
        {
            if (!ContainsPhrase(fact.EvidenceSpan, term))
            {
                continue;
            }

            if (Established(establishedDetails, term))
            {
                continue;
            }

            return term;
        }

        return null;
    }

    /// <summary>
    /// The journaled reason the claim is discarded: the fact type, the agent, the new detail, and what the prose should
    /// have done instead. It is worded like the other extraction discards so the Director panel can read it beside them.
    /// </summary>
    public static string Reason(ExtractedFact fact, string term)
    {
        ArgumentNullException.ThrowIfNull(fact);
        ArgumentException.ThrowIfNullOrWhiteSpace(term);
        return $"fact type '{fact.FactTypeId}' for agent '{fact.AgentId}' was discarded: its evidence introduces the "
            + $"physical detail '{term}', which no committed fact carries. An observation must be about state that already "
            + "exists (a present agent, a known fact, an action in this beat); an incidental description stays prose and "
            + "does not become a fact (prose-claim grounding; new physical condition).";
    }

    private static bool Established(IReadOnlyList<string>? establishedDetails, string term)
    {
        if (establishedDetails is null)
        {
            return false;
        }

        foreach (var detail in establishedDetails)
        {
            if (!string.IsNullOrWhiteSpace(detail) && ContainsPhrase(detail, term))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A whole-word (or whole-phrase) case-insensitive occurrence, the same boundary rule the verifier uses.</summary>
    private static bool ContainsPhrase(string text, string phrase)
    {
        if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(phrase))
        {
            return false;
        }

        var index = 0;
        while ((index = text.IndexOf(phrase, index, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            var beforeOk = index == 0 || !char.IsLetterOrDigit(text[index - 1]);
            var afterIndex = index + phrase.Length;
            var afterOk = afterIndex >= text.Length || !char.IsLetterOrDigit(text[afterIndex]);
            if (beforeOk && afterOk)
            {
                return true;
            }

            index += phrase.Length;
        }

        return false;
    }
}
