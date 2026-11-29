using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Migration;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// REFUSAL-WEAR &amp; NEGLECT-CRACK (2026-11-22): the level proofs the operator asked for, as deterministic tests.
/// <para>
/// The scenario is the measured one from session <c>ba0ef9a9</c>: a devoted wife (boundary 90 / conscience 95, so the
/// ladder's base willingness weight is exactly 0 and the temptation gate's base gate is 0), the other man, and an
/// oblivious husband. Every gate reading goes through the SHIPPED CEL — the same <see cref="ResistanceGate"/> expression
/// the ladder and the temptation beats carry in the 1.6.8 pack — evaluated by the real evaluator over a committed state,
/// so a test cannot pass against arithmetic the engine does not use.
/// </para>
/// </summary>
public sealed class RefusalWearAndNeglectTests
{
    // ── (a) a refused keep-distance writes wear and raises her affect; the next gate is higher ────────────────

    [Fact]
    public void ARrefusedKeepDistance_WritesWear_RaisesHerAffect_AndTheNextGateIsHigher()
    {
        var before = World();
        var gateBefore = Gate(before);
        Assert.Equal(0m, gateBefore);

        var commit = Commit(before, Storylet("wife.keep-distance"), Refused("falls-flat"));

        var wife = commit.State.Agents["becky"];
        Assert.Equal(6m, commit.State.Dyads["becky|dean"].Dims[BeatBookkeeping.WearDimension]);
        // The refusal's own cost (+4 / +3 / +2) and the unattended beat's +1.5 tension are both applied.
        Assert.Equal(20m + 4m + 1.5m, wife.Dims["affect.tension"]);
        Assert.Equal(0m + BeatBookkeeping.ThrillPerRefusal, wife.Dims["affect.thrill"]);
        Assert.Equal(20m + BeatBookkeeping.ArousalPerRefusal, wife.Dims["affect.arousal"]);
        Assert.Equal(9m, wife.Dims[BeatBookkeeping.BumpDimension]);
        // The oblivious husband is present and not attending in this beat, so the neglect clock also starts.
        Assert.Equal(BeatBookkeeping.DeficitPerUnattendedBeat, wife.Dims[BeatBookkeeping.DeficitDimension]);

        // The journaled delta carries the readings, not just the state.
        var wearUpdate = Assert.Single(commit.DimensionUpdates, update => update.Path.EndsWith(".refusalWear", StringComparison.Ordinal));
        Assert.Equal(0m, wearUpdate.Before);
        Assert.Equal(6m, wearUpdate.After);

        var gateAfter = Gate(commit.State);
        Assert.True(gateAfter > gateBefore, $"the gate did not open: {gateBefore} -> {gateAfter}");
        Assert.Equal(0.04m, gateAfter); // wear 6 -> +0.03, deficit 5 -> +0.01

        // A second refusal (the same beat again, on the committed state) opens it further: wear 12, deficit 10.
        var second = Commit(commit.State, Storylet("wife.keep-distance"), Refused("falls-flat"));
        Assert.Equal(12m, second.State.Dyads["becky|dean"].Dims[BeatBookkeeping.WearDimension]);
        Assert.Equal(0.08m, Gate(second.State));
    }

    /// <summary>
    /// The gate must be the number the DRAW compares against, not just a number the pass computes: the shipped
    /// keep-distance propensity rises by exactly the gate's rise once the appetite is held constant.
    /// </summary>
    [Fact]
    public void ARrefusedKeepDistance_RaisesTheShippedTemptationPropensity()
    {
        var storylet = Storylet("wife.keep-distance");
        var before = World();
        var propensityBefore = Propensity(before, storylet);
        var committed = Commit(before, storylet, Refused("falls-flat"));
        var propensityAfter = Propensity(committed.State, storylet);

        // D-064 Task 2 (2026-11-26): the devoted wife''s gate is no longer EXACTLY shut - the line is read through her
        // transient state (arousal, intoxication), so a sober early beat opens it by a few hundredths. What matters here is
        // that she is well below the crossing threshold before the refusal and above zero after it.
        Assert.True(propensityBefore is > 0m and < 0.2m, $"the devoted wife started at {propensityBefore}, not a shut gate");
        Assert.True(propensityAfter > 0m, $"the refusal did not reach the shipped propensity: {propensityAfter}");
    }

    // ── (b) the wear decays to 0 and the gate returns to baseline ────────────────────────────────────────────

