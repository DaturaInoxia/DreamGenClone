using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay.ImageStep;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// B-166 D8 — which reference view a moment shows. The recommendation is GUIDANCE derived from recorded facts; with
/// no recorded angle it returns nothing rather than guessing, because a wrong suggestion is worse than none.
/// </summary>
public sealed class SceneViewRecommenderTests
{
    [Fact]
    public void Resolve_FacingTheCamera_RecommendsFront()
    {
        var recommendation = SceneViewRecommender.Resolve("Directed forward toward the camera", "Standing upright");

        Assert.Equal(SceneImageReferenceFaceView.Front, recommendation.FaceView);
        Assert.Equal(SceneImageReferenceBodyView.Front, recommendation.BodyView);
    }

    [Fact]
    public void Resolve_GazeLeft_RecommendsThreeQuarterLeft()
    {
        // The sightline states the FACING direction: "left" = nose to the LEFT of the frame = LEFT side shown.
        var recommendation = SceneViewRecommender.Resolve("Directed left, away from the others", "Standing upright");

        Assert.Equal(SceneImageReferenceFaceView.ThreeQuarterLeft, recommendation.FaceView);
        Assert.Equal(SceneImageReferenceBodyView.ThreeQuarterLeft, recommendation.BodyView);
    }

    [Fact]
    public void Resolve_GazeRightInProfile_RecommendsProfileRight()
    {
        // The sightline states the FACING direction: "right" = nose to the RIGHT of the frame = RIGHT side shown.
        var recommendation = SceneViewRecommender.Resolve("Directed right in profile", "Standing side-on");

        Assert.Equal(SceneImageReferenceFaceView.ProfileRight, recommendation.FaceView);
        Assert.Equal(SceneImageReferenceBodyView.ProfileRight, recommendation.BodyView);
    }

    [Fact]
    public void Resolve_PlacedLeftOfFrame_RecommendsThreeQuarterRight()
    {
        // The position states PLACEMENT: a character on the LEFT is turned toward the centre, so the camera sees their
        // RIGHT side — the opposite of the word.
        var recommendation = SceneViewRecommender.Resolve("Watching Dean", "Standing to the left of Dean");

        Assert.Equal(SceneImageReferenceFaceView.ThreeQuarterRight, recommendation.FaceView);
        Assert.Equal(SceneImageReferenceBodyView.ThreeQuarterRight, recommendation.BodyView);
    }

    [Fact]
    public void Resolve_PlacedRightOfFrame_RecommendsThreeQuarterLeft()
    {
        var recommendation = SceneViewRecommender.Resolve("Watching Dean", "Standing to the right of Dean");

        Assert.Equal(SceneImageReferenceFaceView.ThreeQuarterLeft, recommendation.FaceView);
        Assert.Equal(SceneImageReferenceBodyView.ThreeQuarterLeft, recommendation.BodyView);
    }

