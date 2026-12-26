using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// The writer-facing instructions for the speech bands (D-437), rewritten by D-494 after the operator reported that the
/// one-line band labels did not produce the desired prose, and re-authored by D-512 (2026-12-20) when the operator
/// corrected the third axis: it is a role-relative adoration ladder, not a husband-reference allowance. The wife's
/// ladder is cock adoration (None, Praise, Adore, Compare, Claim); the other man's and the husband's ladder is pussy
/// adoration (None, Praise, Adore). The bands are concept instructions, never example lines or a phrase library (the
/// D-437 rule).
/// <para>
/// The axes are independent and each is stated as a behaviour the writer can follow: the vocal band is HOW MUCH and
/// HOW INSISTENTLY the speaker talks, the explicit band is the VOCABULARY, and the adoration band is the CONTENT: how
/// far the speaker goes in verbally adoring the partner's body, with the wife's Compare and Claim bands naming her
/// husband. The adoration band is an allowance that activates from the authored arousal floor, not a per-beat climb;
/// when it is inactive (or None), no adoration is allowed, and the private is never a substitute for the spoken line.
/// D-525 adds the other man's independent husband-reference axis (None, Mention, Compare, Claim; see
/// <see cref="SpeechHusbandReferenceRules"/>): his pussy-adoration allowance and his husband-reference allowance are
/// separate and both use the same authored content floor.
/// </para>
/// </summary>
public static class SpeechBands
{
    /// <summary>
    /// The speaker context the scene writer needs to make the three axes concrete. Husband/Partner/Other are display
    /// names; null means the cast did not carry a name and the instruction falls back to a role description.
    /// </summary>
    public sealed record SpeechSpeaker(
        string DisplayName,
        string Role,
        string? HusbandName,
        string? PartnerName,
        string? OtherName);

    public static string VocalWord(int band) => band switch
    {
        0 => "no words at all; breath, sighs, moans - the body carries it. Do not give this speaker spoken lines.",
        1 => "one or two words at most, mostly sound; no full sentence.",
        2 => "short phrases about what they feel right now; no speech beyond that.",
        3 => "direct wants and instructions in ordinary sentences.",
        4 => "states what they want and what is happening directly, without hinting. The X band decides how explicit the "
            + "vocabulary is; do not make the words crude just because the speaker is at V4.",
        5 => "talks through the whole beat, loud and insistent; most of the dialogue is theirs; sustained demands, praise "
            + "and claim; stops only for breath. The X band decides whether the words themselves are explicit; do not "
            + "upgrade the vocabulary to match the volume.",
        _ => throw new ArgumentOutOfRangeException(nameof(band), band, "Vocal bands are V0-V5."),
    };

    public static string ExplicitWord(int band) => band switch
    {
        0 => "no sexual words; clean or oblique. The speaker can still be loud and urgent, but the vocabulary stays clean.",
        1 => "suggestive and indirect - hints, euphemism and implication; no anatomical naming.",
        2 => "explicit - the body and the act named plainly.",
        3 => "crude and obscene - raw body words, no softening.",
        _ => throw new ArgumentOutOfRangeException(nameof(band), band, "Explicit bands are X0-X3."),
    };

    /// <summary>How the independent axes compose, printed once above the per-speaker blocks.</summary>
    public const string CompositionRule =
        "The axes combine without overriding each other: the amount/voice band sets how much and how insistently the "
        + "speaker talks; the vocabulary band sets the words (V5/X1 = talks constantly and insistently, but in hints and "
        + "euphemism; V1/X3 = almost silent, but the few words are crude). The adoration band is independent too: a loud, "
        + "crude speaker can be at no adoration; a quiet, clean speaker can be at Adore. When an adoration band is active, "
        + "its behavior must happen in the spoken lines of this scene, not only in the private thoughts; the wife's cock "
        + "adoration targets the other man's cock (her Compare and Claim bands also name her husband), and the male "
        + "speaker's pussy adoration targets the wife's pussy. The husband-reference band is the other man's independent "
        + "axis: when active, he names her husband and compares himself to him in the spoken lines of this scene, not "
        + "only in the private thoughts; a loud, crude speaker can be at None while a quiet, clean speaker is at Claim. "
        + "State it in the vocabulary the X band allows.";

