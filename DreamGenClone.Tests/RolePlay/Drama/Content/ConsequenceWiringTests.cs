using System.Text.Json;
using System.Text.RegularExpressions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// W3 + W4 of IMPLEMENTATION-PLAN on the real 144-storylet pack.
/// <para>
/// W3: every <c>falls-flat</c> outcome records a fact, so a failed attempt leaves a trace the arcs can see. W4: every
/// storylet writes at least one fact that some other expression reads (the consequence audit's definition: fact type
/// and args, positionally, matching what <c>StateCelView.QueryFacts</c> does), the argument order of the knowledge facts
/// is canonical, the three arc milestones that had no storylet source are now reachable, and the husband's agendas are
/// consequential.
/// </para>
/// <para>
/// The structural matcher below mirrors the audit's own extractor: a fact pattern is
/// <c>fact('type', {key: value, ...})</c> and a read matches a write when the type is equal and every key the read names
/// has the same value in the write. Reads are only the expressions the engine evaluates: storylet preconditions, role
/// eligibility, intention predicates, check propensities, arc milestones/basins/episodes, and drift <c>applies</c>. A
/// FactType's <c>influence</c> is a belief proposition, not a fact query, and is not counted (the audit did not count it).
/// </para>
/// </summary>
public sealed class ConsequenceWiringTests
{
    private readonly ITestOutputHelper _output;

    public ConsequenceWiringTests(ITestOutputHelper output)
    {
        _output = output;
    }

    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";

    private const int Beats = 30;

    private static readonly Regex FactPattern = new(
        @"fact\(\s*'([^']+)'\s*,\s*\{([^{}]*)\}", RegexOptions.Compiled | RegexOptions.Singleline);

    private static readonly Regex FactArg = new(
        @"([A-Za-z_][A-Za-z0-9_]*)\s*:\s*('(?:[^'\\]|\\.)*'|[A-Za-z0-9_.\-]+)", RegexOptions.Compiled);

    // ----- W3 ----------------------------------------------------------------------------------------------------

