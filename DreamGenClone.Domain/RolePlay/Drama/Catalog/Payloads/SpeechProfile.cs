using System.Text.Json.Serialization;

namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>
/// D-512 (2026-12-20, operator correction of D-437): the role-relative adoration speech band a character's profile
/// allows. It replaces the misunderstood husband-reference allowance: the wife's ladder is cock adoration (None, Praise,
/// Adore, Compare, Claim) and the other man's (and the husband's) ladder is pussy adoration (None, Praise, Adore). It is
/// a disposition/allowance activated from the authored arousal floor, never a per-beat climb. The compare/claim bands
/// are the wife's: Compare names her husband, Claim uses the comparison against him.
/// </summary>
public enum SpeechAdoration
{
    None = 0,
    Praise = 1,
    Adore = 2,
    Compare = 3,
    Claim = 4,
}

/// <summary>
/// D-525 (2026-12-21, operator): the other man's restored husband-reference ladder. D-437's original third axis allowed
/// the other man to mention/compare her husband; D-512's adoration migration folded his Compare/Humiliate into Adore and
/// the axis disappeared. This is a separate content axis, independent of his pussy adoration: None, Mention, Compare,
/// Claim. The wife's husband reference stays the Compare/Claim bands of her cock-adoration ladder (D-512); the other
/// man's is this axis; the husband and background cast have no husband referent (ceiling None).
/// </summary>
public enum SpeechHusbandReference
{
    None = 0,
    Mention = 1,
    Compare = 2,
    Claim = 3,
}

/// <summary>
/// D-437 (ruled 2026-12-18, §0 ruling 2) / D-512 (2026-12-20): the character's authored speech range, on the
/// <c>CharacterDefinition</c> beside the voice line. The voice line is the diction/rhythm cue; this profile is the RANGE
/// cue: how much the character says (<c>Vocal</c>, bands V0-V5), how dirty the words get (<c>Explicit</c>, bands X0-X3),
/// the role-relative adoration allowance, and (D-525) the other man's independent husband-reference allowance. The range
/// is stable per character; the per-encounter mode and the per-beat
/// band live in the journal, never here. Authored for every cast member (§0 ruling 3): a missing profile is a named
/// payload failure, never an inferred default.
/// <para>
/// The two range axes are deliberately independent (§0: a near-silent woman can use obscene words under her breath; a
/// loud woman can speak in clean, urgent pleas), and neither is a heat level: explicitness is additionally capped by the
/// resolved rung's <c>SpeechExplicitnessCeiling</c>, while vocal presence is never rung-capped. The adoration band is an
/// allowance (a mode), not a climb: it activates from the arousal floor and is independent of V/X (a loud, crude speaker
/// can be at None; a quiet, clean speaker can be at Adore).
/// </para>
/// </summary>
public sealed record SpeechProfile(
    [property: JsonRequired] int VocalMin,
    [property: JsonRequired] int VocalMax,
    [property: JsonRequired] int ExplicitMin,
    [property: JsonRequired] int ExplicitMax,
    [property: JsonRequired] SpeechAdoration Adoration,
    [property: JsonRequired] SpeechHusbandReference HusbandReference)
{
    /// <summary>The vocal-presence bands are V0 (wordless) through V5 (unrestrained).</summary>
    public const int VocalFloor = 0;
    public const int VocalCeiling = 5;

    /// <summary>The explicitness bands are X0 (clean or oblique) through X3 (crude and obscene).</summary>
    public const int ExplicitFloor = 0;
    public const int ExplicitCeiling = 3;

    /// <summary>The wife's cock-adoration ladder is None through Claim; the male ladder is None through Adore.</summary>
    public const SpeechAdoration AdorationFloor = SpeechAdoration.None;
    public const SpeechAdoration WifeAdorationCeiling = SpeechAdoration.Claim;
    public const SpeechAdoration PussyAdorationCeiling = SpeechAdoration.Adore;

    /// <summary>D-525: the other man's husband-reference ladder is None through Claim; every other role has None only.</summary>
    public const SpeechHusbandReference HusbandReferenceFloor = SpeechHusbandReference.None;
    public const SpeechHusbandReference OtherManHusbandReferenceCeiling = SpeechHusbandReference.Claim;
}

/// <summary>
/// D-437 (§0 ruling 11, 2026-12-18): one weighted speech-profile option a character may offer the session draw. When a
/// definition authors options, genesis draws one per session (like the personality presets), the review shows it, and
/// the accepted seed pins it; the definition's standing <see cref="SpeechProfile"/> then governs only characters that
/// author no options.
/// </summary>
public sealed record SpeechProfileOption(SpeechProfile Profile, decimal Weight);
