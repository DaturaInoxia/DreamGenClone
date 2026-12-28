using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// HUSBAND-KNOWLEDGE (2026-11-23, THEME-MODEL §2b): the acceptance ladder. He does not jump from "he does not know" to
/// "he arranges it"; he moves along seven steps, and how far he can go is capped by what kind of man he is.
/// <code>
/// unaware(0) -> suspects(15) -> knows-shocked(30) -> tolerates(50) -> accepts(65) -> encourages(80) -> arranges(95)
/// </code>
/// <para>
/// <b>What moves him.</b> Evidence, and only evidence:
/// <list type="bullet">
/// <item>a NEAR MISS or a hidden sighting — <c>noticed</c>, <c>suspected</c>, <c>watched</c> or <c>hides-knows</c>
/// (husband → wife) — moves him one step (+15) and never past <see cref="Suspects"/> on its own;</item>
/// <item>a DISCOVERY — <c>evidence-found</c> or <c>discovered</c> (husband → wife) — moves him two steps (+30), so a
/// confrontation can carry him from unaware to knows-shocked in the beat the evidence lands;</item>
/// <item>once he KNOWS (>= <see cref="KnowsShocked"/>), each further beat the evidence still stands adds
/// <see cref="TolerancePerBeat"/> (5) — the slow erosion of shock into tolerance, tolerance into acceptance. It stops at
/// his cap.</item>
/// </list>
/// </para>
/// <para>
/// <b>The cap is his disposition.</b> <see cref="CapFor"/>: jealousy >= 70 stops him at <see cref="Suspects"/> (24);
/// jealousy 40..69 at knows-shocked (44); jealousy 20..39 at tolerates (64); below that, a compersive man (>= 40) can reach
/// <see cref="Arranges"/> (100) and a non-compersive one stops at accepts (79). A jealous husband therefore cannot be
/// talked into an arrangement by evidence alone, and a compersive one can travel the whole ladder — the model's
/// "jealousy stops him early; compersion lets him go far".
/// </para>
/// <para>
/// <b>What it writes.</b> The ladder is a dimension (<c>disposition.acceptance</c>, effect-only, genesis seeds 0) plus
/// three facts, each with a consumer outside this class:
/// <list type="bullet">
/// <item><c>accepted{a: husband, b: wife}</c> when he reaches accepts — read by the facilitator act
/// <c>facilitate.arrange-to-watch</c> (an alternative to his voyeurism floor);</item>
/// <item><c>hides-knows{a: husband, b: wife}</c> when he reaches knows-shocked and his discretion (or jealousy) makes him
/// conceal it — read by the exhibitionism variant <c>display.pretends</c> (he sees, gives no sign);</item>
/// <item><c>knows-she-does-not{a: husband, b: wife}</c> when he reaches knows-shocked without concealment and she has not
/// been told — read by the exhibitionism variant <c>display.knows-she-does-not</c> (she performs for an audience of one
/// she does not know is there).</item>
/// </list>
/// The <c>watched</c> fact (written by the display variants when he sees unseen) is an INPUT here: that is the fact's
/// consumer outside its writer.
/// </para>
/// </summary>
public static class HusbandAcceptance
{
    /// <summary>The effect-only dimension the ladder is stored in (0-100, genesis seeds 0).</summary>
    public const string Dimension = "disposition.acceptance";

    /// <summary>The fact that says he watched and she did not know (written by the display variants).</summary>
    public const string WatchedFactType = "watched";

    /// <summary>The coupling fact: he knows, and she does not know he knows.</summary>
    public const string CouplingFactType = "knows-she-does-not";

    /// <summary>The tolerance step: he has accepted it.</summary>
    public const string AcceptedFactType = "accepted";

    /// <summary>The reused pretence fact: he knows and actively conceals it.</summary>
    public const string HidesKnowsFactType = "hides-knows";

    /// <summary>The reused disclosure fact: she has been told he wants it, so she knows he knows.</summary>
    public const string EncouragementKnownFactType = "encouragement-known";

