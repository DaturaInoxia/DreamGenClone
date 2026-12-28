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
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// THEME FOCUS ACTS (COHESION STAGE 2, 2026-11-22; retagged by the THEME-MODEL MIGRATION, 2026-11-24): the families that had
/// no act content now have it, and the tests prove the properties that matter:
/// <list type="number">
/// <item><b>A theme act is gated on the theme that PLAYS it.</b> No act is eligible before its tag family's
/// <c>theme-ignited</c> fact exists; once it does, the family's act is eligible and drawable, and a live dominant theme's
/// reservation takes the beat for it. The brief-disappearance acts are tagged <c>theme:public-facade</c> (they are a mode
/// of Under his nose) and the retired combo's facade acts are tagged the same way.</item>
/// <item><b>A discovery act is a BRANCH act.</b> It carries <c>branch:discovery</c> and no <c>theme:</c> tag, has no
/// <c>theme-ignited</c> gate, is eligible from its own state, and refuses a night where the husband already knows
/// (<c>encouragement-known</c>).</item>
/// <item><b>Each act writes its own fact, and only that.</b> The committed fact is the one the spec names, the payload has
/// no phases (no <c>checks</c>, no <c>themeStage</c>), and its effects touch no body and no <c>intimacy-step</c> — these
/// families are visual/social only.</item>
/// </list>
/// </summary>
public sealed class ThemeFocusActTests
{
    private const string PublicFacade = "public-facade";
    private const string WifeReawakening = "wife-reawakening";

    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    /// <summary>Every THEME focus act: id, the theme family it is tagged with, the fact it writes, its prerequisite.</summary>
    public static TheoryData<string, string, string, string?> ThemeActs => new()
    {
        // brief-disappearance is a MODE of Under his nose: its acts are tagged public-facade and gate on theme 2.
        { "brief.slip-away", PublicFacade, "slipped-away", null },
        { "brief.return-composed", PublicFacade, "returned-composed", "slipped-away" },
        { "brief.lie-where", PublicFacade, "lying-to-husband", "returned-composed" },
        { "brief.hide-mark", PublicFacade, "mark-hidden", "returned-composed" },

        { "reawaken.attention-lands", WifeReawakening, "attention-taken", null },
        { "reawaken.detail-remembered", WifeReawakening, "admired-detail", "attention-taken" },
        { "reawaken.first-admission", WifeReawakening, "desire-spoken", "admired-detail" },

        // public-facade-exhibition was the retired combo; its display-under-cover acts are Under his nose's display mode.
        { "facade.facade-display", PublicFacade, "displayed", null },
        { "facade.almost-seen", PublicFacade, "nearly-seen", "displayed" },
        // EROTIC-ARC PHASE 3 (2026-12-02): the almost-seen game's two opposed registers. Same act, same gate, same
        // committed `nearly-seen` record, same band — `composed` (she never lost her nerve) and `shaken` (it frightened
        // her), priced on her confidence/self-regard vs her tension/guilt.
        { "facade.almost-seen.composed", PublicFacade, "nearly-seen", "displayed" },
        { "facade.almost-seen.shaken", PublicFacade, "nearly-seen", "displayed" },
        { "facade.hide-it-again", PublicFacade, "facade-hidden", "nearly-seen" },
    };

    /// <summary>Every DISCOVERY BRANCH act: id, the fact it writes, its prerequisite.</summary>
    public static TheoryData<string, string, string?> BranchActs => new()
    {
        { "discovery.someone-notices", "noticed", null },
        { "discovery.evidence-appears", "evidence-found", "noticed" },
        { "discovery.near-catch", "near-discovery", null },
        { "discovery.the-question", "asked", "noticed" },
    };

