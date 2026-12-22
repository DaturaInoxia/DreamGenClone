using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-242 (2026-12-08, operator's facade brainstorm): the cover is the capacity, not a wall. A facade contact act is
/// drawable only when the room's authored cover hides its family from the husband's vantage; when no cover fits, the act
/// carries `facade:no-cover` and the pair's route is the cover/slip. The check is the selection's half of the same room
/// reading the brief prints and the verifier's `facadeInPlainSight` enforces.
/// </summary>
public sealed class FacadeCoverCapacityTests
{
    [Fact]
    public void AFacadeContactAct_IsNotDrawable_WhenTheRoomHasNoCoverThatFits()
    {
        var outcome = Select([Act()], [Room(withCover: false)], facade: true);

        var row = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.touch.clothed");
        Assert.False(row.Eligible, string.Join(",", row.Failed));
        Assert.Contains("facade:no-cover", row.Failed);
    }

    [Fact]
    public void AFacadeContactAct_IsDrawable_WhenTheCoverHidesItFromTheHusbandsVantage()
    {
        var outcome = Select([Act()], [Room(withCover: true)], facade: true);

        var row = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.touch.clothed");
        Assert.True(row.Eligible, string.Join(",", row.Failed));
        Assert.DoesNotContain("facade:no-cover", row.Failed);
        Assert.True(row.Salience > 0m);
    }

    [Fact]
    public void TheSameAct_OutsideAFacadeScene_IsNotAskedForACover()
    {
        var outcome = Select([Act()], [Room(withCover: false)], facade: false);

        var row = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.touch.clothed");
        Assert.True(row.Eligible, string.Join(",", row.Failed));
        Assert.DoesNotContain("facade:no-cover", row.Failed);
    }

    /// <summary>
    /// D-460 (2026-12-18): a kiss is a face-level contact act. A waist-high cover hides the lap and hands in this room
    /// but leaves the kiss itself in plain sight; it is not drawable even when the lap-level clothed touch is.
    /// </summary>
    [Fact]
    public void AKiss_BehindALapCover_WithThePartyPresent_IsNotDrawable()
    {
        var outcome = Select(
            [Kiss(), Act()],
            [Room(withCover: true, guestsVantage: true, guestsSightlineState: "partial")],
            facade: true,
            withGuests: true);

        var kiss = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.kiss");
        Assert.False(kiss.Eligible, string.Join(",", kiss.Failed));
        Assert.Contains("facade:no-cover", kiss.Failed);

        var touch = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.touch.clothed");
        Assert.True(touch.Eligible, string.Join(",", touch.Failed));
    }

    /// <summary>D-460: the same lap-level cover still supports the covered facade touch with the guests in the room.</summary>
    [Fact]
    public void AClothedTouch_BehindTheLapCover_WithThePartyPresent_IsDrawable()
    {
        var outcome = Select(
            [Act()],
            [Room(withCover: true, guestsVantage: true, guestsSightlineState: "partial")],
            facade: true,
            withGuests: true);

        var row = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.touch.clothed");
        Assert.True(row.Eligible, string.Join(",", row.Failed));
        Assert.DoesNotContain("facade:no-cover", row.Failed);
    }

    /// <summary>
    /// D-462 (2026-12-18): the hold is face-level like the kiss (the operator: "act hold is like act kissing, not
    /// where the husband or other people can see"). The lap cover that hides the hands is not enough.
    /// </summary>
    [Fact]
    public void AHold_BehindALapCover_WithThePartyPresent_IsNotDrawable()
    {
        var outcome = Select(
            [Hold()],
            [Room(withCover: true, guestsVantage: true, guestsSightlineState: "partial")],
            facade: true,
            withGuests: true);

        var row = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.hold");
        Assert.False(row.Eligible, string.Join(",", row.Failed));
        Assert.Contains("facade:no-cover", row.Failed);
    }

    /// <summary>D-460: a room with a full-height cover can hide a kiss from the husband alone; the kiss is not banned.</summary>
    [Fact]
    public void AKiss_BehindAFaceCover_WithOnlyTheHusbandPresent_IsDrawable()
    {
        var outcome = Select([Kiss()], [Room(withCover: true, faceCover: true)], facade: true);

        var row = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.kiss");
        Assert.True(row.Eligible, string.Join(",", row.Failed));
        Assert.DoesNotContain("facade:no-cover", row.Failed);
    }

    /// <summary>
    /// D-460: the guests are an audience. A face cover hidden from the husband but clear from the guest vantage does not
    /// hide the kiss from the room, so the kiss is not drawable with the guests present.
    /// </summary>
    [Fact]
    public void AKiss_BehindAFaceCover_WhenTheGuestsCanSeeIt_IsNotDrawable()
    {
        var outcome = Select(
            [Kiss()],
            [Room(withCover: true, faceCover: true, guestsVantage: true, guestsSightlineState: "clear")],
            facade: true,
            withGuests: true);

        var row = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.kiss");
        Assert.False(row.Eligible, string.Join(",", row.Failed));
        Assert.Contains("facade:no-cover", row.Failed);
    }

    /// <summary>D-460: an open room with guests and no husband cannot host the covered contact either.</summary>
    [Fact]
    public void AClothedTouch_InAnOpenRoom_WithGuestsPresent_IsNotDrawable()
    {
        var outcome = Select(
            [Act()],
            [Room(withCover: false, guestsVantage: true, withHusbandVantage: false)],
            facade: false,
            actKind: "open",
            withGuests: true,
            withHusband: false);

        var row = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.touch.clothed");
        Assert.False(row.Eligible, string.Join(",", row.Failed));
        Assert.Contains("contact:no-cover", row.Failed);
    }

    [Fact]
    public void ContactAudience_ExcludesBoundParticipantsAndIncludesVisiblePrincipalOtherMen()
    {
        var room = Room(withCover: false, withHusbandVantage: false);
        var pairOnly = Select(
            [Act()],
            [room],
            facade: true,
            withHusband: false);
        var pairAct = pairOnly.Report.Candidates.Single(candidate => candidate.StoryletId == "act.touch.clothed");
        Assert.True(pairAct.Eligible, string.Join(",", pairAct.Failed));

        var withOutsidePrincipal = Select(
            [Act()],
            [room],
            facade: true,
            withHusband: false,
            withPrincipalOtherOutsider: true);
        var blocked = withOutsidePrincipal.Report.Candidates.Single(candidate => candidate.StoryletId == "act.touch.clothed");
        Assert.False(blocked.Eligible, string.Join(",", blocked.Failed));
        Assert.Contains("facade:no-cover", blocked.Failed);
    }

    [Fact]
    public void MissingOrZeroCoverCapacity_IsInvalidConfiguration()
    {
        foreach (var capacity in new int?[] { null, 0 })
        {
            var original = Room(withCover: true);
            var room = original with
            {
                CoverZones = [original.CoverZones![0] with { MaxCoveredParticipants = capacity }],
            };

            Assert.Throws<DramaConfigurationException>(() =>
                PayloadSchemaValidator.ValidateRoomGraph(
                    "living-room",
                    room,
                    (field, reason) => new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"living-room: {field} {reason}")));
        }
    }

    private static StoryletEntry Act()
        => DramaFixtures.MakeStorylet(
            "act.touch.clothed",
            tags: ["ladder", "agenda:pursue"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: "present(wife) and present(other) and together(wife, other)",
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1f'}, channel: 'Private')"],
            location: "living-room");

    private static StoryletEntry Hold()
        => DramaFixtures.MakeStorylet(
            "act.hold",
            tags: ["ladder", "agenda:pursue"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: "present(wife) and present(other) and together(wife, other)",
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1e'}, channel: 'Private')"],
            location: "living-room");

    private static StoryletEntry Kiss()
        => DramaFixtures.MakeStorylet(
            "act.kiss",
            tags: ["ladder", "agenda:pursue"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: "present(wife) and present(other) and together(wife, other)",
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1c'}, channel: 'Private')"],
            location: "living-room");

    private static LocationDefinition Room(
        bool withCover,
        bool faceCover = false,
        bool guestsVantage = false,
        string guestsSightlineState = "partial",
        bool withHusbandVantage = true)
    {
        var zone = new CoverZone(
            "bar",
            "The bar",
            "bar",
            "waist",
            "opaque",
            "fixed",
            faceCover ? ["faces", "whole-body"] : ["standing-grope", "lap", "lower-body"],
            "behind the bar",
            MaxCoveredParticipants: 2);
        var vantages = new List<Vantage>();
        var sightlines = new List<Sightline>();
        if (withHusbandVantage)
        {
            vantages.Add(new Vantage("husband-chair", "The chair", "chair", "seated", ["husband"], "the bar", "by the fire"));
            if (withCover)
            {
                sightlines.Add(new Sightline("chair-bar", "husband-chair", "bar", [], "partial", "the bar hides her hands"));
            }
        }

        if (guestsVantage)
        {
            vantages.Add(new Vantage("guests-table", "The table", "table", "standing", ["guests"], "the room", "by the door"));
            if (withCover)
            {
                sightlines.Add(new Sightline("guests-bar", "guests-table", "bar", [], guestsSightlineState, "the guests see the bar"));
            }
        }

        return new LocationDefinition(
            "living-room",
            "Living room",
            null,
            20m,
            [],
            "A long low room.",
            Surfaces: ["floor", "seat"],
            UndressLimit: "partial",
            Facilities: [],
            Sound: "muffled",
            WalkIn: true,
            Opportunity: "some",
            OwnerRole: "shared",
            CoverZones: withCover ? [zone] : [],
            Vantages: vantages,
            Sightlines: sightlines);
    }

    private static SelectionOutcome Select(
        IReadOnlyList<StoryletEntry> candidates,
        IReadOnlyList<LocationDefinition> locations,
        bool facade,
        string? actKind = null,
        bool withGuests = false,
        bool withHusband = true,
        bool withPrincipalOtherOutsider = false)
    {
        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent("becky", "wife"),
            DramaFixtures.Agent("dean", "other"),
        };
        if (withHusband)
        {
            agents.Add(DramaFixtures.Agent("ken", "husband"));
        }

        if (withGuests)
        {
            agents.Add(DramaFixtures.Agent("priya", "background", principal: false));
        }

        if (withPrincipalOtherOutsider)
        {
            agents.Add(DramaFixtures.Agent("sam", "other2"));
        }

        var state = DramaFixtures.State(
            agents: agents,
            dyads:
            [
                new DyadRuntime(
                    "becky",
                    "dean",
                    null,
                    new SortedDictionary<string, decimal>(StringComparer.Ordinal)
                    {
                        ["trust"] = 50m,
                        ["stakes"] = 50m,
                        ["attraction"] = 50m,
                        ["guilt"] = 50m,
                    }),
            ]);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, candidates, view);
        var advanceResponse = DramaFixtures.AdvanceResponsePolicy();

        var request = new SelectionRequest(
            candidates,
            agents,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            2,
            42UL,
            0,
            0,
            locations,
            Scene: new SceneSelectionContext(IsOpen: false, PairTogether: true, GapActive: false)
            {
                ActKind = actKind ?? (facade ? "facade" : "private"),
                BeatsInScene = 2,
            },
            AdvanceResponsePolicy: advanceResponse);

        Assert.Same(advanceResponse, request.AdvanceResponsePolicy);
        return StoryletSelector.TrySelect(request);
    }
}