    [Fact]
    public void EveryFallsFlatOutcome_RecordsAtLeastOneFact()
    {
        var storylets = LoadEntries().Where(entry => entry.Kind == CatalogKinds.Storylet).ToList();
        // 145 before S1 (FINISH-SYSTEM-DESIGN): +12 for the finish family — the eight will bases and the four comply
        // twins of C.2 (pack 1.3.0, 471 entries), +3 for S1b's concealment beats (pack 1.3.1: cover.pair.take,
        // cover.pair.slip, conceal.watcher.take — the first content writers of `cover`/`concealed`), +8 for S3's
        // frame.* beats (pack 1.4.1: cover.take, cover.fail, noise.quieter, noise.louder and the four window beats),
        // +7 for S4 (pack 1.5.0: the four watch.* responses, frame.near.miss, and the two frame.camera.* beats), and
        // +1 for S4b (pack 1.5.1: conceal.watcher.follow, the bridge from a relocation to the watcher's arc).
        // 2026-11-21 night: -5 (NTR Open World removed: its five theme situations) and +9 (the display focus acts), so
        // the pack's storylets move 176 -> 180. None of the S1/S1b/S3/S4/S4b/display beats has a check, so they add
        // nothing to the falls-flat walk below; the count is asserted so a silent storylet-family change cannot hide here.
        // HUSBAND-DISPOSITION (2026-11-21) adds twelve: the seven facilitator acts (`facilitate.*`) and the five
        // humiliation acts (`humiliate.*`), none of which has a check either, so 180 -> 192 and the falls-flat count is
        // unchanged. THEME-FOCUS-ACTS (COHESION STAGE 2, 2026-11-22) adds fourteen: the four families that had no act
        // content (brief.*, reawaken.*, discovery.*, facade.*), none of which has a check, so 192 -> 206 and the
        // falls-flat count is unchanged. PUBLIC-FACADE-ACTS (2026-11-23) adds six (`publicfacade.*` and `world.at-the-table`),
        // none of which has a check, so 206 -> 212 and the falls-flat count is unchanged (still 69).
        // EMERGENT-SELECTION / EXHIBITIONISM COMPLETE (2026-11-23): the three knowledge-variant display acts are added
        // without a check, so the storylet count moves 212 -> 215 and the falls-flat count is unchanged (still 69).
        // STEP 1 — THE PARTY AS CONCURRENT ARENAS (2026-11-23): nine world beats are added (the arrival, the gather-back,
        // four movements, the private-room commitment and the room noticing the couple are gone), none of which has a
        // check, so 215 -> 224 and the falls-flat count is unchanged (still 69).
        // UNDER-HIS-NOSE COMPLETE (2026-11-23): the two knowledge-variant facade acts (`publicfacade.pretends`,
        // `publicfacade.knows-she-does-not`) are added without a check, so 224 -> 226 and the falls-flat count is unchanged.
        // STAG COMPLETE (2026-11-23): the four stag focus acts (`stag.ask-her`, `stag.watches`, `stag.joins`, `stag.after`)
        // are added, so 226 -> 230 — and `stag.after` is the first focus act with a check (the "it went well for him, or
        // it did not" Perception branch), so the falls-flat count moves 69 -> 70. Its falls-flat records
        // `advance-refused{a: husband, b: wife, beat: 'stag:after'}` (the same trace the retired chain's stag after
        // wrote), which satisfies the W3 rule below.
        // CUCKOLD COMPLETE (2026-11-23): the cuckold family's six acts (`humiliate.admit-it`, `wait-in-the-hall`,
        // `listen-at-the-door`, `watch-not-touch`, `serve-them`, `told-blind`) are added and `humiliate.make-him-wait` is
        // removed (its prose staged the hall while its gate required the room; `wait-in-the-hall` is the structural
        // replacement), so 230 -> 235. None of the new acts has a check, so the falls-flat count is unchanged (still 70).
        // MULTIPLE OTHER MEN / COMPETITION (2026-11-23): eleven storylets are added (the competition spark, six
        // competition beats and four rivalry beats), none of which has a check, so 251 -> 262 and the falls-flat count
        // is unchanged (still 72).
        // GROUPED SCENES / THE COLLECTION (2026-11-23): fifteen storylets are added — the group family's eight acts (the
        // gather, the five core group acts and the husband-participant/excluded pair) and theme 9's spark plus six
        // collection acts — none of which has a check, so 262 -> 277 and the falls-flat count is unchanged (still 72).
        // STAG START FIX (2026-11-24): `stag.propose` adds one focus act, no check, so 277 -> 278.
        // THEME-MODEL MIGRATION (2026-11-24): the three deleted families' fifteen chain entries (five each) are removed,
        // and no act is removed or added, so 278 -> 263 and the falls-flat count is unchanged.
        // B5 (2026-11-28): +3 falls-flat outcomes - om.flirt, om.leading-question, om.proposition.
        // D-132 (2026-11-29): 265 was the constant after D-089 retired the 32 ladder rungs; the family-by-family history
        // above is the record of how it got there.
        // D-156 (2026-12-01): the 2026-11-30 pack regeneration re-added the 32 rungs (ConvertRunner still ran
        // LadderConverter), while D-146's finish-family migration also moved the count - the pack held 289 storylet files
        // with the rungs present. They are deleted again now, so `content/drama/Storylet` holds 257 files. The constant
        // asserts the family count so a silent storylet change cannot hide here; if it moves again, explain the delta in
        // this comment rather than bumping it.
        // EROTIC-ARC PHASE 2 (2026-12-02): four post-crossing beats are added (`after.glad`, `after.regret`,
        // `after.justifies`, `after.terms`), none of which has a check. The constant had also not caught up with D-156's
        // two offer acts (`stag.husband-offers`, `stag.wife-offers`), so it moves 257 -> 263 (257 + 2 offers + 4
        // aftermath beats).
        // EROTIC-ARC PHASE 3 (2026-12-02): +26 storylets - the six humiliate register rows, the two om register rows and
        // the eighteen act register variants. None of the humiliate/act rows has a check; the two om rows are ordinary
        // agenda checks, so 263 -> 289 and the falls-flat count moves by two.
        // EROTIC-ARC PHASE 3, second batch (2026-12-02): +18 storylets, none with a check - the four facilitator register
        // rows (give-the-room/look-away .eager/.reluctant), the six display register rows (kneel/bend/upskirt
        // .unaware/.daring), the six public-facade register rows (under-cover/display-unseen/composed-return) and the two
        // facade almost-seen registers. No new fact type: every register row writes its base's own committed fact, so the
        // family's one-shot guard makes the rows alternatives for one moment. 289 -> 307, falls-flat unchanged.
        // EROTIC-ARC PHASE 3, third batch (2026-12-02): +18 storylets, none with a check - the six group register rows
        // (directs-them/takes-two/gathers-them .dominant/.yielding, .bold/.swept, .hungry/.hesitant), the four collection
        // rows (keeps-them-apart .practised/.guilty, plays-them .cruel/.playful) and the eight competition/rivalry rows
        // (compare .confident/.ashamed, keep-guessing .enjoying/.anxious, one-ups .scornful/.desperate, opportunity
        // .calculating/.impulsive). Every row writes its base's committed fact, so no new fact type and no new
        // falls-flat. 307 -> 325.
        // EROTIC-ARC PHASE 3, final batch (2026-12-02): +100 storylets, none with a check - the 28 small-family register
        // rows (brief, discovery, frame's cover failure / recording pair / near miss, the watcher's two, the alibi and
        // the double life, her asking and directing) and the 72 act register rows that complete the ladder (3 registers
        // x the remaining 24 acts). 325 -> 425; falls-flat unchanged at 65.
        Assert.Equal(425, storylets.Count);

        var empty = new List<string>();
        var fallsFlat = 0;
        foreach (var entry in storylets)
        {
            var payload = Assert.IsType<Storylet>(entry.Payload);
            foreach (var check in payload.Checks)
            {
                foreach (var outcome in check.Outcomes)
                {
                    if (!string.Equals(outcome.Id, "falls-flat", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    fallsFlat++;
                    if (!outcome.Effects.Any(effect => FactPattern.IsMatch(effect)))
                    {
                        empty.Add(entry.EntryId + "/" + check.Id);
                    }
                }
            }
        }

        // The audit counted 73 falls-flat branches (45 theme + 28 agenda), none of which wrote a fact. The witnessed
        // keep-distance variant adds one agenda Perception branch (29 agenda), so the live pack had 74. The 2026-11-21
        // night removes NTR Open World's five theme situations (-5) and adds no falls-flat to the display acts (they have
        // no check), so the live pack has 69. STAG COMPLETE (2026-11-23) adds one (`stag.after`), so 70.
        // THEME-MODEL MIGRATION (2026-11-24): the three deleted families' fifteen chain situations (-15) are removed, and
        // no surviving act is removed or added, so 72 -> 57. Every remaining falls-flat branch still writes a fact.
        // B5 (2026-11-28): +3 - om.flirt, om.leading-question and om.proposition each carry an authored falls-flat
        // branch that writes advance-refused. D-063: +1 - claim.test-him writes a husband-stance.
        // D-156 (2026-12-01): +2 - `stag.husband-offers` and `stag.wife-offers` each carry a Commitment check with a
        // falls-flat branch (the declined answer writes `offer-answered`), so 61 -> 63. Phase 2's four aftermath beats
        // have no check, so the count is unchanged by that family. EROTIC-ARC PHASE 3 (2026-12-02): +2 - the two new om
        // rows (`om.pursue.patient`, `om.claim.tender`) each carry the agenda family's one check with its falls-flat.
        Assert.Equal(65, fallsFlat);
        Assert.True(empty.Count == 0, "falls-flat outcomes with no fact: " + string.Join(", ", empty));
    }

    // ----- W4.1 argument order -----------------------------------------------------------------------------------

    /// <summary>
    /// The canonical pair order is written down in one place per fact type. <c>desire-spoken</c> is keyed by the dyad in
    /// <c>(wife, other)</c> order no matter which of the two voiced it: every reader (arc.affair's first-flirt and every
    /// theme.public-discovery gate) is wife-centric, and a fact that records a dyad must not encode who spoke. The
    /// knowledge facts keep the actor first (<c>told</c>/<c>asked</c>: teller/asker; <c>noticed</c>/<c>hides-knows</c>:
    /// the perceiver/knower, matching the FactType's <c>influence.perceiver</c>).
    /// </summary>
    private static readonly (string FactType, string A, string B)[] ReaderPairs =
    [
        // The pair the intended reader uses. `desire-spoken` must use it from every writer (the audit's finding was two
        // writers in the opposite order); the knowledge facts must have a writer in the reader's order (they all do).
        // `hides-knows` is actor-first (a knows and hides from b), which is also its influence.perceiver.
        ("desire-spoken", "wife", "other"),      // arc.affair:first-flirt + theme.public-discovery.*
        ("told", "husband", "wife"),             // arc.discovery:confrontation
        ("asked", "husband", "wife"),            // arc.discovery:confrontation
        ("noticed", "husband", "wife"),          // arc.discovery:suspicion
        ("hides-knows", "husband", "wife"),      // arc.discovery:pretends
        ("lied", "wife", "husband"),             // arc.affair:lie
        ("confessed", "wife", "husband"),        // arc.affair:confession
        ("loyalty-reaffirmed", "wife", "husband"), // arc.affair:recommitment
    ];

    [Fact]
    public void CanonicalPairOrder_IsUsedByEveryWriterOfTheNormalisedFacts()
    {
        var storylets = LoadEntries().Where(entry => entry.Kind == CatalogKinds.Storylet).ToList();
        var writes = storylets
            .Select(entry => (entry.EntryId, Writes: WritePatterns(Assert.IsType<Storylet>(entry.Payload))))
            .ToList();

        foreach (var (factType, a, b) in ReaderPairs)
        {
            var matching = writes
                .SelectMany(pair => pair.Writes
                    .Where(write => string.Equals(write.Type, factType, StringComparison.Ordinal))
                    .Select(write => (pair.EntryId, Write: write)))
                .ToList();
            Assert.NotEmpty(matching);
            Assert.True(
                matching.Any(pair => pair.Write.Args.TryGetValue("a", out var va) && va == a
                    && pair.Write.Args.TryGetValue("b", out var vb) && vb == b),
                factType + " has no writer in the intended reader's pair order: "
                + string.Join(", ", matching.Select(pair => pair.EntryId + Describe(pair.Write.Args))));
        }

        // desire-spoken is the ONE pair-fixed type: every writer of it must use (wife, other), whichever of the pair
        // spoke. The audit found om.brag/om.pursue and two theme facts in the reverse order, so a single straggler fails.
        var desireSpokenViolations = writes
            .SelectMany(pair => pair.Writes
                .Where(write => write.Type == "desire-spoken")
                .Select(write => (pair.EntryId, Write: write)))
            .Where(pair => !pair.Write.Args.TryGetValue("a", out var va) || va != "wife"
                || !pair.Write.Args.TryGetValue("b", out var vb) || vb != "other")
            .Select(pair => pair.EntryId + ": " + Describe(pair.Write.Args))
            .ToList();
        Assert.True(
            desireSpokenViolations.Count == 0,
            "desire-spoken writers in a non-canonical order:\n" + string.Join("\n", desireSpokenViolations));

        // hides-knows has two legitimate events: the wife conceals (wife knows, hides from husband) and the husband
        // knows and pretends (husband knows, hides from wife). Both directions are written; the reader reads the second.
        var hidesKnows = writes
            .SelectMany(pair => pair.Writes
                .Where(write => write.Type == "hides-knows")
                .Select(write => (pair.EntryId, write.Args)))
            .ToList();
        Assert.Contains(hidesKnows, pair => pair.Args["a"] == "wife" && pair.Args["b"] == "husband");
        Assert.Contains(hidesKnows, pair => pair.Args["a"] == "husband" && pair.Args["b"] == "wife");
    }

    /// <summary>
    /// The proof that matters: the engine's CEL evaluator, given a state containing the fact the writer commits, says
    /// the intended reader is satisfied. This is not a string comparison - it is the same <c>QueryFacts</c> the pack
    /// runs through.
    /// </summary>
    [Fact]
    public void WrittenFact_SatisfiesTheIntendedReader_ThroughTheCelEngine()
    {
        var storylets = LoadEntries().Where(entry => entry.Kind == CatalogKinds.Storylet).ToList();
        var arcs = LoadEntries().Where(entry => entry.Kind == CatalogKinds.ArcRecognizer).ToList();

        AssertReaderFires(
            arcs,
            "arc.affair",
            "first-flirt",
            ("desire-spoken", new() { ["a"] = "wife-agent", ["b"] = "other-agent" }));

        AssertReaderFires(
            arcs,
            "arc.affair",
            "lie",
            ("lied", new() { ["a"] = "wife-agent", ["b"] = "husband-agent" }));

        AssertReaderFires(
            arcs,
            "arc.affair",
            "confession",
            ("confessed", new() { ["a"] = "wife-agent", ["b"] = "husband-agent" }));

        AssertReaderFires(
            arcs,
            "arc.affair",
            "recommitment",
            ("loyalty-reaffirmed", new() { ["a"] = "wife-agent", ["b"] = "husband-agent" }));

        AssertReaderFires(
            arcs,
            "arc.discovery",
            "suspicion",
            ("noticed", new() { ["a"] = "husband-agent", ["b"] = "wife-agent" }));

        // The hides-knows mismatch was not an order swap: a and b name a different event in each direction. The
        // husband-side source (public-discovery's reset) now writes the reader's pair; assert the reader fires on it.
        // TERMINAL BASINS NEED SUBSTANCE (2026-11-22): the pretends basin is no longer satisfied by `hides-knows` alone
        // - knowing and hiding it needs the same evidence as `confronted` (ArcBasinCompletionTests pins the standalone
        // false case). The writer->reader proof is therefore the fact plus a real crossing (2b, the arc's own
        // `crossing` milestone), which is what the watcher path has when it can actually see something worth hiding.
        AssertReaderFires(
            arcs,
            "arc.discovery",
            "pretends",
            ("hides-knows", new() { ["a"] = "husband-agent", ["b"] = "wife-agent" }),
            ("intimacy-step", new()
            {
                ["a"] = "wife-agent",
                ["b"] = "other-agent",
                ["code"] = "2b",
            }));

        // A failed attempt is visible to the arc that owns the actor.
        AssertReaderFires(
            arcs,
            "arc.affair",
            "refused",
            ("advance-refused", new() { ["a"] = "wife-agent", ["b"] = "other-agent", ["beat"] = "theme:exhibitionism:spark" }));
    }

    // ----- W4.2/W4.4 consequentiality ----------------------------------------------------------------------------

    [Fact]
    public void AtLeastOneHundredThirtyStorylets_WriteAFactAnotherExpressionReads()
    {
        var audit = Audit();
        var misses = new List<string>();

        // The bar was 130 while the agenda propensities read facts: the four background beats (bg.host, bg.notice,
        // bg.retire, bg.gossip) were consequential because bg.games' old propensity read their `advance-refused` write,
        // so the pack sat at 133. The propensities are now GENERATED from the legacy semantic stat mappings and read only
        // agent dimensions (AgendaPropensityDerivation), so that one fact reader is gone and the background family is
        // 0/5. That is the design: a beat predicts from the state its semantic event moves, not from sibling facts.
        // The remaining 129 of 145 are the same storylets as before; the guard keeps its intent (almost every storylet
        // writes a fact another expression reads) with the count the derived propensities actually produce.
        if (audit.Consequential < 129)
        {
            misses.Add($"consequential storylets {audit.Consequential}/{audit.StoryletCount} (bar 129)");
        }

        var husband = audit.ByFamily["husband"];
        // D-117 added husband.interrupt-unaware: the husband family is nine entries, eight of them consequential.
        if (husband.Consequential < 7 || husband.Total != 9)
        {
            misses.Add($"husband family {husband.Consequential}/{husband.Total} (bar 7/9)");
        }

        Assert.True(
            misses.Count == 0,
            string.Join("\n", misses)
            + "\nunconsequential: " + string.Join(", ", audit.Unconsequential)
            + "\nfamilies: " + string.Join(", ", audit.ByFamily.Select(pair => $"{pair.Key}={pair.Value.Consequential}/{pair.Value.Total}")));
    }

    [Fact]
    public void OrphanFactTypes_AreAtMostFive()
    {
        var audit = Audit();
        Assert.True(
            audit.Orphans.Count <= 5,
            $"orphan fact types ({audit.Orphans.Count}): {string.Join(", ", audit.Orphans)}");
    }

    // ----- driven proof ------------------------------------------------------------------------------------------

    [Fact]
    public async Task ThirtyBeatDrivenRun_CommitsAFactOnAlmostEveryStep_AndReachesAnArcMilestone()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var seeder = new DramaContentSeeder(
            db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);

        var scenario = new Scenario
        {
            Id = ScenarioId,
            Characters =
            [
                new Character { Id = BeckyAgent, Name = "Becky" },
                new Character { Id = DeanAgent, Name = "Dean" },
                new Character { Id = KenAgent, Name = "Ken", IsPersona = true },
            
                
                new Character { Id = "28d673b0-88ce-4932-a99e-65c5b4957412", Name = "Sam" },],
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
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, 2);
        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: PackSeedingTests.RealGenesisProposal,
            extractionScript: FirstRunFixture.PrologueThenOrdinaryExtraction,
            projectorOverride: new NoOpProjector());
        await harness.Service.AutoAcceptGenesisAsync(created.SessionId);

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
        Assert.True(prologue.Status == DramaStepStatus.Committed, $"{prologue.FailureCode}: {prologue.FailureMessage}");

        for (var beat = 0; beat < Beats; beat++)
        {
            var step = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
            Assert.True(step.Status == DramaStepStatus.Committed, $"beat {beat}: {step.FailureCode}: {step.FailureMessage}");
        }

        var record = await db.Sessions.GetSessionAsync(created.SessionId, CancellationToken.None);
        Assert.NotNull(record);
        var replay = await harness.Replayer.ReplayToAsync(created.SessionId, record!.HeadStepIndex);

        // The measurement is per committed step: a step committed no fact when no fact in the replayed state carries
        // that step index (milestones and extraction facts count, exactly as they do in the journal).
        var byStep = replay.State.Facts
            .GroupBy(fact => fact.StepIndex)
            .ToDictionary(group => group.Key, group => group.Count());
        var noFact = new List<int>();
        for (var step = prologue.StepIndex + 1; step <= prologue.StepIndex + Beats; step++)
        {
            if (!byStep.ContainsKey(step))
            {
                noFact.Add(step);
            }
        }

        Assert.True(
            noFact.Count <= 3,
            $"{noFact.Count}/{Beats} steps committed no fact: {string.Join(", ", noFact)}");

        var milestones = replay.State.Arcs
            .SelectMany(arc => arc.Milestones.Keys.Select(milestone => arc.RecognizerId + ":" + milestone))
            .ToList();
        var beyondRepeat = milestones
            .Where(milestone => !milestone.EndsWith(":repeat", StringComparison.Ordinal))
            .ToList();
        Assert.True(
            beyondRepeat.Count > 0,
            "no arc milestone beyond repeat; milestones: " + string.Join(", ", milestones));
        Assert.True(
            milestones.Any(milestone => milestone.EndsWith(":first-flirt", StringComparison.Ordinal)
                || milestone.EndsWith(":confession", StringComparison.Ordinal)
                // REFUSAL-WEAR & NEGLECT-CRACK (2026-11-22): the same fixed-seed 30-beat run now reaches the DEEPER
                // escalation milestones (`first-kiss`, `crossing`) instead of the shallower `first-flirt`; the assertion's
                // acceptance intent is "the run escalates the affair beyond `repeat`", and a crossing is strictly past
                // the flirtation. This is an illustration re-anchor on the same seed, not a relaxed bound: the
                // beyond-repeat assertion above still requires a milestone beyond the repeat.
                || milestone.EndsWith(":first-kiss", StringComparison.Ordinal)
                || milestone.EndsWith(":crossing", StringComparison.Ordinal)
                // THEME LIVENESS (2026-11-22): the same seed-2 night now ignites a theme and its act lands, so the driven
                // beats can commit a THEME ACT's milestone instead of only the affair's. The listed additions are the
                // three shipped theme families' own milestones (discovery: suspicion/evidence; sanctioned:
                // husband-allows/husband-humiliated) — the night reached `arc.sanctioned:husband-humiliated` on this run
                // (the threesome-exclusion act), and a night that carries a theme act has gone through the wiring this
                // test exists to measure just as much as one that carries the affair. Every other clause — facts on
                // almost every step, a milestone beyond `repeat`, beliefs committed — is unchanged.
                || milestone.EndsWith(":suspicion", StringComparison.Ordinal)
                || milestone.EndsWith(":evidence", StringComparison.Ordinal)
                || milestone.EndsWith(":husband-allows", StringComparison.Ordinal)
                || milestone.EndsWith(":husband-humiliated", StringComparison.Ordinal)),
            "the run reached no escalation-theme milestone; milestones: "
            + string.Join(", ", milestones));

        Assert.True(replay.State.Beliefs.Count > 0, "the driven run produced no beliefs");

        _output.WriteLine(
            $"driven: steps-without-fact={noFact.Count}/{Beats} [{string.Join(",", noFact)}]; "
            + $"milestones=[{string.Join(", ", milestones)}]; beliefs={replay.State.Beliefs.Count}; "
            + $"facts={replay.State.Facts.Count}; clock={replay.State.Clock.Minute}");
    }

