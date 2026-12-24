using System.Globalization;
using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// ONE FINISHING MOVE, read from the pack's <c>finish-locations</c> / <c>finish-her-locations</c> vocabulary — the list
/// that was designed for this and, until now, was authored and never read (2026-11-30).
/// <para>
/// Every entry carries what the engine needs and what the old per-act finish beats hard-coded: <see cref="Acts"/> (the act
/// families the move can follow), <see cref="Requires"/> (oral, penetration, a minimum ejaculation intensity), its
/// <see cref="Tier"/> and whether it implies <see cref="Submission"/> (a move he takes rather than one she offers).
/// </para>
/// </summary>
public sealed record FinishMove(
    string ListId,
    string Key,
    IReadOnlyList<string> Acts,
    string Requires,
    int Tier,
    bool Submission,
    string Control,
    string? AliasOf,
    string? Facial,
    // D-465: content-authored "this is an intense landing" marker (the facial entries and Pearl Necklace in
    // finish-locations). The finish-selection policy (FinishSelectionPolicy) reads this for the wife-heat gate; the
    // marker is content, so the gate can be removed or retuned without touching the engine's act choice.
    bool Intense = false,
    // The authored move description (the prose before the "| Acts:" fields), for the finish-move chooser's menu.
    string Description = "");

/// <summary>
/// THE ENDING, AS THE ENGINE STAGES IT (2026-11-30): the chosen move plus the four registers the fact records. The beat's
/// prose renders this; the `finish` fact is written from it. Nothing here is a literal on a storylet any more.
/// </summary>
public sealed record FinishChoice(
    FinishMove Move,
    string ActFamily,
    string Willingness,
    string Control,
    string Receptivity,
    string? Facial,
    bool Swallow,
    bool Overridden);

/// <summary>The readings the selector needs. All of them are state, none is a default.</summary>
public sealed record FinishMoveRequest(
    IReadOnlyList<FinishMove> Moves,
    string ActFamily,
    decimal HerArousal,
    decimal HerThrill,
    decimal HerSelfRegard,
    decimal HerAssertiveness,
    decimal HisAssertiveness,
    decimal HisEjaculationIntensity,
    IReadOnlyList<Limit> HerLimits,
    double Draw)
{
    /// <summary>She is far enough gone for a submission move, and he is dominant enough to take it.</summary>
    public bool DominanceOverride =>
        HisAssertiveness >= HerAssertiveness + FinishMoveSelector.DominanceMargin
        && HerArousal >= FinishMoveSelector.OverrideArousal
        && HerThrill >= FinishMoveSelector.OverrideThrill
        && HerSelfRegard >= FinishMoveSelector.OverrideSelfRegard;
}

/// <summary>
/// FINISH-LOCATIONS IS THE FINISH (2026-11-30, operator: *"I though finish-locations was implemented … implementation went
/// sideways"*). The old design was one finish beat per act family, each carrying a hard-coded rotation of places; this
/// selector replaces that rotation and the `.comply` twins:
/// <list type="number">
/// <item>only moves whose <c>Acts</c> include the open act's family;</item>
/// <item>only moves whose <c>Requires</c> the state satisfies (oral, penetration, ejaculation intensity, act availability);</item>
/// <item><b>her HARD limits are absolute</b> — a move they forbid is never offered, however dominant he is;</item>
/// <item>a SUBMISSION-flavoured landing (<c>Submission: yes</c> — On Face, In Mouth No Swallow, On Ass, Pearl Necklace) is
/// offered to every man; it reads as TAKEN (<c>comply</c>, Leads/Commands) when the dominance line holds — his
/// assertiveness ≥ hers + <see cref="DominanceMargin"/>, her arousal/thrill/selfRegard above their floors — and as GIVEN
/// (<c>will</c>, Asks) when it does not. A move her SOFT limit stands against is offered only past the line, because a
/// preference she will not volunteer needs him to lead (D-222);</item>
/// <item>her state can make it HER ask: at the <see cref="BeggingRegister"/> level she is the one who wants it and says so,
/// and the fact records <c>willingness: 'ask'</c> with <c>control: 'her'</c> (D-222, operator: "the wife can ask for it");
/// </item>
/// <item>the permitted set is the state's whole offer, and the landing is a TIER-WEIGHTED DRAW over it (D-219): the
/// explicitness the state admits still leads the odds, but it does not decide alone (see <see cref="Select"/>);</item>
/// <item>her state sets the outcome register (Enthusiastic → CumDodging), his sets <c>control</c>.</item>
/// </list>
/// <para>
/// <b>D-465 (2026-12-18):</b> the finish path no longer uses the D-219 draw. <see cref="Permitted"/> is the draw-free
/// menu, <see cref="FinishSelectionPolicy"/> heat-gates it from the wife's context, and the finish-move chooser picks one
/// key. <see cref="Select"/>/<see cref="TrySelect"/> remain legacy/reference for the historic selector tests only; the
/// finish beat calls neither.
/// </para>
/// </summary>
public static class FinishMoveSelector
{
    /// <summary>His assertiveness must exceed hers by this much to take a submission move.</summary>
    public const decimal DominanceMargin = 15m;