    // The seven steps, as 0-100 numbers. The bands are what BandOf names and the journal prints.
    public const decimal Unaware = 0m;
    public const decimal Suspects = 15m;
    public const decimal KnowsShocked = 30m;
    public const decimal Tolerates = 50m;
    public const decimal Accepts = 65m;
    public const decimal Encourages = 80m;
    public const decimal Arranges = 95m;

    /// <summary>One near miss moves him one step.</summary>
    public const decimal NearMissMove = 15m;

    /// <summary>A discovery can move him two steps (the model's "a confrontation moves him several").</summary>
    public const decimal DiscoveryMove = 30m;

    /// <summary>The slow tolerance drift per beat while the evidence stands and he already knows.</summary>
    public const decimal TolerancePerBeat = 5m;

    /// <summary>The threshold at which his concealment becomes the "pretends" variant rather than passive ignorance.</summary>
    public const decimal ConcealmentDiscretion = 50m;

    /// <summary>The jealousy at which a husband hides what he knows rather than letting it show.</summary>
    public const decimal ConcealmentJealousy = 40m;

    /// <summary>The band name of one ladder value (the seven-step string the journal and the report use).</summary>
    public static string BandOf(decimal value)
    {
        if (value >= Arranges)
        {
            return "arranges";
        }

        if (value >= Encourages)
        {
            return "encourages";
        }

        if (value >= Accepts)
        {
            return "accepts";
        }

        if (value >= Tolerates)
        {
            return "tolerates";
        }

        if (value >= KnowsShocked)
        {
            return "knows-shocked";
        }

        return value >= Suspects ? "suspects" : "unaware";
    }

    /// <summary>
    /// How far this husband's disposition lets him climb. Reported exactly in the decisions record; the numbers are the
    /// band ceilings of <see cref="BandOf"/>, so a cap can never sit inside a band it does not name.
    /// </summary>
    public static decimal CapFor(decimal jealousy, decimal compersion)
    {
        if (jealousy >= 70m)
        {
            return 24m; // stops at suspects
        }

        if (jealousy >= 40m)
        {
            return 44m; // stops at knows-shocked
        }

        if (jealousy >= 20m)
        {
            return 64m; // stops at tolerates
        }

        if (compersion >= 40m)
        {
            return 100m; // arranges
        }

        return 79m; // accepts
    }

