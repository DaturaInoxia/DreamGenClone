using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DramaConfigurationException = DreamGenClone.Domain.RolePlay.Drama.DramaConfigurationException;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-379 (design §2A.4/§2B.5): the encounter frame's canonical persistence. Booleans persist as numeric 0/1 (the fact
/// gate rejects booleans), every field has its own argument, the reader reads the names the writer wrote, the three
/// locations stay separate, readers take the LATEST frame for a scene, and a malformed/missing argument is
/// DRAMA-CFG-003 — never a default.
/// </summary>
public sealed class EncounterFrameTests
{
    private static readonly ActBudgetPolicyTable Table = DramaFixtures.BudgetPolicyTable();

    [Fact]
    public void ParticipantAwareFrame_RoundTripsAxesFinishAndMaterialRevision()
    {
        var axes = new EncounterAxes(EncounterSetting.Private, EncounterExposure.None, EncounterHusbandRole.Participant,
            EncounterTime.Some, EncounterOrigin.Planned, EncounterOtherManBand.Multiple);
        var frame = EncounterFrameResolver.Resolve(EncounterPolicyResolverTests.Resolver(),
            new EncounterAxesReading(axes, "place|wife;dean;sam;husband"), 1, 1, "garden", "bunkie-one") with
        {
            EncounterId = EncounterId.ForOpening(5, 1), MaterialChangeSeq = 2,
        };
        var fact = EncounterFrame.ToFact("policy-frame", frame, 1m, "Engine", 300, 7);
        Assert.Equal("enc:5:1", fact.Args[EncounterFrame.Args.Encounter]);
        Assert.Equal(frame, EncounterFrame.FromFact(fact));
        Assert.Equal(4, frame.ActBudget);
        Assert.Equal(EncounterFinishPolicy.AllActiveMenMustFinish, frame.FinishPolicy);
        Assert.Equal(EncounterDisposition.Active, frame.Disposition);
        var args = new SortedDictionary<string, object>(fact.Args, StringComparer.Ordinal);
        args.Remove("finishPolicy");
        var error = Assert.Throws<DramaConfigurationException>(() => EncounterFrame.FromFact(fact with { Args = args }));
        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains("finishPolicy", error.Message);
    }

    private static EncounterFrame Frame(
        ActSituationKind kind,
        int sceneNumber = 1,
        string openLocation = "garden",
        string currentLocation = "garden",
        string? routeDestination = null,
        int? routeCompletedAtStep = null)
    {
        var frame = EncounterFrameResolver.Resolve(
            Table,
            kind,
            encounterNumber: sceneNumber,
            sceneNumber: sceneNumber,
            openSceneLocationId: openLocation,
            currentLocationId: currentLocation);
        return frame with
        {
            RouteDestinationId = routeDestination,
            RouteCompletedAtStep = routeCompletedAtStep,
        };
    }

    [Fact]
    public void AFrameFact_RoundTripsEveryField_WithTheSameArgumentNames()
    {
        var frame = Frame(ActSituationKind.Private, sceneNumber: 2);
        var fact = EncounterFrame.ToFact("f-frame-1", frame, sceneNumber: 2, "Engine", 120, 8);

        Assert.Equal("encounter-frame", fact.FactTypeId);
        Assert.Equal(2m, fact.Args[EncounterFrame.Args.Encounter]);
        // Booleans persist as numeric 0/1: the fact gate rejects a boolean argument.
        Assert.Equal(1m, fact.Args[EncounterFrame.Args.FinishAllowed]);
        Assert.Equal(1m, fact.Args[EncounterFrame.Args.RouteRequired]);
        Assert.Equal(1m, fact.Args[EncounterFrame.Args.MayRouteToPrivate]);

        var round = EncounterFrame.FromFact(fact);
        Assert.Equal(frame, round);
    }

    [Fact]
    public void AFrameWithoutARoute_LeavesTheRouteArgumentsOut_AndRoundTrips()
    {
        var frame = Frame(ActSituationKind.Brief);
        var fact = EncounterFrame.ToFact("f-frame-2", frame, sceneNumber: 1, "Engine", 120, 8);

        Assert.False(fact.Args.ContainsKey(EncounterFrame.Args.RouteDestinationId));
        Assert.False(fact.Args.ContainsKey(EncounterFrame.Args.RouteCompletedAtStep));

        var round = EncounterFrame.FromFact(fact);
        Assert.Null(round!.RouteDestinationId);
        Assert.Null(round.RouteCompletedAtStep);
        Assert.True(round.FinishAllowed);
        Assert.Equal(2, round.ActBudget);
    }

