using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// THE AFFAIR AND THE FLING COMPLETE (2026-11-23, THEME-MODEL Â§2 #3/#4, Â§2b and Â§3): the same situation seen from
/// different dyad histories.
/// <para>
/// <b>The claim under test.</b> The two themes are not two kinds of night; they are one situation with two pasts. The
/// Fling's four acts require that the dyad has NO history (<c>lovers-before</c> absent) and the Affair's five require
/// that it HAS one; the two sparks' preconditions are exact negations, so no cast can satisfy both. Neither needs the
/// husband away: he may be occupied, looking the other way, or not in the house at all, and no act in either family reads
/// a place, a clock, an arena or a retired beat.
/// </para>
/// <para>
/// Every proof is deterministic: the acts are evaluated through the real CEL engine against the real generated pack,
/// selection runs through the real <see cref="StoryletSelector"/>, the suspicion loop through the real
/// <see cref="AffairSuspicion"/> pass, and no rendered <c>drama-create</c> session is run.
/// </para>
/// </summary>
public sealed class AffairFlingCompleteTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    private const string LivingRoom = "living-room";
    private const string GuestRoom = "guest-room";
    private const string Hallway = "hallway";

    private const string LoversBefore = "fact('lovers-before', {a: wife, b: other})";

    // â”€â”€ level proof (c): the alibi, the suspicion and the discovery branch â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public void LevelProofC_TheAlibiIsAWriterFact_AContradictionWritesSuspicion_AndThePatternOpensDiscovery()
    {
        // (i) The alibi has a WRITER: the cover-story act's effects write it, with the story in `what`.
        var coverStory = Act("affair.cover-story");
        Assert.Single(WrittenFacts(coverStory).Where(fact => fact.Type == "alibi"));
        Assert.Contains("what:", string.Join(" ", coverStory.Effects), StringComparison.Ordinal);

        // (ii) The alibi has a CONSUMER outside its writer: the near-miss act's gate reads it, and the engine's
        // suspicion pass reads it (proven below through the pass itself).
        Assert.Contains("alibi", Act("affair.near-miss").Preconditions, StringComparison.Ordinal);

        // Three consecutive contradictions, each on a different kind of evidence: the near-miss's own doubt, his
        // question, and a near-catch. Each writes a `suspected`; D-592: without an `observed-interaction`, the pattern
        // still records `suspected` but cannot open `evidence-found` alone.
        var ungroundedFacts = AffairNight(doubted: false);
        var u1 = RunSuspicion(ungroundedFacts, [("alibi-doubted", [("a", Husband), ("b", Wife)])], clock: 420, step: 4);
        var u2 = RunSuspicion([.. ungroundedFacts, .. Tuples(u1!.Facts)], [("asked", [("a", Husband), ("b", Wife)])], clock: 430, step: 5);
        var u3 = RunSuspicion(
            [.. ungroundedFacts, .. Tuples(u1.Facts), .. Tuples(u2!.Facts)],
            [("near-discovery", [("a", Husband), ("b", Wife), ("how", "heard")])],
            clock: 440,
            step: 6);
        Assert.NotNull(u3);
        Assert.Equal(3, u3!.SuspicionCount);
        Assert.False(u3.PatternOpened, "D-592: alibi contradictions alone cannot write evidence-found without an observed interaction");
        Assert.DoesNotContain(u3.Facts, fact => fact.FactTypeId == "evidence-found");

        // With an observed interaction on the journal, the third contradiction corroborates it and opens `evidence-found`.
        var facts = AffairNight(doubted: false);
        facts.Add(("observed-interaction", [("a", Husband), ("b", Wife), ("c", Other), ("how", "saw"), ("source", "f1:1"), ("kind", "courted")]));

        var first = RunSuspicion(facts, [("alibi-doubted", [("a", Husband), ("b", Wife)])], clock: 420, step: 4);
        Assert.NotNull(first);
        Assert.Equal("excuse", first!.How);
        Assert.Equal(1, first.SuspicionCount);
        Assert.Contains(first.Facts, fact => fact.FactTypeId == "suspected" && Equals(fact.Args["how"], "excuse"));
        Assert.False(first.PatternOpened);

        facts = [.. facts, .. Tuples(first.Facts)];
        var second = RunSuspicion(facts, [("asked", [("a", Husband), ("b", Wife)])], clock: 430, step: 5);
        Assert.NotNull(second);
        Assert.Equal(2, second!.SuspicionCount);
        Assert.False(second.PatternOpened);

        facts = [.. facts, .. Tuples(second.Facts)];
        var third = RunSuspicion(
            facts,
            [("near-discovery", [("a", Husband), ("b", Wife), ("how", "heard")])],
            clock: 440,
            step: 6);
        Assert.NotNull(third);
        Assert.Equal(3, third!.SuspicionCount);

        // (iii) The pattern OPENS THE DISCOVERY BRANCH: the third contradiction writes the evidence the discovery
        // branch's question gates on, and the branch needs no theme — the question becomes eligible from the state.
        Assert.True(third.PatternOpened);
        Assert.Contains(third.Facts, fact => fact.FactTypeId == "evidence-found");
        facts = [.. facts, .. Tuples(third.Facts)];
        var afterPattern = WithFacts(GateState(history: true, act: "affair.near-miss"), facts);
        Assert.True(Evaluate(Act("discovery.the-question").Preconditions, afterPattern));

        // A story he had already BELIEVED costs him one fewer contradiction: the pass reads `alibi-believed`, so the same
        // evidence opens the pattern at 2 (the fact's consumer outside the near-miss act that writes it).
        var believed = AffairNight(doubted: false);
        believed.Add(("observed-interaction", [("a", Husband), ("b", Wife), ("c", Other), ("how", "saw"), ("source", "f1:1"), ("kind", "courted")]));
        believed.Add(("alibi-believed", [("a", Husband), ("b", Wife)]));
        var believedFirst = RunSuspicion(believed, [("asked", [("a", Husband), ("b", Wife)])], clock: 420, step: 4);
        Assert.NotNull(believedFirst);
        Assert.False(believedFirst!.PatternOpened);
        var believedSecond = RunSuspicion(
            [.. believed, .. Tuples(believedFirst.Facts)],
            [("near-discovery", [("a", Husband), ("b", Wife), ("how", "heard")])],
            clock: 430,
            step: 5);
        Assert.NotNull(believedSecond);
        Assert.True(believedSecond!.PatternOpened, "a believed story takes one fewer contradiction");
        Assert.Contains(believedSecond.Facts, fact => fact.FactTypeId == "evidence-found");

        // (iv) The ladder consumes it: a contradiction moves him along the acceptance ladder on the beat it lands.
        var ladder = HusbandAcceptancePass.Apply(
            StateOf(WithFacts(GateState(history: true, act: "affair.near-miss"), facts)),
            FactsOf([("suspected", [("a", Husband), ("b", Wife), ("how", "excuse")])], clock: 440, step: 6),
            DramaFixtures.Plan("affair.near-miss", stepIndex: 6),
            6,
            440,
            DramaFixtures.FactIds());
        Assert.NotNull(ladder);
        Assert.True(ladder!.Value.Reading.After > 0m, "the suspicion must move his acceptance");

        // (v) Nothing happens without an alibi: the pass is inert on a night with no cover story.
        Assert.Null(RunSuspicion(
            [.. AffairNight(doubted: false).Where(fact => fact.Type != "alibi")],
            [("evidence-found", [("a", Husband), ("b", Wife)])],
            clock: 420,
            step: 4));

        // (vi) The evidence a contradiction carries decides the `how` the ladder scores: a real find beats a bad story.
        Assert.Equal(
            "found-evidence",
            RunSuspicion(
                AffairNight(doubted: false),
                [("evidence-found", [("a", Husband), ("b", Wife)])],
                clock: 420,
                step: 4)!.How);
    }

    // â”€â”€ level proof (e): the first-time framing is in the contract â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public void LevelProofE_TheFirstTimeContractForbidsEstablishedAffairLanguage()
    {
        var firstTime = Act("fling.first-time");
        var mustNot = firstTime.Contract.MustNot;

        // The framing is not a hint: the contract carries a real prohibition list, and every clause is about the language
        // of an established affair (what a first time cannot say).
        Assert.True(mustNot.Count >= 8, "the first-time framing needs a real prohibition list, not one token");
        string[] forbidden =
        [
            "always", "usual", "familiar", "again", "practised", "routine", "every time", "knows", "lovers", "ease",
            "pick up where",
        ];
        foreach (var clause in mustNot)
        {
            Assert.True(
                forbidden.Any(word => clause.Contains(word, StringComparison.OrdinalIgnoreCase)),
                "the clause '" + clause + "' is not established-affair language");
        }

        // And the contract's must-include says what the beat IS: the first time, nothing before it.
        Assert.Contains(
            firstTime.Contract.MustInclude,
            clause => clause.Contains("first time", StringComparison.OrdinalIgnoreCase));

        // The deterministic must-not path is the enforcement: the clause is a forbidden PHRASE, not a rule sentence, so
        // prose that states it is caught. (The scene below IS the forbidden language; every content word of the clause
        // has to appear for the check to fire, which is the pack's documented whole-clause rule.)
        foreach (var clause in mustNot.Take(4))
        {
            var contract = DramaVerifyFixtures.Contract("becky", mustNot: [clause], wordMin: 1, wordMax: 400);
            var scene = new PositionRender(DeterministicVerifier.SceneAgentId, "<public>It was " + clause + ".</public>");
            var violations = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
                [DramaVerifyFixtures.Position("becky", contract)],
                [],
                DramaVerifyFixtures.Presence(),
                [],
                DramaVerifyFixtures.Policy(),
                DramaVerifyFixtures.Format,
                Scene: scene));
            Assert.Contains(
                violations,
                violation => violation.Class == VerificationClass.Commitment
                    && violation.Evidence.Contains(clause, StringComparison.Ordinal));
        }
    }

    // â”€â”€ the history read has two writers, and one meaning â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public void TheHistoryRead_IsOnePerDyadFact_WithTwoWriters()
    {
        // Writer 1, genesis: the other-man profile supplies history (THEME-MODEL Â§1 principle 5, Â§4's old flame) and the
        // her-ex origin does too (DATA-MODEL 3.2's own example). A charmer is not a history.
        Assert.True(DyadHistory.ImpliesHistory(Dyad("origin.random-man"), AgentSeed("om.old-flame")));
        Assert.True(DyadHistory.ImpliesHistory(Dyad("origin.her-ex"), AgentSeed("om.charmer")));
        Assert.False(DyadHistory.ImpliesHistory(Dyad("origin.random-man"), AgentSeed("om.charmer")));

        // The preset is real pack content, so a cast can be pinned to it on the harness.
        var preset = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "CharacterPreset", "om.old-flame.md")));
        var payload = (CharacterPreset)PayloadSchemaValidator.Validate(preset.Kind, preset.EntryId, preset.PayloadJson);
        Assert.Single(payload.Roles);
        Assert.Equal("role.other-man", payload.Roles[0]);

        // The genesis writer turns that into the fact the acts read: an old-flame cast (or an her-ex origin) starts the
        // night with `lovers-before{a: wife, b: other}`, and a charmer starts it without.
        var flame = DyadHistory.GenesisFacts(Seed(AgentSeed("om.old-flame"), "origin.random-man"));
        Assert.Single(flame);
        Assert.Equal("lovers-before", flame[0].FactTypeId);
        Assert.Equal(Wife, flame[0].Args["a"]);
        Assert.Equal(Other, flame[0].Args["b"]);
        Assert.Single(DyadHistory.GenesisFacts(Seed(AgentSeed("om.charmer"), "origin.her-ex")));
        Assert.Empty(DyadHistory.GenesisFacts(Seed(AgentSeed("om.charmer"), "origin.random-man")));

        // Writer 2, the clock: a dyad whose intimacy belongs to an earlier day, at least a night old, becomes a dyad with
        // a past â€” once, and never for the same night.
        // The encounter is on day 0 (clock 1300) and the beat is on day 1 (clock 2140): 840 minutes, i.e. a night later.
        var night = OldIntimacy(factClockMinute: 1300);
        var writes = DyadHistory.Apply(StateOf(night), [], 12, 2140, DramaFixtures.FactIds());
        Assert.Single(writes);
        Assert.Equal("lovers-before", writes[0].Fact.FactTypeId);
        Assert.Equal(Wife, writes[0].Fact.Args["a"]);
        Assert.Equal(Other, writes[0].Fact.Args["b"]);

        // Already written: never twice.
        var already = WithFacts(night, [writes[0].Fact]);
        Assert.Empty(DyadHistory.Apply(StateOf(already), [], 13, 2200, DramaFixtures.FactIds()));

        // Same night: no history. A party that crosses midnight is still one night â€” the gap and the day must BOTH move.
        Assert.Empty(DyadHistory.Apply(StateOf(OldIntimacy(factClockMinute: 1200)), [], 12, 1300, DramaFixtures.FactIds()));
        // A day boundary alone is not enough either: an encounter an hour before midnight and a beat an hour after it.
        Assert.Empty(DyadHistory.Apply(StateOf(OldIntimacy(factClockMinute: 1380)), [], 12, 1500, DramaFixtures.FactIds()));
    }

    // â”€â”€ the discovery branch â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public void TheDiscoveryBranch_CanFireOnBothFamilies()
    {
        // Discovery is a BRANCH, not a theme (THEME-MODEL §1 principle 4), and both families are concealment themes: the
        // difference between them is the dyad's history, not whether he can find out. THEME-MODEL MIGRATION (2026-11-24,
        // changed expectation): the branch holds no slot and is in no compatibility table any more; it fires from its own
        // state on either night.
        Assert.False(ThemeIgnition.Compatible("affair", "public-discovery"));
        Assert.False(ThemeIgnition.Compatible("fling", "public-discovery"));

        // The transition, for each family: the family's own record of what he could notice, then the branch's first act —
        // with no discovery theme live.
        foreach (var (historyPresent, notice) in new[]
                 {
                     (false, "fling.not-telling"),
                     (true, "affair.familiarity"),
                 })
        {
            var state = GateState(history: historyPresent, act: notice);
            Assert.True(Evaluate(Act(notice).Preconditions, state), notice + " must be the branch's first step");

            // D-592: discovery.someone-notices requires a committed observed-interaction.
            Assert.False(Evaluate(Act("discovery.someone-notices").Preconditions, state));

            var observed = WithFacts(
                state,
                [("observed-interaction", [("a", Husband), ("b", Wife), ("c", Other), ("how", "saw"), ("source", "f1:1"), ("kind", "courted")])]);
            Assert.True(Evaluate(Act("discovery.someone-notices").Preconditions, observed));
        }

        // His side moves ACROSS the branch: suspicion (what the alibi tests write) moves the acceptance ladder, and the
        // ladder is what writes the knowledge facts the discovery branch's later beats read.
        Assert.Equal(HusbandAcceptance.Suspects, HusbandAcceptance.EvidenceRung(FactsOf(Suspicion()), Husband, Wife));
        Assert.Equal(
            HusbandAcceptance.KnowsShocked,
            HusbandAcceptance.EvidenceRung(
                FactsOf(Suspicion([("evidence-found", [("a", Husband), ("b", Wife)])])),
                Husband,
                Wife));
    }

    // â”€â”€ helpers: the pack â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private static Storylet Act(string id) => Entry(id).Payload;

    private static bool Binds(Storylet payload, string role)
        => payload.Roles.Any(candidate => string.Equals(candidate.Name, role, StringComparison.Ordinal));

    private static FactType FactPayload(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "FactType", id + ".md")));
        return (FactType)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
    }

    private static StoryletEntry Entry(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 1, (Storylet)payload);
    }

    private static IReadOnlyList<StoryletEntry> Acts(string family)
        => Directory.EnumerateFiles(
                Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet"),
                family + ".*.md")
            .Order(StringComparer.Ordinal)
            .Select(file => Entry(Path.GetFileNameWithoutExtension(file)))
            .ToList();

    /// <summary>Every pack entry that names the fact type in an expression (a consumer candidate).</summary>
    private static IReadOnlyList<string> Consumers(string factType)
    {
        var consumers = new List<string>();
        var root = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        foreach (var directory in new[] { "Storylet", "ArcRecognizer", "GenesisRule" })
        {
            foreach (var file in Directory.EnumerateFiles(Path.Combine(root, directory), "*.md"))
            {
                var text = File.ReadAllText(file);
                if (text.Contains("fact(", StringComparison.Ordinal)
                    && text.Contains(factType, StringComparison.Ordinal))
                {
                    consumers.Add(Path.GetFileNameWithoutExtension(file));
                }
            }
        }

        return consumers;
    }

    private static ScenarioSetup PartyScenario()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "ScenarioSetup");
        foreach (var file in Directory.EnumerateFiles(directory, "*.md").Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = (ScenarioSetup)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            if (string.Equals(payload.TimeframeId, "timeframe.the-party", StringComparison.Ordinal))
            {
                return payload;
            }
        }

        throw new InvalidOperationException("the pack has no Party scenario");
    }

    // â”€â”€ helpers: CEL evaluation and the state â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private static bool Evaluate(string precondition, FakeCelState state)
        => (bool)CelEvaluator.Evaluate(CelParser.Parse(precondition), state, Bindings());

    private static SortedDictionary<string, object> Bindings()
        => new(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
            ["husband"] = Husband,
        };

    /// <summary>
    /// The cast and the state both families are evaluated in. <paramref name="history"/> is the ONE difference between a
    /// fling state and an affair state; <paramref name="act"/> adds exactly the facts the named act needs (and none of the
    /// records its own guard refuses).
    /// </summary>
    private static FakeCelState GateState(
        bool history,
        string? act = null,
        string place = LivingRoom,
        string? husbandPlace = LivingRoom,
        bool discovery = false)
    {
        var state = new FakeCelState();
        state.SetPresence(Wife, place);
        state.SetPresence(Other, place);
        if (husbandPlace is not null)
        {
            state.SetPresence(Husband, husbandPlace);
        }

        state.SetDyadDimension(Wife, Husband, "love", 60m);
        state.SetDyadDimension(Wife, Other, "attraction", 50m);
        state.SetLocationPrivacy(Wife, 50m);
        state.SetSession("scene.number", 1m);
        // The acts read BEATS since their own record, so the fixture's state is a few beats into the scene.
        state.StepIndex = 5;

        state.SetAgentDimension(Wife, "disposition.assertiveness", 60m);
        state.SetAgentDimension(Wife, "disposition.warmth", 50m);
        state.SetAgentDimension(Wife, "affect.thrill", 60m);
        state.SetAgentDimension(Wife, "affect.guilt", 20m);
        state.SetAgentDimension(Wife, "affect.arousal", 40m);
        state.SetAgentDimension(Wife, "affect.tension", 10m);
        state.SetAgentDimension(Wife, "disposition.receptivity", 60m);
        state.SetAgentDimension(Wife, "disposition.boundaryFirmness", 40m);
        state.SetAgentDimension(Wife, "disposition.selfRegard", 60m);
        state.SetAgentDimension(Wife, "disposition.riskTolerance", 50m);
        state.SetAgentDimension(Wife, "disposition.manipulativeness", 50m);
        state.SetAgentDimension(Wife, "disposition.exhibitionism", 40m);
        state.SetAgentDimension(Wife, "disposition.impulseControl", 40m);
        state.SetAgentDimension(Wife, "disposition.conscience", 60m);
        state.SetAgentDimension(Wife, "disposition.discretion", 55m);
        state.SetAgentDimension(Wife, "disposition.guiltProneness", 45m);
        state.SetAgentDimension(Wife, "need.attention", 50m);
        state.SetAgentDimension(Wife, "need.novelty", 55m);
        state.SetAgentDimension(Wife, "need.sexual", 55m);
        state.SetAgentDimension(Other, "affect.arousal", 50m);
        state.SetAgentDimension(Other, "affect.thrill", 40m);
        state.SetAgentDimension(Other, "need.intimacy", 50m);
        state.SetAgentDimension(Other, "drive.pursuit", 60m);
        state.SetAgentDimension(Husband, "disposition.humiliation", 30m);
        state.SetAgentDimension(Husband, "disposition.compersion", 50m);
        state.SetAgentDimension(Husband, "disposition.voyeurism", 40m);
        state.SetAgentDimension(Husband, "disposition.encouragement", 40m);
        state.SetAgentDimension(Husband, "disposition.jealousy", 30m);
        state.SetAgentDimension(Husband, "disposition.attentiveness", 50m);
        state.SetAgentDimension(Husband, "disposition.perceptiveness", 50m);
        state.SetAgentDimension(Husband, "disposition.selfRegard", 60m);
        state.SetAgentDimension(Husband, "affect.tension", 20m);
        state.SetAgentDimension(Husband, "affect.arousal", 40m);
        state.SetAgentDimension(Husband, "affect.confidence", 50m);
        state.SetAgentDimension(Husband, "affect.jealousy", 30m);
        state.SetAgentDimension(Husband, "need.novelty", 40m);

        foreach (var (type, args) in FamilyFacts(history, act, discovery))
        {
            state.AddFact(type, Args(args), 30);
        }

        return state;
    }

    private static List<(string Type, (string Key, object Value)[] Args)> FamilyFacts(
        bool history,
        string? act,
        bool discovery)
    {
        var family = history ? "affair" : "fling";
        var facts = new List<(string Type, (string Key, object Value)[] Args)>
        {
            ("theme-ignited", [("theme", family), ("slot", "dominant"), ("class", "scene-transforming"), ("step", 1m)]),
        };

        if (history)
        {
            facts.Add(("lovers-before", [("a", Wife), ("b", Other)]));
        }

        if (discovery)
        {
            // THEME-MODEL MIGRATION (2026-11-24): the branch is state, not a secondary theme slot. The notice is what the
            // branch's first act reads, and no `theme-ignited` public-discovery fact exists any more.
            facts.Add(("noticed", [("a", Husband), ("b", Wife)]));
        }

        // The family's own night, per act: only the records the act needs, and never the record its guard refuses.
        switch (act)
        {
            case "fling.first-time":
                // D-084: first-time reads the rung (it is the act AT the first rung), so its own state carries one.
                facts.Add(("desire-spoken", [("a", Wife), ("b", Other)]));
                facts.Add(("intimacy-step", [("a", Wife), ("b", Other), ("code", "2b"), ("scene", 1m)]));
                break;
            case "fling.aftermath":
                // D-084: aftermath reads the rung and must sit at least one beat AFTER it, so the rung goes in first.
                facts.Add(("intimacy-step", [("a", Wife), ("b", Other), ("code", "2b"), ("scene", 1m)]));
                facts.Add(("desire-spoken", [("a", Wife), ("b", Other)]));
                break;
            case "fling.not-telling":
                facts.Add(("desire-spoken", [("a", Wife), ("b", Other)]));
                facts.Add(("intimacy-step", [("a", Wife), ("b", Other), ("code", "2b"), ("scene", 1m)]));
                facts.Add(("guilt-suppressed", [("a", Wife)]));
                break;
            case "affair.cover-story":
            // EROTIC-ARC PHASE 3, final batch (2026-12-02): the alibi's registers need exactly the alibi's own state —
            // the rung, and the same committed fact as the base (the guard the base's one-shot closes on).
            case "affair.cover-story.practised":
            case "affair.cover-story.guilty":
                facts.Add(("intimacy-step", [("a", Wife), ("b", Other), ("code", "2b"), ("scene", 1m)]));
                break;
            case "affair.near-miss":
                facts.Add(("intimacy-step", [("a", Wife), ("b", Other), ("code", "2b"), ("scene", 1m)]));
                facts.Add(AlibiFact());
                break;
            case "affair.familiarity":
                facts.Add(("intimacy-step", [("a", Wife), ("b", Other), ("code", "2b"), ("scene", 1m)]));
                break;
            case "affair.double-life":
            // EROTIC-ARC PHASE 3, final batch (2026-12-02): the double life's registers need the alibi and the rung, as
            // their base does.
            case "affair.double-life.cold":
            case "affair.double-life.tender":
                facts.Add(("intimacy-step", [("a", Wife), ("b", Other), ("code", "2b"), ("scene", 1m)]));
                facts.Add(AlibiFact());
                break;
        }

        return facts;
    }

    private static (string Type, (string Key, object Value)[] Args) AlibiFact()
        => ("alibi", [("a", Wife), ("b", Husband), ("what", "the drive home took longer")]);

    private static FakeCelState WithFacts(
        FakeCelState state,
        IReadOnlyList<(string Type, (string Key, object Value)[] Args)> facts)
    {
        foreach (var (type, args) in facts)
        {
            state.AddFact(type, Args(args), 60);
        }

        return state;
    }

    private static FakeCelState WithFacts(FakeCelState state, IEnumerable<Fact> facts)
        => WithFacts(state, Tuples(facts));

    private static SortedDictionary<string, object> Args((string Key, object Value)[] args)
    {
        var result = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            result[key] = value;
        }

        return result;
    }

    // â”€â”€ helpers: the real DramaState the passes run on â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private static DramaState StateOf(FakeCelState state)
    {
        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent(Wife, "wife", location: LivingRoom, arousal: 40m),
            DramaFixtures.Agent(Other, "other", location: LivingRoom),
            DramaFixtures.Agent(Husband, "husband", location: LivingRoom),
        };

        var facts = state.AllFacts().Select((fact, index) => new Fact(
            "f-" + index,
            fact.FactTypeId,
            new SortedDictionary<string, object>(fact.Args, StringComparer.Ordinal),
            "Engine",
            "Public",
            true,
            fact.ClockMinute,
            fact.StepIndex,
            true,
            null,
            null)).ToList();

        return DramaFixtures.State(
            agents: agents,
            dyads: [DramaFixtures.Dyad(Wife, Husband), DramaFixtures.Dyad(Wife, Other)],
            couples: [DramaFixtures.Couple(Wife, Husband)],
            facts: facts,
            clockMinute: state.ClockMinute,
            stepIndex: 5);
    }

    private static List<(string Type, (string Key, object Value)[] Args)> AffairNight(bool doubted)
    {
        var facts = FamilyFacts(history: true, act: "affair.near-miss", discovery: false);
        if (doubted)
        {
            facts.Add(("alibi-doubted", [("a", Husband), ("b", Wife)]));
        }

        return facts;
    }

    private static List<(string Type, (string Key, object Value)[] Args)> Suspicion(
        IReadOnlyList<(string Type, (string Key, object Value)[] Args)>? extra = null)
    {
        var facts = new List<(string Type, (string Key, object Value)[] Args)>
        {
            ("suspected", [("a", Husband), ("b", Wife), ("how", "excuse")]),
        };
        if (extra is not null)
        {
            facts.AddRange(extra);
        }

        return facts;
    }

    /// <summary>
    /// Runs the real suspicion pass for one beat. The state is the couple's, the plan binds the three roles, and the
    /// pass's own facts are returned so a caller can chain a night.
    /// </summary>
    private static AffairSuspicionReading? RunSuspicion(
        IReadOnlyList<(string Type, (string Key, object Value)[] Args)> night,
        IReadOnlyList<(string Type, (string Key, object Value)[] Args)> beatFacts,
        int clock,
        int step)
    {
        var state = StateOf(WithFacts(GateState(history: true), night));
        var newFacts = beatFacts.Select((pair, index) => new Fact(
            "b-" + index,
            pair.Type,
            Args(pair.Args),
            "Prose",
            "Public",
            true,
            clock,
            step,
            true,
            null,
            null)).ToList();

        return AffairSuspicion.Apply(
            state,
            newFacts,
            DramaFixtures.Plan("affair.near-miss", stepIndex: step),
            step,
            clock,
            DramaFixtures.FactIds());
    }

    private static FakeCelState OldIntimacy(int factClockMinute)
    {
        var state = new FakeCelState();
        foreach (var agent in new[] { Wife, Other, Husband })
        {
            state.SetPresence(agent, LivingRoom);
        }

        state.SetAgentDimension(Wife, "need.sexual", 50m);
        state.SetSession("scene.number", 1m);
        state.AddFact("intimacy-step", Args([("a", Wife), ("b", Other), ("code", "2b")]), factClockMinute);
        return state;
    }

    /// <summary>The pass's own facts as the plain tuple form the night helpers use.</summary>
    private static IReadOnlyList<(string Type, (string Key, object Value)[] Args)> Tuples(IEnumerable<Fact> facts)
        => facts.Select(fact => (
            fact.FactTypeId,
            fact.Args.Select(pair => (pair.Key, pair.Value)).ToArray())).ToList();

    /// <summary>The same tuples as committed facts, for the passes that read <see cref="Fact"/> records.</summary>
    private static IReadOnlyList<Fact> FactsOf(
        IReadOnlyList<(string Type, (string Key, object Value)[] Args)> tuples,
        int clock = 440,
        int step = 6)
        => tuples.Select((pair, index) => new Fact(
            "p-" + index,
            pair.Type,
            Args(pair.Args),
            "Engine",
            "Backstory",
            true,
            clock,
            step,
            false,
            null,
            null)).ToList();

    private static DyadSeed Dyad(string origin)
        => new(Wife, Other, origin, new SortedDictionary<string, decimal>(StringComparer.Ordinal), []);

    private static AgentSeed AgentSeed(string preset)
        => new(
            Other,
            "other",
            AgentControl.Engine,
            true,
            "Dean",
            "char.dean",
            new GenesisPresetRefs(preset, "sexself.balanced", null),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal),
            [],
            [],
            [],
            [],
            [],
            "Easy, amused, and used to being wanted.");

    /// <summary>A minimal accepted-shape seed: the wife, the other man, and the one wife/other dyad.</summary>
    private static GenesisSeed Seed(AgentSeed other, string origin)
    {
        var wife = new AgentSeed(
            Wife,
            "wife",
            AgentControl.Engine,
            true,
            "Becky",
            "char.becky",
            new GenesisPresetRefs("wife.devoted", "sexself.balanced", null),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal),
            [],
            [],
            [],
            [],
            [],
            "Warm, careful, and more tired than she lets on.");

        return new GenesisSeed(
            "session-1",
            "scenario-1",
            1,
            new SortedDictionary<string, SortedDictionary<string, int>>(StringComparer.Ordinal),
            1L,
            GenesisSeedMode.Review,
            null,
            null,
            [wife, other],
            [Dyad(origin)],
            [],
            new ArrangementSeed("monogamous", GenesisSource.Scenario),
            [],
            [],
            [],
            new SortedDictionary<string, GenesisProvenance>(StringComparer.Ordinal),
            [],
            null,
            [],
            null);
    }

    // â”€â”€ helpers: ignition and facts â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private static SparkCandidate Spark(string id, string theme, string themeClass, bool eligible)
        => new(
            Entry(id),
            theme,
            themeClass,
            "condition",
            eligible,
            eligible ? null : "precondition",
            Wife,
            Other,
            Husband,
            ActCapability.Now);

    /// <summary>
    /// Both families' sparks with the eligibility this state really gives them: the preconditions are evaluated through
    /// the real CEL engine, so the ineligible one is journaled `not-eligible` by the real ignition pass rather than
    /// assumed to be.
    /// </summary>
    private static IReadOnlyList<SparkCandidate> SparkPool(FakeCelState state)
        =>
        [
            Spark("theme.fling.spark", "fling", "scene-transforming", Evaluate(Act("theme.fling.spark").Preconditions, state)),
            Spark("theme.affair.spark", "affair", "scene-transforming", Evaluate(Act("theme.affair.spark").Preconditions, state)),
        ];

    private static ThemeIgnitionPlan FirstIgnition(IReadOnlyList<SparkCandidate> sparks, FakeCelState state)
    {
        var weights = new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["fling"] = 1m,
            ["affair"] = 1m,
        };

        for (var beat = 1; beat <= 200; beat++)
        {
            var plan = ThemeIgnition.Plan(sparks, ThemeState.None, state, sceneOpen: false, weights, beat, 4242UL);
            if (plan.Report.IgnitedTheme is not null)
            {
                return plan;
            }
        }

        throw new InvalidOperationException("neither spark ignited in 200 beats");
    }

    private static IReadOnlyList<(string Type, string Expression)> WrittenFacts(Storylet payload)
    {
        var facts = new List<(string, string)>();
        foreach (var effect in payload.Effects)
        {
            facts.AddRange(FactCalls(effect));
        }

        foreach (var check in payload.Checks)
        {
            foreach (var outcome in check.Outcomes)
            {
                foreach (var effect in outcome.Effects)
                {
                    facts.AddRange(FactCalls(effect));
                }
            }
        }

        return facts;
    }

    private static IReadOnlyList<string> WrittenFactTypes(Storylet payload)
        => WrittenFacts(payload).Select(fact => fact.Type).ToList();

    private static IEnumerable<(string Type, string Expression)> FactCalls(string expression)
        => Nodes(CelParser.Parse(expression))
            .OfType<CelCall>()
            .Where(call => call.Target is CelIdentifier { Name: "fact" }
                && call.Arguments.Count > 0
                && call.Arguments[0].Value is CelString)
            .Select(call => (((CelString)call.Arguments[0].Value!).Value, expression));

    private static IEnumerable<CelExpression> Nodes(CelExpression expression)
    {
        yield return expression;
        switch (expression)
        {
            case CelCall call:
                foreach (var nested in call.Arguments.SelectMany(argument => Nodes(argument.Value)))
                {
                    yield return nested;
                }

                break;
            case CelMember member:
                foreach (var nested in Nodes(member.Target))
                {
                    yield return nested;
                }

                break;
            case CelUnary unary:
                foreach (var nested in Nodes(unary.Operand))
                {
                    yield return nested;
                }

                break;
            case CelBinary binary:
                foreach (var nested in Nodes(binary.Left).Concat(Nodes(binary.Right)))
                {
                    yield return nested;
                }

                break;
            case CelConditional conditional:
                foreach (var nested in Nodes(conditional.Condition)
                    .Concat(Nodes(conditional.WhenTrue))
                    .Concat(Nodes(conditional.WhenFalse)))
                {
                    yield return nested;
                }

                break;
            case CelList list:
                foreach (var nested in list.Items.SelectMany(Nodes))
                {
                    yield return nested;
                }

                break;
            case CelObject obj:
                foreach (var nested in obj.Fields.SelectMany(field => Nodes(field.Value)))
                {
                    yield return nested;
                }

                break;
        }
    }
}
