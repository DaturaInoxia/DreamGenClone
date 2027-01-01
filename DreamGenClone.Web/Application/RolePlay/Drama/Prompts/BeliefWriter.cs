using System.Text;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

/// <summary>
/// D-500 (2026-12-19): the writer-facing belief renderer. It turns a character's <see cref="ActorView.Beliefs"/> into short
/// plain-language lines for the position prompt's BELIEFS section.
/// <para>
/// It is deliberately separate from the verifier's raw belief formatter (which keeps proposition keys, booleans, confidence,
/// level, pretence and source fact ids for the canonical view reference). The writer surface:
/// </para>
/// <list type="bullet">
/// <item>suppresses presence proposition rows (<c>seen</c>/<c>present</c>) because the LOCATION section's
/// <c>BelievedPresence</c> lines already own that surface;</item>
/// <item>parses the proposition key strictly and resolves agent arguments to the view's cast names (never raw ids);</item>
/// <item>renders one natural template per fact type, so an unknown writer-relevant proposition type fails with a named
/// <c>DRAMA-CFG-002</c> rather than printing an internal key;</item>
/// <item>never prints booleans, confidence, level, pretence, source fact ids or internal UUIDs;</item>
/// <item>uses the neutral "You believe that ..." wording. No authored Level wording exists in the catalog, and D-500
/// forbids inventing an interval mapping in code; the operator approved this neutral wording with the handoff</item>
/// </list>
/// </summary>
public static class BeliefWriter
{
    private const string SeenFactType = "seen";
    private const string PresentFactType = "present";
    private const string DiscoveredFactType = "discovered";
    private const string PresentAtPrefix = "present-at:";

    /// <summary>
    /// D-506 / D-514 (DQ-12): the explicit, named suppression set. Presence propositions (<see cref="SeenFactType"/>,
    /// <see cref="PresentFactType"/>, and <c>present-at:*</c>) are owned by the LOCATION section's believed-presence
    /// lines and are always suppressed from BELIEFS. <see cref="DiscoveredFactType"/> is suppressed whenever
    /// <see cref="BeliefView.Evidence"/> is null/blank because a generic "learned what X was hiding" line carries no
    /// usable knowledge; when concrete <see cref="BeliefView.Evidence"/> is present, <c>discovered</c> renders that
    /// concrete evidence cleanly. A type not listed here must have a writer-language template or fail
    /// <c>DRAMA-CFG-002</c>; the writer never silently drops every non-presence belief.
    /// </summary>
    public static readonly IReadOnlySet<string> SuppressedFactTypes = new HashSet<string>(StringComparer.Ordinal)
    {
        SeenFactType,
        PresentFactType,
        DiscoveredFactType,
    };