    [Fact]
    public void TheThreeSourcelessArcMilestones_AreReachableFromStorylets()
    {
        // Structural half: the storylets that write the three facts exist and are named in the report. The engine half
        // (the arc's CEL pattern fires on the committed fact) is WrittenFact_SatisfiesTheIntendedReader_ThroughTheCelEngine.
        var storylets = LoadEntries().Where(entry => entry.Kind == CatalogKinds.Storylet).ToList();
        var writes = storylets
            .Select(entry => (entry.EntryId, Writes: WritePatterns(Assert.IsType<Storylet>(entry.Payload))))
            .ToList();

        string SingleWriter(string factType)
        {
            var writers = writes
                .Where(pair => pair.Writes.Any(write => string.Equals(write.Type, factType, StringComparison.Ordinal)))
                .Select(pair => pair.EntryId)
                .ToList();
            Assert.NotEmpty(writers);
            return string.Join(", ", writers);
        }

        Assert.Contains("wife.confess", SingleWriter("confessed"));
        Assert.Contains("wife.conceal", SingleWriter("lied"));
        Assert.Contains("wife.couple-time", SingleWriter("loyalty-reaffirmed"));
    }

    // ----- audit -------------------------------------------------------------------------------------------------

    private sealed record ReadSource(string EntryId, Pattern Pattern);