    /// <summary>
    /// The evidence reading of a fact list: <see cref="KnowsShocked"/> when a discovery is present, <see cref="Suspects"/>
    /// when only a near miss / hidden sighting is, 0 when nothing is. This is where <c>watched</c> is consumed.
    /// <para>
    /// D-592 (2026-12-27): general <c>noticed</c> signs raise awareness only and never move acceptance; only a
    /// discovery-linked <c>noticed</c> (<c>source == 'discovery'</c> with an <c>observationId</c> matching a committed
    /// <c>observed-interaction</c> for this husband and wife) qualifies. Similarly, ungrounded prose-extracted
    /// <c>suspected</c> facts do not move acceptance; engine-authored suspicion (<c>AffairSuspicion</c> / planned
    /// effects) still qualifies.
    /// </para>
    /// </summary>
    public static decimal EvidenceRung(IEnumerable<Fact> facts, string husbandId, string wifeId)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var list = facts is IReadOnlyList<Fact> ready ? ready : facts.ToList();
        return EvidenceRung(list, husbandId, wifeId, ObservationIdsFor(list, husbandId, wifeId));
    }

    public static decimal EvidenceRung(
        IEnumerable<Fact> facts,
        string husbandId,
        string wifeId,
        IReadOnlySet<string> validObservationIds)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(validObservationIds);

        var nearMiss = false;
        var discovery = false;
        foreach (var fact in facts)
        {
            if (!NamesPair(fact, husbandId, wifeId))
            {
                continue;
            }

            switch (fact.FactTypeId)
            {
                case "evidence-found":
                case "discovered":
                    discovery = true;
                    break;
                case "noticed":
                    if (IsVerifiedDiscoveryNotice(fact, validObservationIds))
                    {
                        nearMiss = true;
                    }

                    break;
                case "suspected":
                    if (string.Equals(fact.Provenance, StateCommitter.Provenance, StringComparison.Ordinal))
                    {
                        nearMiss = true;
                    }

                    break;
                case WatchedFactType:
                case HidesKnowsFactType:
                    nearMiss = true;
                    break;
            }
        }

        if (discovery)
        {
            return KnowsShocked;
        }

        if (nearMiss)
        {
            return Suspects;
        }

        return 0m;
    }

    public static IReadOnlySet<string> ObservationIdsFor(
        IEnumerable<Fact> facts,
        string husbandId,
        string wifeId)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var fact in facts)
        {
            if (fact.Truth
                && string.Equals(fact.FactTypeId, DiscoveryObservation.FactTypeId, StringComparison.Ordinal)
                && fact.Args.TryGetValue("a", out var rawA)
                && rawA is string a
                && string.Equals(a, husbandId, StringComparison.Ordinal)
                && fact.Args.TryGetValue("b", out var rawB)
                && rawB is string b
                && string.Equals(b, wifeId, StringComparison.Ordinal))
            {
                ids.Add(fact.FactId);
            }
        }

        return ids;
    }

    private static bool IsVerifiedDiscoveryNotice(Fact fact, IReadOnlySet<string> validObservationIds)
        => fact.Truth
            && fact.Args.TryGetValue("source", out var rawSource)
            && rawSource is string source
            && string.Equals(source, DiscoveryGround.DiscoverySourceValue, StringComparison.Ordinal)
            && fact.Args.TryGetValue("observationId", out var rawObsId)
            && rawObsId is string observationId
            && !string.IsNullOrWhiteSpace(observationId)
            && validObservationIds.Contains(observationId);

    /// <summary>
    /// One beat's ladder move. <paramref name="newEvidenceRung"/> is the reading of the facts committed THIS beat,
    /// <paramref name="priorEvidenceRung"/> the reading of the state before it: the arrival move comes from the new
    /// evidence, the tolerance drift from evidence that still stands after it.
    /// </summary>
    public static decimal Next(
        decimal current,
        decimal newEvidenceRung,
        decimal priorEvidenceRung,
        decimal jealousy,
        decimal compersion)
    {
        if (current < 0m)
        {
            current = 0m;
        }

        var cap = CapFor(jealousy, compersion);
        var after = current;
        if (newEvidenceRung >= KnowsShocked)
        {
            after += DiscoveryMove;
        }
        else if (newEvidenceRung >= Suspects)
        {
            after += NearMissMove;
        }

        // Evidence always establishes at least the rung it proves, even when the step hit the cap.
        if (newEvidenceRung > after)
        {
            after = newEvidenceRung;
        }

        // The slow erosion: once he knows, each beat the evidence stands moves him one notch toward his cap. The beat the
        // evidence ARRIVES is the shock, not the erosion, so the drift reads the prior reading.
        if (newEvidenceRung < KnowsShocked
            && priorEvidenceRung >= KnowsShocked
            && current >= KnowsShocked)
        {
            after += TolerancePerBeat;
        }

        if (after > cap)
        {
            after = cap;
        }

        return after < 0m ? 0m : after;
    }

    /// <summary>
    /// The knowledge facts one ladder crossing writes, as fact-type ids. Pure, so the rule can be asserted without a
    /// committed state. The caller writes the ids it does not already hold.
    /// </summary>
    public static IReadOnlyList<string> FactsToWrite(
        decimal after,
        bool hasHidesKnows,
        bool hasEncouragementKnown,
        bool hasAccepted,
        bool hasCoupling,
        decimal discretion,
        decimal jealousy)
    {
        var facts = new List<string>(2);
        if (after >= Accepts && !hasAccepted)
        {
            facts.Add(AcceptedFactType);
        }

        if (after < KnowsShocked || hasEncouragementKnown)
        {
            return facts;
        }

        if (hasHidesKnows)
        {
            // The "pretends" variant is already in force; the coupling fact is its alternative, never its companion.
            return facts;
        }

        if (discretion >= ConcealmentDiscretion || jealousy >= ConcealmentJealousy)
        {
            facts.Add(HidesKnowsFactType);
        }
        else if (!hasCoupling)
        {
            facts.Add(CouplingFactType);
        }

        return facts;
    }

    /// <summary>True when the fact is about exactly this husband and wife (a and b in either order).</summary>
    private static bool NamesPair(Fact fact, string husbandId, string wifeId)
    {
        if (!fact.Args.TryGetValue("a", out var a) || !fact.Args.TryGetValue("b", out var b)
            || a is not string actor || b is not string subject)
        {
            return false;
        }

        return (string.Equals(actor, husbandId, StringComparison.Ordinal)
                && string.Equals(subject, wifeId, StringComparison.Ordinal))
            || (string.Equals(actor, wifeId, StringComparison.Ordinal)
                && string.Equals(subject, husbandId, StringComparison.Ordinal));
    }
}