    /// <summary>
    /// D-568 R1/R7: how much the speaker talks in Layer A — the ordinary, deniable conversation about the surroundings.
    /// V0 stays wordless and V1 stays sparse; V2-V5 rise in amount but the subject never leaves ordinary small talk.
    /// Concept instruction only, never example lines or a phrase library (the D-437 rule).
    /// </summary>
    public static string FacadeConversationVocalWord(int band) => band switch
    {
        0 => "no conversation at all - this speaker stays wordless; breath and body carry it and no spoken words appear.",
        1 => "one or two words of ordinary small talk at most; no full sentence.",
        2 => "short phrases of ordinary small talk about the surroundings; nothing beyond that.",
        3 => "direct, answered small talk about the surroundings in ordinary sentences.",
        4 => "talks through the whole beat in ordinary conversation, plainly and without hinting. The X band decides "
            + "how explicit the vocabulary is; do not make the words crude just because the speaker is at V4.",
        5 => "carries the conversation alone, loud and insistent; most of the spoken words are theirs, sustained and "
            + "answered. The X band decides whether the words themselves are explicit; do not upgrade the vocabulary to "
            + "match the volume.",
        _ => throw new ArgumentOutOfRangeException(nameof(band), band, "Vocal bands are V0-V5."),
    };

    /// <summary>
    /// D-568 R1-R7: the common facade rules, printed once above the per-speaker blocks. Layer A is the ordinary
    /// conversation; Layer B is the whispered dirty talk under the cover; the non-spoken channel keeps the act's
    /// weight at the authored intensity. Concept instructions only, never example lines or a phrase library.
    /// </summary>
    public static string FacadeRules(int nonSpokenIntensity) =>
        "Facade voice rules for this beat: "
        + "Layer A is an ordinary, answered conversation about the surroundings - party, drinks, music, cards, the "
        + "room - at each speaker's printed V band; it is deniable small talk and never talks about the act. "
        + "Layer B is whispered fragments about the act only, spoken under the cover at each speaker's printed count "
        + "and X band; the count is a maximum, not a quota, and nothing spoken in Layer B is said at conversation "
        + "volume. "
        + "The non-spoken channel carries the act's weight for every speaker, including a wordless one: "
        + NonSpokenChannel(nonSpokenIntensity)
        + " Neither spoken layer produces a second line for the same moment: the Line-Once rule applies to both - "
        + "one rendered line per speaker per beat, conversation and whispered fragments together.";

    private static string NonSpokenChannel(int intensity) => intensity switch
    {
        0 => "prose only - the narrative carries it and no breath or body sound is added.",
        1 => "breath and caught breath; no extra quoted lines.",
        2 => "breath, body sound and a bitten-off fragment of a word; no extra quoted lines.",
        3 => "sustained explicit non-spoken emission - the body carries the act audibly; no extra quoted lines.",
        _ => throw new ArgumentOutOfRangeException(
            nameof(intensity),
            intensity,
            "Non-spoken intensity is 0-3."),
    };