    /// <summary>
    /// The writer-facing BELIEFS body for one view: one natural line per meaningful belief, in a deterministic order.
    /// Empty when the character holds no renderable belief.
    /// </summary>
    public static string Render(ActorView view)
    {
        ArgumentNullException.ThrowIfNull(view);

        var lines = new List<string>();
        foreach (var belief in view.Beliefs.OrderBy(candidate => candidate.PropositionKey, StringComparer.Ordinal))
        {
            if (IsPresencePropositionKey(belief.PropositionKey))
            {
                continue;
            }

            var proposition = ParseProposition(belief.PropositionKey, view.AgentId);
            if (IsAlwaysSuppressed(proposition.FactTypeId))
            {
                continue;
            }

            var evidence = CleanEvidence(belief.Evidence);
            if (string.Equals(proposition.FactTypeId, DiscoveredFactType, StringComparison.Ordinal)
                && evidence is null)
            {
                continue;
            }

            var clause = Clause(proposition, view, evidence);
            lines.Add(belief.BelievedValue
                ? $"You believe that {clause}."
                : $"You no longer believe that {clause}.");
        }

        // D-621 Slice 1: project the husband's own non-rendered public-surface witness records into HIS writer view.
        // The facts are Private/Backstory and scoped to `a` in ViewBuilder, so the wife's and other man's views never see
        // them. A decided miss is stated explicitly so the writer cannot invent a noticing the engine refused.
        // D-621 IG-10: keep the projection bounded, deduplicated and contextual; a prompt cannot carry the whole
        // history of every public beat.
        var witnessLines = new List<(int Step, string Text)>();
        var witnessKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var segment in view.PerceivedHistory.OfType<ViewFactSegment>())
        {
            var fact = segment.Fact;
            if (!string.Equals(fact.FactTypeId, "witness-response", StringComparison.Ordinal)
                && !string.Equals(fact.FactTypeId, "observed-interaction", StringComparison.Ordinal))
            {
                continue;
            }

            if (!fact.Args.TryGetValue("a", out var rawA)
                || rawA is not string holder
                || !string.Equals(holder, view.AgentId, StringComparison.Ordinal))
            {
                continue;
            }

            var wife = FactAgent(fact, "b", view);
            var other = FactAgent(fact, "c", view);
            var what = fact.Args.TryGetValue("what", out var rawWhat) ? rawWhat as string : null;
            var loc = fact.Args.TryGetValue("loc", out var rawLoc) ? rawLoc as string : null;
            var contextParts = new List<string>(2);
            if (!string.IsNullOrWhiteSpace(what))
            {
                contextParts.Add("during " + Humanize(what));
            }

            if (!string.IsNullOrWhiteSpace(loc)
                && !string.Equals(loc, "unknown", StringComparison.OrdinalIgnoreCase))
            {
                contextParts.Add("at " + loc);
            }

            var suffix = contextParts.Count == 0 ? string.Empty : " " + string.Join(", ", contextParts);
            string line;
            if (string.Equals(fact.FactTypeId, "witness-response", StringComparison.Ordinal))
            {
                var perception = fact.Args.TryGetValue("perception", out var rawPerception) ? rawPerception as string : null;
                if (!string.Equals(perception, "misses", StringComparison.Ordinal))
                {
                    continue;
                }

                line = $"You were present but did not notice a moment between {wife} and {other}{suffix}; do not invent having seen or heard it.";
            }
            else
            {
                var how = fact.Args.TryGetValue("how", out var rawHow) ? rawHow as string : null;
                var verb = string.Equals(how, "heard", StringComparison.Ordinal) ? "heard" : "saw";
                line = $"You {verb} {wife} with {other}{suffix}.";
            }

            if (witnessKeys.Add(line))
            {
                witnessLines.Add((fact.StepIndex, line));
            }
        }

        foreach (var entry in witnessLines
                     .OrderByDescending(item => item.Step)
                     .Take(5)
                     .OrderBy(item => item.Step))
        {
            lines.Add(entry.Text);
        }

