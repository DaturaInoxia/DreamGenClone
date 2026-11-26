using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Tests.RolePlay.Drama.Director;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// The ladder must not stall or repeat a rung. A crossing rung records <c>intimacy-step</c> when it lands and
/// <c>intimacy-attempt</c> when it is flat; the next rung keys on either, and a rung's own attempt/step gate keeps it from
/// firing twice. A flat attempt therefore ADVANCES the ladder rather than looping it.
/// </summary>
public sealed class LadderProgressionTests
{
    [Fact]
    public void FlatAttempt_BlocksTheSameRungAndUnlocksTheNext()
    {
        var attempt = DramaFixtures.MakeFact(
            "f1",
            "intimacy-attempt",
            1200,
            ("a", "becky"),
            ("b", "dean"),
            ("code", "1a"));

        var result = Select(
            [Storylet("ladder.1a"), Storylet("ladder.1b")],
            [attempt]);

        Assert.Equal("ladder.1b", result.Storylet.Id);
        var blocked = result.Report.Candidates.Single(candidate => candidate.StoryletId == "ladder.1a");
        Assert.False(blocked.Eligible);
        Assert.Contains("preconditions", blocked.Failed);
    }

    [Fact]
    public void LandedRung_StillUnlocksTheNext()
    {
        var landed = DramaFixtures.MakeFact(
            "f1",
            "intimacy-step",
            1200,
            ("a", "becky"),
            ("b", "dean"),
            ("code", "1a"));

        var result = Select(
            [Storylet("ladder.1a"), Storylet("ladder.1b")],
            [landed]);

        Assert.Equal("ladder.1b", result.Storylet.Id);
    }

    [Fact]
    public void FlatOutcome_CommitsAnAttemptFactForTheRung()
    {
        var storylet = Storylet("ladder.1c");
        var plan = DramaFixtures.Plan(
            "ladder.1c",
            checks:
            [
                new ResolvedCheck(
                    "crossing",
                    OutcomeClass.Crossing,
                    "becky",
                    new PropensityTerms(0.5m, 1m, 0.5m),
                    0.99m,
                    "resist"),
            ]);

        var result = StateCommitter.Commit(new CommitInput(
            DramaFixtures.State(agents: Agents()),
            plan,
            storylet,
            [FactType("intimacy-attempt")],
            Array.Empty<ArcRecognizerEntry>(),
            [storylet],
            Array.Empty<ResolvedNoticing>(),
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal) { [DramaFixtures.LivingRoom] = 30m },
            DramaFixtures.LocationMap(),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            DramaFixtures.LivingRoom,
            DramaFixtures.FactIds()));