    [Fact]
    public void AFalseBoolean_PersistsAsZero_AndReadsBackFalse()
    {
        var frame = Frame(ActSituationKind.Open);
        Assert.False(frame.FinishAllowed);
        Assert.False(frame.RouteRequired);

        var fact = EncounterFrame.ToFact("f-frame-3", frame, sceneNumber: 1, "Engine", 120, 8);
        Assert.Equal(0m, fact.Args[EncounterFrame.Args.FinishAllowed]);
        Assert.Equal(0m, fact.Args[EncounterFrame.Args.RouteRequired]);

        var round = EncounterFrame.FromFact(fact);
        Assert.False(round!.FinishAllowed);
        Assert.False(round.RouteRequired);
        Assert.Equal(0, round.ActBudget);
    }

    [Fact]
    public void TheFrame_KeepsTheOpeningCurrentAndRouteLocationsSeparate()
    {
        var frame = Frame(
            ActSituationKind.Private,
            openLocation: "garden",
            currentLocation: "bunkie-one",
            routeDestination: "bunkie-one",
            routeCompletedAtStep: 9);

        var fact = EncounterFrame.ToFact("f-frame-4", frame, sceneNumber: 1, "Engine", 130, 9);
        Assert.Equal("garden", fact.Args[EncounterFrame.Args.OpenSceneLocationId]);
        Assert.Equal("bunkie-one", fact.Args[EncounterFrame.Args.CurrentLocationId]);
        Assert.Equal("bunkie-one", fact.Args[EncounterFrame.Args.RouteDestinationId]);

        var round = EncounterFrame.FromFact(fact);
        Assert.Equal("garden", round!.OpenSceneLocationId);
        Assert.Equal("bunkie-one", round.CurrentLocationId);
        Assert.Equal("bunkie-one", round.RouteDestinationId);
        Assert.Equal(9, round.RouteCompletedAtStep);
    }

    [Fact]
    public void LatestFor_TakesTheNewestFrameForTheScene_AndIgnoresOtherScenes()
    {
        var first = EncounterFrame.ToFact(
            "f-1", Frame(ActSituationKind.Brief, sceneNumber: 1), 1, "Engine", 100, 8);
        var newer = EncounterFrame.ToFact(
            // A successor frame (an S2 route writes one): a different budget on the same scene, so the test can tell
            // the newest record from the first.
            "f-2", Frame(ActSituationKind.Brief, sceneNumber: 1, currentLocation: "bunkie-one") with { ActBudget = 5 },
            1, "Engine", 130, 12);
        var otherScene = EncounterFrame.ToFact(
            "f-3", Frame(ActSituationKind.Private, sceneNumber: 2), 2, "Engine", 140, 13);
        var facts = new List<Fact> { first, otherScene, newer };

        var latest = EncounterFrame.LatestFor(facts, sceneNumber: 1);
        Assert.Equal("bunkie-one", latest!.CurrentLocationId);
        Assert.Equal(5, latest.ActBudget);

        Assert.Equal(2, EncounterFrame.LatestFor(facts, sceneNumber: 2)!.SceneNumber);
        Assert.Null(EncounterFrame.LatestFor(facts, sceneNumber: 3));
    }

