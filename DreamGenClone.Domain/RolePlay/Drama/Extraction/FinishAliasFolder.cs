using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;

namespace DreamGenClone.Domain.RolePlay.Drama.Extraction;

/// <summary>One legacy event fact the fold consumed, and what it became (decision 8, §D.4).</summary>
public sealed record FoldedAlias(string AliasFactTypeId, string AgentId, string Detail);

/// <summary>One extracted <c>finish</c> the beat's own plan owns, so it is not committed a second time.</summary>
public sealed record SupersededFinish(ExtractedFact Fact, string Reason);

/// <summary>The result of one fold: the facts that survive to reconciliation, and what the fold consumed.</summary>
/// <param name="Facts">The facts that reach reconciliation (a kept alias is one of them).</param>
/// <param name="Folded">The aliases folded into a same-finisher finish (not committed separately).</param>
/// <param name="Superseded">The prose finishes the beat's plan owns (not committed).</param>
/// <param name="Kept">The aliases KEPT as their own record because no finish of the same finisher exists on this beat
/// (ruling A, 2026-12-06: a release the page shows is recorded, even when its finisher is not the beat's planned finish).</param>
public sealed record FinishAliasFoldResult(
    IReadOnlyList<ExtractedFact> Facts,
    IReadOnlyList<FoldedAlias> Folded,
    IReadOnlyList<SupersededFinish> Superseded,
    IReadOnlyList<FoldedAlias>? Kept = null);

/// <summary>
/// FINISH-SYSTEM-DESIGN decision 8 / §D.4, S1b: the five legacy event types that duplicate a finish are **extractor
/// aliases**. They stay in the pack; when prose names one and a finish by the SAME finisher exists on the beat, the
/// extractor folds it into the <c>finish</c> fact's args and does not commit the alias (one release commits one fact).
/// RULING A (operator, 2026-12-06): a release the page shows is RECORDED. When no finish by the same finisher exists —
/// e.g. the wife's orgasm on a beat whose plan writes his finish — the alias is KEPT as its own non-terminal fact. It
/// may not invent a <c>place</c>/<c>act</c>; it commits with the args the prose gave.
/// <para>
/// <b>One place.</b> The whole map is the table in this class, and the orchestrator calls <see cref="Fold"/> once, before
/// the reconciler, so no folded alias can reach the commit boundary and the "addition is a deviation, effects apply" rule
/// never has a legacy event fact to apply. A FOLDED alias's own effects are deliberately not applied: the finish's effects
/// are empty and the state moves live on the storylet variant, so applying an alias's delta would record one release
/// twice. A KEPT alias (ruling A) commits as its own non-terminal fact, so its own effect applies — it is the only record
/// of that release, and the plan's finish is a different event.
/// </para>
/// <para>
/// <b>Who wins, deterministically.</b> A step is either a FINISH BEAT (its storylet's own effects write a
/// <c>finish</c> for the bound pair — see <see cref="PlannedFactPairs"/>) or it is not.
/// </para>
/// <list type="bullet">
/// <item><b>A finish beat.</b> The storylet's finish wins for ITS finisher. An extracted <c>finish</c> of that step is
/// SUPERSEDED and not committed (<see cref="SupersededFinish"/>); an alias by the SAME finisher is folded into the
/// planned fact's event and dropped. An alias by a DIFFERENT finisher is KEPT as its own record (ruling A).</item>
/// <item><b>Any other beat.</b> The extraction's own <c>finish</c> (if it emitted one) is the event; each alias of the
/// same direction merges into it — <c>cum-on-face</c> contributes <c>place: 'On Face'</c> with its direction swapped
/// (its <c>a</c> is the RECIPIENT, the finish convention's <c>a</c> is the finisher). An alias with no same-finisher
/// finish to fold into is **KEPT as its own record**, not dropped: inventing a <c>place</c>/<c>act</c> for it is the
/// defect the S1 render exposed, but the release still happened and is recorded.</item>
/// </list>
/// Pure: no clock, no randomness, no I/O; the input order is the output order for everything that survives.
/// </summary>
public static class FinishAliasFolder
{
    public const string FinishFactType = "finish";