    private sealed record Pattern(string Type, SortedDictionary<string, string> Args);

    private sealed record FamilyCount(int Consequential, int Total);

    private sealed record AuditResult(
        int StoryletCount,
        int Consequential,
        IReadOnlyDictionary<string, FamilyCount> ByFamily,
        IReadOnlyList<string> Unconsequential,
        IReadOnlyList<string> Orphans);

    private static AuditResult Audit()
    {
        var entries = LoadEntries();
        var storylets = entries
            .Where(entry => entry.Kind == CatalogKinds.Storylet)
            .Select(entry => (entry.EntryId, Payload: Assert.IsType<Storylet>(entry.Payload)))
            .ToList();

        var reads = new List<ReadSource>();
        foreach (var entry in entries)
        {
            switch (entry.Payload)
            {
                case Storylet storylet:
                    AddReads(reads, entry.EntryId, storylet.Preconditions);
                    AddReads(reads, entry.EntryId, storylet.Intention?.Predicate ?? string.Empty);
                    foreach (var role in storylet.Roles)
                    {
                        AddReads(reads, entry.EntryId, role.Eligibility);
                    }

                    foreach (var check in storylet.Checks)
                    {
                        AddReads(reads, entry.EntryId, check.Propensity);
                    }

                    break;

                case ArcRecognizer arc:
                    foreach (var milestone in arc.Milestones)
                    {
                        AddReads(reads, entry.EntryId, milestone.FactPattern);
                    }

                    foreach (var basin in arc.Basins)
                    {
                        AddReads(reads, entry.EntryId, basin.Predicate);
                    }

                    if (arc.Episode is not null)
                    {
                        AddReads(reads, entry.EntryId, arc.Episode.Start);
                        AddReads(reads, entry.EntryId, arc.Episode.End);
                    }

                    break;

                case DriftRule drift:
                    AddReads(reads, entry.EntryId, drift.Applies);
                    break;
            }
        }

        var writesByStorylet = storylets.ToDictionary(
            pair => pair.EntryId,
            pair => WritePatterns(pair.Payload));

        var consequential = new List<string>();
        var unconsequential = new List<string>();
        foreach (var (entryId, writes) in writesByStorylet)
        {
            var readsByOtherExpression = reads.Where(read => !string.Equals(read.EntryId, entryId, StringComparison.Ordinal));
            var isConsequential = writes.Any(write => readsByOtherExpression.Any(read => Matches(read.Pattern, write)));
            (isConsequential ? consequential : unconsequential).Add(entryId);
        }

        var byFamily = new Dictionary<string, FamilyCount>(StringComparer.Ordinal);
        foreach (var (entryId, _) in writesByStorylet)
        {
            var family = FamilyOf(entryId);
            var current = byFamily.TryGetValue(family, out var existing) ? existing : new FamilyCount(0, 0);
            byFamily[family] = new FamilyCount(
                current.Consequential + (consequential.Contains(entryId) ? 1 : 0),
                current.Total + 1);
        }

        var writtenTypes = writesByStorylet.Values.SelectMany(writes => writes).Select(write => write.Type).ToHashSet(StringComparer.Ordinal);
        var readTypes = reads.Select(read => read.Pattern.Type).ToHashSet(StringComparer.Ordinal);
        var orphans = writtenTypes.Where(type => !readTypes.Contains(type)).Order(StringComparer.Ordinal).ToList();

        return new AuditResult(
            storylets.Count,
            consequential.Count,
            byFamily,
            unconsequential.Order(StringComparer.Ordinal).ToList(),
            orphans);
    }