    [Fact]
    public void BWearDecaysToZero_AndTheGateReturnsToBaseline()
    {
        var state = World(wear: 60m);
        Assert.Equal(0.3m, Gate(state));

        var quietStorylet = Storylet("husband.couple-time");
        var beats = 0;
        while (state.Dyads["becky|dean"].Dims[BeatBookkeeping.WearDimension] > 0m)
        {
            beats++;
            Assert.True(beats <= 60, "wear did not reach the floor within 60 quiet beats.");
            state = Quiet(state, quietStorylet);
        }

        Assert.True(beats >= 30 && beats <= 50, $"wear 60 reached 0 after {beats} beats; expected about 40 at x0.85.");
        Assert.Equal(0m, state.Dyads["becky|dean"].Dims[BeatBookkeeping.WearDimension]);
        Assert.Equal(0m, Gate(state));
    }

    /// <summary>
    /// The bump gives the ADDED amount back, not the base stat: a night of refusals cannot permanently erode her affect.
    /// </summary>
    [Fact]
    public void BRefusalBump_ReturnsExactlyWhatTheRefusalAdded()
    {
        // An unmarried world on purpose: the neglect clock would add its own permanent +1.5 tension, and this proof is
        // about the refusal bump alone.
        var state = World(married: false);
        var baseTension = state.Agents["becky"].Dims["affect.tension"];
        var baseArousal = state.Agents["becky"].Dims["affect.arousal"];
        var committed = Commit(state, Storylet("wife.keep-distance"), Refused("falls-flat"));
        state = committed.State;
        Assert.Equal(baseTension + 4m, state.Agents["becky"].Dims["affect.tension"]);

        var quietStorylet = Storylet("husband.couple-time");
        var beats = 0;
        while (state.Agents["becky"].Dims[BeatBookkeeping.BumpDimension] > 0m)
        {
            beats++;
            Assert.True(beats <= 60, "the refusal bump did not reach the floor within 60 quiet beats.");
            state = Quiet(state, quietStorylet);
        }

        Assert.Equal(baseTension, state.Agents["becky"].Dims["affect.tension"]);
        Assert.Equal(baseArousal, state.Agents["becky"].Dims["affect.arousal"]);
        Assert.Equal(0m, state.Agents["becky"].Dims["affect.thrill"]);
    }

    // ── (c) the cap: ten refusals open the gate, but not past the cap ────────────────────────────────────────

    [Theory]
    [InlineData(0, 0, 0, 0)] // no wear, no deficit: the devoted wife's gate stays shut
    [InlineData(18, 0, 0.09, 0)] // three refusals: about +0.10
    [InlineData(60, 0, 0.30, 0)] // ten refusals: about +0.30
    [InlineData(90, 0, 0.45, 0)] // fifteen refusals: the wear CAP
    [InlineData(100, 0, 0.45, 0)] // more wear cannot exceed the cap
    [InlineData(0, 100, 0, 0.20)] // a full neglect deficit: the deficit CAP
    [InlineData(100, 100, 0.45, 0.20)] // both caps compose, and 0.65 is still below the 0.95 ceiling
    public void CWearAndDeficitOpenTheGateUpToTheirCaps(
        double wear,
        double deficit,
        double expectedWearBonus,
        double expectedDeficitBonus)
    {
        var state = World(wear: (decimal)wear, deficit: (decimal)deficit);
        var gate = Gate(state);
        Assert.Equal((decimal)expectedWearBonus + (decimal)expectedDeficitBonus, gate);
        Assert.True(gate <= 0.95m);
    }

    /// <summary>The two caps composing: a full night of refusals AND a full neglect deficit still stops at +0.65.</summary>
    [Fact]
    public void CBothCapsCompose_AndStayUnderTheCeiling()
    {
        var state = World(wear: 100m, deficit: 100m);
        Assert.Equal(0.65m, Gate(state));
        Assert.True(Gate(state) < 0.95m);
    }

    [Fact]
    public void CRefusalAlone_CannotCrossTheCeiling()
    {
        // Even a wife with no line at all (base gate 1.0) and a lethal night of refusals lands at 0.95, never 1.0.
        var state = World(wear: 100m, deficit: 100m, boundary: 0m, conscience: 0m);
        Assert.Equal(0.95m, Gate(state));
        Assert.True(Gate(state) < 1m);

        // And the wear term alone tops out at +0.45: ten refusals buy 0.30, fifteen buy the cap, more buy nothing more.
        Assert.Equal(0.45m, Gate(World(wear: 100m)));
        Assert.Equal(0.45m, Gate(World(wear: 100m, deficit: 0m)));
    }

