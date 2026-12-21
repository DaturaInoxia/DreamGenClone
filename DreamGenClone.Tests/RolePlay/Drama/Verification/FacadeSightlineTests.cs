using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Tests.RolePlay.Drama.Verification;

/// <summary>
/// D-239 (2026-12-08) / D-460 (2026-12-18): the deterministic facade sightline check. A <c>facade</c> scene claims the
/// husband is present but the act is hidden from him and any visible other people; a room that records no cover doing
/// that makes the claim false. The check re-reads the place, so it does not merely trust the brief's copy, and it is
/// silent whenever the engine cannot know (no brief, no place, a non-facade kind, a room with no graph, no husband
/// vantage).
/// </summary>
public sealed class FacadeSightlineTests
{
    [Fact]
    public void AFacadeBeatWithNoCoverInTheRoom_IsAContinuityViolation()
    {
        var violations = Verify(Brief(ActSituationKind.Facade, reading: null));

        var violation = Assert.Single(violations, item => item.Class == VerificationClass.Continuity);
        Assert.StartsWith(VerificationKinds.FacadeInPlainSight + ": ", violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("the act would be seen", violation.Evidence, StringComparison.Ordinal);
    }

    [Fact]
    public void AFacadeBeatWithAnAuthoredPartialSightline_PassesTheCheck()
    {
        var reading = new RoomSightline(
            "game-room.card-chair",
            "the chair at the card table",
            "game-room.card-table",
            "the card table",
            "table",
            "partial",
            "faces and hands above the table; the lap hidden");

        var violations = Verify(Brief(ActSituationKind.Facade, reading));

        Assert.DoesNotContain(violations, item => item.Class == VerificationClass.Continuity);
    }

    [Fact]
    public void ANonFacadeBeat_IsNotChecked()
    {
        var violations = Verify(Brief(ActSituationKind.Open, reading: null));

        Assert.DoesNotContain(violations, item => item.Class == VerificationClass.Continuity);
    }

    [Fact]
    public void AFacadeApproach_ThatIsNotAContactAct_IsNotChecked()
    {
        // D-235's step 19 was an APPROACH in a facade scene: it needs no cover, and the room's graph must not turn it
        // into a contradiction.
        var violations = Verify(Brief(ActSituationKind.Facade, reading: null, contactAct: false));

        Assert.DoesNotContain(violations, item => item.Class == VerificationClass.Continuity);
    }

    private static IReadOnlyList<VerificationViolation> Verify(SceneBrief brief)
    {
        var plans = new[] { DramaVerifyFixtures.Position("becky", DramaVerifyFixtures.Contract("becky")) };
        var scene = new PositionRender(DeterministicVerifier.SceneAgentId, "<public>She waits.</public>");
        return DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            plans,
            [new PositionRender("becky", "<public>She waits.</public>")],
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            scene,
            plans,
            Brief: brief,
            ScenePlace: Place()));
    }

    private static SceneBrief Brief(ActSituationKind kind, RoomSightline? reading, bool contactAct = true) => new(
        "party",
        "The party",
        "long",
        "Normal",
        "one stage",
        1,
        1,
        4,
        8,
        8,
        1,
        2,
        "now",
        "high",
        "seen",
        "full",
        "none",
        "none",
        "muffled",
        "You believe you are alone here: nobody else is in this room.",
        [],
        [],
        [],
        [],
        [],
        [],
        [],
        [],
        ["a"],
        ["a"],
        Situation: new ActSituation(kind, 4, false, 0),
        FacadeSightline: reading,
        ContactAct: contactAct);

    private static LocationDefinition Place() => new(
        "game-room",
        "Game room",
        "game-room",
        25m,
        ["hallway"],
        "A converted back room with a card table and a low couch.",
        Surfaces: ["table", "seat", "floor", "wall"],
        UndressLimit: "partial",
        Facilities: [],
        Sound: "carries",
        WalkIn: true,
        Opportunity: "some",
        OwnerRole: "shared",
        CoverZones:
        [
            new CoverZone(
                "game-room.card-table",
                "the card table",
                "table",
                "waist",
                "opaque",
                "fixed",
                ["lap", "lower-body", "seated-act"],
                "by the window"),
        ],
        Vantages:
        [
            new Vantage(
                "game-room.card-chair",
                "the chair at the card table",
                "chair",
                "seated",
                ["husband"],
                "the table",
                "the east wall"),
        ],
        Sightlines:
        [
            new Sightline(
                "game-room.card-chair->card-table",
                "game-room.card-chair",
                "game-room.card-table",
                ["game-room.card-table"],
                "partial",
                "faces and hands above the table; the lap hidden",
                "Seated eye about four feet."),
        ]);
}