    public const decimal OverrideArousal = 40m;

    public const decimal OverrideThrill = 35m;

    public const decimal OverrideSelfRegard = 40m;

    /// <summary>Facials and pearl necklaces need a finish with enough volume to land there.</summary>
    public const decimal FacialIntensity = 30m;

    /// <summary>
    /// The <c>finish-receptivity</c> level that reads as HER initiative (D-222): at this level she is the one asking for
    /// the finish, so the choice records <c>willingness: 'ask'</c> and <c>control: 'her'</c> instead of the man's.
    /// </summary>
    public const string BeggingRegister = "Begging";

    /// <summary>
    /// D-198 (2026-12-07, harness iteration 5, session 5177b839 step 9): the finish's place comes from ITS OWNER's list.
    /// The man's finish (<c>finish.him</c>, the fact's <c>a: other</c>) reads <c>finish-locations</c> - "On Face" is
    /// across HER face; her finish (<c>finish.her</c>, <c>a: wife</c>) reads <c>finish-her-locations</c> - "On His Face"
    /// is her on him. Both lists were offered to both renderers, so the man's finish recorded the woman's place
    /// ("On His Face") instead of the facial ("On Face"). A filtered-out move is not retried from the other list: the
    /// finish then has no permitted move (the selector's <c>finish:no-permitted-move</c>).
    /// </summary>
    public static IReadOnlyList<FinishMove> ForOwner(string storyletId, IReadOnlyList<FinishMove> moves)
    {
        ArgumentNullException.ThrowIfNull(moves);
        var listId = storyletId.Contains(".him", StringComparison.Ordinal) ? FinishVocabulary.HisListId
            : storyletId.Contains(".her", StringComparison.Ordinal) ? FinishVocabulary.HerListId
            : null;
        return listId is null
            ? moves
            : moves.Where(move => string.Equals(move.ListId, listId, StringComparison.Ordinal)).ToList();
    }

    /// <summary>
    /// The readings the menu needs, assembled from the step's cast and the act in progress. The selector's eligibility
    /// gate and the orchestrator's finish chooser both use this request; the policy heat-gates it and the chooser picks
    /// from it, and the recorded choice is validated against that same menu. Returns null when the cast has no wife/other
    /// pair. A missing dimension is a config error, never a zero: a gate read from a default would silently change who may
    /// finish.
    /// </summary>
    public static FinishMoveRequest? ForState(
        IReadOnlyList<AgentRuntime> agents,
        string wifeAgentId,
        string finishingManId,
        string? openActCode,
        IReadOnlyList<FinishMove> moves,
        double draw)
    {
        ArgumentNullException.ThrowIfNull(agents);
        ArgumentNullException.ThrowIfNull(moves);
        ArgumentException.ThrowIfNullOrWhiteSpace(wifeAgentId);
        ArgumentException.ThrowIfNullOrWhiteSpace(finishingManId);
        var wife = agents.FirstOrDefault(agent =>
            string.Equals(agent.AgentId, wifeAgentId, StringComparison.Ordinal));
        var other = agents.FirstOrDefault(agent =>
            string.Equals(agent.AgentId, finishingManId, StringComparison.Ordinal));
        if (wife is null || !string.Equals(wife.Role, DramaRoles.Wife, StringComparison.Ordinal)
            || other is null || !DramaRoles.IsOtherMan(other.Role))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Finish menu requires bound wife '{wifeAgentId}' and finishing man '{finishingManId}' from the other-man pool.");
        }