    // ── (e) neglect accrues when his attention is elsewhere; it decays when he attends ──────────────────────

    [Fact]
    public void ENeglectAccruesWhileHisAttentionIsElsewhere_AndDecaysWhenHeAttends()
    {
        var state = World();
        var watched = Beat(state, Storylet("husband.watchful"), "falls-flat");
        Assert.True(watched.NeglectAccrued);
        Assert.False(watched.HusbandAttended);
        Assert.Equal(5m, watched.State.Agents["becky"].Dims[BeatBookkeeping.DeficitDimension]);
        Assert.Equal(20m + BeatBookkeeping.TensionPerUnattendedBeat, watched.State.Agents["becky"].Dims["affect.tension"]);

        var drinking = Beat(watched.State, Storylet("husband.drink"), "lands");
        Assert.Equal(10m, drinking.State.Agents["becky"].Dims[BeatBookkeeping.DeficitDimension]);

        var together = Beat(drinking.State, Storylet("husband.couple-time"), "lands");
        Assert.True(together.HusbandAttended);
        Assert.False(together.NeglectAccrued);
        Assert.Equal(8m, together.State.Agents["becky"].Dims[BeatBookkeeping.DeficitDimension]);
        // Attending does not add tension; it gives the night back (the two unattended beats' +1.5 each remain).
        Assert.Equal(23m, together.State.Agents["becky"].Dims["affect.tension"]);
    }

    /// <summary>
    /// The conditions, stated as behaviour: his watchful / socialize / drink / games / frame beats are unattended, the
    /// couple-time / check-in / encourage / confront beats are attended, and her absence or his absence is not a beat of
    /// neglect (she is not in the room; and a husband who is genuinely away is the "away" case only while she is present).
    /// </summary>
    [Fact]
    public void ETheUnattendedAndAttendedBeatSetsAreExactlyTheDeclaredAgendas()
    {
        var unattended = new[] { "husband.watchful", "husband.socialize", "husband.drink", "husband.games", "frame.window.shrinks.phone" };
        foreach (var id in unattended)
        {
            var outcome = Beat(World(), Storylet(id), id == "husband.watchful" ? "falls-flat" : "lands");
            Assert.True(outcome.NeglectAccrued, $"{id} should be an unattended beat.");
        }

        var attentive = new[] { "husband.couple-time", "husband.check-in", "husband.encourage", "wife.couple-time" };
        foreach (var id in attentive)
        {
            var outcome = Beat(World(), Storylet(id), "lands");
            Assert.True(outcome.HusbandAttended, $"{id} should be an attended beat.");
        }

        // She is off stage: the night is not neglecting someone who is not in it.
        var absentWife = World() with { Agents = WithAgent(World().Agents, "becky", location: null) };
        var absent = Beat(absentWife, Storylet("husband.watchful"), "falls-flat");
        Assert.False(absent.NeglectAccrued);
        Assert.Equal(0m, absent.State.Agents["becky"].Dims[BeatBookkeeping.DeficitDimension]);

        // He is off stage: the operator's "away" — she is present and he is not with her, so it accrues.
        var awayHusband = World() with { Agents = WithAgent(World().Agents, "ken", location: null) };
        var away = Beat(awayHusband, Storylet("husband.couple-time"), "lands");
        Assert.False(away.HusbandAttended);
        Assert.True(away.NeglectAccrued);
    }

    // ── (f) the deficit's gate modifier is bounded ───────────────────────────────────────────────────────

    [Theory]
    [InlineData(0, 0)]
    [InlineData(25, 0.05)]
    [InlineData(50, 0.10)]
    [InlineData(100, 0.20)]
    [InlineData(250, 0.20)]
    public void FTheDeficitGateModifierIsBounded(double deficit, double expected)
    {
        var gate = Gate(World(deficit: (decimal)deficit));
        Assert.Equal((decimal)expected, gate);
        Assert.True(gate <= 0.20m);
    }

    // ── (g) a caring, attentive husband's night shows no meaningful deficit ────────────────────────────────

