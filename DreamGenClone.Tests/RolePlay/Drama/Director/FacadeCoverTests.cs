using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-521: a facade contact act that opens the encounter used the room's cover reading, but that reading was never
/// written into state. The facade-only beats read cover/cover-change; these tests pin the bridge and its boundaries.
/// </summary>
public sealed class FacadeCoverTests
{
    private const string Wife = "wife-id";
    private const string Other = "other-id";

    private static readonly IReadOnlyDictionary<string, string> Bindings =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
        };

    private static readonly RoomSightline Sightline =
        new("living-room.hearth-couch", "the long couch at the hearth", "living-room.couch-back-hearth",
            "the long couch's back", "sofa", "partial", "heads over the back; hands and lap hidden");

    [Fact]
    public void TheOpeningFacadeAct_RecordsTheCoverChangeAndConcealment()
    {
        var effects = FacadeCover.Effects(
            Bindings,
            Sightline,
            sceneNumber: 1,
            opensScene: true,
            actLanded: true,
            facadeContactAct: true,
            facts: []);

        Assert.Collection(
            effects,
            effect => Assert.Equal("fact('cover', {a: wife, b: other, kind: 'sofa', scope: 'facade'}, channel: 'Private')", effect),
            effect => Assert.Equal(
                "fact('cover-change', {a: wife, b: other, to: 'sofa', how: 'taken', scene: 1, scope: 'facade'}, channel: 'Public')",
                effect),
            effect => Assert.Equal("set(dyad(wife, other).concealment, 50)", effect));
    }

    [Fact]
    public void ANonOpeningBeat_DoesNotWriteTheCover()
    {
        Assert.Empty(FacadeCover.Effects(Bindings, Sightline, sceneNumber: 1, opensScene: false, actLanded: true,
            facadeContactAct: true, facts: []));
    }

    [Fact]
    public void AnUnlandedOpeningAct_DoesNotWriteTheCover()
    {
        Assert.Empty(FacadeCover.Effects(Bindings, Sightline, sceneNumber: 1, opensScene: true, actLanded: false,
            facadeContactAct: true, facts: []));
    }

    [Fact]
    public void ANonFacadeAct_DoesNotWriteTheCover()
    {
        Assert.Empty(FacadeCover.Effects(Bindings, Sightline, sceneNumber: 1, opensScene: true, actLanded: true,
            facadeContactAct: false, facts: []));
    }

    [Fact]
    public void AnExistingPairCover_IsNotOverwritten()
    {
        var facts = new[]
        {
            new Fact(
                "f-cover",
                "cover",
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = Wife,
                    ["b"] = Other,
                    ["kind"] = "table",
                },
                "Engine",
                "Private",
                Truth: true,
                ClockMinute: 0,
                StepIndex: 1,
                IsMilestone: false,
                PlannedCheckId: null,
                EvidenceSpan: null),
        };

        Assert.Empty(FacadeCover.Effects(Bindings, Sightline, sceneNumber: 1, opensScene: true, actLanded: true,
            facadeContactAct: true, facts: facts));
    }

    [Fact]
    public void AFacadeScopedCover_IsNotTheBriefCover_WhileAnOrdinaryCoverIs()
    {
        Assert.True(FacadeCover.IsFacadeScopedCover([CoverFact("facade")], Wife, Other));
        Assert.False(FacadeCover.IsFacadeScopedCover([CoverFact(null)], Wife, Other));
    }

    private static Fact CoverFact(string? scope)
    {
        var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = Wife,
            ["b"] = Other,
            ["kind"] = "sofa",
        };
        if (scope is not null)
        {
            args["scope"] = scope;
        }

        return new Fact(
            "f-cover",
            "cover",
            args,
            "Engine",
            "Private",
            Truth: true,
            ClockMinute: 0,
            StepIndex: 1,
            IsMilestone: false,
            PlannedCheckId: null,
            EvidenceSpan: null);
    }

    [Fact]
    public void TheCouchCoverKind_IsThePartialCoverTheRoomGraphNames()
    {
        Assert.Equal(CoverLift.Partial, FrameBands.LiftOf("sofa"));
    }

    [Fact]
    public void ASightlineWithoutACoverKind_FailsLoudly()
    {
        var sightline = Sightline with { ZoneKind = string.Empty };

        Assert.Throws<DramaConfigurationException>(() =>
            FacadeCover.Effects(Bindings, sightline, sceneNumber: 1, opensScene: true, actLanded: true,
                facadeContactAct: true, facts: []));
    }
}