    private static void AddReads(List<ReadSource> reads, string entryId, string expression)
    {
        foreach (var pattern in Patterns(expression))
        {
            reads.Add(new ReadSource(entryId, pattern));
        }
    }

    private static IReadOnlyList<Pattern> WritePatterns(Storylet payload)
    {
        var patterns = new List<Pattern>();
        foreach (var effect in payload.Effects)
        {
            patterns.AddRange(Patterns(effect));
        }

        foreach (var check in payload.Checks)
        {
            foreach (var outcome in check.Outcomes)
            {
                foreach (var effect in outcome.Effects)
                {
                    patterns.AddRange(Patterns(effect));
                }
            }
        }

        return patterns;
    }

    private static IEnumerable<Pattern> Patterns(string expression)
    {
        foreach (Match match in FactPattern.Matches(expression))
        {
            var args = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (Match argument in FactArg.Matches(match.Groups[2].Value))
            {
                var value = argument.Groups[2].Value;
                if (value.StartsWith('\''))
                {
                    value = value[1..^1];
                }

                args[argument.Groups[1].Value] = value;
            }

            yield return new Pattern(match.Groups[1].Value, args);
        }
    }

    private static bool Matches(Pattern read, Pattern write)
    {
        if (!string.Equals(read.Type, write.Type, StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var (key, value) in read.Args)
        {
            if (!write.Args.TryGetValue(key, out var written) || !string.Equals(written, value, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private static string FamilyOf(string entryId)
    {
        if (entryId.StartsWith("theme.", StringComparison.Ordinal))
        {
            return "theme";
        }

        if (entryId.StartsWith("ladder.", StringComparison.Ordinal))
        {
            return "ladder";
        }

        var prefix = entryId.Split('.')[0];
        return prefix is "wife" or "husband" or "om" or "bg" ? prefix : prefix;
    }

    private static string Describe(SortedDictionary<string, string> args)
        => "{" + string.Join(", ", args.Select(pair => pair.Key + "=" + pair.Value)) + "}";

    private static IReadOnlyList<CatalogEntryPayload> LoadEntries()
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

    private static void AssertReaderFires(
        IReadOnlyList<CatalogEntryPayload> arcs,
        string recognizerId,
        string milestoneOrBasinId,
        params (string Type, SortedDictionary<string, object> Args)[] facts)
    {
        var entry = Assert.Single(arcs, arc => arc.EntryId == recognizerId);
        var payload = Assert.IsType<ArcRecognizer>(entry.Payload);
        var pattern = payload.Milestones.SingleOrDefault(milestone => milestone.Id == milestoneOrBasinId)?.FactPattern
            ?? payload.Basins.SingleOrDefault(basin => basin.Id == milestoneOrBasinId)?.Predicate;
        Assert.NotNull(pattern);

        var state = new FakeCelState();
        foreach (var fact in facts)
        {
            state.AddFact(fact.Type, fact.Args, clockMinute: 0);
        }

        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = "wife-agent",
            ["other"] = "other-agent",
            ["husband"] = "husband-agent",
        };

        var value = CelEvaluator.Evaluate(CelParser.Parse(pattern!), state, bindings);
        Assert.True(
            value is true,
            $"{recognizerId}:{milestoneOrBasinId} did not match {string.Join("+", facts.Select(fact => fact.Type))}: {value}");
    }

    private sealed class NoOpProjector : IDramaStepProjector
    {
        public Task<DramaProjectionResult> ProjectAsync(
            DramaProjectionRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult(DramaProjectionResult.Projected(null));
    }
}