    public static string Line(SpeechSpeaker speaker, SpeechBeat beat)
    {
        ArgumentNullException.ThrowIfNull(speaker);
        ArgumentNullException.ThrowIfNull(beat);

        if (beat.FacadeVoice)
        {
            return FacadeLine(speaker, beat);
        }

        // D-512 / D-525: every speaker's two content allowances are validated against the role's ladder here too
        // (session creation validates the profiles first); a band above the role's ceiling fails by name, never clamps.
        SpeechAdorationRules.Validate(speaker.Role, beat.AdorationAllowance, speaker.DisplayName);
        SpeechHusbandReferenceRules.Validate(speaker.Role, beat.HusbandReferenceAllowance, speaker.DisplayName);

        var state = beat.AdorationPermitted ? "active" : "inactive";
        var line = $"{speaker.DisplayName} speaks now:{Environment.NewLine}"
            + $"- Amount/voice (V{beat.Vocal} - {VocalName(beat.Vocal)}): {VocalWord(beat.Vocal)}{Environment.NewLine}"
            + $"- Vocabulary (X{beat.Explicit} - {ExplicitName(beat.Explicit)}): {ExplicitWord(beat.Explicit)}{Environment.NewLine}"
            + $"- {AdorationLabel(speaker.Role)} ({beat.AdorationAllowance}, {state}): {AdorationInstruction(speaker, beat)}";

        // D-525: only the other man has a husband-reference ladder; the wife's is inside her adoration Compare/Claim,
        // the husband has no husband referent and the background cast has none.
        if (DramaRoles.IsOtherMan(speaker.Role?.Trim().ToLowerInvariant()))
        {
            var referenceState = beat.HusbandReferencePermitted ? "active" : "inactive";
            line += Environment.NewLine
                + $"- Husband reference ({beat.HusbandReferenceAllowance}, {referenceState}): "
                + HusbandReferenceInstruction(speaker, beat);
        }

        return line;
    }

    /// <summary>The room-physics audibility of the pair's loudest voice. The shared scene is watcher-blind: this is room
    /// physics, never what the hidden watcher hears (the watcher's own hearing clause is the contract's job).</summary>
    public static string AudibilityLine(int maxVocal, bool facadeConversation = false) => maxVocal switch
    {
        <= 1 => RoomPhysicsLine(maxVocal, facadeConversation),
        <= 3 => RoomPhysicsLine(maxVocal, facadeConversation),
        _ => RoomPhysicsLine(maxVocal, facadeConversation),
    };

    private static string RoomPhysicsLine(int maxVocal, bool facadeConversation)
    {
        var physics = maxVocal switch
        {
            <= 1 => "Their voices stay between them: breath and sound more than words; what is said does not carry past the room.",
            <= 3 => "They speak at conversational volume: words, but quiet ones; only someone close would make them out.",
            _ => "They are loud: the words carry past the room plainly.",
        };

        return facadeConversation
            ? physics + " The ordinary conversation carries at this room-physics level; the whispered fragments and the "
                + "non-spoken sound stay under the cover and do not carry."
            : physics;
    }

    /// <summary>
    /// D-568: the facade branch of <see cref="Line"/>. The ordinary V/X/adoration/husband-reference bullets are not
    /// rendered; the speaker gets the Layer A conversation instruction, the Layer B whispered-fragment instruction,
    /// and the shared subject boundary. Roles are the facade participants (wife, bound other men, a participant
    /// husband) and an unknown role fails by name; V and X fail through the band switches.
    /// </summary>
    private static string FacadeLine(SpeechSpeaker speaker, SpeechBeat beat)
    {
        if (DramaRoles.SexOf(speaker.Role?.Trim().ToLowerInvariant()) is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Speaker '{speaker.DisplayName}' (role '{speaker.Role}') has no speech ladder, so it cannot speak in "
                + "facade voice.");
        }

        // V0-V5 and X0-X3 validate through the band switches; a whispered fragment validates its own X band.
        var whisper = beat.Whisper > 0
            ? $"Layer B - whispered fragments (max {beat.Whisper} this beat, X{beat.WhisperExplicit} - "
                + $"{ExplicitName(beat.WhisperExplicit)}): {ExplicitWord(beat.WhisperExplicit)}"
            : "Layer B - no whispered fragment is available this beat; say nothing in Layer B.";