    [Fact]
    public void AFrameFactMissingAnArgument_IsCfg003NamingTheFactAndArgument()
    {
        var fact = EncounterFrame.ToFact("f-5", Frame(ActSituationKind.Brief), 1, "Engine", 100, 8);
        var stripped = new SortedDictionary<string, object>(fact.Args, StringComparer.Ordinal);
        stripped.Remove(EncounterFrame.Args.PolicyId);
        var malformed = fact with { Args = stripped };

        var error = Assert.Throws<DramaConfigurationException>(() => EncounterFrame.FromFact(malformed));
        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains("'f-5'", error.Message, StringComparison.Ordinal);
        Assert.Contains("'policyId'", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null, "(null)")]
    [InlineData(42, "42")]
    public void AFrameFactWithAnInvalidEncounter_IsCfg003NamingTheFactAndArgument(object? encounter, string value)
    {
        var fact = EncounterFrame.ToFact("f-invalid-encounter", Frame(ActSituationKind.Brief), 1, "Engine", 100, 8);
        var args = new SortedDictionary<string, object>(fact.Args, StringComparer.Ordinal)
        {
            [EncounterFrame.Args.Encounter] = encounter!,
        };

        var error = Assert.Throws<DramaConfigurationException>(() => EncounterFrame.FromFact(fact with { Args = args }));
        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains("Fact='encounter-frame'", error.Message, StringComparison.Ordinal);
        Assert.Contains("'f-invalid-encounter'", error.Message, StringComparison.Ordinal);
        Assert.Contains("'encounter'", error.Message, StringComparison.Ordinal);
        Assert.Contains($"'{value}'", error.Message, StringComparison.Ordinal);
        Assert.Contains("a durable encounter id or legacy encounter number", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AFrameFactWithAnUnknownEnum_IsCfg003()
    {
        var fact = EncounterFrame.ToFact("f-6", Frame(ActSituationKind.Brief), 1, "Engine", 100, 8);
        var stripped = new SortedDictionary<string, object>(fact.Args, StringComparer.Ordinal)
        {
            [EncounterFrame.Args.Situation] = "Banquet",
        };
        var malformed = fact with { Args = stripped };

        var error = Assert.Throws<DramaConfigurationException>(() => EncounterFrame.FromFact(malformed));
        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains("'situation'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AFrameFactWithANonBooleanFlagOrFractionalInteger_IsCfg003()
    {
        var frame = EncounterFrameResolver.Resolve(EncounterPolicyResolverTests.Resolver(),
            new EncounterAxesReading(
                new EncounterAxes(EncounterSetting.Private, EncounterExposure.None, EncounterHusbandRole.Absent,
                    EncounterTime.Some, EncounterOrigin.Spontaneous, EncounterOtherManBand.One),
                "room|wife;dean"),
            1, 1, "room", "room") with
        {
            EncounterId = EncounterId.ForOpening(2, 1),
            MaterialChangeSeq = 0,
        };
        var fact = EncounterFrame.ToFact("f-invalid-value", frame, 1m, "Engine", 120, 2);

        var args = new SortedDictionary<string, object>(fact.Args, StringComparer.Ordinal)
        {
            [EncounterFrame.Args.FinishAllowed] = 2m,
        };
        var error = Assert.Throws<DramaConfigurationException>(() =>
            EncounterFrame.FromFact(fact with { Args = args }));
        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains(EncounterFrame.Args.FinishAllowed, error.Message, StringComparison.Ordinal);

        args = new SortedDictionary<string, object>(fact.Args, StringComparer.Ordinal)
        {
            [EncounterFrame.Args.Scene] = 1.5m,
        };
        error = Assert.Throws<DramaConfigurationException>(() => EncounterFrame.FromFact(fact with { Args = args }));
        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains(EncounterFrame.Args.Scene, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFrame_RecordsTheSelectedCell_AndItsReason()
    {
        var frame = Frame(ActSituationKind.Brief);
        Assert.Equal("actbudget.brief.ordinary", frame.PolicyId);
        Assert.Equal(DurationIntentKind.Ordinary, frame.DurationIntent);
        Assert.Equal(2, frame.ActBudget);
        Assert.True(frame.FinishAllowed);
        Assert.Contains("budgetpacket.brief", frame.BudgetReason, StringComparison.Ordinal);
        Assert.Contains("actbudget.brief.ordinary", frame.BudgetReason, StringComparison.Ordinal);
        // The Brief cell permits a private route but requires none: the location policy is RouteIfNeeded.
        Assert.Equal(EncounterLocationPolicy.RouteIfNeeded, frame.LocationPolicy);
        // The start-rung mode is the selected cell's, persisted for S3 - never acted on in S1.
        Assert.Equal(StartRungMode.State, frame.StartRungMode);
    }

    [Fact]
    public void ARequiredRoute_CellProjectsTheRequiredLocationPolicy()
    {
        var frame = Frame(ActSituationKind.Private);
        Assert.True(frame.RouteRequired);
        Assert.Equal(EncounterLocationPolicy.RouteRequired, frame.LocationPolicy);
    }
}