    /// <summary>The five legacy types decision 8 makes aliases. They are never committed.</summary>
    public static readonly IReadOnlySet<string> AliasFactTypes = new HashSet<string>(StringComparer.Ordinal)
    {
        "wife-orgasm",
        "orgasm",
        "sexual-release",
        "cum-on-face",
        "encounter-completed",
    };

    /// <summary>The journaled code a superseded extracted finish carries: the beat's own finish won.</summary>
    public const string SupersededByPlanCode = "DRAMA-EXT-011";

    /// <summary>
    /// S3, the prose/fact seam (SCENE-FRAMING DESIGN F.3, the S1 prose/fact seam carried): a finish beat's contract admits
    /// ALTERNATIVE landing places in prose ("It ends across her thighs; it may instead end across her stomach, or across
    /// her pussy, or away from her body"). When the prose lands one of them, the plan's fact still records the primary
    /// (the plan is the authority, S1b-11), and this note says so: it names both places and whether the prose's place was
    /// an ADMITTED alternative in the beat's own location clause or a deviation the contract did not name. The note is
    /// journaled as a <c>ProseDeviation</c> and printed by the transcript and the analyser, so the disagreement between
    /// the prose and the fact is visible instead of silent.
    /// </summary>
    public static string PlaceNote(string? prosePlace, string? plannedPlace, string? contractLocationClause)
    {
        if (string.IsNullOrWhiteSpace(prosePlace)
            || string.IsNullOrWhiteSpace(plannedPlace)
            || string.Equals(prosePlace, plannedPlace, StringComparison.Ordinal))
        {
            return string.Empty;
        }

        var admitted = IsAdmittedAlternative(prosePlace, contractLocationClause);
        return $"the prose landed '{prosePlace}' and the plan's finish records '{plannedPlace}'; the plan is the "
            + "authority (S1b-11), so the fact keeps the planned place and the prose's is journaled here"
            + (admitted
                ? $" - '{prosePlace}' IS an admitted alternative in the beat's contract"
                : $" - '{prosePlace}' is not named by the beat's contract location clause");
    }