/// <summary>The ladder reading of one committed beat (what the journal records).</summary>
public sealed record HusbandAcceptanceReading(
    string HusbandId,
    string WifeId,
    decimal Before,
    decimal After,
    string BeforeBand,
    string AfterBand,
    decimal Cap,
    decimal NewEvidenceRung,
    decimal PriorEvidenceRung,
    IReadOnlyList<string> FactsWritten);

/// <summary>
/// The commit-stage application of the ladder: reads the plan's husband/wife bindings, the state's disposition numbers and
/// the beat's committed facts, and returns the dimension update plus any knowledge fact the crossing writes. Pure and
/// deterministic; the committer merges the update and the facts into the step's own delta, so replay reads them from the
/// journal like every other effect.
/// </summary>
public static class HusbandAcceptancePass
{
    /// <summary>The role names the pass resolves the two identities from (the pack's cast roles).</summary>
    public const string HusbandRole = "husband";
    public const string WifeRole = "wife";

    /// <summary>Runs the pass for one beat, or returns null when the beat binds no husband/wife or the pair is unknown.</summary>
    public static (HusbandAcceptanceReading Reading, IReadOnlyList<DimensionUpdate> Updates, IReadOnlyList<Fact> Facts)? Apply(
        DramaState state,
        IReadOnlyList<Fact> newFacts,
        StepPlan plan,
        int stepIndex,
        int clockMinute,
        Func<string> nextFactId)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(newFacts);
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(nextFactId);

        // The pair the ladder is about: the beat's own bindings when it staged them, otherwise the session's couple. The
        // second path is what lets the tolerance drift run on a beat that binds neither of them (the evidence is already
        // in state; the ladder is not a per-beat role reading). A state with no husband/wife couple has no ladder.
        var husbandId = Bound(plan, HusbandRole);
        var wifeId = Bound(plan, WifeRole);
        if (husbandId is null || wifeId is null)
        {
            if (!TryCouple(state, out husbandId, out wifeId))
            {
                return null;
            }
        }

        if (!state.Agents.TryGetValue(husbandId, out var husband)
            || !state.Agents.TryGetValue(wifeId, out _))
        {
            return null;
        }

        var current = Dim(husband, HusbandAcceptance.Dimension);
        var jealousy = Dim(husband, "disposition.jealousy");
        var compersion = Dim(husband, "disposition.compersion");
        var discretion = Dim(husband, "disposition.discretion");

        var allFacts = new List<Fact>(state.Facts.Count + newFacts.Count);
        allFacts.AddRange(state.Facts);
        allFacts.AddRange(newFacts);
        var validObservationIds = HusbandAcceptance.ObservationIdsFor(allFacts, husbandId, wifeId);

        var priorRung = HusbandAcceptance.EvidenceRung(state.Facts, husbandId, wifeId, validObservationIds);
        var newRung = HusbandAcceptance.EvidenceRung(newFacts, husbandId, wifeId, validObservationIds);
        var after = HusbandAcceptance.Next(current, newRung, priorRung, jealousy, compersion);
        var hasHidesKnows = Has(allFacts, HusbandAcceptance.HidesKnowsFactType, husbandId, wifeId);
        var hasEncouragementKnown = Has(allFacts, HusbandAcceptance.EncouragementKnownFactType, husbandId, wifeId);
        var hasAccepted = Has(allFacts, HusbandAcceptance.AcceptedFactType, husbandId, wifeId);
        var hasCoupling = Has(allFacts, HusbandAcceptance.CouplingFactType, husbandId, wifeId);