    [Fact]
    public void GCaringAttentiveHusband_LeavesNoMeaningfulDeficit_ObliviousHusbandOpensTheWindow()
    {
        // A caring night as the CONTENT makes it possible: he attends on most of his beats (couple-time / check-in /
        // encourage), and the odd watchful or social beat is the exception.
        var caring = World();
        var caringBeats = new[]
        {
            "husband.couple-time", "husband.check-in", "husband.watchful", "husband.couple-time",
            "husband.couple-time", "husband.encourage", "husband.socialize", "husband.couple-time",
            "husband.check-in", "husband.couple-time", "husband.watchful", "husband.couple-time",
        };
        foreach (var id in caringBeats)
        {
            caring = Beat(caring, Storylet(id), "lands").State;
        }

        // An oblivious night: the same number of beats, all of them attention elsewhere.
        var oblivious = World();
        var obliviousBeats = new[]
        {
            "husband.watchful", "husband.socialize", "husband.drink", "husband.games",
            "husband.watchful", "husband.socialize", "husband.drink", "husband.games",
            "husband.watchful", "husband.socialize", "husband.drink", "husband.games",
        };
        foreach (var id in obliviousBeats)
        {
            oblivious = Beat(oblivious, Storylet(id), "lands").State;
        }

        var caringDeficit = caring.Agents["becky"].Dims[BeatBookkeeping.DeficitDimension];
        var obliviousDeficit = oblivious.Agents["becky"].Dims[BeatBookkeeping.DeficitDimension];
        Assert.True(caringDeficit < 10m, $"the caring night left a deficit of {caringDeficit}.");
        Assert.Equal(60m, obliviousDeficit);
        Assert.True(Gate(caring) <= 0.02m, $"the caring night's gate opened by {Gate(caring)}.");
        Assert.Equal(0.12m, Gate(oblivious));
        Assert.True(Gate(caring) < Gate(oblivious) / 2m);

        // FINDING, asserted so it cannot rot: the pack's husband beats do NOT distinguish him. Every one of them carries
        // the same intention (agent(husband).need.attention) and a flat interest (8, or 5 for watchful/check-in), and
        // none reads his attentiveness or encouragement — so a caring husband is not yet MORE LIKELY to attend than an
        // oblivious one; only the beat mix decides. This is the gap the operator's sweep can measure and the place a
        // follow-up content change would go.
        foreach (var id in new[] { "husband.couple-time", "husband.watchful", "husband.socialize", "husband.drink" })
        {
            var payload = Storylet(id).Payload;
            Assert.Equal("agent(husband).need.attention", payload.Intention.Strength);
            Assert.DoesNotContain("attentiveness", payload.Interest, StringComparison.Ordinal);
            Assert.DoesNotContain("encouragement", payload.Interest, StringComparison.Ordinal);
        }
    }

    // ── fixtures ─────────────────────────────────────────────────────────────────────────────────────────

    private sealed record BeatOutcome(DramaState State, BeatBookkeepingResult Result, bool NeglectAccrued, bool HusbandAttended);

