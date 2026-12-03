using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// 2026-12-02 (THE STAGING IS DATA): an act is a KIND of act; the position and the state of dress are staging. These
/// proofs pin the reading the act contract takes from data — the frame's position table filtered by the place's
/// surfaces, and the exposure between them capped by the place's undress limit — so the act's own mechanics never have
/// to carry a picture again.
/// </summary>
public sealed class ActStagingTests
{
    private static readonly string[] BedAndFloor = ["bed", "floor"];
    private static readonly string[] FloorOnly = ["floor"];

    [Fact]
    public void ClothedGrind_KeepsTheClothAtTheContact_AndMayFreeHim()
    {
        var staging = Select("act.grind.through-cloth", FloorOnly, "partial");

        Assert.NotNull(staging);
        Assert.Equal("cloth", staging!.Exposure);
        // The one escalation the clothed rung may show: the trousers come open, her cloth stays at the contact.
        Assert.Contains("free his cock", staging.Step, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("inside", staging.Step, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void BareGrind_IsSkinAtTheContact_AndNeverThePenetrationThatFollows()
    {
        var staging = Select("act.grind.bare", BedAndFloor, "partial");

        Assert.NotNull(staging);
        Assert.Equal("bare", staging!.Exposure);
        Assert.Contains("neither of them gets inside the other", staging.Step, StringComparison.OrdinalIgnoreCase);
        // Bare is not "both naked": the clothes can stay on everywhere else.
        Assert.Contains("stays on", staging.Step, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void BareGrind_IsBareEvenWhereFullNudityIsAllowed()
    {
        // The bare rung is skin at the contact, not an undressing act: a room that allows full nudity does not turn 2e
        // into an undressed act.
        var staging = Select("act.grind.bare", BedAndFloor, "full");

        Assert.NotNull(staging);
        Assert.Equal("bare", staging!.Exposure);
    }

    [Fact]
    public void APlaceThatAllowsNoUndress_CapsTheBareRungAtTheCloth()
    {
        // Visible contradiction rather than a hidden default: the clause says the cloth stays, so the operator can see
        // that this act cannot actually be staged here instead of the engine inventing nudity the room forbids.
        var staging = Select("act.grind.bare", BedAndFloor, "none");

        Assert.NotNull(staging);
        Assert.Equal("cloth", staging!.Exposure);
    }

    [Fact]
    public void Penetration_IsOutOfTheClothes()
    {
        var staging = Select("act.penetrative.missionary", BedAndFloor, "full");

        Assert.NotNull(staging);
        Assert.Equal("undressed", staging!.Exposure);
    }

    [Fact]
    public void TheRegisterChoosesThePosition_NotANewAct()
    {
        // Two registers of the same bare grind, same room: the picture differs, the act does not.
        var performative = Select("act.grind.bare", BedAndFloor, "partial", "performative");
        var hesitant = Select("act.grind.bare", BedAndFloor, "partial", "hesitant");
        var hungry = Select("act.grind.bare", BedAndFloor, "partial", "hungry");

        Assert.NotNull(performative);
        Assert.NotNull(hesitant);
        Assert.NotNull(hungry);
        Assert.Equal("Cowgirl", performative!.Position);
        Assert.Equal("her", performative.Control);
        Assert.Equal("Missionary", hesitant!.Position);
        Assert.Equal("either", hesitant.Control);
        // Chair Straddle and Seated Lap need a seat, which this room does not have: the hungry register takes the
        // closest contact the room can host rather than a position it cannot.
        Assert.Equal("Cowgirl", hungry!.Position);
        Assert.NotEqual(performative.Position, hesitant.Position);
    }

    [Fact]
    public void ThePositionIsOneTheRoomCanActuallyHost()
    {
        // A wall-only place cannot host a bed or a floor position: every candidate must name a surface the room has.
        var staging = Select("act.grind.bare", ["wall"], "partial");

        Assert.NotNull(staging);
        var rule = FrameBands.Positions.Single(position => position.Key == staging!.Position);
        Assert.Contains("wall", rule.Surfaces);
    }

    [Fact]
    public void WarmUpRungs_GetNoStaging()
    {
        // 1c (a kiss) belongs to no finish-bearing family by design; staging is not invented for it.
        Assert.Null(ActStaging.Select(Payload("act.kiss"), BedAndFloor, "partial", registerKind: null));
    }

    [Fact]
    public void WithoutSurfaces_NoStagingIsInvented()
    {
        Assert.Null(ActStaging.Select(Payload("act.grind.bare"), placeSurfaces: null, "partial", registerKind: null));
        Assert.Null(ActStaging.Select(Payload("act.grind.bare"), placeSurfaces: [], "partial", registerKind: null));
        Assert.Null(ActStaging.Select(Payload("act.grind.bare"), brief: null, registerKind: null));
    }

    [Fact]
    public void AnUnknownUndressLimit_IsAConfigurationError()
    {
        var error = Assert.Throws<DramaConfigurationException>(
            () => ActStaging.Select(Payload("act.grind.bare"), BedAndFloor, "half", registerKind: null));
        Assert.Equal("DRAMA-CFG-002", error.Code);
    }

    [Fact]
    public void TheClause_NamesTheStagingAndKeepsTheBeatInIt()
    {
        var staging = ActStaging.Select(Payload("act.grind.bare"), BedAndFloor, "partial", "performative");
        var clause = ActStaging.Clause(staging!);

        Assert.StartsWith("Staged: astride him, facing him.", clause, StringComparison.Ordinal);
        Assert.Contains("She sets the rhythm.", clause, StringComparison.Ordinal);
        Assert.Contains("bare skin at the point of contact", clause, StringComparison.Ordinal);
        Assert.EndsWith("Stay in that staging for the beat.", clause, StringComparison.Ordinal);
    }

    private static StagingChoice? Select(
        string id,
        IReadOnlyList<string> surfaces,
        string undressLimit,
        string? registerKind = null)
        => ActStaging.Select(Payload(id), surfaces, undressLimit, registerKind);

    private static Storylet Payload(string id)
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(directory, id + ".md")));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
