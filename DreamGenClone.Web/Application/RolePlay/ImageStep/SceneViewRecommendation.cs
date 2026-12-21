using DreamGenClone.Domain.RolePlay;

namespace DreamGenClone.Web.Application.RolePlay.ImageStep;

/// <summary>
/// Which face and body reference VIEW a character's recorded stance suggests for one scene (B-166 D8).
/// </summary>
/// <param name="FaceView">The face angle nearest the head angle the scene shows, or null when none is recorded.</param>
/// <param name="BodyView">The body angle the scene shows, or null when none is recorded.</param>
/// <param name="Basis">
/// The recorded fact the recommendation came from, in the operator's words, or the reason there is none. Shown beside
/// the view selector so the operator can judge the suggestion instead of trusting it.
/// </param>
public sealed record SceneViewRecommendation(
    SceneImageReferenceFaceView? FaceView,
    SceneImageReferenceBodyView? BodyView,
    string Basis)
{
    /// <summary>No angle recorded — the operator picks, and the step must not pre-select a view.</summary>
    public bool IsEmpty => FaceView is null && BodyView is null;
}

/// <summary>
/// One other person the moment records, with the frame seat the render's own blocking gives them.
/// </summary>
/// <param name="Name">The character's story name, the form a facing target most often records.</param>
/// <param name="ProfileKey">The participant profile key the enrichment may record instead of the name.</param>
/// <param name="FrameSeat">Where the render's frame places them, or null when the frame records no placement.</param>
public sealed record SceneViewCastMate(string Name, string ProfileKey, FrameHorizontal? FrameSeat);

/// <summary>
/// The recorded facts one character's view recommendation is derived from: their own stance prose and v4
/// <c>facing.toward</c> fact, the frame seat the brief's blocking gives them, the POV's camera holder (null for an
/// Omniscient frame) and the other people the moment records.
/// </summary>
/// <remarks>
/// A recommendation that reads only the stance prose (the two-string <see cref="SceneViewRecommender.Resolve"/>
/// overload) misses the two facts that decide the view most often: the v4 facing fact, which states whom the body
/// faces without prose pattern-matching, and the frame seat, which states which side of the character the render's
/// own frame shows. Production group 38609edb (2026-11-13) recommended FRONT for two characters facing each other
/// because their prose said "directly in front of her" and "facing forward toward her mouth" — placement and
/// other-person facing, read as camera-facing. The facts this record carries are what expose that error.
/// </remarks>
public sealed record SceneViewFacts(
    string? Sightline,
    string? Position,
    string? FacingToward,
    FrameHorizontal? FrameSeat,
    string? CameraHolderName,
    string? CameraHolderProfileKey,
    IReadOnlyList<SceneViewCastMate> Cast);