        var written = HusbandAcceptance.FactsToWrite(
            after,
            hasHidesKnows,
            hasEncouragementKnown,
            hasAccepted,
            hasCoupling,
            discretion,
            jealousy);

        var updates = new List<DimensionUpdate>();
        if (after != current)
        {
            updates.Add(new DimensionUpdate(
                "agent." + husbandId + "." + HusbandAcceptance.Dimension,
                current,
                after));
        }

        var facts = new List<Fact>(written.Count);
        foreach (var factType in written)
        {
            facts.Add(new Fact(
                nextFactId(),
                factType,
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = husbandId,
                    ["b"] = wifeId,
                },
                StateCommitter.Provenance,
                // Engine bookkeeping: no character perceives these in prose. `hides-knows` is the one a character could
                // display, but the variant act carries its meaning in the contract; `knows-she-does-not` and `accepted`
                // must never be rendered to her, so Backstory is the honest channel.
                FactChannels.Backstory,
                true,
                clockMinute,
                stepIndex,
                false,
                null,
                null));
        }

        var reading = new HusbandAcceptanceReading(
            husbandId,
            wifeId,
            current,
            after,
            HusbandAcceptance.BandOf(current),
            HusbandAcceptance.BandOf(after),
            HusbandAcceptance.CapFor(jealousy, compersion),
            newRung,
            priorRung,
            written);

        return (reading, updates, facts);
    }

    /// <summary>
    /// One dimension read, or a named error. The ladder starts at 0 because genesis writes it (the seed default in
    /// GenesisDraftBuilder), not because a reader substitutes a value: a state missing it was built by a caller that
    /// bypassed the seed, and guessing would hide that.
    /// </summary>
    private static decimal Dim(AgentRuntime agent, string dimension)
    {
        if (agent.Dims.TryGetValue(dimension, out var value))
        {
            return value;
        }

        throw new DramaConfigurationException(
            "DRAMA-CEL-003",
            $"agent '{agent.AgentId}' has no dimension '{dimension}', which the acceptance ladder reads. Genesis seeds "
            + "every disposition for every agent; a state missing it was built by a caller that bypassed the seed.");
    }

    private static string? Bound(StepPlan plan, string role)
        => plan.RoleBindings.TryGetValue(role, out var agentId) && !string.IsNullOrWhiteSpace(agentId) ? agentId : null;

    /// <summary>
    /// The session's husband/wife couple, when the beat did not bind them: the husband role's agent and its spouse from
    /// the committed couples. A match requires the wife role on the other side, so a stray non-marital pairing is not
    /// silently treated as the ladder's couple.
    /// </summary>
    private static bool TryCouple(DramaState state, out string husbandId, out string wifeId)
    {
        husbandId = string.Empty;
        wifeId = string.Empty;
        foreach (var pair in state.Couples)
        {
            var couple = pair.Value;
            if (state.Agents.TryGetValue(couple.A, out var a) && state.Agents.TryGetValue(couple.B, out var b))
            {
                if (string.Equals(a.Role, HusbandRole, StringComparison.Ordinal)
                    && string.Equals(b.Role, WifeRole, StringComparison.Ordinal))
                {
                    husbandId = a.AgentId;
                    wifeId = b.AgentId;
                    return true;
                }

                if (string.Equals(b.Role, HusbandRole, StringComparison.Ordinal)
                    && string.Equals(a.Role, WifeRole, StringComparison.Ordinal))
                {
                    husbandId = b.AgentId;
                    wifeId = a.AgentId;
                    return true;
                }
            }
        }

        return false;
    }

    private static bool Has(IReadOnlyList<Fact> facts, string factType, string husbandId, string wifeId)
    {
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, factType, StringComparison.Ordinal))
            {
                continue;
            }

            if (fact.Args.TryGetValue("a", out var a)
                && fact.Args.TryGetValue("b", out var b)
                && a is string actor
                && b is string subject
                && ((string.Equals(actor, husbandId, StringComparison.Ordinal)
                        && string.Equals(subject, wifeId, StringComparison.Ordinal))
                    || (string.Equals(actor, wifeId, StringComparison.Ordinal)
                        && string.Equals(subject, husbandId, StringComparison.Ordinal))))
            {
                return true;
            }
        }

        return false;
    }
}
