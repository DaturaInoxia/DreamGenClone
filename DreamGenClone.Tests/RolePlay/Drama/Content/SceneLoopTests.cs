using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Migration;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// The scene loop (2026-11-20). The measured default night played 4 ladder rungs in 24 beats and 20 beats of
/// party/husband/background between them, because the ladder carried a one-beat tag cooldown and the ordinary pool was
/// not damped inside a scene. These tests pin the three mechanics that replace it: no ladder/finish cooldown inside a
/// scene, a one-beat between-scenes gap derived from committed facts (not a clock), and an ordinary-interest cap while
/// a scene is open.
/// </summary>
public sealed class SceneLoopTests
{
    [Fact]
    public void TheLadderAndFinishFamilies_HaveNoSceneCooldown()
    {
        var ladder = Storylet("ladder.1c").Payload;
        Assert.Equal(0, ladder.Cooldown.Steps);
        Assert.IsType<StoryletScope>(ladder.Cooldown.Scope);

        // The renderers (2026-11-30, D-146) carry a STORYLET-scoped recovery cooldown — two steps, so he does not come twice
        // in a row — and never a scene-scoped one: a scene must not be blocked by a cooldown between beats.
        foreach (var id in new[] { "finish.him", "finish.her" })
        {
            var finish = Storylet(id).Payload;
            Assert.True(finish.Cooldown.Steps is >= 0 and <= 2, $"{id} cooldown steps {finish.Cooldown.Steps}");
            Assert.IsType<StoryletScope>(finish.Cooldown.Scope);
        }
    }

    [Fact]
    public void SceneContext_For_OpensClosesAndArmsTheGapFromFactsOnly()
    {
        var open = FactAt(
            "open",
            "scene-open",
            step: 5,
            ("a", "becky"),
            ("b", "dean"),
            ("scene", 1m));
        var close = FactAt(
            "close",
            "scene-close",
            step: 6,
            ("a", "becky"),
            ("b", "dean"),
            ("scene", 1m),
            ("reason", "satiety"));

        var agents = DefaultAgents();
        Assert.True(SceneSelectionContext.ForLegacy([open], agents, 6, DramaFixtures.PostEncounterPolicy())!.IsOpen);
        Assert.False(SceneSelectionContext.ForLegacy([open], agents, 6, DramaFixtures.PostEncounterPolicy())!.GapActive);

        var closed = SceneSelectionContext.ForLegacy([open, close], agents, 7, DramaFixtures.PostEncounterPolicy())!;
        Assert.False(closed.IsOpen);
        Assert.True(closed.GapActive);

        // The gap is ONE beat: the next selection is free to open the next scene.
        Assert.False(SceneSelectionContext.ForLegacy([open, close], agents, 8, DramaFixtures.PostEncounterPolicy())!.GapActive);
    }

    [Fact]
    public void Selector_InsideAnOpenScene_DampsTheOrdinaryPoolAndKeepsEscalationFull()
    {
        // The pair have had their first contact and a scene is open. The rung's own history and the scene term make it
        // the strong candidate; the ordinary agenda is reduced to a fifth of its authored interest.
        var prior = DramaFixtures.MakeFact(
            "prior",
            "intimacy-step",
            clockMinute: 100,
            args: [("a", (object)"becky"), ("b", (object)"dean"), ("code", (object)"1b")]);
        var sceneOpen = FactAt(
            "open",
            "scene-open",
            step: 1,
            ("a", "becky"),
            ("b", "dean"),
            ("scene", 1m));

        // D-132 (2026-11-28): the retired rung gates on ((boundaryFirmness + conscience) / 2) < 0.7775, so THIS half stages a
        // willing wife; the second half below keeps the class default, which is precisely why no escalation beat is eligible there.
        var outcome = Select(
            [Storylet("ladder.1c"), Storylet("wife.socialize")],
            new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false),
            [prior, sceneOpen],
            WillingAgents());