    /// <summary>
    /// D-147 (2026-11-30, operator ruling "do 1"): `brief.slip-away` is an engine-authored move. The payload declares
    /// the `private-if-needed` relocation, so the PLAN resolves the destination and carries the arrival, and the
    /// contract needs no invented architecture - measured in session `5e926fee` step 4, where the writer invented a
    /// living-room door and lock the place record does not have to satisfy "the corridor (or stair, or garden)". The
    /// must-include now names the destination only by what the engine resolves.
    /// </summary>
    [Fact]
    public void SlipAway_IsAnEngineAuthoredMove_PrivateIfNeededAndNoInventedArchitecture()
    {
        var payload = Load("brief.slip-away").Payload;

        // The engine carries the move: the policy resolves the destination (most private, suppressed when she is
        // already somewhere private, the bound other man gathered in), and the contract's relocation clause is
        // composed from the plan.
        Assert.Equal(StoryletRelocations.PrivateIfNeeded, payload.Relocation);
        Assert.Null(payload.Location);

        // The contract orders the departure without naming architecture that may not exist in the destination.
        var must = string.Join(";", payload.Contract.MustInclude);
        Assert.DoesNotContain("corridor", must, StringComparison.Ordinal);
        Assert.DoesNotContain("stair", must, StringComparison.Ordinal);
        Assert.DoesNotContain("door", must, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(ThemeActs))]
    public void EveryThemeAct_IsTaggedGatedOnTheThemeThatPlaysIt_AndHasNoPhases(
        string entryId,
        string family,
        string factTypeId,
        string? prerequisite)
    {
        var payload = Load(entryId).Payload;

        // Tagged with the theme that plays it, which is what the tendency bias and the act reservation read.
        Assert.Contains(ThemeArc.FamilyTagPrefix + family, payload.Tags, StringComparer.Ordinal);
        Assert.True(ThemeArc.IsAct(payload), $"{entryId} is not a theme act");

        // No phases: no check, no theme stage. These are acts, not the retired chain.
        Assert.Empty(payload.Checks);
        Assert.Null(payload.ThemeStage);

        // Gated on the theme's ignition fact (the one committed marker of "this theme is live").
        Assert.Contains(
            $"exists(fact('theme-ignited', {{theme: '{family}'}}))",
            payload.Preconditions,
            StringComparison.Ordinal);

        // The one fact it writes, and the prerequisite that chains it to the act before it.
        Assert.Contains(payload.Effects, effect => effect.Contains($"fact('{factTypeId}'", StringComparison.Ordinal));
        if (prerequisite is not null)
        {
            Assert.Contains(prerequisite, payload.Preconditions, StringComparison.Ordinal);
        }

        // Visual/social only: no touch, no intimacy-step, no position, no climax.
        var effects = string.Join(";", payload.Effects);
        Assert.DoesNotContain("intimacy-step", effects, StringComparison.Ordinal);
        Assert.DoesNotContain("forbidden-touch", effects, StringComparison.Ordinal);
        Assert.DoesNotContain("consensual-contact", effects, StringComparison.Ordinal);
        Assert.DoesNotContain("finish", effects, StringComparison.Ordinal);
        Assert.DoesNotContain("position-change", effects, StringComparison.Ordinal);
        Assert.True(payload.IntensityBand.Max <= 3, $"{entryId} band max {payload.IntensityBand.Max} is not visual/social");
    }

    [Theory]
    [MemberData(nameof(BranchActs))]
    public void EveryDiscoveryAct_IsABranchAct_NotAThemeAct(string entryId, string factTypeId, string? prerequisite)
    {
        var payload = Load(entryId).Payload;

        // THEME-MODEL MIGRATION (2026-11-24): discovery is the branch, not a theme (THEME-MODEL §1 principle 4). The act
        // carries the branch tag and NO theme family tag, so no theme reservation can own it and no family gate exists.
        Assert.Contains("branch:discovery", payload.Tags, StringComparer.Ordinal);
        Assert.DoesNotContain(payload.Tags, tag => tag.StartsWith("theme:", StringComparison.Ordinal));
        Assert.False(ThemeArc.IsAct(payload), $"{entryId} must not be a theme act");
        Assert.DoesNotContain("theme-ignited", payload.Preconditions, StringComparison.Ordinal);
        Assert.Empty(payload.Checks);
        Assert.Null(payload.ThemeStage);

        // The branch belongs to a night where he does not already know: the knowledge pair is the gate, not a discovery
        // theme. (He has been told / has accepted it only on a stag or cuckold night.)
        Assert.Contains(
            "not exists(fact('encouragement-known', {a: husband, b: wife}))",
            payload.Preconditions,
            StringComparison.Ordinal);

        Assert.Contains(payload.Effects, effect => effect.Contains($"fact('{factTypeId}'", StringComparison.Ordinal));
        if (prerequisite is not null)
        {
            Assert.Contains(prerequisite, payload.Preconditions, StringComparison.Ordinal);
        }
    }

