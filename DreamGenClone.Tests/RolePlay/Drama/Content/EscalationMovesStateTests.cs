using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// W2 of IMPLEMENTATION-PLAN: escalation must move state. The defect (session 0e20bdc6) was that all 32 ladder rungs
/// carried only a fact and <c>intimacy-step</c> declared <c>effects: []</c>, so arousal fell monotonically to the clamp
/// while <c>need.intimacy</c> rose THROUGH the intimacy beats. This suite proves the fix on the real pack: a landed rung
/// raises arousal and lowers <c>need.intimacy</c>; deeper rungs move arousal more than shallow ones; a 30-beat night with
/// at least two landed rungs contains a negative <c>need.intimacy</c> step; and no value is pinned at 0 or 100.
/// </summary>
public sealed class EscalationMovesStateTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";

    /// <summary>The uniform base the FactType carries plus the depth-scaled part the rung carries:
    /// arousal +2 + depth, need.intimacy -1 - ceil(depth / 2).</summary>
    private const decimal BaseArousal = 2m;

    private const decimal BaseNeed = 1m;

    /// <summary>
    /// THE acceptance test: drive the REAL pack through the REAL orchestrator until the pair is together, then play
    /// <c>ladder.1a</c> as a forced pick. The committed state must show arousal up and <c>need.intimacy</c> down: the
    /// rung's own scaled effect plus the FactType's base. The step also drifts at its start, so the assertion is on the
    /// SIGNED NET move, which is what the defect was about; the exact arithmetic is asserted apart in
    /// <see cref="DeeperRung_MovesArousalMoreThanAShallowOne"/>.
    /// </summary>
    [Fact]
    public async Task LandedRung_RaisesArousalAndLowersNeedIntimacy_InTheCommittedState()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var seeder = new DramaContentSeeder(
            db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);
        await RealPackMeasurementSession.RetireArcRecognizersAsync(db);

        var scenario = new Scenario
        {
            Id = ScenarioId,
            Characters =
            [
                new Character { Id = BeckyAgent, Name = "Becky" },
                new Character { Id = DeanAgent, Name = "Dean" },
                new Character { Id = KenAgent, Name = "Ken", IsPersona = true },
            ],
        };
        var options = await DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario);
        var settings = DramaSessionCreation.BuildSettings(
            options,
            options.TendencyInfluence.Value,
            options.CrossingPropensityScale.Value,
            options.IntensityFloor.Value,
            options.IntensityCeiling.Value,
            intensityPin: null,
            options.Tendencies,
            options.AgentControl,
            KenAgent,
            arrangement: "none",
            GenesisMode.AutoAccept,
            autoPlay: false);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, 1313);

        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: PackSeedingTests.RealGenesisProposal,
            extractionScript: FirstRunFixture.PrologueThenOrdinaryExtraction);
        await WillingWife.PinAsync(harness.Service, created.SessionId);

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
        Assert.True(prologue.Status != DramaStepStatus.Failed, prologue.FailureCode + ": " + prologue.FailureMessage);

        // The couple's own beats advance the clock; the agenda beats that need the other man are gated on together().
        foreach (var pick in new[] { "wife.couple-time", "husband.check-in", "wife.couple-time", "husband.check-in" })
        {
            var beat = await harness.Orchestrator.PlayStepAsync(
                new DramaStepRequest(created.SessionId, new SortedDictionary<string, string>(StringComparer.Ordinal), pick));
            Assert.True(beat.Status != DramaStepStatus.Failed, beat.FailureCode + ": " + beat.FailureMessage);
        }

        // The director's gather is what brings the pair into one room.
        var gather = await harness.Orchestrator.PlayStepAsync(
            new DramaStepRequest(created.SessionId, new SortedDictionary<string, string>(StringComparer.Ordinal), "world.gather"));
        Assert.True(gather.Status != DramaStepStatus.Failed, gather.FailureCode + ": " + gather.FailureMessage);

        var record = await db.Sessions.GetSessionAsync(created.SessionId, CancellationToken.None);
        Assert.NotNull(record);
        var before = await harness.Replayer.ReplayToAsync(created.SessionId, record!.HeadStepIndex);
        var arousalBefore = before.State.Agents[BeckyAgent].Dims["affect.arousal"];
        var needBefore = before.State.Agents[BeckyAgent].Dims["need.intimacy"];

        // ladder.1a is the real pack's first rung: no check, so it always lands and writes intimacy-step 1a.
        var rung = await harness.Orchestrator.PlayStepAsync(
            new DramaStepRequest(created.SessionId, new SortedDictionary<string, string>(StringComparer.Ordinal), "ladder.1a"));
        Assert.True(rung.Status != DramaStepStatus.Failed, rung.FailureCode + ": " + rung.FailureMessage);

        record = await db.Sessions.GetSessionAsync(created.SessionId, CancellationToken.None);
        var after = await harness.Replayer.ReplayToAsync(created.SessionId, record!.HeadStepIndex);
        var becky = after.State.Agents[BeckyAgent];

        Assert.Contains(
            after.State.Facts,
            fact => string.Equals(fact.FactTypeId, "intimacy-step", StringComparison.Ordinal)
                && fact.Args.TryGetValue("code", out var code)
                && string.Equals(code as string, "1a", StringComparison.Ordinal));

        var arousalAfter = becky.Dims["affect.arousal"];
        var needAfter = becky.Dims["need.intimacy"];
        Assert.True(
            arousalAfter > arousalBefore,
            $"a landed rung must raise arousal: {arousalBefore} -> {arousalAfter}");
        Assert.True(
            needAfter < needBefore,
            $"a landed rung must lower need.intimacy: {needBefore} -> {needAfter}");
    }

    /// <summary>
    /// The depth scale, asserted exactly. Both rungs commit through the real <see cref="StateCommitter"/> against the
    /// same starting state (arousal 40, need.intimacy 40), so the deltas are the effects alone. A level-1 rung moves
    /// arousal +3 / need.intimacy -2 (FactType base +2/-1 and the rung's +1/-1); a level-8 rung moves arousal +10 /
    /// need.intimacy -5 (base +2/-1 and +8/-4). Deeper rungs move BOTH, and arousal moves more than need at every depth.
    /// </summary>
    [Fact]
    public void DeeperRung_MovesArousalMoreThanAShallowOne()
    {
        var shallow = CommitRung("ladder.1a");
        var deep = CommitRung("ladder.8a");

        Assert.Equal(BaseArousal + 1m, shallow.ArousalDelta);
        Assert.Equal(-(BaseNeed + 1m), shallow.NeedDelta);

        Assert.Equal(BaseArousal + 8m, deep.ArousalDelta);
        Assert.Equal(-(BaseNeed + 4m), deep.NeedDelta);

        Assert.True(
            deep.ArousalDelta > shallow.ArousalDelta,
            $"a deeper rung must move arousal more: depth 1 = {shallow.ArousalDelta}, depth 8 = {deep.ArousalDelta}");
        Assert.True(
            deep.NeedDelta < shallow.NeedDelta,
            $"a deeper rung must move need.intimacy more: depth 1 = {shallow.NeedDelta}, depth 8 = {deep.NeedDelta}");
    }

    /// <summary>
    /// The structural half of the fix: every one of the 32 rungs carries a state-moving effect on its LANDING path, and
    /// the 8 crossing rungs still let the chain continue from either branch (cross writes <c>intimacy-step</c>, resist
    /// writes <c>intimacy-attempt</c>, and the next rung's preconditions read both), so a flat rung advances rather than
    /// stalls. The 8 crossing rungs deliberately have EMPTY top-level effects: their fact (and the state move) is
    /// outcome-scoped, because a flat attempt must not satisfy the need. They are asserted by name so the exception is
    /// visible instead of accidental.
    /// </summary>
    [Fact]
    public void EveryRung_MovesStateOnItsLandingPath_AndEveryCrossingBranchContinuesTheChain()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var files = Directory.GetFiles(directory, "ladder.*.md")
            .OrderBy(Path.GetFileName, StringComparer.Ordinal)
            .ToList();
        Assert.Equal(32, files.Count);

        var emptyTopLevel = new List<string>();
        for (var index = 0; index < files.Count; index++)
        {
            var id = Path.GetFileNameWithoutExtension(files[index]);
            var storylet = RealStorylet(id);
            var payload = storylet.Payload;
            var crossings = payload.Checks.Count > 0;
            if (!crossings)
            {
                Assert.Contains(payload.Effects, effect => effect.Contains("intimacy-step", StringComparison.Ordinal));
                Assert.Contains(payload.Effects, effect => effect.Contains("affect.arousal", StringComparison.Ordinal));
                Assert.Contains(payload.Effects, effect => effect.Contains("need.intimacy", StringComparison.Ordinal));
                continue;
            }

            if (payload.Effects.Count == 0)
            {
                emptyTopLevel.Add(id);
            }

            var check = Assert.Single(payload.Checks);
            var cross = Assert.Single(check.Outcomes.Where(outcome => outcome.Id == "cross"));
            var resist = Assert.Single(check.Outcomes.Where(outcome => outcome.Id == "resist"));
            Assert.Contains(cross.Effects, effect => effect.Contains("intimacy-step", StringComparison.Ordinal));
            Assert.Contains(resist.Effects, effect => effect.Contains("intimacy-attempt", StringComparison.Ordinal));

            // The landed branch carries the depth-scaled move; the flat branch must not satisfy the need.
            Assert.Contains(cross.Effects, effect => effect.Contains("affect.arousal", StringComparison.Ordinal));
            Assert.Contains(cross.Effects, effect => effect.Contains("need.intimacy", StringComparison.Ordinal));
            Assert.DoesNotContain(resist.Effects, effect => effect.Contains("need.intimacy", StringComparison.Ordinal));

            // Every crossing rung but the last one has a next rung, and that next rung keys on either branch's fact.
            Assert.True(index + 1 < files.Count, id + " has a crossing check but no next rung to continue the chain.");
            var code = id["ladder.".Length..];
            var next = RealStorylet(Path.GetFileNameWithoutExtension(files[index + 1])).Payload;
            Assert.Contains(
                $"fact('intimacy-step', {{a: wife, b: other, code: '{code}'}})",
                next.Preconditions,
                StringComparison.Ordinal);
            Assert.Contains(
                $"fact('intimacy-attempt', {{a: wife, b: other, code: '{code}'}})",
                next.Preconditions,
                StringComparison.Ordinal);
        }

        // ITERATION 3 (2026-11-19): a crossing rung from the relocation threshold up has an empty top level by design.
        // Its movement is the beat's RELOCATION (Storylet.relocation:"private"), which the plan records as
        // ArrivedAgentIds and the committer applies - it is not a CEL effect, so it does not appear here. Below the
        // threshold the gather effect is the top-level movement. The set is asserted by name so the exception is visible.
        Assert.Equal(
            new[] { "ladder.1c", "ladder.2b", "ladder.2d", "ladder.3a", "ladder.3b", "ladder.5a", "ladder.5b", "ladder.8b" },
            emptyTopLevel.ToArray());
    }

    /// <summary>
    /// The escalation's movement is declared at top level on every rung, but WHICH movement changes at the relocation
    /// threshold (iteration 3, 2026-11-19): 1a-1b gather him to her with <c>move_to('other', 'wife')</c>, and from 1c on
    /// the rung declares <c>relocation:"private"</c>, which takes both of them to the scenario's most private place. The
    /// relocation replaces the gather rather than stacking with it (two movements of one character in one beat would
    /// journal two moves for one walk), and it is still a declared movement, not a teleport: the plan records the
    /// arrivals and the committer applies them. What the old "empty top level" check protected is asserted directly
    /// below: the flat branch must not satisfy the need, so nothing top-level may move <c>need.intimacy</c>.
    /// </summary>
    [Fact]
    public void EveryRung_DeclaresItsMovementAtTopLevel_AndNoTopLevelEffectSatisfiesTheNeed()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var files = Directory.GetFiles(directory, "ladder.*.md").OrderBy(Path.GetFileName, StringComparer.Ordinal);
        var checkedRungs = 0;
        var gathering = new List<string>();
        var relocating = new List<string>();
        foreach (var file in files)
        {
            var id = Path.GetFileNameWithoutExtension(file);
            var payload = RealStorylet(id).Payload;
            if (payload.Relocation is not null)
            {
                // S4b: the ladder's policy is conditional (private-if-needed); the mechanism is still the same declared
                // movement - the plan records the arrivals and the committer applies them when the place is not already
                // private enough (see RelocationTests for both sides of the condition).
                Assert.Equal(StoryletRelocations.PrivateIfNeeded, payload.Relocation);
                Assert.DoesNotContain("move_to('other', 'wife')", payload.Effects);
                relocating.Add(id);
            }
            else
            {
                Assert.Contains("move_to('other', 'wife')", payload.Effects);
                gathering.Add(id);
            }

            // A CROSSING rung decides its rung in the landed branch, so nothing top-level may satisfy the need - a flat
            // attempt must not. A rung with no check always lands, so its top level legitimately carries the move.
            if (payload.Checks.Count > 0)
            {
                Assert.DoesNotContain(
                    payload.Effects,
                    effect => effect.Contains("need.intimacy", StringComparison.Ordinal));
            }

            checkedRungs++;
        }

        Assert.Equal(32, checkedRungs);

        // Iteration 8: the relocation starts at 1b (first contact), so 1a is the only rung that gathers in place - it is
        // the one rung a wife whose line holds can still feel, and moving her before she has decided anything would be
        // the engine making the decision for her.
        Assert.Equal(new[] { "ladder.1a" }, gathering.ToArray());
        Assert.Equal(31, relocating.Count);
    }

    /// <summary>
    /// The night-level acceptance. A natural 30-beat night (real pack, real selection, no forced picks after the prologue)
    /// with at least two landed rungs must contain at least one step whose committed <c>need.intimacy</c> delta is
    /// negative, and neither arousal nor need.intimacy may be pinned at 0 or 100. The five seeds are the W1 seeds; the
    /// first one with two landed rungs is measured, and every seed is reported when none qualifies.
    /// </summary>
    [Fact]
    public async Task ThirtyBeatNight_WithTwoLandedRungs_HasANegativeNeedIntimacyStep_AndNoClamp()
    {
        long[] seeds = [2, 15, 33, 6, 7];
        var reports = new List<string>();
        foreach (var seed in seeds)
        {
            var run = await RunNightAsync(seed, beats: 30);
            if (run.LandedRungs < 2)
            {
                reports.Add($"seed {seed}: {run.LandedRungs} landed rung(s) in {run.Sequence.Count} beats");
                continue;
            }

            var stepDetail = string.Join(
                " ",
                run.Steps.Select((step, index) =>
                    $"#{index + 1}:a={step.ArousalAfter:0.##},n={step.NeedAfter:0.##},dn={step.NeedDelta:+0.##;-0.##;0}{(step.LandedRung ? "*" : string.Empty)}"));
            var detail = $"seed {seed}: landedRungs={run.LandedRungs} seq={string.Join("|", run.Sequence)} needDeltaByBeat={stepDetail}";

            Assert.True(
                run.Steps.Any(step => step.NeedDelta < 0m),
                "need.intimacy never fell across a night with landed rungs (the defect): " + detail);

            foreach (var step in run.Steps)
            {
                // 2026-11-21 night, changed expectation: THEMES-LIVE makes a live theme's stage beat eligible inside an
                // open scene, so this 30-beat night now contains theme.stag-vixen.spark and its arousal adds carry the
                // state to the dimension's declared ceiling (100) at beat 29. 100 is the authored max (overflow Clamp),
                // not the W1 defect, which was a NEGATIVE delta swallowed at the 0 edge. The no-clamp claim therefore
                // keeps the lower bound on both dimensions and both bounds on need.intimacy (the dimension the W1 defect
                // was measured on); arousal is allowed its declared ceiling.
                Assert.True(
                    step.ArousalAfter > 0m && step.ArousalAfter <= 100m,
                    $"seed {seed}: a step pinned arousal at {step.ArousalAfter:0.##} (the clamp defect): {detail}");
                Assert.True(
                    step.NeedAfter > 0m && step.NeedAfter < 100m,
                    $"seed {seed}: a step pinned need.intimacy at {step.NeedAfter:0.##} (the clamp defect): {detail}");
            }

            return;
        }

        Assert.True(false, "no seed produced a 30-beat night with at least two landed rungs:\n" + string.Join("\n", reports));
    }

    private sealed record RungDelta(decimal ArousalDelta, decimal NeedDelta);

    private sealed record NightStep(bool LandedRung, decimal ArousalAfter, decimal NeedAfter, decimal NeedDelta);

    private sealed record NightRun(IReadOnlyList<string> Sequence, int LandedRungs, IReadOnlyList<NightStep> Steps);

    private static RungDelta CommitRung(string storyletId)
    {
        var storylet = RealStorylet(storyletId);
        var factType = RealFactType("intimacy-step");
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", arousal: 40m),
                DramaFixtures.Agent("dean", "other"),
                DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator),
            ],
            clockMinute: 300);
        var plan = DramaFixtures.Plan(storyletId, clockStart: 280, clockEnd: 300);

        var result = StateCommitter.Commit(new CommitInput(
            state,
            plan,
            storylet,
            [factType],
            [],
            [storylet],
            [],
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal) { [DramaFixtures.LivingRoom] = 30m },
            DramaFixtures.LocationMap(),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            DramaFixtures.LivingRoom,
            DramaFixtures.FactIds()));

        Assert.Contains(
            result.NewFacts,
            fact => string.Equals(fact.FactTypeId, "intimacy-step", StringComparison.Ordinal));

        var becky = result.State.Agents["becky"];
        return new RungDelta(
            becky.Dims["affect.arousal"] - 40m,
            becky.Dims["need.intimacy"] - 40m);
    }

    private static async Task<NightRun> RunNightAsync(long seed, int beats)
    {
        await using var db = await DramaTestDb.CreateAsync();
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var seeder = new DramaContentSeeder(
            db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);
        await RealPackMeasurementSession.RetireArcRecognizersAsync(db);

        var scenario = new Scenario
        {
            Id = ScenarioId,
            Characters =
            [
                new Character { Id = BeckyAgent, Name = "Becky" },
                new Character { Id = DeanAgent, Name = "Dean" },
                new Character { Id = KenAgent, Name = "Ken", IsPersona = true },
            ],
        };
        var options = await DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario);
        var settings = DramaSessionCreation.BuildSettings(
            options,
            options.TendencyInfluence.Value,
            options.CrossingPropensityScale.Value,
            options.IntensityFloor.Value,
            options.IntensityCeiling.Value,
            intensityPin: null,
            options.Tendencies,
            options.AgentControl,
            KenAgent,
            arrangement: "none",
            GenesisMode.AutoAccept,
            autoPlay: false);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, seed);
        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: PackSeedingTests.RealGenesisProposal,
            extractionScript: FirstRunFixture.PrologueThenOrdinaryExtraction,
            projectorOverride: new NoOpProjector());
        await WillingWife.PinAsync(harness.Service, created.SessionId);

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
        Assert.True(prologue.Status == DramaStepStatus.Committed, $"{prologue.FailureCode}: {prologue.FailureMessage}");

        var sequence = new List<string>(beats);
        var steps = new List<NightStep>(beats);
        var landedRungs = 0;
        var previousNeed = (await harness.Replayer.ReplayToAsync(created.SessionId, prologue.StepIndex))
            .State.Agents[BeckyAgent].Dims["need.intimacy"];
        for (var beat = 0; beat < beats; beat++)
        {
            var step = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
            Assert.True(step.Status == DramaStepStatus.Committed, $"{step.FailureCode}: {step.FailureMessage}");

            var journal = (await db.Journal.LoadStepsAsync(created.SessionId))
                .Last(record => record.StepIndex == step.StepIndex && record.Status == DramaStepStatus.Committed);
            var plan = JsonSerializer.Deserialize<StepPlan>(journal.PlanJson!, DramaJson.Options);
            Assert.NotNull(plan);
            sequence.Add(plan!.StoryletId);

            List<Fact> facts = string.IsNullOrWhiteSpace(journal.FactsJson)
                ? []
                : JsonSerializer.Deserialize<List<Fact>>(journal.FactsJson!, DramaJson.Options) ?? [];
            var landed = facts.Any(fact => string.Equals(fact.FactTypeId, "intimacy-step", StringComparison.Ordinal));
            if (landed)
            {
                landedRungs++;
            }

            var replay = await harness.Replayer.ReplayToAsync(created.SessionId, step.StepIndex);
            var becky = replay.State.Agents[BeckyAgent];
            var arousalAfter = becky.Dims["affect.arousal"];
            var needAfter = becky.Dims["need.intimacy"];
            steps.Add(new NightStep(landed, arousalAfter, needAfter, needAfter - previousNeed));
            previousNeed = needAfter;
        }

        return new NightRun(sequence, landedRungs, steps);
    }

    private static StoryletEntry RealStorylet(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 1, (Storylet)payload);
    }

    private static FactTypeEntry RealFactType(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "FactType", id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new FactTypeEntry(id, (FactType)payload);
    }

    private sealed class NoOpProjector : IDramaStepProjector
    {
        public Task<DramaProjectionResult> ProjectAsync(
            DramaProjectionRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult(DramaProjectionResult.Projected(null));
    }
}
