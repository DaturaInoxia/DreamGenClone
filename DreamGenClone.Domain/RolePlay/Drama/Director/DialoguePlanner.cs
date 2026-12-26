using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// One beat's speech band for one actor: the vocal-presence band (V0-V5), the explicitness band (X0-X3, already capped
/// by the rung's <c>SpeechExplicitnessCeiling</c>), the encounter's role-relative adoration allowance (D-512: the wife's
/// cock-adoration ladder, the man's pussy-adoration ladder), the other man's husband-reference allowance (D-525) and
/// whether each content allowance may activate this beat. Computed by <see cref="DialoguePlanner.Beat"/> from the
/// journaled baseline and committed state; never stored.
/// </summary>
public sealed record SpeechBeat(
    int Vocal,
    int Explicit,
    SpeechAdoration AdorationAllowance,
    bool AdorationPermitted,
    SpeechHusbandReference HusbandReferenceAllowance,
    bool HusbandReferencePermitted,
    bool FacadeVoice = false,
    int Whisper = 0,
    int WhisperExplicit = 0,
    int NonSpokenIntensity = 0);

/// <summary>
/// D-437: the ONE pure planner behind the actors' spoken dialogue. It draws each actor's per-encounter baseline once
/// (seeded within the character's authored <see cref="SpeechProfile"/> range, on the named <c>speech</c> stream) and
/// computes each beat's band from committed state only — arousal, the act register and the rung's authored ceiling.
/// There is no stage, counter, beat number or arc input (invariant I-18), no C# literal threshold (the climb lives in
/// the pack's <c>SpeechSettings</c>), and no fallback: a missing profile, setting or rung ceiling fails by name.
/// D-512: the adoration band is a mode/allowance, not a climb — it activates from the authored arousal floor, exactly as
/// the prior husband-reference allowance did; only the two range axes climb. D-525: the other man's husband-reference
/// allowance (None/Mention/Compare/Claim) is a second independent mode that shares the same authored content floor.
/// <para>
/// An agent the state gives no arousal to gets no band (<c>null</c>) — a documented absence, never a guessed value, the
/// same rule the dimension-band lexicon follows.
/// </para>
/// </summary>
public static class DialoguePlanner
{
    /// <summary>The named RNG stream the per-encounter baselines draw on.</summary>
    public const string StreamName = "speech";

    private const string ArousalDimension = "affect.arousal";

    /// <summary>The act register that pulls the band toward quiet (the packs' <c>hesitant</c> register variants).</summary>
    public const string HesitantRegister = "hesitant";

    /// <summary>
    /// The encounter's per-actor baseline, drawn once at the encounter's opening: seeded within the profile's range. The
    /// per-beat climb is NOT folded in — the opening beat computes its own band from this baseline like every other
    /// beat, so the mode is the character's starting point and the climb is state, not part of the draw.
    /// </summary>
    public static SpeechMode Baseline(
        SpeechProfile profile,
        AgentRuntime agent,
        SpeechSettings settings,
        decimal vocalDraw,
        decimal explicitDraw,
        bool facadeVoice = false)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(agent);
        ValidateSettings(settings);