    /// <summary>A back view shows NO face, so recommending a face view would tell the operator to bind an image the
    /// scene cannot use. The face stays null and the basis says why.</summary>
    [Fact]
    public void Resolve_FacingAway_RecommendsTheBackBodyAndNoFace()
    {
        var recommendation = SceneViewRecommender.Resolve("Away from the camera", "Standing with her back to the camera");

        Assert.Null(recommendation.FaceView);
        Assert.Equal(SceneImageReferenceBodyView.Back, recommendation.BodyView);
        Assert.Contains("away from the camera", recommendation.Basis, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Resolve_WithNoRecordedAngle_ReturnsNothingRatherThanAGuess()
    {
        var recommendation = SceneViewRecommender.Resolve(null, null);

        Assert.True(recommendation.IsEmpty);
        Assert.Contains("no angle is recorded", recommendation.Basis, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Resolve_WithAnAngleFreeSentence_ReturnsNothing()
    {
        var recommendation = SceneViewRecommender.Resolve("Watching the fire", "Sitting quietly");

        Assert.True(recommendation.IsEmpty);
    }

    // ------------------------------------------------------------------ the full recorded stance

    /// <summary>
    /// The live shape that recommended FRONT for both characters (production group 38609edb, 2026-11-13): two people
    /// face each other, the frame places one LEFT and one RIGHT, and each v4 facing fact names the other. The nose of
    /// the character on the LEFT points frame-right, so the camera sees their RIGHT side — and the mirror image for
    /// the other. A front reference for either would condition the render on a view the frame does not show.
    /// </summary>
    [Fact]
    public void ResolveFacts_TwoCharactersFacingEachOther_RecommendsOpposingSideViews()
    {
        var dean = SceneViewRecommender.Resolve(new SceneViewFacts(
            Sightline: "down toward Becky's hair and eyes",
            Position: "standing over Becky, directly in front of her kneeling body and approximately one foot from "
                + "her face, facing forward toward her mouth",
            FacingToward: "Becky's mouth and face",
            FrameSeat: FrameHorizontal.Left,
            CameraHolderName: null,
            CameraHolderProfileKey: null,
            Cast: [new SceneViewCastMate("Becky", "p0", FrameHorizontal.Right)]));

        Assert.Equal(SceneImageReferenceFaceView.ThreeQuarterRight, dean.FaceView);
        Assert.Equal(SceneImageReferenceBodyView.ThreeQuarterRight, dean.BodyView);
        Assert.Contains("Becky", dean.Basis, StringComparison.Ordinal);
        Assert.Contains("RIGHT", dean.Basis, StringComparison.Ordinal);

        var becky = SceneViewRecommender.Resolve(new SceneViewFacts(
            Sightline: "up toward Dean's lower abdomen and face",
            Position: "kneeling on the wet concrete directly in front of Dean, facing forward toward his pelvis",
            FacingToward: "Dean's pelvis and lower abdomen",
            FrameSeat: FrameHorizontal.Right,
            CameraHolderName: null,
            CameraHolderProfileKey: null,
            Cast: [new SceneViewCastMate("Dean", "p1", FrameHorizontal.Left)]));

        Assert.Equal(SceneImageReferenceFaceView.ThreeQuarterLeft, becky.FaceView);
        Assert.Equal(SceneImageReferenceBodyView.ThreeQuarterLeft, becky.BodyView);
    }

    [Fact]
    public void ResolveFacts_FacingTowardTheCamera_RecommendsFront()
    {
        var recommendation = SceneViewRecommender.Resolve(new SceneViewFacts(
            Sightline: "straight ahead",
            Position: "standing upright",
            FacingToward: "the camera",
            FrameSeat: FrameHorizontal.Center,
            CameraHolderName: null,
            CameraHolderProfileKey: null,
            Cast: []));

        Assert.Equal(SceneImageReferenceFaceView.Front, recommendation.FaceView);
        Assert.Equal(SceneImageReferenceBodyView.Front, recommendation.BodyView);
    }

    /// <summary>A participant POV's holder IS the lens: a facing target naming them means the face is toward the
    /// camera, the same conclusion the projection's own facing reader draws.</summary>
    [Fact]
    public void ResolveFacts_FacingThePovHolder_RecommendsFront()
    {
        var recommendation = SceneViewRecommender.Resolve(new SceneViewFacts(
            Sightline: "up toward Dean's face",
            Position: "kneeling directly in front of Dean",
            FacingToward: "Dean's chest",
            FrameSeat: null,
            CameraHolderName: "Dean",
            CameraHolderProfileKey: "p1",
            Cast: []));

        Assert.Equal(SceneImageReferenceFaceView.Front, recommendation.FaceView);
        Assert.Equal(SceneImageReferenceBodyView.Front, recommendation.BodyView);
    }

    [Fact]
    public void ResolveFacts_FacingAwayFromTheCamera_RecommendsBackAndNoFace()
    {
        var recommendation = SceneViewRecommender.Resolve(new SceneViewFacts(
            Sightline: "at the boards",
            Position: "standing with her back to the room",
            FacingToward: "away from the camera",
            FrameSeat: FrameHorizontal.Left,
            CameraHolderName: null,
            CameraHolderProfileKey: null,
            Cast: []));

        Assert.Null(recommendation.FaceView);
        Assert.Equal(SceneImageReferenceBodyView.Back, recommendation.BodyView);
    }

    /// <summary>A facing target that names a person the frame does not place proves the character does not face the
    /// camera, but the side the lens is on is NOT derivable — so nothing is recommended rather than a guessed side.</summary>
    [Fact]
    public void ResolveFacts_FacingAMateWithoutSeats_ReturnsNothingRatherThanAGuess()
    {
        var recommendation = SceneViewRecommender.Resolve(new SceneViewFacts(
            Sightline: "toward her",
            Position: "standing close",
            FacingToward: "Becky's back",
            FrameSeat: null,
            CameraHolderName: null,
            CameraHolderProfileKey: null,
            Cast: [new SceneViewCastMate("Becky", "p0", null)]));

        Assert.True(recommendation.IsEmpty);
        Assert.Contains("Becky", recommendation.Basis, StringComparison.Ordinal);
    }

    /// <summary>A place feature is not the camera and not a placed person: it proves the character does not face the
    /// lens, and claims no side.</summary>
    [Fact]
    public void ResolveFacts_FacingAPlace_ReturnsNothingAndNeverFront()
    {
        var recommendation = SceneViewRecommender.Resolve(new SceneViewFacts(
            Sightline: "at the wall",
            Position: "standing still",
            FacingToward: "the tin wall beyond the workbench",
            FrameSeat: FrameHorizontal.Left,
            CameraHolderName: null,
            CameraHolderProfileKey: null,
            Cast: [new SceneViewCastMate("Becky", "p0", FrameHorizontal.Right)]));

        Assert.True(recommendation.IsEmpty);
        Assert.Contains("tin wall", recommendation.Basis, StringComparison.Ordinal);
    }

    /// <summary>The exact prose of the live record, WITHOUT a v4 facing fact: "directly in front of her" is a
    /// placement and "facing forward toward her mouth" faces the other person — neither may claim the front view.</summary>
    [Fact]
    public void Resolve_TheLivePlacementProse_DoesNotRecommendFront()
    {
        var recommendation = SceneViewRecommender.Resolve(
            "down toward Becky's hair and eyes",
            "standing over Becky, directly in front of her kneeling body and approximately one foot from her face, "
            + "facing forward toward her mouth");

        Assert.True(recommendation.IsEmpty);
    }

    /// <summary>A direction-word target names no person or place, so it claims nothing and the stance prose is read
    /// for the side — the same reading the projection gives a direction word.</summary>
    [Fact]
    public void ResolveFacts_DirectionWordTarget_ReadsTheProseSide()
    {
        var recommendation = SceneViewRecommender.Resolve(new SceneViewFacts(
            Sightline: "Directed left, away from the others",
            Position: "Standing upright",
            FacingToward: "down",
            FrameSeat: FrameHorizontal.Center,
            CameraHolderName: null,
            CameraHolderProfileKey: null,
            Cast: []));

        Assert.Equal(SceneImageReferenceFaceView.ThreeQuarterLeft, recommendation.FaceView);
        Assert.Equal(SceneImageReferenceBodyView.ThreeQuarterLeft, recommendation.BodyView);
    }

    /// <summary>Facing AWAY from a placed mate inverts the nose direction: away from a mate on the RIGHT means the
    /// nose points frame-left, so the camera sees the LEFT side.</summary>
    [Fact]
    public void ResolveFacts_FacingAwayFromAMate_RecommendsTheOppositeSide()
    {
        var recommendation = SceneViewRecommender.Resolve(new SceneViewFacts(
            Sightline: "toward the door behind her",
            Position: "standing turned from the group",
            FacingToward: "away from Becky",
            FrameSeat: FrameHorizontal.Left,
            CameraHolderName: null,
            CameraHolderProfileKey: null,
            Cast: [new SceneViewCastMate("Becky", "p0", FrameHorizontal.Right)]));

        Assert.Equal(SceneImageReferenceFaceView.ThreeQuarterLeft, recommendation.FaceView);
        Assert.Equal(SceneImageReferenceBodyView.ThreeQuarterLeft, recommendation.BodyView);
    }

    /// <summary>A recorded "profile" word deepens the derived side into a full profile, the same convention the prose
    /// reader applies.</summary>
    [Fact]
    public void ResolveFacts_WithARecordedProfileWord_RecommendsTheFullProfile()
    {
        var recommendation = SceneViewRecommender.Resolve(new SceneViewFacts(
            Sightline: "toward her, in profile",
            Position: "standing close",
            FacingToward: "Becky's mouth",
            FrameSeat: FrameHorizontal.Left,
            CameraHolderName: null,
            CameraHolderProfileKey: null,
            Cast: [new SceneViewCastMate("Becky", "p0", FrameHorizontal.Right)]));

        Assert.Equal(SceneImageReferenceFaceView.ProfileRight, recommendation.FaceView);
        Assert.Equal(SceneImageReferenceBodyView.ProfileRight, recommendation.BodyView);
    }
}