    [Theory]
    [MemberData(nameof(ThemeActs))]
    public void NoThemeAct_IsEligibleBeforeTheThemeThatPlaysItIgnites(
        string entryId,
        string family,
        string factTypeId,
        string? prerequisite)
    {
        var act = Load(entryId);

        // The theme never ignited: the gate fails whatever else is true, and no other candidate is invented to cover
        // for it (the request holds the act alone).
        var outcome = Select([act], familyIgnited: false, prerequisite);
        var row = outcome.Report.Candidates.Single();
        Assert.False(row.Eligible);
        Assert.Contains("preconditions", row.Failed);
        Assert.Null(outcome.Result);
    }

    [Theory]
    [MemberData(nameof(ThemeActs))]
    public void OnceTheThemeIgnites_TheActIsEligible_AndTheChainPrerequisiteIsWhatGatesIt(
        string entryId,
        string family,
        string factTypeId,
        string? prerequisite)
    {
        var act = Load(entryId);

        // Ignited, with the chain's earlier act committed: the act is a candidate.
        var outcome = Select([act], familyIgnited: true, prerequisite, tagFamily: family);
        var row = outcome.Report.Candidates.Single();
        Assert.True(row.Eligible, entryId + " failed " + string.Join(",", row.Failed));
        Assert.Equal(entryId, outcome.Result!.Storylet.Id);
        Assert.True(row.Salience > 0m);
    }

    [Fact]
    public void ABranchAct_IsEligibleWithNoThemeIgnited_AndTheNoticeIsItsOwnGate()
    {
        // D-592: discovery requires an observed wife–other-man interaction; without one, noticing is ineligible even
        // when husband and wife are together.
        var ungrounded = Select([Load("discovery.someone-notices")], familyIgnited: false, prerequisite: null);
        Assert.False(ungrounded.Report.Candidates.Single().Eligible);

        // With an observed interaction and NO theme ignited, the notice is selectable on its own state.
        var outcome = Select([Load("discovery.someone-notices")], familyIgnited: false, prerequisite: "observed-interaction");
        var row = outcome.Report.Candidates.Single();
        Assert.True(row.Eligible, "discovery.someone-notices failed " + string.Join(",", row.Failed));
        Assert.Equal("discovery.someone-notices", outcome.Result!.Storylet.Id);

        // The second branch act still needs the first (or evidence) in addition to the observed interaction.
        var later = Select([Load("discovery.the-question")], familyIgnited: false, prerequisite: "observed-interaction");
        Assert.False(later.Report.Candidates.Single().Eligible);
    }

    [Fact]
    public void WithoutTheChainPrerequisite_TheLaterActIsIneligible()
    {
        // The chain is the committed facts, not a stage index: the second act of each family needs the first.
        foreach (var entryId in new[]
        {
            "brief.return-composed", "reawaken.detail-remembered", "facade.almost-seen",
        })
        {
            var act = Load(entryId);
            var outcome = Select([act], familyIgnited: true, prerequisite: null, tagFamily: ThemeArc.FamiliesOf(act.Payload)[0]);
            var row = outcome.Report.Candidates.Single();
            Assert.False(row.Eligible);
            Assert.Contains("preconditions", row.Failed);
        }
    }

    [Fact]
    public void ALiveThemeReservation_TakesTheBeatForTheFamilyAct_AndCommitsItsMilestone()
    {
        // The reservation is what makes the act ACT rather than merely be eligible: with the theme live as the dominant
        // slot, the window is armed from the ignition beat and the act is the beat. The family's spark is in the pool so
        // the ignition pass has a candidate and the beat journals a reservation decision at all.
        var act = Load("reawaken.attention-lands");
        var spark = Load("theme.wife-reawakening.spark");
        var ordinary = Load("wife.socialize");

        var outcome = Select(
            [act, spark, ordinary],
            familyIgnited: true,
            prerequisite: null,
            tagFamily: WifeReawakening,
            liveTheme: WifeReawakening,
            ignitedStep: 1,
            step: 4);

        Assert.Equal("reawaken.attention-lands", outcome.Result!.Storylet.Id);
        Assert.Equal(ThemeReservationDecision.Honoured, outcome.Result.Ignition!.Reservation!.Decision);
        // D-180 (2026-12-04, operator: "go with recommended"): the reservation reserves the ACT SLOT, not the beat. The
        // theme's act is the reserved, drawable act; the ordinary non-act candidate stays eligible, so the theme's
        // window cannot silence the encounter's cast.
        var ordinaryRow = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "wife.socialize");
        Assert.True(ordinaryRow.Eligible);
        Assert.DoesNotContain(ThemeArc.ReservedFailure(WifeReawakening), ordinaryRow.Failed);