/// <summary>
/// Derives the reference VIEW a scene shows from the facts the brief already records.
/// </summary>
/// <remarks>
/// <para>
/// Binding a front face to a moment whose person is turned away is a real, repeated failure mode: the reference wins
/// over the prose and the render comes back facing the wrong way. The pack already knows which views it has, so the
/// missing piece is only "which one does THIS moment show" — and that is recorded in the character's stance and
/// sightline.
/// </para>
/// <para>
/// "Left"/"right" are read in FRAME terms (a left profile is "her nose pointing to the left of the frame" — see the
/// qwen-21-native-reference RUNBOOK). The two inputs mean different things and are read separately: a SIGHTLINE of
/// "gaze left" means the nose points left, so the camera sees the LEFT side; a POSITION of "to the left of Dean" places
/// the character left-of-frame, where they are turned toward the centre and the camera sees their RIGHT side.
/// </para>
/// <para>
/// This is GUIDANCE and nothing else. It never selects, substitutes or falls back to another view: a step with no
/// recorded angle says so, and a recommended view the pack has not approved fails by name where the caller binds it.
/// </para>
/// </remarks>
public static class SceneViewRecommender
{
    /// <summary>The recommendation for a character's recorded stance and sightline.</summary>
    /// <param name="sightline">The character's recorded sightline, or null.</param>
    /// <param name="stance">The character's recorded position/stance, or null.</param>
    public static SceneViewRecommendation Resolve(string? sightline, string? stance)
    {        var text = $"{sightline} {stance}".Trim();
        if (text.Length == 0)
        {
            return None("no angle is recorded on this brief");
        }

        // Back first: a turned-away body shows the back view and NO face, so recommending a face would be wrong.
        if (Contains(text, "away from the camera") || Contains(text, " back to ") || Contains(text, "back to the camera")
            || Contains(text, "from behind") || Contains(text, "behind her") || Contains(text, "behind him"))
        {
            return new SceneViewRecommendation(null, SceneImageReferenceBodyView.Back, "the character faces away from the camera");
        }

        var profile = RecordsProfileWord(sightline, position: stance);

        // The SIGHTLINE is the gaze/facing DIRECTION, recorded in frame terms ("gaze left", "Directed right"). "Left"
        // means the nose points to the LEFT of the frame, so the camera sees the LEFT side. It is read FIRST because it
        // is the direct statement of which way the character faces.
        if (HasWord(sightline ?? string.Empty, "left"))
        {
            return Side(profile, leftSide: true,
                "the recorded sightline looks to the LEFT of the frame, so the camera sees their LEFT side");
        }

        if (HasWord(sightline ?? string.Empty, "right"))
        {
            return Side(profile, leftSide: false,
                "the recorded sightline looks to the RIGHT of the frame, so the camera sees their RIGHT side");
        }

        // The POSITION is where the character stands in the frame ("to the left of Dean"). A character on the LEFT is
        // turned toward the centre — to the right — so the camera sees their RIGHT side: the word maps to the OPPOSITE
        // reference. This frame-placement rule is the opposite of the gaze rule above, which is why the two fields are
        // read separately instead of concatenated.
        if (HasWord(stance ?? string.Empty, "left"))
        {
            return Side(profile, leftSide: false,
                "the recorded position places the character on the LEFT of the frame, so the camera sees their RIGHT side");
        }

        if (HasWord(stance ?? string.Empty, "right"))
        {
            return Side(profile, leftSide: true,
                "the recorded position places the character on the RIGHT of the frame, so the camera sees their LEFT side");
        }

        // Only words that name the LENS claim the front view. "Directly in front of her kneeling body" is a PLACEMENT
        // relative to another person and "facing forward toward her mouth" faces HER — reading either as camera-facing
        // recommended a front reference for two characters facing each other (production group 38609edb, 2026-11-13).
        // The v4 facing fact is the exact statement of camera-facing when the record carries one; this prose branch is
        // for the records that do not.
        if (NamesTheCamera(text))
        {
            return new SceneViewRecommendation(
                SceneImageReferenceFaceView.Front,
                SceneImageReferenceBodyView.Front,
                "the recorded stance or sightline faces the camera");
        }

        return None("the recorded stance and sightline name no angle");
    }