        var attempt = Assert.Single(result.NewFacts);
        Assert.Equal("intimacy-attempt", attempt.FactTypeId);
        Assert.Equal("1c", attempt.Args["code"]);
        Assert.Equal("becky", attempt.Args["a"]);
        Assert.Equal("dean", attempt.Args["b"]);
        Assert.DoesNotContain(result.NewFacts, fact => string.Equals(fact.FactTypeId, "intimacy-step", StringComparison.Ordinal));
    }

    /// <summary>
    /// A-41 / section 11 item 2: every rung's interest is a CEL function of the SITUATION (arousal x privacy), of the
    /// pair's intimacy history, and of the wife's WILLINGNESS, not a constant, not the initiator's need, and not the
    /// rung's ordinal. Replaces the W7 "8 + (need.intimacy - 50)/2" pressure expression, which read a need that the
    /// ladder itself lowers and never read the room. The willingness factor was added in iteration 2: a hesitant wife's
    /// rung must not outbid the room just because it is next in the chain (the measured loyal wife escalated three rungs
    /// while the nymphomaniac's never fired).
    /// </summary>
    [Theory]
    [InlineData("1c")]
    [InlineData("3c")]
    [InlineData("8g")]
    public void LadderRungs_AuthorInterestAsTheSituationHistoryAndWillingnessExpression(string code)
    {
        const string Situation =
            "clamp((6 + 30 * (agent(wife).affect.arousal / 100) * (location(wife).privacy / 100)"
            + " + 25 * min(count(fact('intimacy-step', {a: wife, b: other})), 3)"
            + " + 24 * clamp(count(fact('scene-open', {})) - count(fact('scene-close', {})), 0, 1)) * clamp((clamp(1 - ";

        var interest = Storylet("ladder." + code).Payload.Interest;
        Assert.StartsWith(Situation, interest, StringComparison.Ordinal);
        Assert.DoesNotContain("need.intimacy", interest, StringComparison.Ordinal);
        Assert.Contains("count(fact('intimacy-step'", interest, StringComparison.Ordinal);
        Assert.Contains("affect.arousal", interest, StringComparison.Ordinal);
        Assert.Contains("location(wife).privacy", interest, StringComparison.Ordinal);
        // The scene loop: an open scene boosts the rung's interest by a constant, but only while the scene is OPEN
        // (open minus close), not merely "a scene has ever opened".
        Assert.Contains("count(fact('scene-open', {})) - count(fact('scene-close', {}))", interest, StringComparison.Ordinal);
        // The same two authored dimensions and the same shape the temptation beats read.
        Assert.Contains("disposition.boundaryFirmness", interest, StringComparison.Ordinal);
        Assert.Contains("disposition.conscience", interest, StringComparison.Ordinal);
        Assert.Contains("0.40", interest, StringComparison.Ordinal);
        Assert.Contains("0.80", interest, StringComparison.Ordinal);
    }

    /// <summary>
    /// The one rung that crosses nothing - 1a, pre-touch tension - carries neither the eligibility gate nor the
    /// willingness weight: a wife whose line holds can still stand in a charged room and feel it, and gating the rung
    /// would zero its interest (and so its salience) for exactly the profile whose refusal the operator wants to see.
    /// <para>
    /// Iteration 5 changed WHAT drives that interest: not a flat base but her attraction to this man, squared, plus her
    /// arousal in the room (base 2, so a cold first rung stays under routine small talk). It is consequently a different
    /// expression from the deeper rungs, and this test pins the difference: same arousal·privacy term, plus the dyad
    /// attraction, and no willingness factor.
    /// </para>
    /// </summary>
    [Fact]
    public void ContactlessFirstRung_IsNotGatedAndIsDrivenByAttractionAndArousal()
    {
        var storylet = Storylet("ladder.1a").Payload;

        Assert.DoesNotContain("boundaryFirmness", storylet.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("boundaryFirmness", storylet.Interest, StringComparison.Ordinal);
        Assert.StartsWith(
            "clamp(2 + 30 * (agent(wife).affect.arousal / 100) * (location(wife).privacy / 100)",
            storylet.Interest,
            StringComparison.Ordinal);
        Assert.Contains("dyad(wife, other).attraction", storylet.Interest, StringComparison.Ordinal);
        Assert.DoesNotContain("0.40", storylet.Interest, StringComparison.Ordinal);

        // Her direction only: the reverse record (his attraction to her) is 59-87 in every profile and would erase the
        // divergence between a wife who wants him and one who does not.
        Assert.DoesNotContain("dyad(other, wife)", storylet.Interest, StringComparison.Ordinal);

        // The second rung keeps the same attraction term but IS gated, so it must carry the willingness weight.
        var second = Storylet("ladder.1b").Payload;
        Assert.Contains("dyad(wife, other).attraction", second.Interest, StringComparison.Ordinal);
        Assert.Contains("boundaryFirmness", second.Interest, StringComparison.Ordinal);
    }

    /// <summary>
    /// FIX 3 (iteration 2): the ladder's willingness gate, read off three acceptance profiles. It is a REFUSAL at or
    /// above the high value (the rung is ineligible, not merely less likely) and a weight on the interest in between:
    /// <list type="bullet">
    /// <item>devoted / low-libido, resistance 0.925 (and the measured draw 0.831): INELIGIBLE all night.</item>
    /// <item>middle, resistance 0.575: eligible, at 0.5625 of the situation weight - it outbids the room only once
    /// arousal, privacy and history have built.</item>
    /// <item>nymphomaniac, the measured 0.3816 draw: full weight, so her rungs lead the pool from the start.</item>
    /// </list>
    /// The probe is <c>ladder.1c</c> (the first gated rung): the previous rung's fact is present and well behind the
    /// clock, so the causal and spacing gates pass and only willingness can refuse. One prior rung and the fixture's
    /// arousal 20 / privacy 30 give a situation interest of <b>32.8</b> before the willingness factor
    /// (<c>6 + 30·0.2·0.3 + 25·1</c>; iteration 4 raised the history weight from 8 to 25, so this number moved from
    /// 15.8 to 32.8 - the gate itself, and the 0.5625 middle weight, are unchanged).
    /// </summary>
    [Theory]
    [InlineData(90d, 95d, false, 0d)]
    [InlineData(83d, 83.2d, false, 0d)]
    [InlineData(55d, 60d, true, 0.5625d)]
    // REFUSAL-WEAR & NEGLECT-CRACK (2026-11-22): the gate's effective maximum is 0.95, so the fully-open profile's
    // weight is 0.95 (was 1.0) and its interest 32.8 x 0.95 = 31.16 (was 32.8). The 0.5625 profile is unchanged: both new
    // terms are 0 in this fixture and 0.5625 is below the ceiling.
    [InlineData(9d, 67d, true, 0.95d)]
    public void LadderRung_WillingnessGateRefusesTheDevotedWifeAndWeightsTheMiddleProfile(
        double boundary,
        double conscience,
        bool eligible,
        double weight)
    {
        var row = Candidate(boundary, conscience);

        Assert.Equal(eligible, row.Eligible);
        if (!eligible)
        {
            Assert.Contains("preconditions", row.Failed);
            Assert.Equal(0m, row.Interest);
            return;
        }

        Assert.Equal(32.8m * (decimal)weight, row.Interest);
    }

    private static EligibilityCandidate Candidate(double boundary, double conscience)
    {
        var agents = new[]
        {
            WithDims(
                DramaFixtures.Agent("becky", "wife", arousal: 20),
                ("disposition.boundaryFirmness", (decimal)boundary),
                ("disposition.conscience", (decimal)conscience)),
            WithReceptivity(DramaFixtures.Agent("dean", "other")),
            DramaFixtures.Agent("ken", "husband"),
        };

        var storylet = Storylet("ladder.1c");
        var state = DramaFixtures.State(
            agents: agents,
            facts:
            [
                DramaFixtures.MakeFact(
                    "test:1b",
                    "intimacy-step",
                    clockMinute: 100,
                    args: [("a", (object)"becky"), ("b", (object)"dean"), ("code", (object)"1b")]),
            ],
            clockMinute: 300);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, [storylet], view);

        var outcome = StoryletSelector.TrySelect(new SelectionRequest(
            [storylet],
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
            null,
            1,
            42UL,
            0,
            0,
            DramaFixtures.Locations()));

        return Assert.Single(outcome.Report.Candidates);
    }

    private static AgentRuntime WithDims(AgentRuntime agent, params (string Path, decimal Value)[] dims)
    {
        var map = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal);
        foreach (var (path, value) in dims)
        {
            map[path] = value;
        }

        return agent with { Dims = map };
    }

    /// <summary>
    /// The journaled interest actually rises with the two things A-41 names for a rung: the pair's intimacy history and
    /// arousal. The old expectation here was need.intimacy 50 -> 8 and 80 -> 23; the rung no longer reads a need at all.
    /// </summary>
    [Fact]
    public void RealRung_JournaledInterestRisesWithTheHistoryAndArousal()
    {
        var cold = JournaledInterest(priorSteps: 0, arousal: 20);
        var aroused = JournaledInterest(priorSteps: 0, arousal: 70);
        var oneRung = JournaledInterest(priorSteps: 1, arousal: 20);
        var twoRungs = JournaledInterest(priorSteps: 2, arousal: 20);

        Assert.True(aroused > cold, $"arousal did not raise the rung's interest: {cold} -> {aroused}");
        Assert.True(oneRung > cold, $"one prior rung did not raise it: {cold} -> {oneRung}");
        Assert.True(twoRungs > oneRung, $"the second prior rung did not raise it: {oneRung} -> {twoRungs}");

        // The history term is 25 per prior rung (saturating at 3; it was 8 before iteration 4), so two rungs add 50.
        Assert.Equal(50m, twoRungs - cold);
    }

    private static decimal JournaledInterest(int priorSteps, int arousal)
    {
        var agents = new[]
        {
            DramaFixtures.Agent("becky", "wife", arousal: arousal),
            WithReceptivity(DramaFixtures.Agent("dean", "other")),
            DramaFixtures.Agent("ken", "husband"),
        };
        var storylet = Storylet("ladder.1a");
        var state = DramaFixtures.State(agents: agents, facts: IntimacyFacts(priorSteps));
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, [storylet], view);

        var outcome = StoryletSelector.TrySelect(new SelectionRequest(
            [storylet],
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
            null,
            1,
            42UL,
            0,
            0,
            DramaFixtures.Locations()));

        var row = Assert.Single(outcome.Report.Candidates);
        Assert.True(row.Eligible, string.Join(",", row.Failed));
        return row.Interest;
    }

    /// <summary><paramref name="priorSteps"/> landed rungs for the pair, which is the ladder's history term.</summary>
    private static IReadOnlyList<Fact> IntimacyFacts(int priorSteps)
    {
        var facts = new List<Fact>(priorSteps);
        for (var index = 0; index < priorSteps; index++)
        {
            facts.Add(DramaFixtures.MakeFact(
                $"test:intimacy-{index}",
                "intimacy-step",
                args:
                [
                    ("a", (object)"becky"),
                    ("b", (object)"dean"),
                    // A code no shipped rung declares, so the history facts cannot also satisfy a rung's own
                    // "not exists(code ...)" gate ("1a" would block ladder.1a itself).
                    ("code", (object)$"history-{index}"),
                ]));
        }

        return facts;
    }

    [Fact]
    public void OtherFamilies_KeepConstantInterest()
    {
        // The rest of the pack is deliberately not converted: only the 32 ladder payloads carry an expression.
        Assert.Equal("8", Storylet("wife.socialize").Payload.Interest);
        Assert.Equal("6", Storylet("world.arrival").Payload.Interest);
    }

    private static IReadOnlyList<AgentRuntime> Agents()
        =>
        [
            DramaFixtures.Agent("becky", "wife"),
            WithReceptivity(DramaFixtures.Agent("dean", "other")),
            DramaFixtures.Agent("ken", "husband"),
        ];

    private static AgentRuntime WithIntimacy(AgentRuntime agent, decimal intimacy)
    {
        var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
        {
            ["need.intimacy"] = intimacy,
        };
        return agent with { Dims = dims };
    }

    private static AgentRuntime WithReceptivity(AgentRuntime agent)
    {
        var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
        {
            ["disposition.receptivity"] = 50m,
        };
        return agent with { Dims = dims };
    }

    private static SelectionResult Select(IReadOnlyList<StoryletEntry> storylets, IReadOnlyList<Fact> facts)
    {
        var agents = Agents();
        var state = DramaFixtures.State(agents: agents, facts: facts);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, storylets, view);

        return StoryletSelector.Select(new SelectionRequest(
            storylets,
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
            null,
            1,
            42UL,
            0,
            0,
            DramaFixtures.Locations()));
    }

    private static StoryletEntry Storylet(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(StoryletPath(id)));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 1, (Storylet)payload);
    }

    private static FactTypeEntry FactType(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "FactType", id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new FactTypeEntry(id, (FactType)payload);
    }

    private static string StoryletPath(string id)
        => Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
}
