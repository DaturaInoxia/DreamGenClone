namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>
/// D-437 (ruled 2026-12-18): the husband-reference allowance a character's speech may reach (H0-H3). It is a ceiling the
/// encounter mode may activate up to, never an unlock everyone eventually reaches: a character whose profile says
/// <see cref="None"/> stays H0 even at V5/X3.
/// </summary>
public enum SpeechHusbandReference
{
    None = 0,
    Mention = 1,
    Compare = 2,
    Humiliate = 3,
}

/// <summary>
/// D-437 (ruled 2026-12-18, §0 ruling 2): the character's authored speech range, on the <c>CharacterDefinition</c>
/// beside the voice line. The voice line is the diction/rhythm cue; this profile is the RANGE cue: how much the
/// character says (<c>Vocal</c>, bands V0-V5), how dirty the words get (<c>Explicit</c>, bands X0-X3), and the
/// husband-reference allowance. The range is stable per character; the per-encounter mode and the per-beat band live in
/// the journal, never here. Authored for every cast member (§0 ruling 3): a missing profile is a named payload failure,
/// never an inferred default.
/// <para>
/// The two axes are deliberately independent (§0: a near-silent woman can use obscene words under her breath; a loud
/// woman can speak in clean, urgent pleas), and neither is a heat level: explicitness is additionally capped by the
/// resolved rung's <c>SpeechExplicitnessCeiling</c>, while vocal presence is never rung-capped.
/// </para>
/// </summary>
public sealed record SpeechProfile(
    int VocalMin,
    int VocalMax,
    int ExplicitMin,
    int ExplicitMax,
    SpeechHusbandReference Husband)
{
    /// <summary>The vocal-presence bands are V0 (wordless) through V5 (unrestrained).</summary>
    public const int VocalFloor = 0;
    public const int VocalCeiling = 5;

    /// <summary>The explicitness bands are X0 (clean or oblique) through X3 (crude and obscene).</summary>
    public const int ExplicitFloor = 0;
    public const int ExplicitCeiling = 3;
}

/// <summary>
/// D-437 (§0 ruling 11, 2026-12-18): one weighted speech-profile option a character may offer the session draw. When a
/// definition authors options, genesis draws one per session (like the personality presets), the review shows it, and
/// the accepted seed pins it; the definition's standing <see cref="SpeechProfile"/> then governs only characters that
/// author no options.
/// </summary>
public sealed record SpeechProfileOption(SpeechProfile Profile, decimal Weight);