        return string.Join("\n", lines);
    }

    private static string Humanize(string storyletId)
        => storyletId.Replace('_', ' ').Replace('.', ' ').Trim();

    private static string FactAgent(
        DreamGenClone.Domain.RolePlay.Drama.State.Fact fact,
        string argName,
        ActorView view)
    {
        var value = fact.Args.TryGetValue(argName, out var raw) ? raw as string : null;
        if (string.IsNullOrWhiteSpace(value))
        {
            return "the other man";
        }

        return view.CastNames.TryGetValue(value, out var name) && !string.IsNullOrWhiteSpace(name)
            ? name
            : "the other man";
    }

    private static bool IsPresencePropositionKey(string propositionKey)
        => propositionKey.StartsWith(PresentAtPrefix, StringComparison.Ordinal);

    private static bool IsAlwaysSuppressed(string factTypeId)
        => string.Equals(factTypeId, SeenFactType, StringComparison.Ordinal)
            || string.Equals(factTypeId, PresentFactType, StringComparison.Ordinal);

    private static string? CleanEvidence(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var cleaned = raw.Trim().TrimEnd('.');
        return cleaned.Length == 0 ? null : cleaned;
    }

    /// <summary>
    /// D-500 4.5: a strict parser for the canonical proposition key <c>&lt;factTypeId&gt;(&lt;arg&gt;=&lt;value&gt;,...)</c>.
    /// It never prints the key; malformed input is a named configuration error. Values are kept as raw text because the
    /// renderer only names the people/places the template asks for, never the extraction payload.
    /// </summary>
    internal static Proposition ParseProposition(string propositionKey, string holderId)
    {
        if (string.IsNullOrWhiteSpace(propositionKey))
        {
            throw Error(holderId, "the belief proposition key is empty.");
        }

        var open = propositionKey.IndexOf('(', StringComparison.Ordinal);
        if (open <= 0 || propositionKey[^1] != ')')
        {
            throw Error(holderId, $"belief proposition key '{propositionKey}' is not in 'factType(args)' form.");
        }

        var factTypeId = propositionKey[..open];
        if (!IsIdentifier(factTypeId))
        {
            throw Error(holderId, $"belief proposition key '{propositionKey}' has an invalid fact type id.");
        }

        var inner = propositionKey[(open + 1)..^1];
        var args = new SortedDictionary<string, string>(StringComparer.Ordinal);
        if (inner.Length > 0)
        {
            foreach (var segment in inner.Split(','))
            {
                var equals = segment.IndexOf('=', StringComparison.Ordinal);
                if (equals <= 0)
                {
                    throw Error(holderId, $"belief proposition '{propositionKey}' has a malformed argument '{segment}'.");
                }

                var name = segment[..equals];
                if (!IsIdentifier(name))
                {
                    throw Error(holderId, $"belief proposition '{propositionKey}' has an invalid argument name '{name}'.");
                }

                var value = segment[(equals + 1)..];
                if (!args.TryAdd(name, value))
                {
                    throw Error(holderId, $"belief proposition '{propositionKey}' repeats argument '{name}'.");
                }
            }
        }

        return new Proposition(factTypeId, args);
    }

    private static string Clause(Proposition proposition, ActorView view, string? evidence)
    {
        if (string.Equals(proposition.FactTypeId, DiscoveredFactType, StringComparison.Ordinal))
        {
            var concrete = evidence ?? throw Error(view.AgentId, "discovered belief reached Clause without concrete evidence.");
            if (HolderIs(proposition, view, "a"))
            {
                return $"you discovered about {Agent(proposition, "b", view)}: {concrete}";
            }

            return HolderIs(proposition, view, "b")
                ? $"{Agent(proposition, "a", view)} discovered about you: {concrete}"
                : $"{Agent(proposition, "a", view)} discovered about {Agent(proposition, "b", view)}: {concrete}";
        }

        var baseClause = BaseClause(proposition, view);
        return evidence is null ? baseClause : $"{baseClause}: {evidence}";
    }

    private static string BaseClause(Proposition proposition, ActorView view)
    {
        switch (proposition.FactTypeId)
        {
            case "alibi-doubted":
                if (HolderIs(proposition, view, "a"))
                {
                    return $"you doubt {Agent(proposition, "b", view)}'s account of where {Agent(proposition, "b", view)} was";
                }

                return HolderIs(proposition, view, "b")
                    ? $"{Agent(proposition, "a", view)} doubts your account of where you were"
                    : $"{Agent(proposition, "a", view)} doubts {Agent(proposition, "b", view)}'s account of where {Agent(proposition, "b", view)} was";

            case "alibi-believed":
                if (HolderIs(proposition, view, "a"))
                {
                    return $"you accept {Agent(proposition, "b", view)}'s account of where {Agent(proposition, "b", view)} was";
                }

                return HolderIs(proposition, view, "b")
                    ? $"{Agent(proposition, "a", view)} accepts your account of where you were"
                    : $"{Agent(proposition, "a", view)} accepts {Agent(proposition, "b", view)}'s account of where {Agent(proposition, "b", view)} was";

            case "asked":
                return $"{Agent(proposition, "a", view)} pressed {Agent(proposition, "b", view)} for an answer that matters";

            case "confessed":
                return $"{Agent(proposition, "a", view)} admitted a betrayal to {Agent(proposition, "b", view)}";

            case "evidence-found":
                if (HolderIs(proposition, view, "a"))
                {
                    return $"you found evidence of what {Agent(proposition, "b", view)} is hiding";
                }

                return HolderIs(proposition, view, "b")
                    ? $"{Agent(proposition, "a", view)} found evidence of what you are hiding"
                    : $"{Agent(proposition, "a", view)} found evidence of what {Agent(proposition, "b", view)} is hiding";

            case "encouragement-known":
                return $"{Agent(proposition, "a", view)} wants this, not merely tolerates it";

            case "feigns-innocence":
                return $"{Agent(proposition, "a", view)} is pretending not to know something";

            case "hides-knows":
                if (HolderIs(proposition, view, "a"))
                {
                    return $"you know something {Agent(proposition, "b", view)} is hiding and are concealing it";
                }

                return HolderIs(proposition, view, "b")
                    ? $"{Agent(proposition, "a", view)} knows something you are hiding"
                    : $"{Agent(proposition, "a", view)} knows something {Agent(proposition, "b", view)} is hiding";

            case "lied":
                return $"{Agent(proposition, "a", view)} lied to {Agent(proposition, "b", view)} about something that matters";

            case "suspected":
                if (HolderIs(proposition, view, "a"))
                {
                    return $"you suspect {Agent(proposition, "b", view)} is hiding something";
                }

                return HolderIs(proposition, view, "b")
                    ? $"{Agent(proposition, "a", view)} suspects you are hiding something"
                    : $"{Agent(proposition, "a", view)} suspects {Agent(proposition, "b", view)} is hiding something";

            case "noticed":
                if (HolderIs(proposition, view, "a"))
                {
                    return $"you noticed a sign that {Agent(proposition, "b", view)} is hiding something";
                }

                return HolderIs(proposition, view, "b")
                    ? $"{Agent(proposition, "a", view)} noticed a sign that you are hiding something"
                    : $"{Agent(proposition, "a", view)} noticed a sign that {Agent(proposition, "b", view)} is hiding something";

            case "watched":
                if (HolderIs(proposition, view, "a"))
                {
                    return $"you watched {Agent(proposition, "b", view)} without being seen";
                }

                return HolderIs(proposition, view, "b")
                    ? $"{Agent(proposition, "a", view)} watched you without being seen"
                    : $"{Agent(proposition, "a", view)} watched {Agent(proposition, "b", view)} without being seen";

            case "told":
                return $"{Agent(proposition, "a", view)} told {Agent(proposition, "b", view)} the truth about what was hidden";

            default:
                throw Error(
                    view.AgentId,
                    $"belief proposition type '{proposition.FactTypeId}' has no writer-language template; add one to "
                    + "BeliefWriter (or suppress it explicitly) instead of printing the raw key.");
        }
    }

    private static bool HolderIs(Proposition proposition, ActorView view, string argName)
    {
        var value = Require(proposition, argName, view);
        return string.Equals(value, view.AgentId, StringComparison.Ordinal);
    }

    private static string Agent(Proposition proposition, string argName, ActorView view)
    {
        var value = Require(proposition, argName, view);
        if (string.Equals(value, view.AgentId, StringComparison.Ordinal))
        {
            return "you";
        }

        if (view.CastNames.TryGetValue(value, out var displayName) && !string.IsNullOrWhiteSpace(displayName))
        {
            return displayName;
        }

        throw Error(view.AgentId, $"belief proposition type '{proposition.FactTypeId}' names agent '{value}', which is not in the view's cast names; the writer surface will not print an internal id.");
    }

    private static string Location(Proposition proposition, string argName, ActorView view)
    {
        var value = Require(proposition, argName, view);
        foreach (var location in view.Setup.Locations)
        {
            if (string.Equals(location.Id, value, StringComparison.Ordinal)
                && !string.IsNullOrWhiteSpace(location.Label))
            {
                return location.Label;
            }
        }

        throw Error(view.AgentId, $"belief proposition type '{proposition.FactTypeId}' names location '{value}', which is not authored with a label in the scenario setup; the writer surface will not print an internal id.");
    }

    private static string Require(Proposition proposition, string argName, ActorView view)
    {
        if (proposition.Args.TryGetValue(argName, out var value) && !string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        throw Error(view.AgentId, $"belief proposition type '{proposition.FactTypeId}' is missing required argument '{argName}'.");
    }

    private static bool IsIdentifier(string text)
    {
        if (text.Length == 0 || !(char.IsLetter(text[0]) || text[0] == '_'))
        {
            return false;
        }

        foreach (var character in text)
        {
            if (!(char.IsLetterOrDigit(character) || character is '_' or '.' or '-'))
            {
                return false;
            }
        }

        return true;
    }

    private static DramaConfigurationException Error(string holderId, string message)
        => new("DRAMA-CFG-002", $"Belief writer for holder '{holderId}': {message}");

    internal sealed record Proposition(string FactTypeId, IReadOnlyDictionary<string, string> Args);
}