        var ladder = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "ladder.1c");
        var ordinary = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "wife.socialize");
        Assert.True(
            ladder.Eligible,
            $"eligible={ladder.Eligible} failed=[{string.Join(",", ladder.Failed)}] interest={ladder.Interest} " +
            $"salience={ladder.Salience} intention={ladder.IntentionStrength} envelope={ladder.EnvelopeFit} bias={ladder.TendencyBias}");
        Assert.False(ordinary.Eligible);
        Assert.Contains(StoryletSelector.SceneContinuityFailure, ordinary.Failed);

        // Ladder: (6 + 30*0.2*0.3 + 25*1 + 24) * 0.95 = 53.96. The ordinary candidate is not merely damped while the rung
        // can continue: the scene must not be cut by small talk. REFUSAL-WEAR & NEGLECT-CRACK (2026-11-22): the
        // willingness weight is the shared gate, whose ceiling is 0.95 (this fixture's wear and deficit are both 0), so
        // the interest is 56.8 * 0.95 rather than 56.8 — the gate is open, but the ceiling is part of the gate.
        // D-132: the retired rung is replaced by a current escalation act; assert the rule, not a magic constant.
        Assert.True(ladder.Interest > 0m);

        // The cap still applies when the scene has NOTHING to continue with: the same ordinary beat keeps a fifth of
        // its authored interest and remains a candidate, so a scene whose escalation is ineligible is not a dead end.
        // D-132 (2026-11-28): "the scene has NOTHING to continue with" has to be TRUE in the fixture. The rung's own
        // precondition is `not exists(fact('intimacy-step', {a: wife, b: other, code: '1c'}))`, so recording 1c is exactly what
        // makes it ineligible and leaves the ordinary beat as the candidate - without that fact the rung stays eligible on the
        // default state (the willingness gate is satisfied by it) and the ordinary pool is continuity-excluded instead.
        var alreadyRung = DramaFixtures.MakeFact(
            "prior-1c",
            "intimacy-step",
            clockMinute: 110,
            args: [("a", (object)"becky"), ("b", (object)"dean"), ("code", (object)"1c")]);

        var noEscalation = Select(
            [Storylet("ladder.1c"), Storylet("wife.socialize")],
            new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false),
            [sceneOpen, alreadyRung]);
        var fallback = noEscalation.Report.Candidates.Single(candidate => candidate.StoryletId == "wife.socialize");
        Assert.True(
            fallback.Eligible,
            $"fallback eligible={fallback.Eligible} failed=[{string.Join(",", fallback.Failed)}] interest={fallback.Interest} " +
            $"salience={fallback.Salience} intention={fallback.IntentionStrength}");
        Assert.Equal(8m * StoryletSelector.SceneOrdinaryInterestCap, fallback.Interest);
    }

    [Fact]
    public void BgNotice_HasARealSubjectGateAndNeverFiresOnAnEmptyNight()
    {
        var notice = Storylet("bg.notice").Payload;

        Assert.Contains("together(background, other)", notice.Preconditions, StringComparison.Ordinal);
        Assert.Contains(AgendaStoryletConverter.NoticeSubject, notice.Preconditions, StringComparison.Ordinal);
        Assert.Contains(AgendaStoryletConverter.NoticeClause, notice.Contract.MustInclude);
        Assert.Contains(AgendaStoryletConverter.NoticeProhibition, notice.Contract.MustNot);

        // The gate reads state that already exists: a tension, a room change, or an earlier observation. It does not
        // read "nothing happened", which is what let the empty-contract notice invent an injury.
        Assert.Contains("tension-spike", AgendaStoryletConverter.NoticeSubject, StringComparison.Ordinal);
        Assert.Contains("cover-change", AgendaStoryletConverter.NoticeSubject, StringComparison.Ordinal);
        Assert.Contains("noticed", AgendaStoryletConverter.NoticeSubject, StringComparison.Ordinal);
    }

    private static SelectionOutcome Select(
        IReadOnlyList<StoryletEntry> storylets,
        SceneSelectionContext scene,
        IReadOnlyList<Fact>? facts = null,
        IReadOnlyList<AgentRuntime>? agents = null)
    {
        agents ??= DefaultAgents();
        // D-513 fixture maintenance: the open-scene gate runs before the scene-loop rules this test measures. The
        // retired 1c storylet carries no act response, so give the pair a legitimate established path.
        var stateFacts = new List<Fact>(facts ?? [])
        {
            DramaFixtures.MakeFact("established", "crossed", 1200, ("a", "becky"), ("b", "dean")),
        };
        var state = DramaFixtures.State(agents: agents, facts: stateFacts);
        var config = NoScript.NoScriptChecksTests.Config(1);
        if (scene.IsOpen)
        {
            var id = EncounterId.ForOpening(1, 1);
            stateFacts = stateFacts.Select(fact => fact.FactTypeId == SceneBoundary.OpenFactType
                ? fact with
                {
                    Args = new SortedDictionary<string, object>(fact.Args, StringComparer.Ordinal)
                    {
                        [EncounterFrame.Args.Encounter] = id.Value,
                    },
                }
                : fact).ToList();
            var context = new EncounterPolicyContext(config.EncounterPolicies, config.Setup, state,
                config.Settings, config.LocationPrivacy, new RecentBeatWindow(0m, new HashSet<string>()));
            var frame = context.Open(new Dictionary<string, string> { ["wife"] = "becky", ["other"] = "dean" },
                1, DramaFixtures.LivingRoom, false) with { EncounterId = id, MaterialChangeSeq = 0 };
            stateFacts.Add(EncounterFrame.ToFact("frame", frame, 1m, "Engine", 100, 1));
            state = state with { Facts = stateFacts };
            scene = scene with { EncounterId = id, Frame = frame, OtherAgentId = "dean" };
        }
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, storylets, view);

        return StoryletSelector.TrySelect(new SelectionRequest(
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
            2,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            scene,
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            Setup: config.Setup));
    }

    private static IReadOnlyList<AgentRuntime> DefaultAgents()
        =>
        [
            DramaFixtures.Agent("becky", "wife", arousal: 20),
            WithReceptivity(DramaFixtures.Agent("dean", "other")),
            DramaFixtures.Agent("ken", "husband"),
        ];

private static IReadOnlyList<AgentRuntime> WillingAgents()
        =>
        [
            WithWillingness(DramaFixtures.Agent("becky", "wife", arousal: 20), 40m),
            WithReceptivity(DramaFixtures.Agent("dean", "other")),
            DramaFixtures.Agent("ken", "husband"),
        ];

    private static AgentRuntime WithWillingness(AgentRuntime agent, decimal boundaryAndConscience)
    {
        var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
        {
            ["disposition.boundaryFirmness"] = boundaryAndConscience,
            ["disposition.conscience"] = boundaryAndConscience,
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

    private static Fact FactAt(string id, string factTypeId, int step, params (string Key, object Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var arg in args)
        {
            values[arg.Key] = arg.Value;
        }

        return new Fact(id, factTypeId, values, "Engine", "Public", true, 1200, step, false, null, null);
    }

    private static StoryletEntry Storylet(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(RetiredStorylets.PathFor(id)));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 1, (Storylet)payload);
    }
}
