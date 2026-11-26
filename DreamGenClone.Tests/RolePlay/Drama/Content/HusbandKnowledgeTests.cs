using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// HUSBAND-KNOWLEDGE (2026-11-23, THEME-MODEL §2b): the three new fact types and the acceptance ladder. Level proof (e) —
/// every new fact has a consumer outside its writer — is the last test; the ladder's movement and caps are pinned to the
/// exact numbers the decisions record states.
/// </summary>
public sealed class HusbandKnowledgeTests
{
    [Fact]
    public void TheThreeFactTypes_AreInThePack_WithBothAgentArgsAndAnExtractionHint()
    {
        var entries = LoadPack();
        string[] ids = ["watched", "knows-she-does-not", "accepted"];
        foreach (var id in ids)
        {
            var entry = Assert.Single(entries, candidate => candidate.Kind == CatalogKinds.FactType && candidate.EntryId == id);
            var payload = Assert.IsType<FactType>(entry.Payload);
            Assert.Equal(new[] { "a", "b" }, payload.Args.Select(arg => arg.Name).ToArray());
            Assert.All(payload.Args, arg => Assert.Equal(FactArgType.Agent, arg.Type));
            Assert.False(string.IsNullOrWhiteSpace(payload.ExtractionHint));
        }

        // `watched` is a real observation (LoadBearing/Observable); the two knowledge states are engine bookkeeping.
        var watched = Assert.IsType<FactType>(Assert.Single(
            entries, entry => entry.Kind == CatalogKinds.FactType && entry.EntryId == "watched").Payload);
        Assert.Equal(FactCategory.LoadBearing, watched.Category);
        Assert.Equal(FactObservability.Observable, watched.Observability);

        foreach (var id in new[] { "knows-she-does-not", "accepted" })
        {
            var payload = Assert.IsType<FactType>(Assert.Single(
                entries, entry => entry.Kind == CatalogKinds.FactType && entry.EntryId == id).Payload);
            Assert.Equal(FactCategory.Texture, payload.Category);
            Assert.Equal(FactObservability.Interpretive, payload.Observability);
            Assert.Contains("Never extracted", payload.ExtractionHint, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheAcceptanceLadder_HasTheReportedSevenBandsAndDispositionCaps()
    {
        // The seven bands, named exactly as the model's ladder: unaware -> suspects -> knows(shocked) -> tolerates ->
        // accepts -> encourages -> arranges.
        var bands = new (decimal Value, string Band)[]
        {
            (0m, "unaware"),
            (15m, "suspects"),
            (30m, "knows-shocked"),
            (50m, "tolerates"),
            (65m, "accepts"),
            (80m, "encourages"),
            (95m, "arranges"),
        };
        foreach (var (value, band) in bands)
        {
            Assert.Equal(band, HusbandAcceptance.BandOf(value));
        }

        // The cap numbers: a jealous husband stops early, a compersive one can travel the whole ladder.
        Assert.Equal(24m, HusbandAcceptance.CapFor(jealousy: 80m, compersion: 0m));   // suspects
        Assert.Equal(44m, HusbandAcceptance.CapFor(jealousy: 50m, compersion: 10m));  // knows-shocked
        Assert.Equal(64m, HusbandAcceptance.CapFor(jealousy: 25m, compersion: 10m));  // tolerates
        Assert.Equal(79m, HusbandAcceptance.CapFor(jealousy: 0m, compersion: 10m));   // accepts
        Assert.Equal(100m, HusbandAcceptance.CapFor(jealousy: 0m, compersion: 60m));  // arranges
    }

    [Fact]
    public void EvidenceMovesHim_ByOneStepForANearMiss_AndSeveralForADiscovery_UpToTheCap()
    {
        // A near miss moves him one step and never past suspects on its own.
        Assert.Equal(15m, HusbandAcceptance.Next(0m, HusbandAcceptance.Suspects, 0m, jealousy: 0m, compersion: 60m));
        Assert.Equal(30m, HusbandAcceptance.Next(15m, HusbandAcceptance.Suspects, 0m, 0m, 60m));

        // A discovery moves him two steps; a confrontation can carry him from unaware to knows-shocked in one beat.
        Assert.Equal(30m, HusbandAcceptance.Next(0m, HusbandAcceptance.KnowsShocked, 0m, 0m, 60m));
        Assert.Equal(60m, HusbandAcceptance.Next(30m, HusbandAcceptance.KnowsShocked, 0m, 0m, 60m));

        // Once he knows, each beat the evidence stands erodes one notch toward the cap.
        Assert.Equal(35m, HusbandAcceptance.Next(30m, 0m, HusbandAcceptance.KnowsShocked, 0m, 60m));
        Assert.Equal(70m, HusbandAcceptance.Next(65m, 0m, HusbandAcceptance.KnowsShocked, 0m, 60m));

        // The cap is the disposition, not the evidence: a jealous husband cannot be moved past suspects by a discovery.
        Assert.Equal(24m, HusbandAcceptance.Next(0m, HusbandAcceptance.KnowsShocked, 0m, jealousy: 80m, compersion: 0m));
        // A compersive one reaches arranges and stays there.
        Assert.Equal(100m, HusbandAcceptance.Next(95m, HusbandAcceptance.KnowsShocked, 0m, 0m, 60m));
    }

    [Fact]
    public void TheKnowledgeFactsAreWrittenAtTheCrossings_AndEachHasAConsumerOutsideItsWriter()
    {
        // `watched` is consumed by the ladder as a near miss. This is the fact's engine consumer outside the display act
        // that writes it.
        var watched = Fact("watched", "ken", "becky", 2);
        Assert.Equal(HusbandAcceptance.Suspects, HusbandAcceptance.EvidenceRung([watched], "ken", "becky"));
        var discovered = Fact("discovered", "ken", "becky", 3);
        Assert.Equal(HusbandAcceptance.KnowsShocked, HusbandAcceptance.EvidenceRung([discovered], "ken", "becky"));

        // `knows-she-does-not` is the gate of the exhibitionism variant that makes her performance an unaware one.
        var coupling = Storylet("display.knows-she-does-not");
        Assert.Contains("exists(fact('knows-she-does-not', {a: husband, b: wife}))", coupling.Preconditions, StringComparison.Ordinal);

        // `accepted` is the alternative gate of the facilitator act that arranges a vantage point.
        var facilitate = Storylet("facilitate.arrange-to-watch");
        Assert.Contains("exists(fact('accepted', {a: husband, b: wife}))", facilitate.Preconditions, StringComparison.Ordinal);

        // The ladder writes the coupling once it knows, and the tolerance step once it accepts.
        Assert.Contains(HusbandAcceptance.CouplingFactType, HusbandAcceptance.FactsToWrite(
            HusbandAcceptance.KnowsShocked, hasHidesKnows: false, hasEncouragementKnown: false, hasAccepted: false,
            hasCoupling: false, discretion: 20m, jealousy: 0m));
        Assert.Contains(HusbandAcceptance.AcceptedFactType, HusbandAcceptance.FactsToWrite(
            HusbandAcceptance.Accepts, hasHidesKnows: false, hasEncouragementKnown: false, hasAccepted: false,
            hasCoupling: true, discretion: 20m, jealousy: 0m));

        // A discreet (or jealous) husband conceals instead: the pretence fact, which the "pretends" variant consumes.
        Assert.Contains(HusbandAcceptance.HidesKnowsFactType, HusbandAcceptance.FactsToWrite(
            HusbandAcceptance.KnowsShocked, hasHidesKnows: false, hasEncouragementKnown: false, hasAccepted: false,
            hasCoupling: false, discretion: 70m, jealousy: 0m));
        Assert.Contains(HusbandAcceptance.HidesKnowsFactType, HusbandAcceptance.FactsToWrite(
            HusbandAcceptance.KnowsShocked, hasHidesKnows: false, hasEncouragementKnown: false, hasAccepted: false,
            hasCoupling: false, discretion: 10m, jealousy: 50m));

        // Once she has been told (`encouragement-known`), neither coupling fact is written: she knows he knows.
        Assert.Empty(HusbandAcceptance.FactsToWrite(
            HusbandAcceptance.KnowsShocked, hasHidesKnows: false, hasEncouragementKnown: true, hasAccepted: false,
            hasCoupling: false, discretion: 70m, jealousy: 0m));
    }

    [Fact]
    public void TheCommitPass_MovesTheDimensionAndWritesTheFact_OnTheBeatTheEvidenceLands()
    {
        var agents = new List<AgentRuntime>
        {
            Dims(DramaFixtures.Agent("becky", "wife"), ("disposition.acceptance", 0m)),
            DramaFixtures.Agent("dean", "other"),
            Dims(
                DramaFixtures.Agent("ken", "husband"),
                ("disposition.acceptance", 0m),
                ("disposition.jealousy", 0m),
                ("disposition.compersion", 60m),
                ("disposition.discretion", 20m)),
        };
        var state = DramaFixtures.State(agents: agents);
        var plan = Plan();
        var counter = 0;

        var evidence = Fact("discovered", "ken", "becky", 2);
        var result = HusbandAcceptancePass.Apply(state, [evidence], plan, 2, 30, () => "fact:ladder:" + (++counter));
        Assert.NotNull(result);
        var (reading, updates, facts) = result!.Value;

        Assert.Equal(0m, reading.Before);
        Assert.Equal(30m, reading.After);
        Assert.Equal("unaware", reading.BeforeBand);
        Assert.Equal("knows-shocked", reading.AfterBand);
        Assert.Equal(100m, reading.Cap);
        Assert.Contains(updates, update => update.Path == "agent.ken.disposition.acceptance" && update.After == 30m);
        Assert.Contains(facts, fact => fact.FactTypeId == HusbandAcceptance.CouplingFactType);
        Assert.DoesNotContain(facts, fact => fact.FactTypeId == HusbandAcceptance.AcceptedFactType);

        // The next beat: the evidence still stands, he already knows, and the tolerance drift carries him to accepts.
        var withAcceptance = agents
            .Select(agent => string.Equals(agent.AgentId, "ken", StringComparison.Ordinal)
                ? Dims(agent, ("disposition.acceptance", 60m))
                : agent)
            .ToList();
        var next = DramaFixtures.State(agents: withAcceptance, facts: [evidence]);
        var drift = HusbandAcceptancePass.Apply(next, [], plan, 3, 40, () => "fact:ladder:" + (++counter));
        Assert.NotNull(drift);
        Assert.Equal(65m, drift!.Value.Reading.After);
        Assert.Equal("accepts", drift.Value.Reading.AfterBand);
        Assert.Contains(drift.Value.Facts, fact => fact.FactTypeId == HusbandAcceptance.AcceptedFactType);
    }

    [Fact]
    public void AJealousHusband_StopsAtSuspects_WhateverTheEvidence()
    {
        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent("becky", "wife"),
            DramaFixtures.Agent("dean", "other"),
            Dims(
                DramaFixtures.Agent("ken", "husband"),
                ("disposition.acceptance", 0m),
                ("disposition.jealousy", 85m),
                ("disposition.compersion", 0m),
                ("disposition.discretion", 20m)),
        };
        var state = DramaFixtures.State(agents: agents);
        var result = HusbandAcceptancePass.Apply(
            state, [Fact("discovered", "ken", "becky", 2)], Plan(), 2, 30, () => "fact:ladder:x");

        Assert.NotNull(result);
        Assert.Equal(24m, result!.Value.Reading.After);
        Assert.Equal("suspects", result.Value.Reading.AfterBand);
        Assert.DoesNotContain(result.Value.Facts, fact => fact.FactTypeId == HusbandAcceptance.CouplingFactType);
    }

    // ── helpers ─────────────────────────────────────────────────────────────────────────────────────────────────────

    private static AgentRuntime Dims(AgentRuntime agent, params (string Path, decimal Value)[] values)
    {
        var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal);
        foreach (var (path, value) in values)
        {
            dims[path] = value;
        }

        return agent with { Dims = dims };
    }

    private static StepPlan Plan()
        => new(
            "step-1",
            2,
            0,
            30,
            "display.pretends",
            1,
            "living-room",
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
                ["husband"] = "ken",
            },
            [],
            [],
            1,
            "tempo.steady",
            []);

    private static Fact Fact(string type, string a, string b, int step)
        => new(
            "fact:" + type + ":" + step,
            type,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = a,
                ["b"] = b,
            },
            "Engine",
            "Private",
            true,
            step * 10,
            step,
            false,
            null,
            null);

    private static Storylet Storylet(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md")));
        return (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
    }

    private static IReadOnlyList<CatalogEntryPayload> LoadPack()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var entries = new List<CatalogEntryPayload>();
        foreach (var file in Directory.EnumerateFiles(packDir, "*.md", SearchOption.AllDirectories)
                     .Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            entries.Add(new CatalogEntryPayload(entry.Kind, entry.EntryId, entry.SourceJson, payload));
        }

        return entries;
    }
}