    /// <summary>
    /// Whether a finish-location key is named by the beat's contract location clause. The pack's clause is PROSE ("it may
    /// instead end across her stomach", "away from her body") while the fact's value is a vocabulary key ("On Stomach",
    /// "Pull-out"), so this matches the key's distinctive word. It is a VERIFICATION note, not a state change: a false
    /// answer never alters the committed fact, it only changes which sentence the operator reads.
    /// </summary>
    public static bool IsAdmittedAlternative(string place, string? contractLocationClause)
    {
        if (string.IsNullOrWhiteSpace(contractLocationClause))
        {
            return false;
        }

        var keyword = PlaceKeyword(place);
        return keyword is not null
            && contractLocationClause.Contains(keyword, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The word the contract's prose uses for a finish-location key ("On Ass" is authored as "arse" there).</summary>
    private static string? PlaceKeyword(string place) => place switch
    {
        "On Thighs" => "thigh",
        "On Stomach" => "stomach",
        "On Pussy" => "pussy",
        "On Ass" => "arse",
        "On Tits" => "tits",
        "On Back" => "back",
        "On Face" => "face",
        "Pearl Necklace" => "collarbone",
        "In Mouth Swallow" => "swallow",
        "In Mouth No Swallow" => "does not swallow",
        "Creampie" => "inside her",
        "Inside Her" => "inside her",
        "Pull-out" => "away from her body",
        "Her Own Hand" => "her own hand",
        "His Fingers" => "his fingers",
        "His Thigh" => "his thigh",
        "His Mouth" => "his mouth",
        "On His Face" => "his face",
        _ => null,
    };

    /// <summary>The journaled code an alias carries when it names no finish to fold into.</summary>
    public const string AliasWithoutFinishCode = "DRAMA-EXT-012";

    /// <summary>The place <c>cum-on-face</c> contributes. It is a <c>finish-locations</c> key (the vocabulary's own).</summary>
    public const string CumOnFacePlace = "On Face";

    /// <summary>The planned <c>finish</c> effect's <c>place</c> arg, or null when the beat plans none.</summary>
    public static string? PlannedFinishPlace(IReadOnlyList<string> effectSources)
    {
        ArgumentNullException.ThrowIfNull(effectSources);

        foreach (var source in effectSources)
        {
            if (string.IsNullOrWhiteSpace(source))
            {
                continue;
            }

            if (CelParser.Parse(source) is not CelCall call
                || call.Target is not CelIdentifier name
                || !string.Equals(name.Name, "fact", StringComparison.Ordinal)
                || call.Arguments.Count < 2
                || call.Arguments[0].Value is not CelString factType
                || !string.Equals(factType.Value, FinishFactType, StringComparison.Ordinal)
                || call.Arguments[1].Value is not CelObject args)
            {
                continue;
            }

            foreach (var field in args.Fields)
            {
                if (string.Equals(field.Name, "place", StringComparison.Ordinal) && field.Value is CelString place)
                {
                    return place.Value;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// The planned <c>finish</c> effect's <c>a</c> role — the one who finishes — or null when the beat plans none. The
    /// caller resolves the role to an agent id and passes it to <see cref="Fold"/>: an alias may only fold into a finish
    /// by the SAME finisher.
    /// </summary>
    public static string? PlannedFinisherRole(IReadOnlyList<string> effectSources)
    {
        ArgumentNullException.ThrowIfNull(effectSources);

        foreach (var source in effectSources)
        {
            if (string.IsNullOrWhiteSpace(source))
            {
                continue;
            }

            if (CelParser.Parse(source) is not CelCall call
                || call.Target is not CelIdentifier name
                || !string.Equals(name.Name, "fact", StringComparison.Ordinal)
                || call.Arguments.Count < 2
                || call.Arguments[0].Value is not CelString factType
                || !string.Equals(factType.Value, FinishFactType, StringComparison.Ordinal)
                || call.Arguments[1].Value is not CelObject args)
            {
                continue;
            }

            foreach (var field in args.Fields)
            {
                if (string.Equals(field.Name, "a", StringComparison.Ordinal) && field.Value is CelIdentifier who)
                {
                    return who.Name;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// The beat's own location clause — the must-include that names the primary landing and the alternatives it admits
    /// ("It ends across her thighs; it may instead end across her stomach, or across her pussy, or away from her body").
    /// It is the prose the WRITER reads, so it is the admitted set the note is reconciled against.
    /// </summary>
    public static string? ContractLocationClause(StoryletContract? contract)
    {
        if (contract is null)
        {
            return null;
        }

        foreach (var clause in contract.MustInclude)
        {
            if (!string.IsNullOrWhiteSpace(clause)
                && clause.Contains("it may instead end", StringComparison.OrdinalIgnoreCase))
            {
                return clause;
            }
        }

        return null;
    }

    public static FinishAliasFoldResult Fold(
        IReadOnlyList<ExtractedFact> facts,
        bool stepPlansFinish,
        string? plannedFinishPlace = null,
        string? contractLocationClause = null,
        string? plannedFinisher = null)
    {
        ArgumentNullException.ThrowIfNull(facts);

        if (stepPlansFinish)
        {
            return new FinishAliasFoldResult(
                WithoutAliasesAndFinishes(
                    facts,
                    plannedFinishPlace,
                    contractLocationClause,
                    plannedFinisher,
                    out var folded,
                    out var superseded,
                    out var keptAliases),
                folded,
                superseded,
                keptAliases);
        }

        // Not a finish beat: the extraction's finish (if any) is the event, and aliases merge into it by direction.
        var finishes = new SortedDictionary<int, ExtractedFact>();
        for (var index = 0; index < facts.Count; index++)
        {
            if (string.Equals(facts[index].FactTypeId, FinishFactType, StringComparison.Ordinal))
            {
                finishes[index] = facts[index];
            }
        }

        var consumed = new List<FoldedAlias>();
        var kept = new List<FoldedAlias>();
        var orphans = new HashSet<int>();
        for (var index = 0; index < facts.Count; index++)
        {
            var fact = facts[index];
            if (!AliasFactTypes.Contains(fact.FactTypeId))
            {
                continue;
            }

            var (finisher, partner, place) = AliasDirection(fact);
            var target = FindTarget(finishes, finisher, partner);
            if (target is null)
            {
                // RULING A (2026-12-06): a release the page shows is RECORDED. No finish by this finisher exists on the
                // beat, so the alias is kept as its own fact; it is not a terminal finish and it does not end the
                // encounter. It may not invent a place/act (the S1 defect), so the alias's own args are what commit.
                orphans.Add(index);
                kept.Add(new FoldedAlias(
                    fact.FactTypeId,
                    fact.AgentId,
                    $"{AliasWithoutFinishCode} aliasKept: '{fact.FactTypeId}' names a release by '{finisher}' and no "
                    + "finish of the same finisher exists on this beat; it is KEPT as the record of the release (the alias "
                    + "may not invent place/act, and it is not a terminal finish)"));
                continue;
            }

            if (place is not null)
            {
                var merged = new SortedDictionary<string, object>(
                    finishes[target.Value].Args,
                    StringComparer.Ordinal)
                {
                    ["place"] = place,
                };
                finishes[target.Value] = finishes[target.Value] with { Args = merged };
            }

            consumed.Add(new FoldedAlias(
                fact.FactTypeId,
                fact.AgentId,
                $"'{fact.FactTypeId}' folded into finish(a={finisher}, b={partner})"
                + (place is null ? string.Empty : $" with place '{place}'")));
        }

        var survivors = new List<ExtractedFact>(facts.Count);
        for (var index = 0; index < facts.Count; index++)
        {
            var fact = facts[index];
            if (AliasFactTypes.Contains(fact.FactTypeId))
            {
                if (orphans.Contains(index))
                {
                    survivors.Add(fact);
                }

                continue;
            }

            survivors.Add(finishes.TryGetValue(index, out var current) ? current : fact);
        }

        return new FinishAliasFoldResult(survivors, consumed, [], kept);
    }

    private static List<ExtractedFact> WithoutAliasesAndFinishes(
        IReadOnlyList<ExtractedFact> facts,
        string? plannedFinishPlace,
        string? contractLocationClause,
        string? plannedFinisher,
        out List<FoldedAlias> folded,
        out List<SupersededFinish> superseded,
        out List<FoldedAlias> keptAliases)
    {
        var kept = new List<ExtractedFact>(facts.Count);
        folded = new List<FoldedAlias>();
        superseded = new List<SupersededFinish>();
        keptAliases = new List<FoldedAlias>();
        foreach (var fact in facts)
        {
            if (AliasFactTypes.Contains(fact.FactTypeId))
            {
                var (finisher, _, _) = AliasDirection(fact);
                if (plannedFinisher is null
                    || !string.Equals(finisher, plannedFinisher, StringComparison.Ordinal))
                {
                    // RULING A (2026-12-06): a release by a DIFFERENT finisher than the beat's planned finish is not
                    // the plan's event. Keep it as its own record; folding it erased the wife's climax into the
                    // pounding act's his-finish at session abb4649d step 42.
                    kept.Add(fact);
                    keptAliases.Add(new FoldedAlias(
                        fact.FactTypeId,
                        fact.AgentId,
                        $"{AliasWithoutFinishCode} aliasKept: '{fact.FactTypeId}' is a release by '{finisher}', not the "
                        + "beat's planned finisher; it is KEPT as the record (not a terminal finish)"));
                    continue;
                }

                // Same finisher: the planned finish is the event; the alias's place/direction is the plan's to decide.
                folded.Add(new FoldedAlias(
                    fact.FactTypeId,
                    fact.AgentId,
                    $"{fact.FactTypeId} folded into the beat's finish (the storylet's planned finish owns the event)"));
                continue;
            }

            if (string.Equals(fact.FactTypeId, FinishFactType, StringComparison.Ordinal))
            {
                // S3: the prose's own landing place, kept in the journal note so a permitted alternative (or an
                // unadmitted one) is visible. The committed fact still records the plan's place.
                var prosePlace = fact.Args.TryGetValue("place", out var raw) && raw is string place ? place : null;
                var placeNote = PlaceNote(prosePlace, plannedFinishPlace, contractLocationClause);
                superseded.Add(new SupersededFinish(
                    fact,
                    $"{SupersededByPlanCode} extractedFinishSuperseded: the beat's own effects write a finish, so the "
                    + $"extracted finish for agent '{fact.AgentId}' is not committed; the planned fact is the event "
                    + "(one finish per event, decision 8)"
                    + (placeNote.Length == 0 ? "." : $". {placeNote}.")));
                continue;
            }

            kept.Add(fact);
        }

        return kept;
    }

    /// <summary>
    /// Whether a beat's plan writes a <c>finish</c> fact at all, which is what makes it a FINISH BEAT for the fold's
    /// precedence rule. It reads the storylet's top-level effects and the effects of the outcome each check actually
    /// committed — never a branch the plan did not take — and it deliberately does NOT resolve roles: the question is
    /// "does this beat own the finish event", which a fact type alone answers.
    /// <para>
    /// This is a separate reader from <see cref="PlannedFactPairs"/> on purpose: that one needs a resolvable
    /// role-to-agent pair, and a planned finish is still the authority even if a binding is missing.
    /// </para>
    /// </summary>
    public static bool PlansFinish(
        IReadOnlyList<string> topLevelEffects,
        IReadOnlyList<string> committedOutcomeEffects)
    {
        ArgumentNullException.ThrowIfNull(topLevelEffects);
        ArgumentNullException.ThrowIfNull(committedOutcomeEffects);

        foreach (var source in topLevelEffects)
        {
            if (WritesFinish(source))
            {
                return true;
            }
        }

        foreach (var source in committedOutcomeEffects)
        {
            if (WritesFinish(source))
            {
                return true;
            }
        }

        return false;
    }

    private static bool WritesFinish(string source)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            return false;
        }

        var expression = CelParser.Parse(source);
        return expression is CelCall call
            && call.Target is CelIdentifier name
            && string.Equals(name.Name, "fact", StringComparison.Ordinal)
            && call.Arguments.Count >= 1
            && call.Arguments[0].Value is CelString factType
            && string.Equals(factType.Value, FinishFactType, StringComparison.Ordinal);
    }

    /// <summary>
    /// The finisher/partner a legacy alias implies, and the place it contributes, or null for each it cannot know. The
    /// same table the class doc names: <c>cum-on-face</c>'s <c>a</c> is the recipient, so its pair is REVERSED relative to
    /// the finish convention; every other alias's <c>a</c> is already the one who finishes.
    /// </summary>
    private static (string Finisher, string Partner, string? Place) AliasDirection(ExtractedFact fact)
    {
        var a = fact.Args.TryGetValue("a", out var first) && first is string firstId ? firstId : string.Empty;
        var b = fact.Args.TryGetValue("b", out var second) && second is string secondId ? secondId : string.Empty;

        if (string.Equals(fact.FactTypeId, "cum-on-face", StringComparison.Ordinal))
        {
            // `a` is the recipient (its own hint and its own effect write `agent(a).selfRegard`), `b` the one who
            // finishes. The finish convention puts the FINISHER in `a` (A.3).
            return (b, a, CumOnFacePlace);
        }

        return (a, b, null);
    }

    private static int? FindTarget(
        IReadOnlyDictionary<int, ExtractedFact> finishes,
        string finisher,
        string partner)
    {
        foreach (var pair in finishes)
        {
            var a = pair.Value.Args.TryGetValue("a", out var first) && first is string firstId ? firstId : string.Empty;
            var b = pair.Value.Args.TryGetValue("b", out var second) && second is string secondId ? secondId : string.Empty;
            if (string.Equals(a, finisher, StringComparison.Ordinal)
                && string.Equals(b, partner, StringComparison.Ordinal))
            {
                return pair.Key;
            }
        }

        return null;
    }
}
