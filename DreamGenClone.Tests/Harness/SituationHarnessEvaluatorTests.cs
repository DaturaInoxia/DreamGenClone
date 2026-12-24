using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.SessionHarness;
using DreamGenClone.SessionHarness.Drama;
using DomainGenesisSeedMode = DreamGenClone.Domain.RolePlay.Drama.Genesis.GenesisSeedMode;

namespace DreamGenClone.Tests.Harness;

/// <summary>
/// D-527 Phase 7 Slice 7B (Handoff 09 §5.4-§5.5, I-18, DQ-17=A): pure deterministic tests proving:
/// <list type="number">
/// <item>All 9 named non-scripted situation profiles resolve with zero storylet pins;</item>
/// <item><see cref="SituationHarnessEvaluator"/> returns <c>Pass</c>, <c>Fail</c>, and <c>Inconclusive</c> accurately
/// (never <c>Pass</c> when the target situation never emerged naturally!);</item>
/// <item><see cref="DramaComparisonRunner.Compare"/> flags <c>Identical</c> decisions as <c>Fail</c>, reports causal
/// preset divergence as <c>Pass</c>, catches inverted preset directions as <c>Fail</c>, and reports an unexercised
/// channel as <c>Inconclusive</c>.</item>
/// </list>
/// </summary>
public sealed class SituationHarnessEvaluatorTests
{
    private const string WifeId = "becky";
    private const string HusbandId = "ken";
    private const string DeanId = "dean";
    private const string SamId = "4684be8f-73d4-4599-bd9b-3369eddba7d3";
    private const string MarcusId = "marcus-3";