    /// <summary>
    /// The recommendation from a character's FULL recorded stance: the v4 facing fact first (it is the exact statement
    /// of whom the body faces), the frame's own blocking for the side, and the stance prose for the records that carry
    /// no facing fact or only a direction word.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The v4 <c>facing.toward</c> fact is read the way <see cref="SceneImagePovProjection"/> reads it: naming the
    /// camera (a participant POV's holder, or the words for the lens) is the front view; naming another cast member
    /// faces THAT person, never the lens. With both seats known the side follows from the frame the render itself
    /// states — the nose points from this character's seat toward the mate's seat, and the camera sees the side the
    /// nose points to, the same reading the sightline rule states. Without both seats the side is NOT derivable, and
    /// the recommendation says so rather than guessing one.
    /// </para>
    /// <para>
    /// A direction-word target ("down", "forward") names no person or place, so it claims nothing — the projection
    /// reads it the same way — and the stance prose is read instead. A place feature or body area ("the tin wall",
    /// "his own hands") proves the character does NOT face the camera but says nothing about which side the lens is
    /// on, so the prose is read for the side and the facing fact is stated as the reason when it records none.
    /// </para>
    /// </remarks>
    public static SceneViewRecommendation Resolve(SceneViewFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var toward = BlankAsNull(facts.FacingToward);
        if (toward is null)
        {
            return Resolve(facts.Sightline, facts.Position);
        }

        var target = StripFacingPrefixes(toward);
        var away = RelationAwayFrom(target, out var named);

        // The camera itself: a participant POV's holder, or the words that name the lens. Facing it is the front view;
        // facing away from it is the back, which shows no face.
        if (NamesCamera(named, facts))
        {
            return away
                ? new SceneViewRecommendation(
                    null, SceneImageReferenceBodyView.Back, "the recorded facing is away from the camera")
                : new SceneViewRecommendation(
                    SceneImageReferenceFaceView.Front,
                    SceneImageReferenceBodyView.Front,
                    "the recorded facing names the camera");
        }

        var mate = MatchMate(named, facts.Cast);
        if (mate is { FrameSeat: { } mateSeat } && facts.FrameSeat is { } ownSeat && mateSeat != ownSeat)
        {
            // The nose points from this character's seat TOWARD the mate's seat (or away from it), and the camera sees
            // the side the nose points to. Seat order is frame order (Left < Center < Right), so a mate seated to my
            // right means my nose points frame-right and the camera sees my RIGHT side; facing away from them inverts it.
            var leftSide = away ? mateSeat > ownSeat : mateSeat < ownSeat;
            return Side(
                RecordsProfileWord(facts.Sightline, facts.Position),
                leftSide,
                $"the recorded facing is {(away ? "away from" : "toward")} {mate.Name}, whom the frame places "
                + $"{PlaceWord(mateSeat)}, so the camera sees their {(leftSide ? "LEFT" : "RIGHT")} side");
        }

        // No side derivable from the facing fact so far: the stance prose is read (it may record the side itself, and
        // a direction-word target claims nothing of its own), and when it records nothing the facing fact is the
        // stated reason there is no suggestion.
        var prose = Resolve(facts.Sightline, facts.Position);
        if (!prose.IsEmpty)
        {
            return prose;
        }

        return None(
            mate is not null
                ? $"the recorded facing is {(away ? "away from" : "toward")} {mate.Name}, so the camera does not see "
                    + "their front, but the frame records no placement, so no side is derivable"
                : IsDirectionWord(named)
                    ? $"the recorded facing is the direction \"{named}\", which names no camera side, and the stance records no angle"
                    : $"the recorded facing is {(away ? "away from" : "toward")} {named}, so the camera does not see "
                        + "their front, and the stance records no side");
    }

    /// <summary>A left- or right-side view at the recorded depth (three-quarter vs full profile).</summary>
    private static SceneViewRecommendation Side(bool profile, bool leftSide, string basis) => leftSide
        ? new SceneViewRecommendation(
            profile ? SceneImageReferenceFaceView.ProfileLeft : SceneImageReferenceFaceView.ThreeQuarterLeft,
            profile ? SceneImageReferenceBodyView.ProfileLeft : SceneImageReferenceBodyView.ThreeQuarterLeft,
            basis)
        : new SceneViewRecommendation(
            profile ? SceneImageReferenceFaceView.ProfileRight : SceneImageReferenceFaceView.ThreeQuarterRight,
            profile ? SceneImageReferenceBodyView.ProfileRight : SceneImageReferenceBodyView.ThreeQuarterRight,
            basis);

    private static SceneViewRecommendation None(string basis) => new(null, null, basis);

    /// <summary>Whether the stance prose names the LENS rather than a person or a place.</summary>
    /// <remarks>
    /// "In front of Becky" is a placement relative to another person and "facing forward toward her mouth" faces HER,
    /// not the lens — the exact false positives that recommended a front reference for two characters facing each
    /// other (production group 38609edb, 2026-11-13). Only a phrase whose object is the camera, the viewer or the lens
    /// claims the front view here.
    /// </remarks>
    private static bool NamesTheCamera(string text)
        => CameraFacingPattern.IsMatch(text);