        return new FinishMoveRequest(
            moves,
            FinishFamilyOf(openActCode),
            Dim(wife, "affect.arousal"),
            Dim(wife, "affect.thrill"),
            Dim(wife, "disposition.selfRegard"),
            Dim(wife, "disposition.assertiveness"),
            Dim(other, "disposition.assertiveness"),
            Dim(other, "sex.ejaculationIntensity"),
            wife.Limits,
            draw);
    }

    /// <summary>
    /// D-465: the menu request for the finish policy/chooser. No draw is supplied; the legacy <c>Draw</c> field is only
    /// read by <see cref="Select"/> and is not a chooser for the finish beat. The finish chooser uses the permitted menu
    /// and the wife-heat gate, never this value.
    /// </summary>
    public static FinishMoveRequest? ForState(
        IReadOnlyList<AgentRuntime> agents,
        string wifeAgentId,
        string finishingManId,
        string? openActCode,
        IReadOnlyList<FinishMove> moves)
        => ForState(agents, wifeAgentId, finishingManId, openActCode, moves, draw: 0.0);

    /// <summary>A required dimension, read loudly. <c>DRAMA-CFG-005</c> when the cast lacks it.</summary>
    private static decimal Dim(AgentRuntime agent, string name)
    {
        if (agent.Dims.TryGetValue(name, out var value))
        {
            return value;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-005",
            $"Agent '{agent.AgentId}' has no '{name}' dimension, which the finishing-move gate reads. The gate has no default.");
    }

    /// <summary>
    /// <see cref="Select"/> for an OFFER: null when no move is permitted (a state where the beat must not be a candidate),
    /// rather than a config error. A caller that needs an ending (the orchestrator, once the beat was chosen) uses
    /// <see cref="Select"/> and gets the loud failure.
    /// </summary>
    public static FinishChoice? TrySelect(FinishMoveRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (Permitted(request).Count == 0)
        {
            return null;
        }

        return Select(request);
    }

    /// <summary>
    /// The permitted menu after the act-family, requirement, limit and dominance-fill gate — WITHOUT a draw. This is the
    /// set the D-465 finish policy heat-gates and the finish-move chooser chooses from; it never chooses a landing itself.
    /// </summary>
    public static IReadOnlyList<FinishMove> Permitted(FinishMoveRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var permitted = new List<FinishMove>();
        foreach (var move in request.Moves)
        {
            if (!move.Acts.Contains(request.ActFamily, StringComparer.Ordinal))
            {
                continue;
            }

            if (!RequirementSatisfied(move.Requires, request))
            {
                continue;
            }

            var limit = LimitFor(move, request.HerLimits);
            if (limit is { Hard: true })
            {
                // NEVER, however dominant he is. A hard limit is not a preference.
                continue;
            }

            // D-222 (operator, 2026-12-07: "the man can be dominant or not" / "Asks and she gives it, vs Commands and she
            // does it"). A SUBMISSION-FLAVOURED landing (On Face, In Mouth No Swallow, On Ass, Pearl Necklace) is no
            // longer gated by the dominance line: it is offered to every man, and the line decides only HOW it reads -
            // past the line he takes it (`comply`, Leads/Commands), below it he asks and she gives it (`will`, Asks).
            // Her SOFT limit is a different thing - a preference she will not volunteer - so that still needs him to lead.
            if (limit is { Hard: false } && !request.DominanceOverride)
            {
                continue;
            }

            permitted.Add(move);
        }

        return permitted;
    }

    /// <summary>
    /// D-219 LEGACY REFERENCE DRAW. The finish beat no longer calls this (D-465): the finish move is chosen from the
    /// permitted menu by the model/agent finish chooser and validated by the finish policy. This method remains for the
    /// old selector tests and callers that still exercise the historical tier-weighted draw; it is not a fallback.
    /// </summary>
    public static FinishChoice Select(FinishMoveRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var permitted = Permitted(request);
        if (permitted.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-004",
                $"No finish move is permitted after a '{request.ActFamily}' act: her limits forbid them all, or none of the "
                + "authored moves lists that family. The encounter cannot end on a finish in this state.");
        }

        // THE LANDING IS THE DRAW, NOT THE CEILING (D-219, 2026-12-07, review item 3). The old rule sorted the permitted
        // moves by tier and used the draw only to break ties INSIDE the highest tier, so one state always landed the same
        // family: whenever the dominance line held, the facial family (tier 4) was the only outcome, and the body landings
        // existed only for a state that could not take a submission move. Round 4 measured the other side of the same
        // rule — every finish was `place: Pull-out`, the only non-submission tier-3 move that listed the open family
        // (tmp/round4, sessions a9985d99/3eca3038/b092d11d) — and the operator's earlier note is the same complaint:
        // "the finish is the same" (D-217).
        //
        // The tier is now the WEIGHT of a lottery over the permitted set. The permitted set is the state's whole offer (the
        // act family, the intensity, her limits and the dominance line have already decided what is in it); the draw
        // decides which of those landings he takes. So the same state can land her tits on one finish and her face on the
        // next, the body/mouth/face families are all reachable whenever the state admits them, and the higher tier is
        // still the likelier landing.
        if (double.IsNaN(request.Draw) || request.Draw < 0d || request.Draw > 1d)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"FinishMoveSelector.Select requires request.Draw in [0, 1]; got {request.Draw}.");
        }

        var total = 0;
        foreach (var move in permitted)
        {
            if (move.Tier < 1)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Finish move '{move.Key}' in list '{move.ListId}' has invalid Tier {move.Tier}; Tier must be at least 1.");
            }

            total += move.Tier;
        }

        var draw = request.Draw;
        if (draw >= 1d)
        {
            draw = 0.999999d;
        }

        var point = draw * total;
        var chosen = permitted[^1];
        var running = 0d;
        foreach (var move in permitted)
        {
            running += move.Tier;
            if (point < running)
            {
                chosen = move;
                break;
            }
        }

        return BuildChoice(request, chosen);
    }

    /// <summary>
    /// D-465: build the recorded choice for a chosen permitted move. Validates the move is in the permitted menu (act,
    /// requirements, limits, dominance); the finish policy's heat gate and the model chooser's key validation happen at
    /// the caller. The finish beat uses this, never <see cref="Select"/>.
    /// </summary>
    public static FinishChoice ChoiceFor(FinishMoveRequest request, FinishMove chosen)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(chosen);
        var permitted = Permitted(request);
        var authoritative = permitted.FirstOrDefault(move => string.Equals(move.Key, chosen.Key, StringComparison.Ordinal))
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-004",
                $"The chosen finish move '{chosen.Key}' is not permitted after a '{request.ActFamily}' act in this state. "
                + "The finish chooser may only return a key from the permitted menu.");
        return BuildChoice(request, authoritative);
    }

    private static FinishChoice BuildChoice(FinishMoveRequest request, FinishMove chosen)
    {
        // D-222 (operator, 2026-12-07: "the man can be dominant or not" / "Asks and she gives it, vs Commands and she does
        // it" / "the wife can ask for it"). Three willingnesses decide the page, not the offer:
        //   SHE ASKS  - her state is at the begging level ("She begs him not to stop … desire overrides all restraint"),
        //               so the finish is what SHE wants and says out loud; control is hers;
        //   HE TAKES  - the dominance line holds over a submission-flavoured landing, or over one her soft limit stands
        //               against (a preference she would not volunteer); control is Leads/Commands;
        //   SHE GIVES - everything else: he asks, she consents; control is Asks.
        var taken = (chosen.Submission && request.DominanceOverride)
            || LimitFor(chosen, request.HerLimits) is { Hard: false };
        var asks = !taken && string.Equals(WillingRegister(request.HerArousal), BeggingRegister, StringComparison.Ordinal);
        return new FinishChoice(
            chosen,
            request.ActFamily,
            asks ? "ask" : taken ? "comply" : "will",
            asks ? "her"
                : taken
                    ? (request.HisAssertiveness >= request.HerAssertiveness + 2 * DominanceMargin ? "Commands" : "Leads")
                    : "Asks",
            taken ? OverriddenRegister(request.HerArousal) : WillingRegister(request.HerArousal),
            chosen.Facial,
            // D-288 (2026-12-09): "In Mouth No Swallow" CONTAINS the word "Swallow"; a substring test recorded
            // `swallow: yes` on the very landing that says she did NOT swallow (session a3290526 step 11: place
            // "In Mouth No Swallow" + swallow "yes"). Only the swallow landing swallows.
            chosen.Requires.Contains("swallow", StringComparison.OrdinalIgnoreCase)
                || string.Equals(chosen.Key, "In Mouth Swallow", StringComparison.Ordinal),
            taken);
    }

    /// <summary>
    /// The asset family a rung belongs to, read from the ladder's own codes. 4c is GRINDING (2026-12-02, D-160): the
    /// retired ladder called it "grinding naked", the act on it is <c>act.grind.her</c>, and the finish moves for the
    /// grinding family are the ones that can end it. Classifying it as manual was the bug that let a fingering act live
    /// under a grind's name and duplicate <c>act.manual.her</c>.
    /// D-457 (2026-12-18): the CLOTHED grind 1g keeps this family for its staging/exposure, but it is not a finishing
    /// act - <see cref="FinishFamilyOf"/> returns empty for it and <see cref="CodesOfFamily"/> leaves it out of
    /// "grinding", so no finish follows 1g; the bare grinding codes 2e/4c remain finishable.
    /// </summary>
    public static string? ActFamilyOf(string? code) => code switch
    {
        "1g" or "2e" or "4c" => "grinding",
        "3a" or "3b" or "3c" => "manual",
        "5a" or "5b" or "6a" => "oral",
        "6b" or "7a" or "7b" or "8a" or "8b" or "8c" or "8d" or "8e" or "8f" or "8g" => "penetrative",
        // The 1a-1f and 2a-2d warm-ups are in NO family: no finish move follows them, which is the operator's design (a
        // scene at that band must climb). Null, never a default — a default would make every warm-up finishable.
        _ => null,
    };

    /// <summary>
    /// The family a FINISH may follow for this open-act code. D-457 (operator, 2026-12-18): the clothed grind (1g,
    /// act.grind.through-cloth) is staged as grinding but is not a finishing act, so it gets no finish family; every
    /// other code uses <see cref="ActFamilyOf"/>. The bare grinding codes 2e/4c stay finishable.
    /// </summary>
    public static string FinishFamilyOf(string? code)
    {
        if (string.Equals(code, "1g", StringComparison.Ordinal))
        {
            return string.Empty;
        }

        var family = ActFamilyOf(code);
        return family is null ? string.Empty : family;
    }

    /// <summary>The rungs a move of this family follows: the inverse of <see cref="FinishFamilyOf"/> (D-457 excludes 1g).</summary>
    public static IReadOnlyList<string> CodesOfFamily(string family) => family switch
    {
        "grinding" => ["2e", "4c"],
        "manual" => ["3a", "3b", "3c"],
        "oral" => ["5a", "5b", "6a"],
        "penetrative" => ["6b", "7a", "7b", "8a", "8b", "8c", "8d", "8e", "8f", "8g"],
        _ => [],
    };

    private static bool RequirementSatisfied(string requires, FinishMoveRequest request)
    {
        if (string.IsNullOrWhiteSpace(requires) || requires == "nothing")
        {
            return true;
        }

        if (requires.StartsWith("needs-act:", StringComparison.Ordinal))
        {
            // An act the engine does not implement yet (anal, foot): the move is authored but unreachable.
            return false;
        }

        if (requires.Contains("ejaculationIntensity", StringComparison.Ordinal))
        {
            return request.HisEjaculationIntensity >= FacialIntensity;
        }

        return requires switch
        {
            "oral" => request.ActFamily == "oral",
            "penetration" => request.ActFamily == "penetrative",
            _ => false,
        };
    }

    /// <summary>Her limit for this move, by the limit tag convention: the move's slug, or <c>no-</c> + slug. An ALIAS
    /// (Facial Open Mouth → On Face) is covered by its target's limit: a hard limit against facials must not be side-stepped
    /// by the alias.</summary>
    private static Limit? LimitFor(FinishMove move, IReadOnlyList<Limit> limits)
    {
        var slug = Slug(move.Key);
        var aliasSlug = move.AliasOf is { Length: > 0 } alias ? Slug(alias) : null;
        Limit? soft = null;
        foreach (var limit in limits)
        {
            if (Matches(limit.Tag, slug) || (aliasSlug is not null && Matches(limit.Tag, aliasSlug)))
            {
                if (limit.Hard)
                {
                    return limit;
                }

                soft = limit;
            }
        }

        return soft;

        static bool Matches(string tag, string slug) =>
            string.Equals(tag, slug, StringComparison.Ordinal)
            || string.Equals(tag, "no-" + slug, StringComparison.Ordinal);
    }

    private static string Slug(string key) => key.ToLowerInvariant().Replace(' ', '-');

    /// <summary>
    /// Her register when she gave it (D-220, 2026-12-07, operator: "there should be different reactions from the wife role
    /// (reluctant, eager, begging for it)"). The scale is the pack's own eight-level <c>finish-receptivity</c>; the old
    /// mapping stopped at Enthusiastic, so <c>Begging</c> — the level the vocabulary leads with — could never be recorded.
    /// </summary>
    private static string WillingRegister(decimal arousal) => arousal switch
    {
        >= 85m => "Begging",
        >= 70m => "Enthusiastic",
        >= 50m => "Eager",
        _ => "Accepting",
    };

    private static string OverriddenRegister(decimal arousal) => arousal switch
    {
        >= 70m => "Accepting",
        >= 50m => "Tolerating",
        >= 40m => "Reluctant",
        _ => "CumDodging",
    };
}