        return $"{speaker.DisplayName} speaks now under the facade:{Environment.NewLine}"
            + $"- Facade conversation (V{beat.Vocal} - {VocalName(beat.Vocal)}): {FacadeConversationVocalWord(beat.Vocal)}{Environment.NewLine}"
            + $"- Conversation vocabulary (X{beat.Explicit} - {ExplicitName(beat.Explicit)}): {ExplicitWord(beat.Explicit)} "
            + "The subject boundary: the conversation is about ordinary surroundings only - never the act and never the "
            + "bodies.{Environment.NewLine}"
            + $"- {whisper}";
    }

    private static string VocalName(int band) => band switch
    {
        0 => "wordless",
        1 => "sparse",
        2 => "low",
        3 => "engaged",
        4 => "explicit",
        5 => "unrestrained",
        _ => throw new ArgumentOutOfRangeException(nameof(band), band, "Vocal bands are V0-V5."),
    };

    private static string ExplicitName(int band) => band switch
    {
        0 => "clean or oblique",
        1 => "suggestive, indirect",
        2 => "explicit",
        3 => "crude and obscene",
        _ => throw new ArgumentOutOfRangeException(nameof(band), band, "Explicit bands are X0-X3."),
    };

    private static string AdorationLabel(string role) => DramaRoles.SexOf(role) switch
    {
        false => "Cock adoration",
        true => "Pussy adoration",
        _ => "Adoration",
    };

    private static string AdorationInstruction(SpeechSpeaker speaker, SpeechBeat beat)
    {
        // D-512: the role decides the ladder; a band above the role's ceiling is a named configuration failure, never a
        // silent clamp. This is the prompt-side guard; session creation also checks the cast's standing profiles.
        SpeechAdorationRules.Validate(speaker.Role, beat.AdorationAllowance, speaker.DisplayName);

        var sex = DramaRoles.SexOf(speaker.Role);
        var partner = string.IsNullOrWhiteSpace(speaker.PartnerName)
            ? (sex == false ? "the other man" : "the wife")
            : speaker.PartnerName;
        var other = OtherName(speaker, partner);
        var husband = string.IsNullOrWhiteSpace(speaker.HusbandName) ? "her husband" : speaker.HusbandName;

        if (sex is null)
        {
            return "no adoration this beat - this speaker has no adoration ladder.";
        }

        if (!beat.AdorationPermitted || beat.AdorationAllowance == SpeechAdoration.None)
        {
            return sex == false
                ? $"no cock adoration this beat - she does not praise or worship {other}'s cock and makes no comparison "
                    + $"to {husband}."
                : $"no pussy adoration this beat - he does not praise or worship {partner}'s pussy.";
        }

        if (sex == false)
        {
            return beat.AdorationAllowance switch
            {
                SpeechAdoration.Praise =>
                    $"in her spoken lines - aloud to {other}, not only in her private thoughts - she makes a brief, plain "
                    + $"positive remark about {other}'s cock (one remark, not sustained adoration). No comparison to "
                    + $"{husband}; the X band sets the wording.",
                SpeechAdoration.Adore =>
                    $"in her spoken lines - aloud to {other}, not only in her private thoughts - she verbally adores "
                    + $"{other}'s cock, sustained across the beat: she names his cock and says what she loves or admires "
                    + "about it (its size, shape, feel, taste) and/or what it does to her, and returns to it. No "
                    + $"comparison to {husband}; the X band sets the wording.",
                SpeechAdoration.Compare =>
                    $"in her spoken lines - aloud to {other}, not only in her private thoughts - she verbally adores "
                    + $"{other}'s cock (as the Adore band describes) and explicitly compares it to {husband}'s cock on at "
                    + $"least one concrete axis - size/endowment, shape, feel, how it makes her feel, or what {husband} "
                    + "lacks. She names both men and the axis; a bare mention, a vague 'better' or a private thought does "
                    + "not satisfy it. The X band sets the wording.",
                SpeechAdoration.Claim =>
                    $"in her spoken lines - aloud to {other}, not only in her private thoughts - she verbally adores "
                    + $"{other}'s cock, explicitly compares it to {husband}'s naming both men, and uses it against "
                    + $"{husband}: ranks {other}'s cock above {husband}'s on a concrete axis, names what {husband} lacks, "
                    + $"or claims she wants or chooses {other}'s cock over {husband}'s. The comparison must name the axis "
                    + "and the two men; a bare mention, a vague 'better' or a private thought does not satisfy it. The X "
                    + "band sets the wording.",
                _ => throw InvalidAdoration(speaker, beat),
            };
        }

        return beat.AdorationAllowance switch
        {
            SpeechAdoration.Praise =>
                $"in his spoken lines - aloud to {partner}, not only in his private thoughts - he makes a brief, plain "
                + $"positive remark about {partner}'s pussy (one remark, not sustained adoration). The X band sets the "
                + "wording.",
            SpeechAdoration.Adore =>
                $"in his spoken lines - aloud to {partner}, not only in his private thoughts - he verbally adores "
                + $"{partner}'s pussy, sustained across the beat: he names her pussy and says what he loves or admires "
                + "about it (its look, feel, taste, tightness, wetness) and/or what it does to him, and returns to it. "
                + "The X band sets the wording.",
            _ => throw InvalidAdoration(speaker, beat),
        };
    }

    private static DramaConfigurationException InvalidAdoration(SpeechSpeaker speaker, SpeechBeat beat) => new(
        "DRAMA-CFG-002",
        $"Speaker '{speaker.DisplayName}' (role '{speaker.Role}') has speech adoration '{beat.AdorationAllowance}', which "
        + $"is outside the {SpeechAdorationRules.LadderName(speaker.Role)} ladder.");

    /// <summary>
    /// D-525: the other man's husband-reference instruction. The bands are concept instructions, never example lines or
    /// a phrase library (D-437); the X band sets the vocabulary, V how much he says.
    /// </summary>
    private static string HusbandReferenceInstruction(SpeechSpeaker speaker, SpeechBeat beat)
    {
        var partner = string.IsNullOrWhiteSpace(speaker.PartnerName) ? "the wife" : speaker.PartnerName;
        var husband = string.IsNullOrWhiteSpace(speaker.HusbandName) ? "her husband" : speaker.HusbandName;

        if (!beat.HusbandReferencePermitted || beat.HusbandReferenceAllowance == SpeechHusbandReference.None)
        {
            return $"no husband reference this beat - he does not mention {husband} or compare himself to him.";
        }

        return beat.HusbandReferenceAllowance switch
        {
            SpeechHusbandReference.Mention =>
                $"in his spoken lines - aloud to {partner}, not only in his private thoughts - he may mention {husband} "
                + "only as a passing fact (where he is, whether he knows); no comparison, ranking or claim. The X band "
                + "sets the wording.",
            SpeechHusbandReference.Compare =>
                $"in his spoken lines - aloud to {partner}, not only in his private thoughts - he explicitly compares "
                + $"himself to {husband} on a concrete axis - how he makes her feel, his cock, his skill, his stamina, or "
                + $"what {husband} lacks - and names {husband}. A bare mention, a vague 'better' or a private thought does "
                + "not satisfy it. The X band sets the wording.",
            SpeechHusbandReference.Claim =>
                $"in his spoken lines - aloud to {partner}, not only in his private thoughts - he explicitly compares "
                + $"himself to {husband} (as the Compare band describes) and uses it against him: ranks himself above "
                + $"{husband} on a concrete axis, names what {husband} lacks, or claims she wants or chooses him over "
                + $"{husband}. The comparison must name the axis and both men; a bare mention, a vague 'better' or a "
                + "private thought does not satisfy it. The X band sets the wording.",
            _ => throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Speaker '{speaker.DisplayName}' (role '{speaker.Role}') has speech husband reference "
                + $"'{beat.HusbandReferenceAllowance}', which is outside the "
                + $"{SpeechHusbandReferenceRules.LadderName(speaker.Role)} ladder."),
        };
    }

    private static string OtherName(SpeechSpeaker speaker, string partner) =>
        !string.IsNullOrWhiteSpace(speaker.OtherName) ? speaker.OtherName : "the other man";
}