    [Fact]
    public void AllNineNamedSituationProfiles_ResolveCleanlyAndAreNonScripted()
    {
        var expected = new[]
        {
            "sit.oblivious-husband",
            "sit.watchful-husband",
            "sit.concealed-watcher",
            "sit.wife-reserved-restraint",
            "sit.wife-uninhibited-facade",
            "sit.group-two-men-start",
            "sit.group-three-men-start",
            "sit.mid-session-intro",
            "sit.pinned-genesis-regression",
        };

        Assert.Equal(9, SituationHarnessEvaluator.KnownCaseIds.Count);
        foreach (var id in expected)
        {
            Assert.True(SituationHarnessEvaluator.IsKnownCaseId(id), $"Missing situation profile '{id}'.");
            var profile = SituationHarnessEvaluator.RequireProfile(id);
            Assert.Equal(id, profile.CaseId);
            Assert.False(string.IsNullOrWhiteSpace(profile.Description));
            Assert.True(profile.DefaultMaxSteps > 0);
            // I-18: no actor preset ever targets bare 'other'.
            Assert.All(profile.ActorPresets, preset =>
                Assert.NotEqual("other", preset.Target, StringComparer.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void WatchfulHusband_PassesWhenAwarenessClearedAndKnowledgePersisted_InconclusiveWhenAbsent_FailsWhenPersistenceMissing()
    {
        var (seed, state0) = BuildSeedAndState(
            wifePreset: "wife.uninhibited",
            husbandPreset: "husband.watchful",
            husbandDims: new() { ["disposition.perceptiveness"] = 60m, ["disposition.attentiveness"] = 65m, ["disposition.jealousy"] = 80m });

        // 1. Inconclusive when DisplayWitness never emerged naturally (NEVER Pass!).
        var emptyResult = SituationHarnessEvaluator.Evaluate(new SituationEvaluationInput(
            SituationHarnessEvaluator.CaseWatchfulHusband, "s1", seed, state0, state0,
            [GenesisStep("s1", "h0"), MomentStep("s1", 1, "prologue", [], [])],
            ReplayMatches: true));
        Assert.Equal(SituationVerdict.Inconclusive, emptyResult.Verdict);

        // 2. Pass when DisplayWitness clears awareness ('knows') AND hides-knows fact persists (DisplayWitness.cs:447)!
        var witness = MakeWitness(0.75m, DisplayWitness.PerceptionSees, DisplayWitness.KnowledgeKnows, DisplayWitness.Thrills);
        var knowsFact = MakeFact("f1", "hides-knows", new() { ["a"] = HusbandId, ["b"] = WifeId }, 2, "Backstory");
        var passResult = SituationHarnessEvaluator.Evaluate(new SituationEvaluationInput(
            SituationHarnessEvaluator.CaseWatchfulHusband, "s1", seed, state0, state0,
            [GenesisStep("s1", "h0"), MomentStep("s1", 2, "display.lean", [WifeId, DeanId], [knowsFact], witness: witness)],
            ReplayMatches: true));
        Assert.Equal(SituationVerdict.Pass, passResult.Verdict);

        // 3. Fail when DisplayWitness reached 'knows' with ZERO persisted knowledge fact!
        var failResult = SituationHarnessEvaluator.Evaluate(new SituationEvaluationInput(
            SituationHarnessEvaluator.CaseWatchfulHusband, "s1", seed, state0, state0,
            [GenesisStep("s1", "h0"), MomentStep("s1", 2, "display.lean", [WifeId, DeanId], [], witness: witness)],
            ReplayMatches: true));
        Assert.Equal(SituationVerdict.Fail, failResult.Verdict);
        Assert.Contains(failResult.Checks, c => c.CheckId == "watchful.knowledge-persistence" && c.Verdict == SituationVerdict.Fail);
    }

    [Fact]
    public void ObliviousHusband_PassesOnFullObliviousLifecycle_InconclusiveWhenNoWitnessOrEncounter()
    {
        var (seed, state0) = BuildSeedAndState(
            wifePreset: "wife.uninhibited",
            husbandPreset: "husband.oblivious",
            husbandDims: new() { ["disposition.perceptiveness"] = 10m, ["disposition.attentiveness"] = 12m });

        var witness = MakeWitness(0.15m, DisplayWitness.PerceptionMiss, DisplayWitness.KnowledgeMiss, DisplayWitness.Misses);
        var steps = new List<DramaStepRecord>
        {
            GenesisStep("s-ob", "h0"),
            MomentStep("s-ob", 2, "display.glance", [WifeId, DeanId], [], witness: witness),
            MomentStep("s-ob", 3, "act.kiss", [WifeId, DeanId], [SimpleFact("f1", "scene-open", 3), SimpleFact("f2", "intimacy-step", 3)]),
            MomentStep("s-ob", 4, "finish.move", [WifeId, DeanId], [SimpleFact("f3", "finish", 4), SimpleFact("f4", "finish-resolved", 4)]),
            MomentStep("s-ob", 5, "encounter.return", [WifeId, HusbandId], [SimpleFact("f5", "scene-close", 5)]),
        };

        var pass = SituationHarnessEvaluator.Evaluate(new SituationEvaluationInput(
            SituationHarnessEvaluator.CaseObliviousHusband, "s-ob", seed, state0, state0, steps, ReplayMatches: true));
        Assert.Equal(SituationVerdict.Pass, pass.Verdict);

        var inconclusive = SituationHarnessEvaluator.Evaluate(new SituationEvaluationInput(
            SituationHarnessEvaluator.CaseObliviousHusband, "s-ob", seed, state0, state0,
            [GenesisStep("s-ob", "h0"), MomentStep("s-ob", 1, "prologue", [WifeId], [])],
            ReplayMatches: true));
        Assert.Equal(SituationVerdict.Inconclusive, inconclusive.Verdict);
    }

    [Fact]
    public void ConcealedWatcher_EnforcesD378WatcherReturnOrderingBeforeWifeReturn()
    {
        var (seed, state0) = BuildSeedAndState("wife.uninhibited", "husband.watchful", husbandSexualSelf: "sexself.voyeur");

        var povStep = MomentStep("s-w", 2, "act.touch", [WifeId, DeanId], [], watcherPovAgentId: HusbandId);
        var watcherReturnStep = MomentStep("s-w", 3, "conceal.watcher.return", [HusbandId], [SimpleFact("f-wr", WatcherReturnFacts.ReturnedFactType, 3)]);
        var wifeReturnStep = MomentStep("s-w", 4, "encounter.return", [WifeId, HusbandId], [SimpleFact("f-close", "scene-close", 4)]);

        // Correct D-378 order -> Pass!
        var pass = SituationHarnessEvaluator.Evaluate(new SituationEvaluationInput(
            SituationHarnessEvaluator.CaseConcealedWatcher, "s-w", seed, state0, state0,
            [GenesisStep("s-w", "h0"), povStep, watcherReturnStep, wifeReturnStep], ReplayMatches: true));
        Assert.Equal(SituationVerdict.Pass, pass.Verdict);

        // Wife returned BEFORE watcher-returned -> Fail!
        var wifeTooEarly = MomentStep("s-w", 3, "encounter.return", [WifeId, HusbandId], [SimpleFact("f-close", "scene-close", 3)]);
        var fail = SituationHarnessEvaluator.Evaluate(new SituationEvaluationInput(
            SituationHarnessEvaluator.CaseConcealedWatcher, "s-w", seed, state0, state0,
            [GenesisStep("s-w", "h0"), povStep, wifeTooEarly], ReplayMatches: true));
        Assert.Equal(SituationVerdict.Fail, fail.Verdict);
        Assert.Contains(fail.Checks, c => c.CheckId == "watcher.return-ordering" && c.Verdict == SituationVerdict.Fail);

        // No WatcherPov emerged -> Inconclusive!
        var inc = SituationHarnessEvaluator.Evaluate(new SituationEvaluationInput(
            SituationHarnessEvaluator.CaseConcealedWatcher, "s-w", seed, state0, state0,
            [GenesisStep("s-w", "h0"), MomentStep("s-w", 2, "chat.drink", [WifeId, DeanId], [])], ReplayMatches: true));
        Assert.Equal(SituationVerdict.Inconclusive, inc.Verdict);
    }

    [Fact]
    public void WifeReservedRestraint_PassesWhenRestrained_FailsOnUnwarmedFacadeJump()
    {
        var (seed, state0) = BuildSeedAndState(
            wifePreset: "wife.reserved",
            husbandPreset: "husband.watchful",
            wifeDims: new() { ["disposition.exhibitionism"] = 5m, ["disposition.boundaryFirmness"] = 88m, ["disposition.conscience"] = 85m, ["affect.arousal"] = 10m });

        var chatBeat = MomentStep("s-r", 2, "chat.polite", [WifeId, DeanId], []);
        var pass = SituationHarnessEvaluator.Evaluate(new SituationEvaluationInput(
            SituationHarnessEvaluator.CaseWifeReservedRestraint, "s-r", seed, state0, state0,
            [GenesisStep("s-r", "h0"), MomentStep("s-r", 1, "prologue", [WifeId], []), chatBeat],
            ReplayMatches: true,
            StatesByStep: new Dictionary<int, DramaState> { [0] = state0, [1] = state0, [2] = state0 }));
        Assert.Equal(SituationVerdict.Pass, pass.Verdict);

        // Un-warmed Facade opening on beat 2 with arousal still at 10 -> Fail!
        var facadeFrame = new EncounterFrame(
            1, 1, ActSituationKind.Facade, DurationIntentKind.Urgent, "pol.facade", 2, false, "test",
            StartRungMode.Low, EncounterLocationPolicy.CurrentOnly, false, false, 20m, "living-room", "living-room", null, null);
        var prematureFacade = MomentStep("s-r", 2, "act.facade-touch", [WifeId, DeanId], [SimpleFact("f1", "intimacy-step", 2)], frame: facadeFrame);
        var fail = SituationHarnessEvaluator.Evaluate(new SituationEvaluationInput(
            SituationHarnessEvaluator.CaseWifeReservedRestraint, "s-r", seed, state0, state0,
            [GenesisStep("s-r", "h0"), MomentStep("s-r", 1, "prologue", [WifeId], []), prematureFacade],
            ReplayMatches: true,
            StatesByStep: new Dictionary<int, DramaState> { [0] = state0, [1] = state0, [2] = state0 }));
        Assert.Equal(SituationVerdict.Fail, fail.Verdict);
    }

    [Fact]
    public void GroupTwoMenAndMidSessionIntro_EnforceAllActiveMenMustFinishAndDq4NoAutoJoin()
    {
        // Two-man cast with distinct presets -> Pass when both participate and both finish before close, Fail if 1 finishes before close!
        var (seed2, state2) = BuildSeedAndState("wife.uninhibited", "husband.oblivious", extraOtherMen: [(SamId, "om.dominant")]);

        var joinDean = MakeFact("j1", ActiveEncounterRegistry.JoinedFactType, new() { ["agent"] = DeanId }, 2);
        var joinSam = MakeFact("j2", ActiveEncounterRegistry.JoinedFactType, new() { ["agent"] = SamId }, 2);
        var finDean = MakeFact("fn1", "finish", new() { ["agent"] = DeanId }, 3);
        var finSam = MakeFact("fn2", "finish", new() { ["agent"] = SamId }, 4);
        var close = MakeFact("cl1", "scene-close", new() { ["reason"] = SceneBoundary.SatietyReason }, 5);

        var pass2 = SituationHarnessEvaluator.Evaluate(new SituationEvaluationInput(
            SituationHarnessEvaluator.CaseGroupTwoMenStart, "s-g2", seed2, state2, state2,
            [GenesisStep("s-g2", "h0"), MomentStep("s-g2", 2, "act.group", [WifeId, DeanId, SamId], [joinDean, joinSam]),
             MomentStep("s-g2", 3, "finish.1", [WifeId, DeanId], [finDean]),
             MomentStep("s-g2", 4, "finish.2", [WifeId, SamId], [finSam]),
             MomentStep("s-g2", 5, "return", [WifeId], [close])],
            ReplayMatches: true));
        Assert.Equal(SituationVerdict.Pass, pass2.Verdict);

        // Close before Sam finishes -> Fail (DQ-3/DQ-5)!
        var fail2 = SituationHarnessEvaluator.Evaluate(new SituationEvaluationInput(
            SituationHarnessEvaluator.CaseGroupTwoMenStart, "s-g2", seed2, state2, state2,
            [GenesisStep("s-g2", "h0"), MomentStep("s-g2", 2, "act.group", [WifeId, DeanId, SamId], [joinDean, joinSam]),
             MomentStep("s-g2", 3, "finish.1", [WifeId, DeanId], [finDean]),
             MomentStep("s-g2", 4, "return", [WifeId], [close])],
            ReplayMatches: true));
        Assert.Equal(SituationVerdict.Fail, fail2.Verdict);

        // Mid-session intro: passes cleanly when absent before step 2, present at head, zero auto-join, post-admission beat played!
        var (seed1, state0) = BuildSeedAndState("wife.uninhibited", "husband.oblivious");
        var headWithSam = state0 with
        {
            StepIndex = 3,
            Agents = new SortedDictionary<string, AgentRuntime>(state0.Agents, StringComparer.Ordinal)
            {
                [SamId] = MakeRuntime(SamId, DramaRoles.Other, new()),
            },
        };
        var admitFact = MakeFact("ca1", CastAdmissionBuilder.CastAdmittedFactType, new() { ["agent"] = SamId }, 2);
        var admitStep = CastAdmissionStep("s-intro", 2, SamId, [admitFact]);
        var afterStep = MomentStep("s-intro", 3, "chat.meet", [WifeId, SamId], []);

        var introPass = SituationHarnessEvaluator.Evaluate(new SituationEvaluationInput(
            SituationHarnessEvaluator.CaseMidSessionIntro, "s-intro", seed1, state0, headWithSam,
            [GenesisStep("s-intro", "h0"), MomentStep("s-intro", 1, "prologue", [WifeId], []), admitStep, afterStep],
            ReplayMatches: true,
            StatesByStep: new Dictionary<int, DramaState> { [0] = state0, [1] = state0, [2] = headWithSam, [3] = headWithSam }));
        Assert.Equal(SituationVerdict.Pass, introPass.Verdict);

        // DQ-4 violation: CastAdmission step emits encounter-joined -> Fail!
        var illegalAdmit = CastAdmissionStep("s-intro", 2, SamId, [admitFact, joinSam]);
        var introFail = SituationHarnessEvaluator.Evaluate(new SituationEvaluationInput(
            SituationHarnessEvaluator.CaseMidSessionIntro, "s-intro", seed1, state0, headWithSam,
            [GenesisStep("s-intro", "h0"), MomentStep("s-intro", 1, "prologue", [WifeId], []), illegalAdmit, afterStep],
            ReplayMatches: true,
            StatesByStep: new Dictionary<int, DramaState> { [0] = state0, [1] = state0, [2] = headWithSam, [3] = headWithSam }));
        Assert.Equal(SituationVerdict.Fail, introFail.Verdict);
        Assert.Contains(introFail.Checks, c => c.CheckId == "intro.dq4-no-auto-join" && c.Verdict == SituationVerdict.Fail);
    }

    [Fact]
    public void GroupThreeMenAndPinnedRegression_EvaluateBudgetsAndBaselineParity()
    {
        var (seed3, state3) = BuildSeedAndState("wife.uninhibited", "husband.oblivious",
            extraOtherMen: [(SamId, "om.dominant"), (MarcusId, "om.nice-guy")]);
        var budgetFail = SituationHarnessEvaluator.Evaluate(new SituationEvaluationInput(
            SituationHarnessEvaluator.CaseGroupThreeMenStart, "s-g3", seed3, state3, state3,
            [GenesisStep("s-g3", "h0"), MomentStep("s-g3", 2, "act.group3", [WifeId, DeanId, SamId, MarcusId], [])],
            ReplayMatches: true,
            FailureCode: "DRAMA-BUD-001"));
        Assert.Equal(SituationVerdict.Fail, budgetFail.Verdict);

        var (pinnedSeed, pinnedState) = BuildSeedAndState("wife.uninhibited", "husband.oblivious", derivedFrom: "source-1");
        var pinnedPass = SituationHarnessEvaluator.Evaluate(new SituationEvaluationInput(
            SituationHarnessEvaluator.CasePinnedGenesisRegression, "s-pin", pinnedSeed, pinnedState, pinnedState,
            [GenesisStep("s-pin", "hash-abc"), MomentStep("s-pin", 1, "prologue", [WifeId], [])],
            ReplayMatches: true,
            BaselineStep0StateHash: "hash-abc"));
        Assert.Equal(SituationVerdict.Pass, pinnedPass.Verdict);

        var pinnedHashMismatch = SituationHarnessEvaluator.Evaluate(new SituationEvaluationInput(
            SituationHarnessEvaluator.CasePinnedGenesisRegression, "s-pin", pinnedSeed, pinnedState, pinnedState,
            [GenesisStep("s-pin", "hash-different"), MomentStep("s-pin", 1, "prologue", [WifeId], [])],
            ReplayMatches: true,
            BaselineStep0StateHash: "hash-abc"));
        Assert.Equal(SituationVerdict.Fail, pinnedHashMismatch.Verdict);
    }

    [Fact]
    public async Task DramaComparisonRunner_FlagsIdenticalAsFail_CausalDivergenceAsPass_UnexercisedAsInconclusive()
    {
        var (seedA, stateA) = BuildSeedAndState("wife.uninhibited", "husband.oblivious",
            husbandDims: new() { ["disposition.perceptiveness"] = 10m, ["disposition.attentiveness"] = 12m });
        var (seedB, stateB) = BuildSeedAndState("wife.uninhibited", "husband.watchful",
            husbandDims: new() { ["disposition.perceptiveness"] = 62m, ["disposition.attentiveness"] = 68m });

        var wObliv = MakeWitness(0.15m, DisplayWitness.PerceptionMiss, DisplayWitness.KnowledgeMiss, DisplayWitness.Misses);
        var wWatch = MakeWitness(0.72m, DisplayWitness.PerceptionSees, DisplayWitness.KnowledgeKnows, DisplayWitness.ConfrontLater);

        // 1. Causal divergence in expected direction -> Pass!
        var snapA = new ComparisonRunSnapshot("A", "sess-a", "The Party", 42L, 10, seedA, stateA, stateA,
            [GenesisStep("sess-a", "ha"), MomentStep("sess-a", 2, "display.touch", [WifeId, DeanId], [], witness: wObliv)], true);
        var snapB = new ComparisonRunSnapshot("B", "sess-b", "The Party", 42L, 10, seedB, stateB, stateB,
            [GenesisStep("sess-b", "hb"), MomentStep("sess-b", 2, "display.touch", [WifeId, DeanId], [], witness: wWatch)], true);

        var passReport = DramaComparisonRunner.Compare(snapA, snapB, "husband", HusbandId);
        Assert.Equal(ComparisonVerdict.Pass, passReport.Verdict);
        Assert.True(passReport.GenesisDiff.FlippedActorDimensionL1 > 0m);
        Assert.Equal(0m, passReport.GenesisDiff.UnflippedActorDrift[WifeId]);
        Assert.Equal(0m, passReport.GenesisDiff.UnflippedActorDrift[DeanId]);
        Assert.Equal(2, passReport.DecisionDiff.FirstDifferingStepIndex);
        Assert.Single(passReport.DecisionDiff.DisplayWitnessDiffs);

        // Verify artifact writing produces both comparison.json and comparison.md!
        var outDir = Path.Combine(Path.GetTempPath(), $"drama-compare-test-{Guid.NewGuid():N}");
        try
        {
            await DramaComparisonRunner.WriteComparisonArtifactsAsync(outDir, passReport);
            Assert.True(File.Exists(Path.Combine(outDir, "comparison.json")));
            Assert.True(File.Exists(Path.Combine(outDir, "comparison.md")));
            var md = await File.ReadAllTextAsync(Path.Combine(outDir, "comparison.md"));
            Assert.Contains("Pass", md, StringComparison.Ordinal);
            Assert.Contains("husband.oblivious", md, StringComparison.Ordinal);
            Assert.Contains("husband.watchful", md, StringComparison.Ordinal);
        }
        finally
        {
            try { if (Directory.Exists(outDir)) Directory.Delete(outDir, true); } catch (IOException) { }
        }

        // 2. Identical decisions when flipped channel WAS exercised -> Fail!
        var identicalBeat = MomentStep("sess-id", 2, "chat.couple", [WifeId, HusbandId], []);
        var identicalReport = DramaComparisonRunner.Compare(
            snapA with { CommittedSteps = [GenesisStep("sess-a", "ha"), identicalBeat] },
            snapB with { CommittedSteps = [GenesisStep("sess-b", "hb"), identicalBeat] },
            "husband", HusbandId);
        Assert.Equal(ComparisonVerdict.Fail, identicalReport.Verdict);
        Assert.True(identicalReport.DecisionDiff.DecisionsIdentical);
        Assert.Contains("Identical", identicalReport.VerdictReason, StringComparison.Ordinal);

        // 3. Inverted direction (watchful propensity LOWER than oblivious) -> Fail!
        var invertedReport = DramaComparisonRunner.Compare(
            snapA with { CommittedSteps = [GenesisStep("sess-a", "ha"), MomentStep("sess-a", 2, "display.touch", [WifeId, DeanId], [], witness: wWatch)] },
            snapB with { CommittedSteps = [GenesisStep("sess-b", "hb"), MomentStep("sess-b", 2, "display.touch", [WifeId, DeanId], [], witness: wObliv)] },
            "husband", HusbandId);
        Assert.Equal(ComparisonVerdict.Fail, invertedReport.Verdict);
        Assert.Contains("Inverted direction", invertedReport.VerdictReason, StringComparison.Ordinal);

        // 4. Flipped channel NEVER exercised (only wife + dean beats, no witness, no husband proposals) -> Inconclusive!
        var unexercisedBeat = MomentStep("sess-u", 2, "chat.private", [WifeId, DeanId], []);
        var incReport = DramaComparisonRunner.Compare(
            snapA with { CommittedSteps = [GenesisStep("sess-a", "ha"), unexercisedBeat] },
            snapB with { CommittedSteps = [GenesisStep("sess-b", "hb"), unexercisedBeat] },
            "husband", HusbandId);
        Assert.Equal(ComparisonVerdict.Inconclusive, incReport.Verdict);
        Assert.False(incReport.DecisionDiff.FlippedChannelExercised);
    }

    [Fact]
    public void DramaComparisonRunner_SpeechOnlyFlipWithIdenticalPresets_EvaluatesCausalDivergenceAndPasses()
    {
        var (baseSeed, baseState) = BuildSeedAndState("wife.uninhibited", "husband.oblivious");

        // Identical PresetRefs and zero dimension L1 delta, flipping ONLY Dean's speech vocal pin (1 vs 5)!
        var seedA = baseSeed with
        {
            Agents = baseSeed.Agents.Select(a => a.AgentId == DeanId ? a with { SpeechVocal = 1 } : a).ToList(),
        };
        var seedB = baseSeed with
        {
            Agents = baseSeed.Agents.Select(a => a.AgentId == DeanId ? a with { SpeechVocal = 5 } : a).ToList(),
        };

        var snapA = new ComparisonRunSnapshot("A", "sess-sp-a", "The Party", 42L, 10, seedA, baseState, baseState,
            [GenesisStep("sess-sp-a", "ha"), MomentStep("sess-sp-a", 2, "flirt.quiet", [WifeId, DeanId], [])], true);
        var snapB = new ComparisonRunSnapshot("B", "sess-sp-b", "The Party", 42L, 10, seedB, baseState, baseState,
            [GenesisStep("sess-sp-b", "hb"), MomentStep("sess-sp-b", 2, "flirt.bold", [WifeId, DeanId], [])], true);

        var passReport = DramaComparisonRunner.Compare(snapA, snapB, "other:1", DeanId);
        Assert.Equal(ComparisonVerdict.Pass, passReport.Verdict);
        Assert.Equal(passReport.GenesisDiff.PresetsA, passReport.GenesisDiff.PresetsB);
        Assert.Equal(0m, passReport.GenesisDiff.FlippedActorDimensionL1);
        Assert.Equal(2, passReport.DecisionDiff.FirstDifferingStepIndex);

        // Identical PresetRefs AND identical speech pins still fails validation.
        var identicalPinReport = DramaComparisonRunner.Compare(snapA, snapB with { SeedData = seedA }, "other:1", DeanId);
        Assert.Equal(ComparisonVerdict.Fail, identicalPinReport.Verdict);
    }

    [Fact]
    public void GroupTwoMenStart_SceneOpenSatietyViolationFails_AndLegalInterruptionCloseIsNotAViolation()
    {
        var (seed2, state2) = BuildSeedAndState("wife.uninhibited", "husband.oblivious", extraOtherMen: [(SamId, "om.dominant")]);

        // (a) Real 2-man scene-open (0 encounter-joined facts) closing on satiety with only 1 terminal finisher -> Fail!
        // Include an in-act finish for Sam to prove FinishTerminal.IsInAct is ignored.
        var sceneOpenParticipants = MakeFact("op1", SceneBoundary.OpenFactType,
            new() { ["a"] = WifeId, ["b"] = DeanId, ["c"] = SamId, ["participants"] = $"{WifeId};{DeanId};{SamId}" }, 2);
        var finDeanTerminal = MakeFact("fn1", SceneBoundary.FinishFactType, new() { ["a"] = DeanId, ["b"] = WifeId }, 3);
        var finSamInAct = MakeFact("fn2", SceneBoundary.FinishFactType,
            new() { ["a"] = SamId, ["b"] = WifeId, [FinishTerminal.InActArgument] = 1m }, 4);
        var satietyClose = MakeFact("cl1", SceneBoundary.CloseFactType,
            new() { ["a"] = WifeId, ["b"] = DeanId, ["c"] = SamId, ["reason"] = SceneBoundary.SatietyReason }, 5);

        var satietyViolation = SituationHarnessEvaluator.Evaluate(new SituationEvaluationInput(
            SituationHarnessEvaluator.CaseGroupTwoMenStart, "s-g2-open-fail", seed2, state2, state2,
            [
                GenesisStep("s-g2-open-fail", "h0"),
                MomentStep("s-g2-open-fail", 2, "act.group", [WifeId, DeanId, SamId], [sceneOpenParticipants]),
                MomentStep("s-g2-open-fail", 3, "finish.him", [WifeId, DeanId], [finDeanTerminal]),
                MomentStep("s-g2-open-fail", 4, "act.manual", [WifeId, SamId], [finSamInAct]),
                MomentStep("s-g2-open-fail", 5, "encounter.return", [WifeId], [satietyClose]),
            ],
            ReplayMatches: true));
        Assert.Equal(SituationVerdict.Fail, satietyViolation.Verdict);
        Assert.Contains(satietyViolation.Checks, c => c.CheckId == "group2.all-active-men-finish" && c.Verdict == SituationVerdict.Fail);

        // (b) 2-man scene-open closing legally on interruption with 0 finishers -> NOT a violation!
        var sceneOpenAbc = MakeFact("op2", SceneBoundary.OpenFactType,
            new() { ["a"] = WifeId, ["b"] = DeanId, ["c"] = SamId }, 2);
        var interruptionClose = MakeFact("cl2", SceneBoundary.CloseFactType,
            new() { ["a"] = WifeId, ["b"] = DeanId, ["c"] = SamId, ["reason"] = SceneBoundary.InterruptionReason }, 3);

        var interruptedZeroFinishes = SituationHarnessEvaluator.Evaluate(new SituationEvaluationInput(
            SituationHarnessEvaluator.CaseGroupTwoMenStart, "s-g2-int-0", seed2, state2, state2,
            [
                GenesisStep("s-g2-int-0", "h0"),
                MomentStep("s-g2-int-0", 2, "act.group", [WifeId, DeanId, SamId], [sceneOpenAbc]),
                MomentStep("s-g2-int-0", 3, "interrupt.knock", [WifeId, HusbandId], [interruptionClose]),
            ],
            ReplayMatches: true));
        Assert.Equal(SituationVerdict.Pass, interruptedZeroFinishes.Verdict);
        Assert.DoesNotContain(interruptedZeroFinishes.Checks, c => c.CheckId == "group2.all-active-men-finish");

        // (b2) 2-man scene-open closing legally on interruption with 1 finisher -> NOT a violation!
        var interruptedOneFinish = SituationHarnessEvaluator.Evaluate(new SituationEvaluationInput(
            SituationHarnessEvaluator.CaseGroupTwoMenStart, "s-g2-int-1", seed2, state2, state2,
            [
                GenesisStep("s-g2-int-1", "h0"),
                MomentStep("s-g2-int-1", 2, "act.group", [WifeId, DeanId, SamId], [sceneOpenAbc]),
                MomentStep("s-g2-int-1", 3, "finish.him", [WifeId, DeanId], [finDeanTerminal]),
                MomentStep("s-g2-int-1", 4, "interrupt.knock", [WifeId, HusbandId], [interruptionClose with { StepIndex = 4 }]),
            ],
            ReplayMatches: true));
        Assert.Equal(SituationVerdict.Pass, interruptedOneFinish.Verdict);
        Assert.DoesNotContain(interruptedOneFinish.Checks, c => c.CheckId == "group2.all-active-men-finish");

        // (c) 2-man scene-open where Sam departs via encounter-left before Dean finishes and closes on satiety -> NOT a violation!
        var samLeft = MakeFact("lv1", ActiveEncounterRegistry.LeftFactType, new() { ["agent"] = SamId }, 3);
        var departedClose = SituationHarnessEvaluator.Evaluate(new SituationEvaluationInput(
            SituationHarnessEvaluator.CaseGroupTwoMenStart, "s-g2-left", seed2, state2, state2,
            [
                GenesisStep("s-g2-left", "h0"),
                MomentStep("s-g2-left", 2, "act.group", [WifeId, DeanId, SamId], [sceneOpenParticipants]),
                MomentStep("s-g2-left", 3, "sam.leaves", [SamId], [samLeft]),
                MomentStep("s-g2-left", 4, "finish.him", [WifeId, DeanId], [finDeanTerminal with { StepIndex = 4 }]),
                MomentStep("s-g2-left", 5, "encounter.return", [WifeId], [satietyClose]),
            ],
            ReplayMatches: true));
        Assert.Equal(SituationVerdict.Pass, departedClose.Verdict);
        Assert.DoesNotContain(departedClose.Checks, c => c.CheckId == "group2.all-active-men-finish");
    }

    private static (GenesisSeed Seed, DramaState State) BuildSeedAndState(
        string wifePreset,
        string husbandPreset,
        string husbandSexualSelf = "sexself.balanced",
        Dictionary<string, decimal>? wifeDims = null,
        Dictionary<string, decimal>? husbandDims = null,
        IReadOnlyList<(string AgentId, string Personality)>? extraOtherMen = null,
        string? derivedFrom = null)
    {
        var wDims = new SortedDictionary<string, decimal>(wifeDims ?? new()
        {
            ["disposition.exhibitionism"] = 70m,
            ["disposition.boundaryFirmness"] = 35m,
            ["disposition.conscience"] = 40m,
            ["affect.arousal"] = 25m,
        }, StringComparer.Ordinal);
        var hDims = new SortedDictionary<string, decimal>(husbandDims ?? new()
        {
            ["disposition.perceptiveness"] = 55m,
            ["disposition.attentiveness"] = 55m,
            ["disposition.jealousy"] = 75m,
        }, StringComparer.Ordinal);
        var dDims = new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["disposition.assertiveness"] = 60m };

        var agents = new List<AgentSeed>
        {
            MakeAgentSeed(WifeId, DramaRoles.Wife, wifePreset, "sexself.balanced", wDims),
            MakeAgentSeed(HusbandId, DramaRoles.Husband, husbandPreset, husbandSexualSelf, hDims),
            MakeAgentSeed(DeanId, DramaRoles.Other, "om.experienced", "sexself.balanced", dDims),
        };
        var runtimeAgents = new SortedDictionary<string, AgentRuntime>(StringComparer.Ordinal)
        {
            [WifeId] = MakeRuntime(WifeId, DramaRoles.Wife, wDims),
            [HusbandId] = MakeRuntime(HusbandId, DramaRoles.Husband, hDims),
            [DeanId] = MakeRuntime(DeanId, DramaRoles.Other, dDims),
        };

        if (extraOtherMen is not null)
        {
            foreach (var (id, pers) in extraOtherMen)
            {
                var oDims = new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["disposition.assertiveness"] = 75m };
                agents.Add(MakeAgentSeed(id, DramaRoles.Other, pers, "sexself.balanced", oDims));
                runtimeAgents[id] = MakeRuntime(id, DramaRoles.Other, oDims);
            }
        }

        var seed = new GenesisSeed(
            "sess", "sc-party", 1, new SortedDictionary<string, SortedDictionary<string, int>>(StringComparer.Ordinal),
            42L, DomainGenesisSeedMode.Review, "Operator", DateTime.UtcNow, agents, [], [],
            new ArrangementSeed("none", GenesisSource.Scenario), [], [], [],
            new SortedDictionary<string, GenesisProvenance>(StringComparer.Ordinal), [], derivedFrom, [], "Warm.");

        var state = new DramaState(
            "sess", 0, new WorldClock(1200),
            runtimeAgents,
            new SortedDictionary<string, DyadRuntime>(StringComparer.Ordinal),
            new SortedDictionary<string, CoupleRuntime>(StringComparer.Ordinal),
            new SortedDictionary<string, ReasonTrack>(StringComparer.Ordinal),
            new SortedDictionary<string, Belief>(StringComparer.Ordinal),
            [],
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            new SortedDictionary<string, long>(StringComparer.Ordinal),
            "none",
            Completion: null);

        return (seed, state);
    }

    private static AgentSeed MakeAgentSeed(string id, string role, string personality, string sexualSelf, SortedDictionary<string, decimal> dims)
        => new(id, role, AgentControl.Engine, true, id, "char." + id,
            new GenesisPresetRefs(personality, sexualSelf, null), dims, [], [], [], [], [], "Voice.");

    private static AgentRuntime MakeRuntime(string id, string role, SortedDictionary<string, decimal> dims)
        => new(id, role, AgentControl.Engine, true, id, "char." + id, "living-room", dims,
            new SortedDictionary<string, string>(StringComparer.Ordinal), [], [], [], [], []);

    private static DisplayWitnessDecision MakeWitness(decimal propensity, string perception, string knowledge, string response)
        => new(HusbandId, WifeId, DeanId, "display.test", "auto", propensity, perception, knowledge, response,
            "jealousy", 70m, 30m, 10m, AgentControl.Engine, [], [], [], null);

    private static Fact MakeFact(string id, string type, SortedDictionary<string, object> args, int step, string channel = "Public")
        => new(id, type, args, "Engine", channel, true, 1200 + step * 5, step, false, null, null);

    private static Fact SimpleFact(string id, string type, int step)
        => MakeFact(id, type, new SortedDictionary<string, object>(StringComparer.Ordinal), step);

    private static DramaStepRecord GenesisStep(string sessionId, string hash)
        => new($"{sessionId}:step:0:a1", sessionId, 0, 1, DramaStepStatus.Committed, DramaStepKind.Genesis,
            null, "{}", null, null, null, "[]", null, null, "[]", null, 1200, 1200, hash, hash, null, null, DateTime.UtcNow);

    private static DramaStepRecord MomentStep(
        string sessionId,
        int stepIndex,
        string storyletId,
        IReadOnlyList<string> stagedAgents,
        IReadOnlyList<Fact> facts,
        DisplayWitnessDecision? witness = null,
        string? watcherPovAgentId = null,
        EncounterFrame? frame = null)
    {
        var positions = stagedAgents.Select(id => new PositionPlan(
            id, AgentControl.Engine,
            new BeatContract(id, [], [], "stop", "normal", 3, new WordRange(20, 80), [], [], []),
            PositionKind.Scene)).ToList();

        if (watcherPovAgentId is not null)
        {
            positions.Add(new PositionPlan(
                watcherPovAgentId, AgentControl.Engine,
                new BeatContract(watcherPovAgentId, [], [], "stop", "normal", 3, new WordRange(20, 80), [], [], []),
                PositionKind.WatcherPov));
        }

        var plan = new StepPlan(
            $"{sessionId}:step:{stepIndex}:a1", stepIndex, 1200 + stepIndex * 5, 1205 + stepIndex * 5,
            storyletId, 1, "living-room", [], new SortedDictionary<string, string>(StringComparer.Ordinal),
            [], positions, 2, "normal", [],
            EncounterFrame: frame,
            DisplayWitness: witness);

        return new DramaStepRecord(
            plan.StepId, sessionId, stepIndex, 1, DramaStepStatus.Committed, DramaStepKind.Moment,
            $"{sessionId}:step:{stepIndex - 1}:a1", "{}",
            JsonSerializer.Serialize(plan, DramaJson.Options),
            null, null, "[]", null, null,
            JsonSerializer.Serialize(facts, DramaJson.Options),
            null, plan.ClockStart, plan.ClockEnd, $"h{stepIndex - 1}", $"h{stepIndex}",
            null, null, DateTime.UtcNow);
    }

    private static DramaStepRecord CastAdmissionStep(string sessionId, int stepIndex, string admittedAgentId, IReadOnlyList<Fact> facts)
    {
        var plan = new StepPlan(
            $"{sessionId}:step:{stepIndex}:a1", stepIndex, 1210, 1210,
            "cast.admission", 1, "living-room", [admittedAgentId],
            new SortedDictionary<string, string>(StringComparer.Ordinal) { [DramaRoles.Other] = admittedAgentId },
            [], [], 1, "normal", []);

        return new DramaStepRecord(
            plan.StepId, sessionId, stepIndex, 1, DramaStepStatus.Committed, DramaStepKind.CastAdmission,
            $"{sessionId}:step:{stepIndex - 1}:a1", "{}",
            JsonSerializer.Serialize(plan, DramaJson.Options),
            null, null, "[]", null, null,
            JsonSerializer.Serialize(facts, DramaJson.Options),
            null, 1210, 1210, $"h{stepIndex - 1}", $"h{stepIndex}",
            null, null, DateTime.UtcNow);
    }
}