/// <summary>
/// The finish vocabularies, parsed from the pack's entry descriptions. The authored form is
/// <c>"Finishes inside her vagina. | Acts: penetrative | Control: him | Submission: no | Tier: 3 | Requires: penetration"</c>
/// — a prose description followed by <c>key: value</c> fields. A malformed row fails loudly: a silently dropped field would
/// change which moves the engine offers, which is exactly the class of drift this selector exists to end.
/// </summary>
public static class FinishVocabulary
{
    public const string HisListId = "finish-locations";

    public const string HerListId = "finish-her-locations";

    public static IReadOnlyList<FinishMove> Parse(Vocabulary vocabulary)
    {
        ArgumentNullException.ThrowIfNull(vocabulary);

        var moves = new List<FinishMove>(vocabulary.Entries.Count);
        foreach (var entry in vocabulary.Entries)
        {
            moves.Add(ParseEntry(vocabulary.ListId, entry));
        }

        return moves;
    }

    private static FinishMove ParseEntry(string listId, VocabularyEntry entry)
    {
        var acts = new List<string>();
        var requires = "nothing";
        var tier = 0;
        var submission = false;
        var control = "him";
        string? aliasOf = null;
        string? facial = null;
        var intense = false;
        var description = entry.Description.Split('|', 2, StringSplitOptions.TrimEntries)[0];

        foreach (var field in entry.Description.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var colon = field.IndexOf(':');
            if (colon <= 0)
            {
                continue;
            }

            var name = field[..colon].Trim();
            var value = field[(colon + 1)..].Trim();
            switch (name)
            {
                case "Acts":
                    acts.AddRange(value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
                    break;
                case "Requires":
                    requires = value;
                    break;
                case "Tier":
                    tier = int.Parse(value, CultureInfo.InvariantCulture);
                    break;
                case "Submission":
                    submission = string.Equals(value, "yes", StringComparison.OrdinalIgnoreCase);
                    break;
                case "Control":
                    control = value.ToLowerInvariant();
                    break;
                case "Alias of":
                    // The authored form can carry the alias's own facial variant: "On Face (face: 'Open Mouth')".
                    var paren = value.IndexOf(" (", StringComparison.Ordinal);
                    aliasOf = paren > 0 ? value[..paren].Trim() : value;
                    break;
                case "Intense":
                    intense = value switch
                    {
                        "yes" => true,
                        "no" => false,
                        _ => throw new DramaConfigurationException(
                            "DRAMA-CFG-004",
                            $"Kind='Vocabulary', EntryId='{listId}', entry '{entry.Key}': 'Intense:' must be yes or no."),
                    };
                    break;
            }

            var face = Regex.Match(value, @"face:\s*'([^']+)'");
            if (face.Success)
            {
                facial = face.Groups[1].Value;
            }
        }

        if (acts.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-004",
                $"Kind='Vocabulary', EntryId='{listId}', entry '{entry.Key}': no 'Acts:' field. A move that cannot say which "
                + "act it follows cannot be offered.");
        }

        if (tier <= 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-004",
                $"Kind='Vocabulary', EntryId='{listId}', entry '{entry.Key}': no 'Tier:' field.");
        }

        return new FinishMove(listId, entry.Key, acts, requires, tier, submission, control, aliasOf, facial, intense, description);
    }
}
