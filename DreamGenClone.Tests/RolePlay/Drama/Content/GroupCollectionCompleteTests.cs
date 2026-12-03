using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// STEP 8 â€” GROUP SCENES (3+ participants) and THE COLLECTION, complete (2026-11-23, THEME-MODEL Â§2 theme 9, Â§4).
/// <para>
/// <b>The claim under test.</b> A group scene is a SCENE SHAPE, not a theme: a beat may declare three principals, and the
/// structural half follows â€” every participant is named and rendered, each participant's boundaries are stated, every
/// participant PAIR the beat stages is its own, the per-pair checks still work, and the commit journals who was present.
/// The Collection is the opposite shape: two lovers in two separate situations, never a group. The husband's place in a
/// group is decided by his own numbers â€” participant, excluded observer, or absent â€” never by a theme id.
/// </para>
/// </summary>
public sealed class GroupCollectionCompleteTests
{
    private const string Wife = "becky";
    private const string Husband = "ken";
    private const string Dean = "dean";
    private const string Theo = "theo";
    private const string LivingRoom = "living-room";
    private const string Kitchen = "kitchen";
    private const string PartyScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";

    // â”€â”€ level proof (a): a three-principal beat renders all three and its contract names all three â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public void LevelProofA_AThreePrincipalBeatRendersAllThree_AndItsContractNamesAllThree()
    {
        var storylet = Payload<Storylet>("Storylet", "group.takes-two");
        Assert.True(storylet.GroupScene);
        Assert.Equal(["wife", "other", "other2"], GroupSceneRules.Participants(storylet));

        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Dean,
            ["other2"] = Theo,
            ["husband"] = Husband,
        };
        var names = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [Wife] = "Becky",
            [Dean] = "Dean",
            [Theo] = "Theo",
            [Husband] = "Ken",
        };
        var controls = new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
        {
            [Wife] = AgentControl.Engine,
            [Dean] = AgentControl.Engine,
            [Theo] = AgentControl.Engine,
            [Husband] = AgentControl.Operator,
        };
        var rules = PackBoundaryRules();
        var contracts = ContractBuilder.Build(new ContractRequest(
            new StoryletEntry("group.takes-two", 1, storylet),
            bindings,
            [],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            4,
            rules.Select(rule => rule.Id).ToList(),
            controls,
            names,
            BoundaryRules: rules));

        // ALL THREE participants have a rendering position: the beat is not a pair with a bystander.
        Assert.Equal(3, contracts.Positions.Count);
        Assert.Equal(
            [Wife, Dean, Theo],
            contracts.Positions.Select(position => position.AgentId).ToArray());

        // The scene render uses the FIRST position's contract (the orchestrator's one-writer rule), so that contract must
        // carry the group: every participant named, every participant's boundaries, every staged pair.
        var sceneContract = contracts.Positions[0].Contract;
        Assert.NotNull(sceneContract.Participants);
        Assert.Equal([Wife, Dean, Theo], sceneContract.Participants!.ToArray());
        Assert.Contains(
            sceneContract.MustInclude,
            clause => clause.Contains("Becky", StringComparison.Ordinal)
                && clause.Contains("Dean", StringComparison.Ordinal)
                && clause.Contains("Theo", StringComparison.Ordinal)
                && clause.Contains("bystander", StringComparison.Ordinal));

        // The per-pair acts: the beat's own two intimacy-steps (wife+other, wife+other2) become two pair clauses.
        Assert.NotNull(sceneContract.PairClauses);
        Assert.Equal(2, sceneContract.PairClauses!.Count);
        Assert.Contains(
            sceneContract.PairClauses,
            clause => clause.Contains("Becky", StringComparison.Ordinal)
                && clause.Contains("Dean", StringComparison.Ordinal));
        Assert.Contains(
            sceneContract.PairClauses,
            clause => clause.Contains("Becky", StringComparison.Ordinal)
                && clause.Contains("Theo", StringComparison.Ordinal));

        // Each participant's boundaries are stated FOR THAT PERSON: the two men carry the same-sex limit (projected as
        // binding them as to each other), and the wife gets an explicit "no separate limit" line rather than silence.
        Assert.NotNull(sceneContract.ParticipantBoundaries);
        Assert.Equal(3, sceneContract.ParticipantBoundaries!.Count);
        Assert.Contains(sceneContract.ParticipantBoundaries, line => line.StartsWith("Becky:", StringComparison.Ordinal));
        Assert.Contains(
            sceneContract.ParticipantBoundaries,
            line => line.StartsWith("Dean:", StringComparison.Ordinal)
                && line.Contains("between two men", StringComparison.Ordinal));
        Assert.Contains(
            sceneContract.ParticipantBoundaries,
            line => line.StartsWith("Theo:", StringComparison.Ordinal)
                && line.Contains("between two men", StringComparison.Ordinal));

        // The rendered contract the writer reads carries all of it.
        var rendered = ContractBuilder.Render(sceneContract);
        Assert.Contains("Becky", rendered, StringComparison.Ordinal);
        Assert.Contains("Dean", rendered, StringComparison.Ordinal);
        Assert.Contains("Theo", rendered, StringComparison.Ordinal);
        Assert.Contains("Each person's limits", rendered, StringComparison.Ordinal);

        // EVERY position of the beat carries the group clause (each participant is told the room), and the excluded
        // non-participant form has no group fields at all (asserted in level proof (d)).
        Assert.All(
            contracts.Positions,
            position => Assert.Contains(
                position.Contract.MustInclude,
                clause => clause.Contains("bystander", StringComparison.Ordinal)));
    }

    // â”€â”€ level proof (b): ineligible with one other man, eligible with two â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public void LevelProofB_TheGroupActsAreIneligibleWithOneOtherMan_AndEligibleWithTwo()
    {
        var act = Act("group.takes-two");

        // ONE other man: the beat declares `other` and `other2`, so the binder cannot fill the second pool slot and the
        // candidate fails by name. This is the engine's existing distinctness rule, not a group-specific gate.
        var one = TrySelect(
            act,
            [
                AgentThen(Wife, "wife", LivingRoom),
                AgentThen(Husband, "husband", Kitchen),
                AgentThen(Dean, "other", LivingRoom),
            ],
            ThemeLive("stag-vixen"));
        Assert.Null(one.Result);
        Assert.Contains(
            one.Report.Candidates.SelectMany(candidate => candidate.Failed),
            failure => failure.Contains("other2", StringComparison.Ordinal));

        // TWO other men, both in her room, the husband NOT in it: the act is eligible and binds all three principals.
        var two = TrySelect(
            act,
            [
                AgentThen(Wife, "wife", LivingRoom),
                AgentThen(Husband, "husband", Kitchen),
                AgentThen(Dean, "other", LivingRoom),
                AgentThen(Theo, "other2", LivingRoom),
            ],
            ThemeLive("stag-vixen"));
        Assert.NotNull(two.Result);
        Assert.Equal(Wife, two.Result!.Bindings["wife"]);
        Assert.Equal(Dean, two.Result.Bindings["other"]);
        Assert.Equal(Theo, two.Result.Bindings["other2"]);
        Assert.Equal(Husband, two.Result.Bindings["husband"]);

        // Every core group act has the same two-suitors requirement: all declare `other2` and the co-presence gate.
        foreach (var id in new[]
                 {
                     "group.gathers-them", "group.directs-them", "group.between-them", "group.watches-them",
                     "group.after",
                 })
        {
            var payload = Act(id);
            Assert.True(payload.GroupScene, id + " is not declared as a group scene");
            Assert.Contains("other2", payload.Preconditions, StringComparison.Ordinal);
            Assert.Contains(
                payload.Roles,
                role => string.Equals(role.Name, "other2", StringComparison.Ordinal) && role.Renders);
        }
    }

    // â”€â”€ level proof (c): the same-sex boundary makes the two-men act ineligible when the rule applies â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public void LevelProofC_TheSameSexBoundaryMakesTheWatchingActIneligible_WhenTheRuleApplies()
    {
        var act = Act("group.watches-them");

        // The act stages contact between the two men, so it carries the boundary rules' OWN tags. That is what makes the
        // existing selection-time tag filter the gate: no new CEL predicate, no new boundary machinery.
        Assert.Contains("same-sex", act.Tags);
        Assert.Contains("gay", act.Tags);
        Assert.Contains(
            "fact('intimacy-step', {a: other, b: other2",
            string.Join(" ", act.Effects),
            StringComparison.Ordinal);

        var agents = new[]
        {
            AgentThen(Wife, "wife", LivingRoom),
            AgentThen(Husband, "husband", Kitchen),
            AgentThen(Dean, "other", LivingRoom),
            AgentThen(Theo, "other2", LivingRoom),
        };

        // WITH the shipped no-same-sex rule in force: ineligible, and the named failure is a boundary rule's id. Both
        // shipped rules are global tag rules and the act carries both tags, so either may be the one that fires first
        // (the deal-breaker's tag is `gay`, the no-same-sex rule's is `same-sex`); the test then narrows the rule set to
        // name the no-same-sex rule exactly.
        var rules = PackBoundaryRules();
        var blocked = TrySelect(
            act,
            agents,
            ThemeLiveAnd("stag-vixen", ("intimacy-step", [("a", Wife), ("b", Dean), ("code", "group-2a")])),
            rules);
        Assert.Null(blocked.Result);
        Assert.Contains(
            blocked.Report.Candidates.SelectMany(candidate => candidate.Failed),
            failure => failure.StartsWith("boundary:", StringComparison.Ordinal));
        Assert.Contains(
            blocked.Report.Candidates.SelectMany(candidate => candidate.Failed),
            failure => string.Equals(failure, "boundary:boundary.no-same-sex", StringComparison.Ordinal)
                || string.Equals(failure, "boundary:boundary.deal-breaker.gay", StringComparison.Ordinal));

        // The no-same-sex rule ALONE is enough to refuse it, by that rule's name: the boundary, not a dead gate.
        var noSameSexOnly = rules
            .Where(rule => string.Equals(rule.Id, "boundary.no-same-sex", StringComparison.Ordinal))
            .ToList();
        Assert.Single(noSameSexOnly);
        var named = TrySelect(
            act,
            agents,
            ThemeLiveAnd("stag-vixen", ("intimacy-step", [("a", Wife), ("b", Dean), ("code", "group-2a")])),
            noSameSexOnly);
        Assert.Null(named.Result);
        Assert.Contains(
            named.Report.Candidates.SelectMany(candidate => candidate.Failed),
            failure => string.Equals(failure, "boundary:boundary.no-same-sex", StringComparison.Ordinal));

        // WITHOUT the rule: the same state and the same cast are eligible, so the ineligibility is the boundary's and not
        // a dead gate. (The act would also need an intimacy-step already committed; the fixture carries one.)
        var allowed = TrySelect(
            act,
            agents,
            ThemeLiveAnd("stag-vixen", ("intimacy-step", [("a", Wife), ("b", Dean), ("code", "group-2a")])),
            id: "group.watches-them");
        Assert.NotNull(allowed.Result);
        Assert.Equal("group.watches-them", allowed.Result!.Storylet.Id);

        // The other group acts are NOT blocked by the rule: they stage no contact between the men.
        var takesTwo = TrySelect(
            Act("group.takes-two"),
            agents,
            ThemeLive("stag-vixen"),
            rules);
        Assert.NotNull(takesTwo.Result);
    }

    // â”€â”€ level proof (d): the husband is a participant, an excluded observer, or absent â€” by state â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public void LevelProofD_TheHusbandCanBeAParticipantAnExcludedObserverOrAbsent_ByState()
    {
        // PARTICIPANT (Stag): his compersion and encouragement beat his humiliation. `group.husband-joins` binds him as
        // one of the three principals â€” the wife + other + husband group.
        var joins = Act("group.husband-joins");
        Assert.Equal(["wife", "other", "husband"], GroupSceneRules.Participants(joins));
        Assert.Contains(
            joins.Roles,
            role => string.Equals(role.Name, "husband", StringComparison.Ordinal) && role.Renders);

        var stag = StageState(compersion: 70m, encouragement: 50m, humiliation: 20m, husbandLocation: LivingRoom);
        Assert.True(Evaluate(joins.Preconditions, stag, Bindings()), "the stag state must make him a participant");
        var cuckoldNumbers = StageState(compersion: 20m, encouragement: 10m, humiliation: 80m, husbandLocation: LivingRoom);
        Assert.False(
            Evaluate(joins.Preconditions, cuckoldNumbers, Bindings()),
            "a humiliated husband must not be the joining participant");

        // EXCLUDED OBSERVER (Cuckold): his humiliation is at or above his compersion and he is present but NOT in the
        // room. The act writes the exclusion, and he is not one of the room's three.
        var waits = Act("group.husband-waits");
        Assert.Equal(["wife", "other", "other2"], GroupSceneRules.Participants(waits));
        Assert.DoesNotContain("husband", GroupSceneRules.Participants(waits));
        var excluded = StageState(compersion: 20m, encouragement: 10m, humiliation: 60m, husbandLocation: Kitchen);
        Assert.True(Evaluate(waits.Preconditions, excluded, Bindings()), "the cuckold state must make him excluded");
        Assert.Contains(
            waits.Effects,
            effect => effect.Contains("fact('excluded'", StringComparison.Ordinal));
        var roomOfThree = StageState(compersion: 20m, encouragement: 10m, humiliation: 60m, husbandLocation: LivingRoom);
        Assert.False(
            Evaluate(waits.Preconditions, roomOfThree, Bindings()),
            "the exclusion needs him OUT of the room");
        var compersive = StageState(compersion: 80m, encouragement: 50m, humiliation: 10m, husbandLocation: Kitchen);
        Assert.False(
            Evaluate(waits.Preconditions, compersive, Bindings()),
            "a compersive husband is not the excluded one");

        // ABSENT: the five core acts require only that he is NOT in the room, so they play whether he is elsewhere in the
        // house or off stage. The husband is a bound NON-RENDERING role there: he is not a participant.
        foreach (var id in new[]
                 {
                     "group.takes-two", "group.directs-them", "group.between-them", "group.watches-them", "group.after",
                 })
        {
            var payload = Act(id);
            Assert.Contains("not together(husband, wife)", payload.Preconditions, StringComparison.Ordinal);
            Assert.Contains(
                payload.Roles,
                role => string.Equals(role.Name, "husband", StringComparison.Ordinal) && !role.Renders);
        }

        var absent = StageState(compersion: 50m, encouragement: 50m, humiliation: 0m, husbandLocation: Kitchen);
        Assert.True(Evaluate(Act("group.takes-two").Preconditions, absent, Bindings()));

        // The contract's participant list is what the journal records: for the absent form it is the three in the room,
        // never the husband.
        var contracts = ContractBuilder.Build(new ContractRequest(
            new StoryletEntry("group.takes-two", 1, Act("group.takes-two")),
            RoleBindings(),
            [],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            4,
            [],
            Controls(),
            Names()));
        Assert.Equal([Wife, Dean, Theo], contracts.Positions[0].Contract.Participants!.ToArray());

        // The excluded form names the three in the room too (the husband's own position is the hall), and his position
        // carries no group clause: he is not told the room's three are together as if he were in it.
        var excludedEntry = ContractBuilder.Build(new ContractRequest(
            new StoryletEntry("group.husband-waits", 1, waits),
            RoleBindings(),
            [],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            4,
            [],
            ControlsWithHusband(),
            Names()));
        Assert.Equal([Wife, Dean, Theo], excludedEntry.Positions[0].Contract.Participants!.ToArray());
        var husbandPosition = excludedEntry.Positions.Single(position => position.AgentId == Husband);
        Assert.Null(husbandPosition.Contract.Participants);
        Assert.Null(husbandPosition.Contract.PairClauses);
        Assert.DoesNotContain(
            husbandPosition.Contract.MustInclude,
            clause => clause.Contains("none of them is a bystander", StringComparison.Ordinal));
    }

    // â”€â”€ level proof (e): the collection works without any group scene â€” two men, separate beats â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public void LevelProofE_CollectionActsWorkWithoutAnyGroupScene_TwoMenSeparateBeats()
    {
        var collection = CollectionActs();
        // EROTIC-ARC PHASE 3 (2026-12-02): the two collection pivots' four register rows are collection acts too — the
        // same shape (two lovers, separate beats, no group scene), the same committed facts.
        Assert.Equal(10, collection.Count);

        foreach (var entry in collection)
        {
            // NO collection act is a group scene: no group declaration, no group fact, no more than ONE other man
            // rendered, and every act carries the four group prohibitions.
            Assert.False(GroupSceneRules.IsDeclared(entry.Payload), entry.Id + " declares a group scene");
            Assert.Empty(GroupSceneRules.Participants(entry.Payload));
            Assert.DoesNotContain(
                "group-act",
                entry.Payload.Effects.SelectMany(FactTypes).ToList());
            Assert.True(
                entry.Payload.Roles.Count(role => role.Renders && DramaRoles.IsOtherMan(role.Name)) <= 1,
                entry.Id + " renders both other men");
            foreach (var clause in GroupProhibitions)
            {
                Assert.Contains(clause, entry.Payload.Contract.MustNot);
            }
        }

        // She sees one then arranges the other: ONE man in the room, the second on stage and elsewhere. It is eligible
        // with the exact state that makes a group act ineligible (the two men are apart).
        var sees = TrySelect(
            Act("collect.sees-one-then-the-other"),
            [
                AgentThen(Wife, "wife", LivingRoom),
                AgentThen(Husband, "husband", Kitchen),
                AgentThen(Dean, "other", LivingRoom),
                AgentThen(Theo, "other2", Kitchen),
            ],
            ThemeLiveAnd(
                "collection",
                ("lovers-before", [("a", Wife), ("b", Dean)])),
            id: "collect.sees-one-then-the-other");
        Assert.NotNull(sees.Result);
        Assert.Equal("collect.sees-one-then-the-other", sees.Result!.Storylet.Id);
        // The same state makes the group act ineligible: the second man is not in her room.
        var group = TrySelect(
            Act("group.takes-two"),
            [
                AgentThen(Wife, "wife", LivingRoom),
                AgentThen(Husband, "husband", Kitchen),
                AgentThen(Dean, "other", LivingRoom),
                AgentThen(Theo, "other2", Kitchen),
            ],
            ThemeLive("stag-vixen"));
        Assert.Null(group.Result);

        // The near-meet is the one beat where both men are NEAR: both on stage, only one with her.
        var nearMeet = Act("collect.near-meet");
        Assert.Contains("not together(other, other2)", nearMeet.Preconditions, StringComparison.Ordinal);
        Assert.Contains("not together(other2, wife)", nearMeet.Preconditions, StringComparison.Ordinal);
    }

    // â”€â”€ level proof (f): the collection spark needs two suitors â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public void LevelProofF_TheCollectionSparkNeedsTwoSuitors()
    {
        var spark = Act("theme.collection.spark");
        var formula = SparkFormulas.For("collection");
        Assert.True(formula.ReadsOther);
        Assert.True(formula.ReadsSecondOther);

        // SPARK PRESENCE FIX (2026-11-24, changed expectation): the spark's precondition is the LOVER-ESTABLISHED history
        // gate only. The second man is required by the formula (ReadsSecondOther makes one suitor a zero) and by the
        // acts/capability gate, not by a presence clause; the collection's presence is the act's business.
        Assert.DoesNotContain("present(other2)", spark.Preconditions, StringComparison.Ordinal);
        Assert.Contains("lovers-before", spark.Preconditions, StringComparison.Ordinal);
        var state = CollectionView();
        Assert.True(Evaluate(spark.Preconditions, state, BindingsWithSecondMan()));
        var noHistory = new FakeCelState();
        CopyInto(state, noHistory);
        foreach (var dimension in AgentDimensions)
        {
            foreach (var agent in new[] { Wife, Husband, Dean, Theo })
            {
                noHistory.SetAgentDimension(agent, dimension, 50m);
            }
        }

        Assert.False(
            Evaluate(spark.Preconditions, noHistory, BindingsWithSecondMan()),
            "the collection needs a lover already established");

        // With two suitors bound the probability is positive and the real ignition pass catches it on a real roll.
        var two = SparkCandidateOf(spark, Theo);
        var caught = FirstIgnition(two, CollectionView());
        Assert.Equal("collection", caught.Report.IgnitedTheme);
        Assert.True(caught.Report.Sparks[0].Probability > 0m);

        // With ONE suitor the formula scores 0 on every beat: a collection of one is not a collection.
        var one = SparkCandidateOf(spark, other2: null);
        for (var beat = 1; beat <= 60; beat++)
        {
            var plan = ThemeIgnition.Plan(
                [one],
                ThemeState.None,
                CollectionView(),
                sceneOpen: false,
                Weights("collection"),
                beat,
                11UL);
            Assert.Equal(0m, plan.Report.Sparks[0].Probability);
            Assert.Null(plan.Report.IgnitedTheme);
        }

        // Discovery applies to the collection (the husband can catch her juggling) as the BRANCH, not as a second live
        // theme; the collection is NOT competition (neither chosen vs both taken) — the pair is named incompatible.
        // THEME-MODEL MIGRATION (2026-11-24, changed expectation): `collection|public-discovery` is no longer allowlisted,
        // because public-discovery is not a theme and can never hold a slot.
        Assert.False(ThemeIgnition.Compatible("collection", "public-discovery"));
        Assert.False(ThemeIgnition.Compatible("competition", "collection"));
        Assert.Contains("collection|competition", ThemeIgnition.IncompatibleTable());
    }

    // â”€â”€ the act tables â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public void TheActTables_GroupAndCollection_EachActHasItsOwnFactAndAConsumerOutsideItsWriter()
    {
        var group = GroupActs();
        var collection = CollectionActs();

        // The group family: the five named acts (she takes two, she directs them, she is between them, she watches
        // them, the after) plus the gather that makes the group reachable, the husband's two state modes and — EROTIC-ARC
        // PHASE 3 (2026-12-02) — the six opposed register rows of the three group pivots (directs-them.dominant/yielding,
        // takes-two.bold/swept, gathers-them.hungry/hesitant).
        Assert.Equal(14, group.Count);
        string[] core =
        [
            "group.takes-two", "group.directs-them", "group.between-them", "group.watches-them", "group.after",
        ];
        foreach (var id in core)
        {
            Assert.Contains(group, entry => entry.Id == id);
        }

        Assert.Contains(group, entry => entry.Id == "group.gathers-them");
        Assert.Contains(group, entry => entry.Id == "group.husband-joins");
        Assert.Contains(group, entry => entry.Id == "group.husband-waits");

        // Each act writes a fact of its own, and every fact has a consumer outside its writer.
        foreach (var entry in group)
        {
            var written = entry.Payload.Effects.SelectMany(FactTypes).ToList();
            Assert.Contains("group-act", written);
            var others = group.Where(other => other.Id != entry.Id).ToList()
                .Concat(collection)
                .ToList();
            Assert.Contains(
                others,
                other => written.Any(fact => other.Payload.Preconditions.Contains($"fact('{fact}'", StringComparison.Ordinal)));
        }

        // The five named acts have distinct `what` values, so the journal (and the once-per-session guard) can tell them.
        var whats = core
            .Select(id => Act(id).Effects.Single(effect => effect.Contains("fact('group-act'", StringComparison.Ordinal)))
            .ToList();
        Assert.Equal(core.Length, whats.Distinct(StringComparer.Ordinal).Count());

        // The collection family: six acts, each with its own record, and the chain facts are read outside their writer.
        // EROTIC-ARC PHASE 3 (2026-12-02) adds the four opposed register rows of the two collection pivots
        // (keeps-them-apart.practised/guilty, plays-them.cruel/playful), so it is ten.
        Assert.Equal(10, collection.Count);
        Assert.Contains(collection, entry => entry.Id == "collect.sees-one-then-the-other");
        Assert.Contains(collection, entry => entry.Id == "collect.keeps-them-apart");
        Assert.Contains(collection, entry => entry.Id == "collect.one-finds-out");
        Assert.Contains(collection, entry => entry.Id == "collect.plays-them");
        Assert.Contains(collection, entry => entry.Id == "collect.favourite");
        Assert.Contains(collection, entry => entry.Id == "collect.near-meet");

        Assert.Contains(
            "collection-step",
            Act("collect.sees-one-then-the-other").Effects.SelectMany(FactTypes).ToList());
        Assert.Contains("kept-apart", Act("collect.keeps-them-apart").Effects.SelectMany(FactTypes).ToList());
        Assert.Contains("found-out", Act("collect.one-finds-out").Effects.SelectMany(FactTypes).ToList());
        Assert.Contains("favourite", Act("collect.favourite").Effects.SelectMany(FactTypes).ToList());
        Assert.Contains("near-meet", Act("collect.near-meet").Effects.SelectMany(FactTypes).ToList());
        Assert.Contains("played", Act("collect.plays-them").Effects.SelectMany(FactTypes).ToList());

        // Consumers outside the writer: near-meet reads kept-apart; playing reads the finding out and the favourite or
        // the near-meet; the calm keeping-apart is over once she has played them.
        Assert.Contains("fact('kept-apart'", Act("collect.near-meet").Preconditions, StringComparison.Ordinal);
        Assert.Contains("fact('found-out'", Act("collect.plays-them").Preconditions, StringComparison.Ordinal);
        Assert.Contains("fact('favourite'", Act("collect.plays-them").Preconditions, StringComparison.Ordinal);
        Assert.Contains("fact('near-meet'", Act("collect.plays-them").Preconditions, StringComparison.Ordinal);
        Assert.Contains("not exists(fact('played'", Act("collect.keeps-them-apart").Preconditions, StringComparison.Ordinal);

        // No act of either family reads a place, an hour, an arena or another act's sequence position.
        foreach (var entry in group.Concat(collection))
        {
            Assert.Null(entry.Payload.Location);
            Assert.Null(entry.Payload.Relocation);
            Assert.Null(entry.Payload.Arena);
            Assert.DoesNotContain("world.clock", entry.Payload.Preconditions, StringComparison.Ordinal);
            Assert.DoesNotContain("theme-step", entry.Payload.Preconditions, StringComparison.Ordinal);
        }
    }

    // ── EROTIC-ARC PHASE 3: the group and collection pivots' opposed registers ─────────────────────────────────────

    /// <summary>
    /// The group and collection pivots' register rows are ALTERNATIVES for the same moment, not a ladder. Each register
    /// row is its base act's whole beat — the exact same precondition (so the same presence, the same
    /// three-in-the-room requirement and the D-044 acceptance gate wherever the base carries them), the same committed
    /// fact(s), the same roles/group shape and participants, the same tags — with its own interest and one state delta.
    /// Because the committed fact is the base's, the base's existence guard spends the whole pivot once any of the rows
    /// has fired, and every downstream read is unchanged.
    /// </summary>
    [Fact]
    public void TheGroupAndCollectionPivots_HaveOpposedRegistersThatAreAlternativesForTheSameMoment()
    {
        foreach (var (pivot, registers) in new[]
                 {
                     ("group.directs-them", new[] { "dominant", "yielding" }),
                     ("group.takes-two", new[] { "bold", "swept" }),
                     ("group.gathers-them", new[] { "hungry", "hesitant" }),
                     ("collect.keeps-them-apart", new[] { "practised", "guilty" }),
                     ("collect.plays-them", new[] { "cruel", "playful" }),
                 })
        {
            var baseAct = Act(pivot);
            var baseFacts = baseAct.Effects
                .Where(effect => effect.Contains("fact(", StringComparison.Ordinal))
                .ToList();
            Assert.NotEmpty(baseFacts);

            foreach (var register in registers)
            {
                var id = pivot + "." + register;
                Assert.True(
                    File.Exists(Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md")),
                    $"no register row '{id}'.");
                var payload = Act(id);

                // Same moment: the base's ENTIRE precondition — presence, three-in-the-room, the D-044 acceptance gate
                // wherever the base carries it, and the committed `what` — is unchanged on the register row.
                Assert.Equal(baseAct.Preconditions, payload.Preconditions);

                // Same committed fact(s): every fact the base writes, the register writes too, so the base's existence
                // guard spends the whole pivot and every downstream read is the same. One register state delta is added.
                foreach (var fact in baseFacts)
                {
                    Assert.Contains(fact, payload.Effects);
                }

                Assert.Equal(baseAct.Effects.Count + 1, payload.Effects.Count);

                // Same act shape and family tags; the group declaration and its participants are the base's.
                Assert.Equal(baseAct.Tags, payload.Tags);
                Assert.Equal(baseAct.GroupScene, payload.GroupScene);
                Assert.Equal(baseAct.GroupParticipants ?? [], payload.GroupParticipants ?? []);

                // The register is priced on its own dims and named in the contract, so the page shows HOW she does it.
                Assert.NotEqual(baseAct.Interest, payload.Interest);
                Assert.Contains(
                    "The register is " + register + ": ",
                    string.Join(" ", payload.Contract.MustInclude),
                    StringComparison.Ordinal);
            }
        }
    }

    // â”€â”€ the group encounter is ONE scene, not one per pair â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public void TheGroupSceneBoundary_OpensOneEncounterForTheGroup_NotOnePerPair()
    {
        var locations = new SortedDictionary<string, string?>(StringComparer.Ordinal)
        {
            [Wife] = LivingRoom,
            [Dean] = LivingRoom,
            [Theo] = LivingRoom,
            [Husband] = Kitchen,
        };
        var stepFacts = new List<Fact>
        {
            DramaFixtures.MakeFact("g1", "group-scene", 300, ("a", Wife), ("b", Dean), ("c", Theo)),
            DramaFixtures.MakeFact("i1", "intimacy-step", 300, ("a", Wife), ("b", Dean), ("code", "group-2a")),
            DramaFixtures.MakeFact("i2", "intimacy-step", 300, ("a", Wife), ("b", Theo), ("code", "group-2b")),
        };

        var first = SceneBoundary.Apply(new SceneBoundaryRequest(
            [],
            stepFacts,
            locations,
            [],
            RoleBindings(),
            SatietyExpression: null,
            SatietyView: null,
            EndsEncounter: false,
            StepIndex: 5,
            ClockMinute: 300,
            NextFactId: DramaFixtures.FactIds(),
            SceneLocationId: LivingRoom));

        // ONE open for the whole group, carrying the third participant; the two per-pair intimacy-steps are stamped with
        // that one scene, so a group night is not two encounters.
        var opens = first.NewFacts.Where(fact => fact.FactTypeId == "scene-open").ToList();
        var open = Assert.Single(opens);
        Assert.Equal(1m, open.Args["scene"]);
        Assert.Equal(Theo, open.Args["c"]);
        Assert.All(
            first.StepFacts.Where(fact => fact.FactTypeId == "intimacy-step"),
            fact => Assert.Equal(1m, fact.Args["scene"]));

        // The group encounter is open for BOTH pairs (the brief's pair read), and the second pair did not open its own.
        var committed = first.NewFacts.Concat(first.StepFacts).ToList();
        Assert.True(SceneBoundary.PairState(committed, Wife, Dean, 5).IsOpen);
        Assert.True(SceneBoundary.PairState(committed, Wife, Theo, 5).IsOpen);
        Assert.Equal(1, SceneBoundary.PairState(committed, Wife, Theo, 5).SceneNumber);

        // A second group beat is the SAME encounter: no second open.
        var second = SceneBoundary.Apply(new SceneBoundaryRequest(
            committed,
            [
                DramaFixtures.MakeFact("g2", "group-scene", 310, ("a", Wife), ("b", Dean), ("c", Theo)),
                DramaFixtures.MakeFact("i3", "intimacy-step", 310, ("a", Wife), ("b", Dean), ("code", "group-between-a")),
                DramaFixtures.MakeFact("i4", "intimacy-step", 310, ("a", Wife), ("b", Theo), ("code", "group-between-b")),
            ],
            locations,
            [],
            RoleBindings(),
            SatietyExpression: null,
            SatietyView: null,
            EndsEncounter: false,
            StepIndex: 6,
            ClockMinute: 310,
            NextFactId: DramaFixtures.FactIds(),
            SceneLocationId: LivingRoom));
        Assert.DoesNotContain(second.NewFacts, fact => fact.FactTypeId == "scene-open");
        Assert.All(
            second.StepFacts.Where(fact => fact.FactTypeId == "intimacy-step"),
            fact => Assert.Equal(1m, fact.Args["scene"]));

        // A pair-only beat INSIDE the open group encounter (a finish with one of the men, no group fact of its own) is
        // still the group's scene: it opens nothing and is stamped with the same number.
        var pairInside = SceneBoundary.Apply(new SceneBoundaryRequest(
            committed,
            [DramaFixtures.MakeFact("f1", "finish", 320, ("a", Wife), ("b", Dean), ("act", "intercourse"), ("place", "Inside Her"))],
            locations,
            [],
            RoleBindings(),
            SatietyExpression: null,
            SatietyView: null,
            EndsEncounter: false,
            StepIndex: 7,
            ClockMinute: 320,
            NextFactId: DramaFixtures.FactIds(),
            SceneLocationId: LivingRoom));
        Assert.DoesNotContain(pairInside.NewFacts, fact => fact.FactTypeId == "scene-open");
        var finish = Assert.Single(pairInside.StepFacts.Where(fact => fact.FactTypeId == "finish"));
        Assert.Equal(1m, finish.Args["scene"]);

        // A plain pair encounter is unchanged: no group fact, one pair open (the existing model).
        var pair = SceneBoundary.Apply(new SceneBoundaryRequest(
            [],
            [DramaFixtures.MakeFact("i5", "intimacy-step", 300, ("a", Wife), ("b", Dean), ("code", "2a"))],
            locations,
            [],
            RoleBindings(),
            SatietyExpression: null,
            SatietyView: null,
            EndsEncounter: false,
            StepIndex: 5,
            ClockMinute: 300,
            NextFactId: DramaFixtures.FactIds(),
            SceneLocationId: LivingRoom));
        var pairOpen = Assert.Single(pair.NewFacts.Where(fact => fact.FactTypeId == "scene-open"));
        Assert.False(pairOpen.Args.ContainsKey("c"));
    }

    // â”€â”€ helpers: the pack â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    // ── the commit journal: the group pass writes WHO WAS IN THE ROOM ───────────────────────────────────────────

    [Fact]
    public void TheGroupPass_JournalsWhoWasInTheRoom_AndNothingForANonGroupBeat()
    {
        var storylet = Act("group.takes-two");
        var plan = GroupPlan(RoleBindings(), LivingRoom);
        var state = DramaFixtures.State(
            agents:
            [
                AgentThen(Wife, "wife", LivingRoom),
                AgentThen(Dean, "other", LivingRoom),
                AgentThen(Theo, "other2", LivingRoom),
                AgentThen(Husband, "husband", Kitchen),
            ],
            stepIndex: 4);

        var pass = GroupPass.Apply(state, storylet, plan, [], DramaFixtures.FactIds());
        Assert.NotNull(pass);
        Assert.Equal("group-scene", pass!.Fact.FactTypeId);
        Assert.Equal(Wife, pass.Fact.Args["a"]);
        Assert.Equal(Dean, pass.Fact.Args["b"]);
        Assert.Equal(Theo, pass.Fact.Args["c"]);

        // A participant the beat declares but does NOT put in the room is not named: with the second man still in the
        // kitchen there are only two in the room, so the beat is not a group scene and nothing is written.
        var apart = DramaFixtures.State(
            agents:
            [
                AgentThen(Wife, "wife", LivingRoom),
                AgentThen(Dean, "other", LivingRoom),
                AgentThen(Theo, "other2", Kitchen),
                AgentThen(Husband, "husband", Kitchen),
            ],
            stepIndex: 4);
        Assert.Null(GroupPass.Apply(apart, storylet, plan, [], DramaFixtures.FactIds()));

        // An ordinary beat writes nothing, even with a group-shaped cast in one room.
        Assert.Null(GroupPass.Apply(state, Act("collect.sees-one-then-the-other"), plan, [], DramaFixtures.FactIds()));
    }

    private static StepPlan GroupPlan(IReadOnlyDictionary<string, string> bindings, string sceneLocation)
    {
        var sorted = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in bindings)
        {
            sorted[pair.Key] = pair.Value;
        }

        return new StepPlan(
            "step-group",
            4,
            240,
            300,
            "group.takes-two",
            1,
            sceneLocation,
            [],
            sorted,
            [],
            [],
            4,
            "tempo.steady",
            []);
    }

    private static Storylet Act(string id) => Payload<Storylet>("Storylet", id);

    private static IReadOnlyList<StoryletEntry> GroupActs()
        => Directory.EnumerateFiles(
                Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet"), "group.*.md")
            .Order(StringComparer.Ordinal)
            .Select(file => Entry(Path.GetFileNameWithoutExtension(file)))
            .ToList();

    private static IReadOnlyList<StoryletEntry> CollectionActs()
        => Directory.EnumerateFiles(
                Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet"), "collect.*.md")
            .Order(StringComparer.Ordinal)
            .Select(file => Entry(Path.GetFileNameWithoutExtension(file)))
            .ToList();

    private static StoryletEntry Entry(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 1, (Storylet)payload);
    }

    private static T Payload<T>(string kind, string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", kind, id + ".md")));
        return (T)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
    }

    /// <summary>The two boundary rules the shipped pack puts in force (both Global, both tag rules).</summary>
    private static IReadOnlyList<BoundaryRuleEntry> PackBoundaryRules()
    {
        var rules = new List<BoundaryRuleEntry>();
        foreach (var file in Directory.EnumerateFiles(
                     Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "BoundaryRule"), "*.md")
                     .Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = (BoundaryRule)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            rules.Add(new BoundaryRuleEntry(entry.EntryId, payload));
        }

        return rules;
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

    // â”€â”€ helpers: selection â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private static SelectionOutcome TrySelect(
        Storylet payload,
        IReadOnlyList<AgentRuntime> agents,
        IReadOnlyList<Fact> facts,
        IReadOnlyList<BoundaryRuleEntry>? boundaryRules = null,
        string id = "test")
    {
        var storylet = new StoryletEntry(id, 1, payload);
        var state = DramaFixtures.State(
            agents: agents,
            dyads:
            [
                DramaFixtures.Dyad(Wife, Dean, attraction: 60m),
                DramaFixtures.Dyad(Wife, Theo, attraction: 55m),
                DramaFixtures.Dyad(Dean, Theo),
                DramaFixtures.Dyad(Wife, Husband, trust: 60m, attraction: 50m),
            ],
            facts: facts,
            stepIndex: 2);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, [storylet], view);
        var request = new SelectionRequest(
            [storylet],
            agents,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            boundaryRules ?? [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            PartyScenarioId,
            null,
            2,
            42UL,
            0,
            0,
            PartySetupFixture.LocationDefinitions());
        return StoryletSelector.TrySelect(request);
    }

    private static AgentRuntime AgentThen(string id, string role, string location)
    {
        var agent = DramaFixtures.Agent(id, role, location: location, control: AgentControl.Engine);
        foreach (var (dimension, value) in new (string, decimal)[]
                 {
                     ("need.sexual", 60m), ("need.attention", 60m), ("need.climax", 50m),
                     ("affect.thrill", 40m), ("affect.arousal", 45m), ("affect.confidence", 40m),
                     ("affect.tension", 20m), ("affect.jealousy", 20m),
                     ("disposition.assertiveness", 55m), ("disposition.manipulativeness", 60m),
                     ("disposition.compersion", 50m), ("disposition.humiliation", 30m),
                     ("disposition.encouragement", 40m), ("disposition.boundaryFirmness", 30m),
                 })
        {
            agent.Dims[dimension] = value;
        }

        return agent;
    }

    private static List<Fact> ThemeLive(string theme)
        => [DramaFixtures.MakeFact("f-theme", "theme-ignited", 60, ("theme", theme), ("slot", "dominant"),
            ("class", "scene-transforming"), ("step", 1m))];

    private static List<Fact> ThemeLiveAnd(string theme, params (string Type, (string Key, object Value)[] Args)[] extra)
    {
        var facts = ThemeLive(theme);
        foreach (var (type, args) in extra)
        {
            facts.Add(DramaFixtures.MakeFact("f-" + type, type, 70, args));
        }

        return facts;
    }

    // â”€â”€ helpers: the CEL state â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private static readonly string[] AgentDimensions =
    [
        "need.sexual", "need.attention", "need.climax", "need.toGive", "need.novelty", "affect.thrill",
        "affect.arousal", "affect.confidence", "affect.tension", "affect.jealousy", "affect.guilt",
        "disposition.assertiveness", "disposition.manipulativeness", "disposition.boundaryFirmness",
        "disposition.compersion", "disposition.humiliation", "disposition.encouragement",
        "disposition.attentiveness", "disposition.exhibitionism", "disposition.warmth", "disposition.receptivity",
        "disposition.riskTolerance", "disposition.selfRegard",
    ];

    private static FakeCelState StageState(
        decimal compersion,
        decimal encouragement,
        decimal humiliation,
        string husbandLocation,
        bool includeAcceptance = true,
        // D-156 (2026-12-01): the group is the other man's to accept too. The proofs describe the HUSBAND's numbers,
        // so the state carries his answered proposition by default; the third-man gate itself is proved in StagOfferTests.
        bool offerAnswered = true)
    {
        var state = new FakeCelState();
        state.SetPresence(Wife, LivingRoom);
        state.SetPresence(Dean, LivingRoom);
        state.SetPresence(Theo, LivingRoom);
        state.SetPresence(Husband, husbandLocation);
        foreach (var agent in new[] { Wife, Husband, Dean, Theo })
        {
            foreach (var dimension in AgentDimensions)
            {
                state.SetAgentDimension(agent, dimension, 50m);
            }
        }

        state.SetAgentDimension(Husband, "disposition.compersion", compersion);
        state.SetAgentDimension(Husband, "disposition.encouragement", encouragement);
        state.SetAgentDimension(Husband, "disposition.humiliation", humiliation);
        state.SetAgentDimension(Wife, "need.sexual", 60m);
        state.SetAgentDimension(Wife, "disposition.assertiveness", 60m);
        state.SetDyadDimension(Wife, Husband, "love", 60m);
        // D-044 (2026-11-28): a participant joins only after a beat in which he DECIDED to. The acceptance ladder writes
        // `accepted` when the husband moves past shock; `group.husband-joins` now requires it exactly as `stag.joins`
        // already did, so the state that makes him a participant has to carry the decision.
        if (includeAcceptance)
        {
            state.AddFact(
                "accepted",
                Args([("a", Husband), ("b", Wife)]),
                clockMinute: 10);
        }
        // D-156: his answered proposition - the other man's own yes, without which the group act may not fire.
        if (offerAnswered)
        {
            state.AddFact(
                "offer-answered",
                Args([("a", Dean), ("b", Wife), ("c", Husband), ("answer", "accepted")]),
                clockMinute: 20);
        }
        // The group family is a scene SHAPE: one of the four themes that can escalate into a group must be live.
        state.AddFact(
            "theme-ignited",
            Args([("theme", "stag-vixen"), ("slot", "dominant"), ("class", "scene-transforming"), ("step", 1m)]),
            clockMinute: 10);
        return state;
    }

    /// <summary>
    /// D-044 (2026-11-28): a participant joins only after a beat in which he DECIDED to. `group.husband-joins` used to
    /// gate on his disposition numbers alone, so the prose could put him in the room with nothing recorded that he had
    /// chosen it. It now requires the acceptance ladder's `accepted` fact, exactly as `stag.joins` already did, and records
    /// his consent with the same `consensual-contact` vocabulary the other joins use.
    /// </summary>
    [Fact]
    public void HusbandJoins_RequiresAndRecordsHisDecision()
    {
        var joins = Act("group.husband-joins");

        Assert.Contains("accepted", joins.Preconditions, StringComparison.Ordinal);
        // The group act records its own crossing - both men named - rather than a generic consensual-contact fact.
        Assert.Contains(joins.Effects, effect => effect.Contains("group-act", StringComparison.Ordinal));

        // With the decision, his numbers make him the participant.
        var decided = StageState(compersion: 70m, encouragement: 50m, humiliation: 20m, husbandLocation: LivingRoom);
        Assert.True(Evaluate(joins.Preconditions, decided, Bindings()));

        // Without it the same numbers are not enough: the decision is the gate, not the disposition. The state is built
        // without the acceptance fact, so the ONLY difference between the two reads is the decision.
        var undecided = StageState(
            compersion: 70m,
            encouragement: 50m,
            humiliation: 20m,
            husbandLocation: LivingRoom,
            includeAcceptance: false);
        Assert.False(
            Evaluate(joins.Preconditions, undecided, Bindings()),
            "a husband who has not decided must not be the joining participant, however high his compersion");
    }

    private static FakeCelState CollectionView()
    {
        var state = StageState(compersion: 40m, encouragement: 20m, humiliation: 30m, husbandLocation: LivingRoom);
        state.SetAgentDimension(Husband, "disposition.attentiveness", 20m);
        state.SetAgentDimension(Husband, "disposition.assertiveness", 30m);
        state.SetDyadDimension(Wife, Dean, "attraction", 60m);
        state.SetDyadDimension(Wife, Theo, "attraction", 55m);
        state.AddFact(
            "lovers-before",
            Args([("a", Wife), ("b", Dean)]),
            clockMinute: 10);
        return state;
    }

    private static void CopyInto(FakeCelState source, FakeCelState target)
    {
        // Only the presence map matters for the "no history" state; the dimensions are re-set by the caller.
        foreach (var agent in new[] { Wife, Husband, Dean, Theo })
        {
            target.SetPresence(agent, agent == Husband ? LivingRoom : LivingRoom);
        }
    }

    private static SortedDictionary<string, object> Args((string Key, object Value)[] args)
    {
        var result = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            result[key] = value;
        }

        return result;
    }

    private static SortedDictionary<string, object> Bindings()
        => new(StringComparer.Ordinal)
        {
            ["wife"] = Wife, ["other"] = Dean, ["other2"] = Theo, ["husband"] = Husband,
        };

    private static SortedDictionary<string, string> RoleBindings()
        => new(StringComparer.Ordinal)
        {
            ["wife"] = Wife, ["other"] = Dean, ["other2"] = Theo, ["husband"] = Husband,
        };

    private static SortedDictionary<string, object> BindingsWithSecondMan()
        => new(StringComparer.Ordinal)
        {
            ["wife"] = Wife, ["other"] = Dean, ["other2"] = Theo, ["husband"] = Husband,
        };

    private static SortedDictionary<string, AgentControl> Controls()
        => new(StringComparer.Ordinal)
        {
            [Wife] = AgentControl.Engine,
            [Dean] = AgentControl.Engine,
            [Theo] = AgentControl.Engine,
            [Husband] = AgentControl.Operator,
        };

    private static SortedDictionary<string, AgentControl> ControlsWithHusband()
        => new(StringComparer.Ordinal)
        {
            [Wife] = AgentControl.Engine,
            [Dean] = AgentControl.Engine,
            [Theo] = AgentControl.Engine,
            [Husband] = AgentControl.Engine,
        };

    private static SortedDictionary<string, string> Names()
        => new(StringComparer.Ordinal)
        {
            [Wife] = "Becky", [Dean] = "Dean", [Theo] = "Theo", [Husband] = "Ken",
        };

    private static bool Evaluate(
        string precondition,
        FakeCelState state,
        SortedDictionary<string, object> bindings)
        => (bool)CelEvaluator.Evaluate(CelParser.Parse(precondition), state, bindings);

    // â”€â”€ helpers: ignition â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private static SparkCandidate SparkCandidateOf(Storylet payload, string? other2)
        => new(
            new StoryletEntry("theme.collection.spark", 1, payload),
            "collection",
            "scene-transforming",
            payload.ThemeCondition,
            true,
            null,
            Wife,
            Dean,
            Husband,
            ActCapability.Now,
            other2);

    private static IReadOnlyDictionary<string, decimal> Weights(string family)
        => new SortedDictionary<string, decimal>(StringComparer.Ordinal) { [family] = 1m };

    private static ThemeIgnitionPlan FirstIgnition(SparkCandidate spark, FakeCelState view)
    {
        for (var beat = 1; beat <= 200; beat++)
        {
            var plan = ThemeIgnition.Plan([spark], ThemeState.None, view, sceneOpen: false, Weights("collection"), beat, 7UL);
            if (plan.Report.IgnitedTheme is not null)
            {
                return plan;
            }
        }

        throw new InvalidOperationException("the collection spark did not ignite in 200 beats");
    }

    // â”€â”€ helpers: effects â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private static readonly IReadOnlyList<string> GroupProhibitions =
    [
        "both other men in an intimate act with her at once",
        "a threesome or any group act",
        "contact between the two other men",
        "the beat staged as her being with both men at the same time",
    ];

    private static IEnumerable<string> FactTypes(string expression)
    {
        foreach (var node in Nodes(CelParser.Parse(expression)).OfType<CelCall>())
        {
            if (node.Target is CelIdentifier { Name: "fact" }
                && node.Arguments.Count > 0
                && node.Arguments[0].Value is CelString text
                && text.Value is { } factType)
            {
                yield return factType;
            }
        }
    }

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