    private static readonly System.Text.RegularExpressions.Regex CameraFacingPattern = new(
        @"\b(?:toward|towards|facing|faces|faced|face|at|into|to)\s+(?:the\s+)?(?:camera|viewer|lens)\b",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase
        | System.Text.RegularExpressions.RegexOptions.CultureInvariant
        | System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>Whether the recorded prose marks the depth of the angle (a full profile rather than a three-quarter).</summary>
    private static bool RecordsProfileWord(string? sightline, string? position)
        => Contains($"{sightline} {position}", "profile");

    /// <summary>Whether a stripped facing target names the camera: the lens words, or the POV's holder.</summary>
    private static bool NamesCamera(string target, SceneViewFacts facts)
        => Contains(target, "camera")
            || Contains(target, "viewer")
            || Contains(target, "lens")
            || (!string.IsNullOrWhiteSpace(facts.CameraHolderName)
                && Contains(target, facts.CameraHolderName.Trim()))
            || (!string.IsNullOrWhiteSpace(facts.CameraHolderProfileKey)
                && HasWord(target, facts.CameraHolderProfileKey.Trim()));

    /// <summary>
    /// The cast member a facing target names, or null. The target is matched by NAME containment (the way
    /// <c>SceneStagingStatement</c> rewrites "Becky's mouth and face") or by whole profile key, and the LONGEST name
    /// wins so "Dean" cannot claim a target written for "Deanna".
    /// </summary>
    private static SceneViewCastMate? MatchMate(string target, IReadOnlyList<SceneViewCastMate> cast)
    {
        SceneViewCastMate? best = null;
        foreach (var mate in cast)
        {
            if (mate is null)
            {
                continue;
            }

            var byName = !string.IsNullOrWhiteSpace(mate.Name)
                && Contains(target, mate.Name.Trim());
            var byKey = !string.IsNullOrWhiteSpace(mate.ProfileKey)
                && HasWord(target, mate.ProfileKey.Trim());
            if (!byName && !byKey)
            {
                continue;
            }

            if (best is null || (mate.Name?.Length ?? 0) > (best.Name?.Length ?? 0))
            {
                best = mate;
            }
        }

        return best;
    }

    /// <summary>
    /// Whether the facing relation is INVERTED ("away from Dean"), and the thing it is inverted from. Searched anywhere
    /// in the target, because the prefix strip above removes only the leading preposition and "facing away from Dean"
    /// still carries the phrase after it.
    /// </summary>
    private static bool RelationAwayFrom(string target, out string named)
    {
        const string marker = "away from";
        var index = target.LastIndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
        {
            named = target;
            return false;
        }

        named = target[(index + marker.Length)..].Trim();
        return true;
    }

    /// <summary>
    /// The thing a recorded facing target names, with a leading preposition ("toward", "facing") removed — the same
    /// strip <see cref="SceneImagePovProjection"/> and the enrichment parser apply, so all three read one fact the
    /// same way.
    /// </summary>
    private static string StripFacingPrefixes(string target)
    {
        var value = target.Trim().TrimEnd('.', ',', ';', ':');
        foreach (var prefix in FacingPrefixes)
        {
            if (value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                value = value[prefix.Length..].Trim();
                break;
            }
        }

        return value;
    }

    /// <summary>Leading words a recorded facing target may carry before the thing it names.</summary>
    private static readonly string[] FacingPrefixes =
        ["facing toward ", "facing towards ", "towards ", "toward ", "facing ", "to ", "at "];

    /// <summary>
    /// Whether a facing target is a bare direction rather than a named thing — the same list
    /// <see cref="SceneImagePovProjection"/> reads. A direction names no target, so it cannot establish which side of
    /// the subject a camera is on, and the stance prose is read instead.
    /// </summary>
    private static bool IsDirectionWord(string target)
        => target is
            "forward" or "forwards" or "ahead" or "backward" or "backwards" or "back"
            or "up" or "down" or "left" or "right" or "straight" or "outward" or "inward";

    /// <summary>Where the frame places the mate, in the operator's words.</summary>
    private static string PlaceWord(FrameHorizontal seat) => seat switch
    {
        FrameHorizontal.Left => "on the LEFT of the frame",
        FrameHorizontal.Center => "in the CENTER of the frame",
        FrameHorizontal.Right => "on the RIGHT of the frame",
        _ => "somewhere the frame does not place"
    };

    private static string? BlankAsNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool Contains(string text, string value)
        => text.Contains(value, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// A WHOLE-WORD match. "upright" contains "right" and "leftover" contains "left", so a substring test would
    /// recommend a three-quarter view for an upright stance — the exact kind of confident nonsense this must not emit.
    /// </summary>
    private static bool HasWord(string text, string word)
        => System.Text.RegularExpressions.Regex.IsMatch(
            text,
            $@"(?<![\p{{L}}\p{{N}}]){System.Text.RegularExpressions.Regex.Escape(word)}(?![\p{{L}}\p{{N}}])",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);
}