        // The family's arc milestone commits with the act — Awakening is the affair arc's first flirt.
        Assert.Contains(
            outcome.Result.IgnitionEffects!,
            effect => effect.Contains("milestone('arc.affair', 'first-flirt')", StringComparison.Ordinal));
    }

    private static StoryletEntry Load(string entryId)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", entryId + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 1, Assert.IsType<Storylet>(payload));
    }

    private static SelectionOutcome Select(
        IReadOnlyList<StoryletEntry> storylets,
        bool familyIgnited,
        string? prerequisite,
        string? tagFamily = null,
        string? liveTheme = null,
        int ignitedStep = 1,
        int step = 2)
    {
        var agents = new List<AgentRuntime>
        {
            Seed(DramaFixtures.Agent(Wife, "wife", arousal: 40m), 60m),
            Seed(DramaFixtures.Agent(Other, "other", arousal: 40m), 60m),
            Seed(DramaFixtures.Agent(Husband, "husband"), 60m),
        };
        var dyad = new DyadRuntime(
            Wife,
            Other,
            null,
            new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                ["trust"] = 40m,
                ["attraction"] = 40m,
                ["concealment"] = 30m,
                ["opportunity"] = 50m,
            });

        var facts = new List<Fact>();
        if (familyIgnited)
        {
            var family = liveTheme ?? tagFamily ?? ThemeArc.FamiliesOf(storylets[0].Payload)[0];
            facts.Add(DramaFixtures.MakeFact(
                "t1",
                "theme-ignited",
                args:
                [
                    ("theme", (object)family),
                    ("slot", (object)"dominant"),
                    ("class", (object)"scene-transforming"),
                    ("step", (object)1m),
                ]));
        }

        if (prerequisite is not null)
        {
            facts.Add(DramaFixtures.MakeFact("p1", prerequisite, args: PrerequisiteArgs(prerequisite)));
        }

        var state = DramaFixtures.State(agents: agents, dyads: [dyad], facts: facts, stepIndex: step);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, storylets, view);
        var themes = liveTheme is null
            ? null
            : ThemeState.None with
            {
                Live =
                [
                    new LiveTheme(liveTheme, ThemeSlot.Dominant, "scene-transforming", ignitedStep, "ignited", ignitedStep),
                ],
            };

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
            step,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            new SceneSelectionContext(IsOpen: false, PairTogether: true, GapActive: false),
            Affair: null,
            Themes: themes));
    }

    /// <summary>The args a prerequisite fact carries: every prerequisite here names the pair or the husband who noticed.</summary>
    private static (string Key, object Value)[] PrerequisiteArgs(string factTypeId)
        => factTypeId switch
        {
            "admired-detail" => [("a", (object)Other), ("b", (object)Wife)],
            "displayed" =>
            [
                ("a", (object)Wife), ("b", (object)Other), ("what", (object)"facade.under-cover"),
                ("deniability", (object)"deniable"), ("aim", (object)"incidental"),
            ],
            "near-discovery" => [("a", (object)Husband), ("b", (object)Wife), ("how", (object)"heard")],
            "observed-interaction" =>
            [
                ("a", (object)Husband), ("b", (object)Wife), ("c", (object)Other),
                ("how", (object)"saw"), ("source", (object)"f1:1"), ("kind", (object)"courted"),
            ],
            "noticed" or "evidence-found" => [("a", (object)Husband), ("b", (object)Wife)],
            "lying-to-husband" => [("a", (object)Wife), ("b", (object)Husband)],
            _ => [("a", (object)Wife), ("b", (object)Other)],
        };

    /// <summary>Every seed dimension the acts' intention/interest read, so the fixture agent is total over them.</summary>
    private static AgentRuntime Seed(AgentRuntime agent, decimal value)
    {
        var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal);
        foreach (var path in new[]
        {
            "affect.thrill", "affect.jealousy", "affect.tension", "affect.intoxication", "need.novelty",
            "need.validation", "need.sexual",
            // Read by the Awakening family's spark (the reservation test puts it in the pool), and by the other families'
            // halves that the ignition pass evaluates even when their spark is not in the pool.
            "disposition.guiltProneness", "disposition.standards", "need.climax", "need.attentionDeficit",
            "sex.oralSkill", "sex.sexualConfidence", "disposition.attentiveness", "disposition.perceptiveness",
            "drive.pursuit", "disposition.receptivity",
        })
        {
            dims[path] = value;
        }

        return agent with { Dims = dims };
    }
}