        return new SpeechMode(
            SceneNumber: 0,
            AgentId: agent.AgentId,
            VocalBaseline: Band(profile.VocalMin, profile.VocalMax, vocalDraw),
            ExplicitBaseline: Band(profile.ExplicitMin, profile.ExplicitMax, explicitDraw),
            Adoration: profile.Adoration,
            HusbandReference: profile.HusbandReference,
            VocalDraw: vocalDraw,
            ExplicitDraw: explicitDraw,
            FacadeVoice: facadeVoice);
    }

    /// <summary>
    /// One beat's band for one actor: the journaled baseline moved by the authored climb (arousal thresholds), the
    /// <c>hesitant</c> register's pull and the finish's climb, clamped to the character's own range, with the
    /// explicitness additionally capped by the rung's authored ceiling. Null when the agent carries no arousal — a
    /// documented absence, never a default.
    /// </summary>
    public static SpeechBeat? Beat(
        SpeechMode mode,
        SpeechProfile profile,
        AgentRuntime agent,
        string? register,
        IntensityRung rung,
        SpeechSettings settings,
        bool isFinish,
        string rungLabel,
        bool facadeVoiceHolds = false)
    {
        ArgumentNullException.ThrowIfNull(mode);
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(agent);
        ArgumentNullException.ThrowIfNull(rung);
        ValidateSettings(settings);

        if (rung.SpeechExplicitnessCeiling is not { } ceiling)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"IntensityRung '{rungLabel}' (rung {rung.Rung}) carries no speechExplicitnessCeiling: the pack must "
                + "state every rung's explicit-dialogue ceiling; no code default is substituted.");
        }

        if (ceiling < SpeechProfile.ExplicitFloor || ceiling > SpeechProfile.ExplicitCeiling)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"IntensityRung '{rungLabel}' (rung {rung.Rung}) speechExplicitnessCeiling {ceiling} is outside the "
                + $"X{SpeechProfile.ExplicitFloor}-X{SpeechProfile.ExplicitCeiling} bands.");
        }

        if (!agent.Dims.TryGetValue(ArousalDimension, out var arousal))
        {
            return null;
        }

        // D-568: a flag-holding actor speaks under the facade cover — the band comes from the authored facade
        // settings and the rung ceiling only; no arousal, register or finish climb enters it.
        if (facadeVoiceHolds)
        {
            return FacadeBeat(mode, profile, settings, ceiling);
        }

        var climb = arousal < settings.ArousalLow
            ? 0
            : arousal < settings.ArousalHigh
                ? settings.MidClimb
                : settings.HighClimb;
        if (register is not null && string.Equals(register, HesitantRegister, StringComparison.OrdinalIgnoreCase))
        {
            climb += settings.HesitantPull;
        }

        if (isFinish)
        {
            climb += settings.FinishClimb;
        }

        var vocal = Math.Clamp(mode.VocalBaseline + climb, profile.VocalMin, profile.VocalMax);
        var explicitBand = Math.Clamp(mode.ExplicitBaseline + climb, profile.ExplicitMin, profile.ExplicitMax);
        explicitBand = Math.Min(explicitBand, ceiling);
        var contentPermitted = arousal >= settings.AdorationArousalFloor;
        var adorationPermitted = mode.Adoration != SpeechAdoration.None
            && contentPermitted;
        // D-525: the other man's husband-reference allowance uses the same authored content floor as the adoration
        // allowance; it is a mode, not a climb, and is independent of it.
        var husbandReferencePermitted = mode.HusbandReference != SpeechHusbandReference.None
            && contentPermitted;

        return new SpeechBeat(
            vocal,
            explicitBand,
            mode.Adoration,
            adorationPermitted,
            mode.HusbandReference,
            husbandReferencePermitted);
    }

    /// <summary>
    /// D-568: the band of a flag-holding actor under the facade cover. The vocal and explicit bands come from the
    /// journaled baseline and the authored facade settings only — no arousal, register or finish climb enters either,
    /// and the content allowances (adoration, husband reference) never activate: the facade speaks about the act only
    /// in whispered fragments, never at conversation volume. Every value is authored data; a missing facade setting
    /// fails by name (<see cref="ValidateSettings"/>), never a substituted default.
    /// </summary>
    private static SpeechBeat FacadeBeat(
        SpeechMode mode,
        SpeechProfile profile,
        SpeechSettings settings,
        int ceiling)
    {
        var vocal = Math.Clamp(mode.VocalBaseline, profile.VocalMin, profile.VocalMax);
        var explicitBand = Math.Max(
            profile.ExplicitMin,
            new[] { mode.ExplicitBaseline, profile.ExplicitMax, settings.FacadeConversationCeiling!.Value, ceiling }.Min());
        var whisperExplicit = Math.Max(
            profile.ExplicitMin,
            new[] { settings.FacadeWhisperCeiling!.Value, profile.ExplicitMax, ceiling }.Min());
        var whisper = vocal == 0 || whisperExplicit == 0 ? 0 : settings.FacadeWhisperAmount!.Value;

        return new SpeechBeat(
            vocal,
            explicitBand,
            mode.Adoration,
            false,
            mode.HusbandReference,
            false,
            FacadeVoice: true,
            Whisper: whisper,
            WhisperExplicit: whisperExplicit,
            NonSpokenIntensity: settings.FacadeNonSpokenIntensity!.Value);
    }

    /// <summary>
    /// D-437 (§0 rulings 2, 3, 11): the ONE speech-profile resolution rule. A character whose definition authors
    /// weighted <c>speechOptions</c> runs on the genesis seed's pinned profile — a session without the pin (created
    /// before the options were authored) fails by name and must be re-genesis'd (I-19); a character without options
    /// runs on the definition's standing profile. No third source, no silent default.
    /// </summary>
    public static SpeechProfile Resolve(CharacterDefinition definition, string agentId, SpeechProfile? pinned)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentException.ThrowIfNullOrWhiteSpace(agentId);

        if (definition.SpeechOptions is { Count: > 0 })
        {
            if (pinned is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Agent '{agentId}' authors speechOptions, but its genesis seed pins no speech profile. A session "
                    + "created before the options were authored must be re-genesis'd (I-19); no default is substituted.");
            }

            return pinned;
        }

        if (definition.SpeechProfile is not { } profile)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Agent '{agentId}' has no authored speech profile: every principal's CharacterDefinition carries a "
                + "speechProfile; no inferred default is substituted.");
        }

        return profile;
    }

    private static int Band(int min, int max, decimal draw)
        => Math.Min(max, min + (int)Math.Floor(draw * (max - min + 1)));

    /// <summary>Validates the authored progression policy; every failure names the setting, never a silent value.</summary>
    public static void ValidateSettings(SpeechSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (settings.ArousalLow < 0m || settings.ArousalLow > 100m)
            throw Invalid("speech.arousalLow", $"{settings.ArousalLow} is outside 0-100.");
        if (settings.ArousalHigh < 0m || settings.ArousalHigh > 100m)
            throw Invalid("speech.arousalHigh", $"{settings.ArousalHigh} is outside 0-100.");
        if (settings.ArousalLow >= settings.ArousalHigh)
            throw Invalid("speech.arousalLow", $"{settings.ArousalLow} must be below arousalHigh {settings.ArousalHigh}.");
        if (settings.MidClimb < 0)
            throw Invalid("speech.midClimb", $"{settings.MidClimb} is negative; a climb never lowers a band.");
        if (settings.HighClimb < settings.MidClimb)
            throw Invalid("speech.highClimb", $"{settings.HighClimb} is below midClimb {settings.MidClimb}; higher arousal never climbs less.");
        if (settings.HesitantPull > 0)
            throw Invalid("speech.hesitantPull", $"{settings.HesitantPull} is positive; the hesitant register only holds a band down.");
        if (settings.FinishClimb < 0)
            throw Invalid("speech.finishClimb", $"{settings.FinishClimb} is negative; a finish never lowers a band.");
        if (settings.AdorationArousalFloor < 0m || settings.AdorationArousalFloor > 100m)
            throw Invalid("speech.adorationArousalFloor", $"{settings.AdorationArousalFloor} is outside 0-100.");

        RequireFacadeBand(settings.FacadeConversationCeiling, "speech.facadeConversationCeiling", 3);
        RequireFacadeBand(settings.FacadeWhisperCeiling, "speech.facadeWhisperCeiling", 3);
        RequireFacadeBand(settings.FacadeWhisperAmount, "speech.facadeWhisperAmount", 5);
        RequireFacadeBand(settings.FacadeNonSpokenIntensity, "speech.facadeNonSpokenIntensity", 3);
    }

    /// <summary>D-568: a facade-voice setting must be authored and inside its band; null fails by name, never defaults.</summary>
    private static void RequireFacadeBand(int? value, string setting, int max)
    {
        if (value is not { } resolved)
            throw Invalid(setting, "is required; the facade-voice setting has no code default.");
        if (resolved < 0 || resolved > max)
            throw Invalid(setting, $"{resolved} is outside 0-{max}.");
    }

    private static DramaConfigurationException Invalid(string setting, string problem)
        => new("DRAMA-CFG-002", $"EngineSettings.speech {setting} {problem} The speech progression is authored data; no default is substituted.");
}