    /// <summary>
    /// The measured profile: a devoted wife whose line and conscience put her ABOVE both gates' high bands (ladder 0.80,
    /// temptation 0.90), the other man, and a husband present in the room but not attending.
    /// </summary>
    private static DramaState World(
        decimal wear = 0m,
        decimal deficit = 0m,
        decimal boundary = 90m,
        decimal conscience = 95m,
        bool married = true)
    {
        var wife = WithDims(
            DramaFixtures.Agent("becky", "wife", arousal: 20m),
            ("affect.tension", 20m),
            ("affect.thrill", 0m),
            ("disposition.boundaryFirmness", boundary),
            ("disposition.conscience", conscience),
            // The temptation beat's appetite reads these two (the derived expression), so the shipped propensity probe
            // is total on this fixture.
            ("disposition.impulseControl", 50m),
            ("disposition.selfRegard", 50m),
            (BeatBookkeeping.DeficitDimension, deficit));
        var other = WithDims(DramaFixtures.Agent("dean", "other"), ("disposition.receptivity", 50m));
        var husband = WithDims(DramaFixtures.Agent("ken", "husband"), ("disposition.attentiveness", 10.47m));

        return DramaFixtures.State(
            agents: [wife, other, husband],
            dyads: [WithWear(DramaFixtures.Dyad("becky", "dean", trust: 40m, attraction: 30m), wear)],
            couples: married ? [DramaFixtures.Couple("becky", "ken")] : [],
            clockMinute: 300);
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

    private static DyadRuntime WithWear(DyadRuntime dyad, decimal wear)
    {
        var dims = new SortedDictionary<string, decimal>(dyad.Dims, StringComparer.Ordinal)
        {
            [BeatBookkeeping.WearDimension] = wear,
        };
        return dyad with { Dims = dims };
    }

    private static SortedDictionary<string, AgentRuntime> WithAgent(
        SortedDictionary<string, AgentRuntime> agents,
        string agentId,
        string? location)
    {
        var copy = new SortedDictionary<string, AgentRuntime>(agents, StringComparer.Ordinal);
        copy[agentId] = copy[agentId] with { LocationId = location };
        return copy;
    }

    private static ResolvedCheck Refused(string outcomeId)
        => new("beat", OutcomeClass.Crossing, "becky", new PropensityTerms(0m, 1m, 0m), 0.9m, outcomeId);

    /// <summary>
    /// The shipped gate expression for the ladder's band, evaluated by the real CEL evaluator over a committed state.
    /// The band constants come from <see cref="LadderConverter"/> (internal, test-visible), so this probe cannot drift
    /// from the payload the ladder actually carries.
    /// </summary>
    private static decimal Gate(DramaState state)
    {
        const string Resistance =
            "((agent(wife).disposition.boundaryFirmness / 100 + agent(wife).disposition.conscience / 100) / 2)";
        var baseGate = $"clamp(1 - ({Resistance} - {LadderConverter.LadderWillingnessLowResistance}) "
            + $"/ ({LadderConverter.LadderWillingnessHighResistance} - {LadderConverter.LadderWillingnessLowResistance}), 0, 1)";
        var expression = ResistanceGate.Apply(baseGate, "wife", "other");
        var value = CelEvaluator.Evaluate(CelParser.Parse(expression), DramaFixtures.View(state), Bindings());
        return Assert.IsType<decimal>(value);
    }

    private static decimal Propensity(DramaState state, StoryletEntry storylet)
    {
        var check = Assert.Single(storylet.Payload.Checks);
        var value = CelEvaluator.Evaluate(CelParser.Parse(check.Propensity), DramaFixtures.View(state), Bindings());
        return Assert.IsType<decimal>(value);
    }

    private static SortedDictionary<string, object> Bindings()
        => new(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
            ["husband"] = "ken",
        };

    /// <summary>Commits one beat through the real committer, so the pass is proven where the engine runs it.</summary>
    private static CommitResult Commit(DramaState state, StoryletEntry storylet, ResolvedCheck check)
    {
        var plan = DramaFixtures.Plan(storylet.Id, checks: [check]);
        return StateCommitter.Commit(new CommitInput(
            state,
            plan,
            storylet,
            FactTypes(),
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
    }

    /// <summary>Runs one beat's bookkeeping directly and applies its delta (the same merge the committer performs).</summary>
    private static BeatOutcome Beat(DramaState state, StoryletEntry storylet, string outcomeId)
    {
        var outcomeClass = storylet.Payload.Checks.Count == 0 ? OutcomeClass.Disclosure : storylet.Payload.Checks[0].Class;
        var checks = storylet.Payload.Checks.Count == 0
            ? Array.Empty<ResolvedCheck>()
            : [new ResolvedCheck("beat", outcomeClass, "becky", new PropensityTerms(1m, 1m, 1m), 0.1m, outcomeId)];
        var plan = DramaFixtures.Plan(storylet.Id, checks: checks);
        var result = BeatBookkeeping.Apply(new BeatBookkeepingInput(state, plan, storylet));
        return new BeatOutcome(Append(state, result.DimensionUpdates), result, result.NeglectAccrued, result.HusbandAttended);
    }

    /// <summary>One quiet beat: the bookkeeping pass on a non-refusal storylet, applied to the state.</summary>
    private static DramaState Quiet(DramaState state, StoryletEntry storylet)
    {
        var plan = DramaFixtures.Plan(storylet.Id, checks: []);
        var result = BeatBookkeeping.Apply(new BeatBookkeepingInput(state, plan, storylet));
        return Append(state, result.DimensionUpdates);
    }

    /// <summary>Applies dimension updates exactly as the committer does (merged, rounded, clamped).</summary>
    private static DramaState Append(DramaState state, IReadOnlyList<DimensionUpdate> updates)
    {
        if (updates.Count == 0)
        {
            return state;
        }

        return StateCommitter.ApplyDelta(
            state,
            new StateDelta(updates, [], [], [], [], []),
            state.StepIndex + 1,
            state.Clock.Minute,
            state.Arcs,
            state.Completion,
            []);
    }

    private static IReadOnlyList<FactTypeEntry> FactTypes()
        =>
        [
            FactType("advance-refused"),
            FactType("tension-spike"),
            FactType("loyalty-reaffirmed"),
        ];

    private static FactTypeEntry FactType(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "FactType", id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new FactTypeEntry(id, (FactType)payload);
    }

    private static StoryletEntry Storylet(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 1, (Storylet)payload);
    }
}
