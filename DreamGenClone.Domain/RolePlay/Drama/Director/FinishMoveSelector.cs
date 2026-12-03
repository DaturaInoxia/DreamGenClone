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
    string? Facial);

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
/// <item>a <c>Submission</c> move (or one her soft limits forbid) needs the dominance line: his assertiveness ≥ hers +
/// <see cref="DominanceMargin"/>, her arousal/thrill/selfRegard above their floors — that is how he overrides what she would
/// have offered, and the fact records <c>willingness: 'comply'</c>;</item>
/// <item>among the permitted moves the highest tier wins, ties broken by the step's draw;</item>
/// <item>her state sets the outcome register (Enthusiastic → CumDodging), his sets <c>control</c>.</item>
/// </list>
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
    /// The readings the selector needs, assembled from the step's cast and the act in progress. Both callers (the selector's
    /// eligibility gate and the orchestrator's commit) use THIS method, so the move that made the beat eligible is the move
    /// the fact records. Returns null when the cast has no wife/other pair. A missing dimension is a config error, never a
    /// zero: a gate read from a default would silently change who may finish.
    /// </summary>
    public static FinishMoveRequest? ForState(
        IReadOnlyList<AgentRuntime> agents,
        string? openActCode,
        IReadOnlyList<FinishMove> moves,
        double draw)
    {
        ArgumentNullException.ThrowIfNull(agents);
        ArgumentNullException.ThrowIfNull(moves);

        AgentRuntime? wife = null;
        AgentRuntime? other = null;
        foreach (var agent in agents)
        {
            if (string.Equals(agent.Role, "wife", StringComparison.Ordinal))
            {
                wife = agent;
            }
            else if (other is null && DramaRoles.IsOtherMan(agent.Role))
            {
                other = agent;
            }
        }

        if (wife is null || other is null)
        {
            return null;
        }

        return new FinishMoveRequest(
            moves,
            ActFamilyOf(openActCode) ?? string.Empty,
            Dim(wife, "affect.arousal"),
            Dim(wife, "affect.thrill"),
            Dim(wife, "disposition.selfRegard"),
            Dim(wife, "disposition.assertiveness"),
            Dim(other, "disposition.assertiveness"),
            Dim(other, "sex.ejaculationIntensity"),
            wife.Limits,
            draw);
    }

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

        try
        {
            return Select(request);
        }
        catch (DramaConfigurationException error) when (error.Code == "DRAMA-CFG-004")
        {
            return null;
        }
    }

    public static FinishChoice Select(FinishMoveRequest request)
    {        ArgumentNullException.ThrowIfNull(request);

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

            var submits = move.Submission || limit is { Hard: false };
            if (submits && !request.DominanceOverride)
            {
                // A submission move, or a move her soft limit stands against, is offered ONLY when he can take it:
                // his assertiveness past hers by the margin and her arousal/thrill/selfRegard above their floors.
                continue;
            }

            permitted.Add(move);
        }

        if (permitted.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-004",
                $"No finish move is permitted after a '{request.ActFamily}' act: her limits forbid them all, or none of the "
                + "authored moves lists that family. The encounter cannot end on a finish in this state.");
        }

        // The highest tier he can reach, with the draw breaking ties so equal-tier moves vary.
        permitted.Sort((left, right) => right.Tier.CompareTo(left.Tier));
        var best = permitted[0].Tier;
        var top = permitted.Where(move => move.Tier == best).ToList();
        var chosen = top[Math.Min((int)(request.Draw * top.Count), top.Count - 1)];

        var overridden = chosen.Submission || LimitFor(chosen, request.HerLimits) is { Hard: false };
        return new FinishChoice(
            chosen,
            request.ActFamily,
            overridden ? "comply" : "will",
            overridden
                ? (request.HisAssertiveness >= request.HerAssertiveness + 2 * DominanceMargin ? "Commands" : "Leads")
                : "Asks",
            overridden ? OverriddenRegister(request.HerArousal) : WillingRegister(request.HerArousal),
            chosen.Facial,
            chosen.Requires.Contains("swallow", StringComparison.Ordinal)
                || chosen.Key.Contains("Swallow", StringComparison.Ordinal),
            overridden);
    }

    /// <summary>
    /// The asset family a rung belongs to, read from the ladder's own codes. 4c is GRINDING (2026-12-02, D-160): the
    /// retired ladder called it "grinding naked", the act on it is <c>act.grind.her</c>, and the finish moves for the
    /// grinding family are the ones that can end it. Classifying it as manual was the bug that let a fingering act live
    /// under a grind's name and duplicate <c>act.manual.her</c>.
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

    /// <summary>The rungs a move of this family follows: the inverse of <see cref="ActFamilyOf"/>.</summary>
    public static IReadOnlyList<string> CodesOfFamily(string family) => family switch
    {
        "grinding" => ["1g", "2e", "4c"],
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
        return Match(move.Key) ?? (move.AliasOf is { Length: > 0 } alias ? Match(alias) : null);

        Limit? Match(string key)
        {
            var slug = Slug(key);
            foreach (var limit in limits)
            {
                if (string.Equals(limit.Tag, slug, StringComparison.Ordinal)
                    || string.Equals(limit.Tag, "no-" + slug, StringComparison.Ordinal))
                {
                    return limit;
                }
            }

            return null;
        }
    }

    private static string Slug(string key) => key.ToLowerInvariant().Replace(' ', '-');

    private static string WillingRegister(decimal arousal) => arousal switch
    {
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

        return new FinishMove(listId, entry.Key, acts, requires, tier, submission, control, aliasOf, facial);
    }
}
