using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-437 (§0 ruling 5): the per-actor speech mode of one encounter — the seeded baseline the <see cref="DialoguePlanner"/>
/// drew at the encounter's opening. It is the sibling <c>speech-mode</c> fact, persisted beside the <c>scene-open</c>
/// exactly like <see cref="EncounterFrame"/> (never an extension of the frame, whose <c>Routed()</c> moves only the
/// route fields, and never plan-only): every argument is a string or a decimal, every field has its own argument, and
/// readers take the LATEST fact for the open scene and actor. A malformed argument is <c>DRAMA-CFG-003</c> naming the
/// fact id and the argument — no default is ever substituted, and a retry re-reads the committed fact instead of
/// redrawing.
/// <para>
/// The mode records the encounter's STARTING vocal and explicitness targets, the role-relative adoration allowance
/// (D-512: the wife's cock-adoration ladder, the man's pussy-adoration ladder) and (D-525) the other man's
/// husband-reference allowance for the encounter; the per-beat band is computed from it by
/// <see cref="DialoguePlanner.Beat"/> and is never stored.
/// </para>
/// <para>
/// The trailing <c>FacadeVoice</c> flag (D-568) is written only when true; its absence is legitimate legacy history
/// (modes recorded before the flag existed) and is never a substitute for missing configuration — a present but
/// invalid value still fails <c>DRAMA-CFG-003</c>.
/// </para>
/// </summary>
public sealed record SpeechMode(
    int SceneNumber,
    string AgentId,
    int VocalBaseline,
    int ExplicitBaseline,
    SpeechAdoration Adoration,
    SpeechHusbandReference HusbandReference,
    decimal VocalDraw,
    decimal ExplicitDraw,
    EncounterId? EncounterId = null,
    bool FacadeVoice = false)
{
    public const string FactType = "speech-mode";

    /// <summary>The canonical argument names. <see cref="ToFact"/> and <see cref="FromFact"/> share them by construction.</summary>
    public static class Args
    {
        public const string Scene = "scene";
        public const string Encounter = "encounter";
        public const string Agent = "agent";
        public const string Vocal = "vocal";
        public const string Explicit = "explicit";
        public const string Adoration = "adoration";
        public const string HusbandReference = "husbandReference";
        public const string VocalDraw = "vocalDraw";
        public const string ExplicitDraw = "explicitDraw";
        public const string FacadeVoice = "facadeVoice";
    }

    public static Fact ToFact(
        string factId,
        SpeechMode mode,
        string provenance,
        int clockMinute,
        int stepIndex)
    {
        ArgumentNullException.ThrowIfNull(mode);

        var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            [Args.Scene] = (decimal)mode.SceneNumber,
            [Args.Agent] = mode.AgentId,
            [Args.Vocal] = (decimal)mode.VocalBaseline,
            [Args.Explicit] = (decimal)mode.ExplicitBaseline,
            [Args.Adoration] = mode.Adoration.ToString(),
            [Args.HusbandReference] = mode.HusbandReference.ToString(),
            [Args.VocalDraw] = mode.VocalDraw,
            [Args.ExplicitDraw] = mode.ExplicitDraw,
        };
        if (mode.EncounterId is { } encounterId)
        {
            args[Args.Encounter] = encounterId.Value;
        }
        if (mode.FacadeVoice)
        {
            args[Args.FacadeVoice] = 1m;
        }

        return new Fact(
            factId,
            FactType,
            args,
            provenance,
            FactChannels.Private,
            true,
            clockMinute,
            stepIndex,
            false,
            null,
            null);
    }

    public static SpeechMode? FromFact(Fact fact)
    {
        if (fact is null || !string.Equals(fact.FactTypeId, FactType, StringComparison.Ordinal))
        {
            return null;
        }

        string Text(string key) => fact.Args.TryGetValue(key, out var raw) && raw is string value && value.Length > 0
            ? value
            : throw Missing(fact.FactId, key);
        int Number(string key) => fact.Args.TryGetValue(key, out var raw) && raw is decimal value
            ? (int)value
            : throw Missing(fact.FactId, key);
        decimal Decimal(string key) => fact.Args.TryGetValue(key, out var raw) && raw is decimal value
            ? value
            : throw Missing(fact.FactId, key);
        EncounterId? encounterId = fact.Args.TryGetValue(Args.Encounter, out var rawId) && rawId is string id
            ? EncounterId.Parse(id)
            : null;
        bool FacadeVoice() => !fact.Args.TryGetValue(Args.FacadeVoice, out var rawFlag)
            ? false
            : rawFlag switch
            {
                0m => false,
                1m => true,
                _ => throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Fact='{FactType}' id='{fact.FactId}' arg '{Args.FacadeVoice}': has an invalid value. Absence is "
                    + "legitimate legacy history, but a present value must be numeric 0 or 1; no default is "
                    + "substituted."),
            };

        return new SpeechMode(
            Number(Args.Scene),
            Text(Args.Agent),
            Number(Args.Vocal),
            Number(Args.Explicit),
            Parse<SpeechAdoration>(Text(Args.Adoration), fact, Args.Adoration),
            Parse<SpeechHusbandReference>(Text(Args.HusbandReference), fact, Args.HusbandReference),
            Decimal(Args.VocalDraw),
            Decimal(Args.ExplicitDraw),
            encounterId,
            FacadeVoice());
    }

    /// <summary>
    /// V1 compatibility reader only: selects a legacy mode without a durable <see cref="EncounterId"/>. V2 callers
    /// must use <see cref="LatestFor(IReadOnlyList{Fact}, EncounterId, string)"/> to avoid scene-number collisions.
    /// </summary>
    public static SpeechMode? LatestFor(IReadOnlyList<Fact> facts, int sceneNumber, string agentId)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentException.ThrowIfNullOrWhiteSpace(agentId);

        for (var index = facts.Count - 1; index >= 0; index--)
        {
            var fact = facts[index];
            if (!string.Equals(fact.FactTypeId, FactType, StringComparison.Ordinal))
            {
                continue;
            }

            if (fact.Args.TryGetValue(Args.Encounter, out var encounter)
                && encounter is string)
            {
                continue;
            }

            if (!fact.Args.TryGetValue(Args.Scene, out var scene) || scene is not decimal sceneValue
                || (int)sceneValue != sceneNumber)
            {
                continue;
            }

            if (!fact.Args.TryGetValue(Args.Agent, out var agent) || agent is not string agentValue
                || !string.Equals(agentValue, agentId, StringComparison.Ordinal))
            {
                continue;
            }

            return FromFact(fact);
        }

        return null;
    }

    public static SpeechMode? LatestFor(IReadOnlyList<Fact> facts, EncounterId encounterId, string agentId)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(encounterId);
        ArgumentException.ThrowIfNullOrWhiteSpace(agentId);

        for (var index = facts.Count - 1; index >= 0; index--)
        {
            var fact = facts[index];
            if (!string.Equals(fact.FactTypeId, FactType, StringComparison.Ordinal)
                || !fact.Args.TryGetValue(Args.Encounter, out var rawId)
                || rawId is not string id
                || !string.Equals(id, encounterId.Value, StringComparison.Ordinal)
                || !fact.Args.TryGetValue(Args.Agent, out var agent)
                || agent is not string agentIdValue
                || !string.Equals(agentIdValue, agentId, StringComparison.Ordinal))
            {
                continue;
            }

            return FromFact(fact);
        }

        return null;
    }

    private static T Parse<T>(string text, Fact fact, string key) where T : struct, Enum
        => Enum.TryParse<T>(text, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed)
            ? parsed
            : throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Fact='{FactType}' id='{fact.FactId}' arg '{key}': '{text}' is not a {typeof(T).Name}. "
                + "Speech modes are required; no default is substituted.");

    private static DramaConfigurationException Missing(string factId, string key)
        => new(
            "DRAMA-CFG-003",
            $"Fact='{FactType}' id='{factId}' has no '{key}' value. Speech modes are required; no default is "
            + "substituted.");
}
