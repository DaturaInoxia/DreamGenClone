using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay.Drama.Events;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-142 (spec v2 §1–§10): THE SCENE KIND, THE ACT IN PROGRESS, AND THE ACT BUDGET. The ten tests of §10, plus the
/// derivation's own table (spec §2) and the schema's fail-fast rules. Every test names the spec section it pins.
/// <para>
/// The point of the suite is the three-way disagreement that produced the defect (session 7ad52cbb): the act's own "one
/// act per beat" rule, the continuity the writer was never told to keep, and the finish the brief could not promote. None
/// of the three is a prose question — all three are state, and they are pinned here.
/// </para>
/// </summary>
public sealed class D142ActSituationTests
{
    [Fact]
    public void AnActThatLandedWithoutItsInProgressFact_IsStillTheOpenAct()
    {
        // D-358 (2026-12-13, session 16ca3505 step 10): the 6a oral act landed, 2a closed, and no act-in-progress was written
        // for 6a - so the encounter read as closed and a camera frame took the next beat. The newest intimacy-step in the scene
        // is the act in progress.
        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact("o-1", "scene-open", 9, ("a", "becky"), ("b", "dean"), ("scene", 1m)),
            DramaFixtures.MakeFact("a-1", "intimacy-step", 10, ("a", "becky"), ("b", "dean"), ("code", "6a"), ("scene", 1m)),
        };

        var open = ActContinuity.Open(facts, "becky", "dean");

        Assert.NotNull(open);
        Assert.Equal("6a", open!.Code);
        Assert.Equal("becky", open.A);
        Assert.Equal("dean", open.B);
    }

    [Fact]
    public void AnExplicitClose_IsNotResurrectedByTheRungFallback()
    {
        // Session 093d0854 steps 10-11: the scene closed at step 9, but the fallback re-read the act's own
        // intimacy-step and the writer was told the encounter was still open. An explicit close must win.
        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact("o-1", "scene-open", 8, ("a", "becky"), ("b", "dean"), ("scene", 1m)),
            DramaFixtures.MakeFact("ip-1", "act-in-progress", 8, ("a", "becky"), ("b", "dean"), ("code", "4c"), ("what", "grinding"), ("started", 8m), ("scene", 1m)),
            DramaFixtures.MakeFact("is-1", "intimacy-step", 8, ("a", "becky"), ("b", "dean"), ("code", "4c"), ("scene", 1m)),
            DramaFixtures.MakeFact("ac-1", "act-closed", 9, ("a", "becky"), ("b", "dean"), ("code", "4c"), ("how", "finished"), ("scene", 1m)),
            DramaFixtures.MakeFact("sc-1", "scene-close", 9, ("a", "becky"), ("b", "dean"), ("scene", 1m), ("reason", "satiety")),
        };

        Assert.Null(ActContinuity.Open(facts, "becky", "dean"));
    }

    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    private static readonly ActSituationTable Table = ActSituationTable.From(
        DramaFixtures.ActSituations().ToDictionary(pair => pair.Id, pair => pair.Payload, StringComparer.Ordinal));

    // ── §2: the derivation ─────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void APublicCoveredEncounter_IsAFacade_EvenWithoutAVisibleHusband()
    {
        // D-549: the open encounter's frame is Public+Covered; a concealed husband is not a visible audience and the
        // pair may not have written their cover fact yet, but the covered public act is still a facade.
        Assert.Equal(
            ActSituationKind.Facade,
            ActSituationDerivation.Derive(Table, new ActSituationFacts(
                CoverInForce: false, SlippedAway: false, LocationPrivacy: 20m, NobodyElsePresent: false,
                HusbandPresent: false, PublicCovered: true)));

        // Brief and Private still win by precedence.
        Assert.Equal(
            ActSituationKind.Brief,
            ActSituationDerivation.Derive(Table, new ActSituationFacts(
                CoverInForce: true, SlippedAway: false, LocationPrivacy: 20m, NobodyElsePresent: false,
                HusbandPresent: false, PublicCovered: true)));
        Assert.Equal(
            ActSituationKind.Private,
            ActSituationDerivation.Derive(Table, new ActSituationFacts(
                CoverInForce: false, SlippedAway: false, LocationPrivacy: 90m, NobodyElsePresent: true,
                HusbandPresent: false, PublicCovered: true)));
    }

    /// <summary>
    /// §10.4 <c>Open_IsTheComplement</c>: the four kinds are exhaustive and ordered. Each row is a reading that must win
    /// (or lose) against the others, and `open` is what remains when nothing narrower applies.
    /// </summary>
    [Fact]
    public void Open_IsTheComplement()
    {
        // Nothing in force, a public place, no husband: the complement.
        Assert.Equal(
            ActSituationKind.Open,
            ActSituationDerivation.Derive(Table, new ActSituationFacts(
                CoverInForce: false, SlippedAway: false, LocationPrivacy: 20m, NobodyElsePresent: false, HusbandPresent: false, PublicCovered: false)));

        // A cover in force wins over everything, even her husband across the room.
        Assert.Equal(
            ActSituationKind.Brief,
            ActSituationDerivation.Derive(Table, new ActSituationFacts(
                CoverInForce: true, SlippedAway: false, LocationPrivacy: 20m, NobodyElsePresent: false, HusbandPresent: true, PublicCovered: false)));

        // A slip-away the return has not superseded is the same window.
        Assert.Equal(
            ActSituationKind.Brief,
            ActSituationDerivation.Derive(Table, new ActSituationFacts(
                CoverInForce: false, SlippedAway: true, LocationPrivacy: 90m, NobodyElsePresent: true, HusbandPresent: false, PublicCovered: false)));

        // A private place with only the two of them: private, even with nobody in particular to perform for.
        Assert.Equal(
            ActSituationKind.Private,
            ActSituationDerivation.Derive(Table, new ActSituationFacts(
                CoverInForce: false, SlippedAway: false, LocationPrivacy: 90m, NobodyElsePresent: true, HusbandPresent: false, PublicCovered: false)));

        // A private place with the husband in it is NOT private: he is present.
        Assert.Equal(
            ActSituationKind.Facade,
            ActSituationDerivation.Derive(Table, new ActSituationFacts(
                CoverInForce: false, SlippedAway: false, LocationPrivacy: 90m, NobodyElsePresent: false, HusbandPresent: true, PublicCovered: false)));

        // A public place with the husband in it: facade.
        Assert.Equal(
            ActSituationKind.Facade,
            ActSituationDerivation.Derive(Table, new ActSituationFacts(
                CoverInForce: false, SlippedAway: false, LocationPrivacy: 20m, NobodyElsePresent: false, HusbandPresent: true, PublicCovered: false)));

        // The private floor is the row's, not a code constant: 66 is open here because the floor is 67.
        Assert.Equal(
            ActSituationKind.Open,
            ActSituationDerivation.Derive(Table, new ActSituationFacts(
                CoverInForce: false, SlippedAway: false, LocationPrivacy: 66m, NobodyElsePresent: true, HusbandPresent: false, PublicCovered: false)));
    }

    /// <summary>
    /// §10.5 <c>MidSceneChange_RecomputesTheKindAndBudget</c>: the same facts except one reading changed produce a
    /// different kind and therefore a different budget — nothing is cached, which is what makes a mid-scene change a new
    /// kind on the next beat.
    /// </summary>
    [Fact]
    public void MidSceneChange_RecomputesTheKindAndBudget()
    {
        var privateFacts = new ActSituationFacts(
            CoverInForce: false, SlippedAway: false, LocationPrivacy: 90m, NobodyElsePresent: true, HusbandPresent: false, PublicCovered: false);
        var before = ActSituationDerivation.Resolve(Table, privateFacts);
        Assert.Equal(ActSituationKind.Private, before.Kind);
        Assert.Equal(3, before.ActBudget);
        Assert.True(before.FinishAllowed);

        // The cover is taken mid-scene (a table, a door): the SAME place is now a brief window with a brief's budget.
        var after = ActSituationDerivation.Resolve(Table, privateFacts with { CoverInForce = true });
        Assert.Equal(ActSituationKind.Brief, after.Kind);
        Assert.Equal(2, after.ActBudget);
        Assert.True(after.FinishAllowed);

        // The husband walks in: the scene is a facade, and a facade never promotes a finish.
        var facade = ActSituationDerivation.Resolve(Table, privateFacts with { HusbandPresent = true, NobodyElsePresent = false });
        Assert.Equal(ActSituationKind.Facade, facade.Kind);
        Assert.Equal(0, facade.ActBudget);
        Assert.False(facade.FinishAllowed);
    }

    /// <summary>
    /// §10.9 <c>Facade_NeverFinishes</c> (already true by content): the authored rows say a facade and an open scene carry
    /// no act budget and no finish, so the promotion cannot fire there whatever the state does.
    /// </summary>
    [Fact]
    public void Facade_NeverFinishes()
    {
        foreach (var kind in new[] { ActSituationKind.Facade, ActSituationKind.Open })
        {
            var row = Table.Of(kind);
            Assert.Equal(0, row.ActBudget);
            Assert.False(row.FinishAllowed, $"{kind} may not promote a finish.");
        }

        foreach (var kind in new[] { ActSituationKind.Brief, ActSituationKind.Private })
        {
            var row = Table.Of(kind);
            Assert.True(row.ActBudget > 0);
            Assert.True(row.FinishAllowed);
        }
    }

    // ── §3/§8: the clause rule and its per-position scoping ───────────────────────────────────────────────────────

    /// <summary>
    /// §10.1 <c>OpenAct_SuppressesTheOneActClause_AndReplacesIt</c>: the contradiction case. While an act is open, the
    /// act's own "one act per beat" sentence and its "a new act starting" prohibition are gone from the contract, and the
    /// continuity clause is in their place — on the wife's and the other man's positions.
    /// </summary>
    [Fact]
    public void OpenAct_SuppressesTheOneActClause_AndReplacesIt()
    {
        var storylet = ActStorylet();
        var open = new OpenAct(Wife, Other, "3a", "her hand on his cock", StartedStep: 2, Scene: 1);

        var contract = Build(storylet, open).Positions.Single(position => position.AgentId == Wife).Contract;

        Assert.DoesNotContain(ContractBuilder.OneActClause, contract.MustInclude);
        Assert.DoesNotContain(ContractBuilder.NewActProhibition, contract.MustNot);
        Assert.Contains(
            contract.MustInclude,
            clause => clause.StartsWith(ContractBuilder.ContinuityClauseBody, StringComparison.Ordinal));

        // The named clause names the act in progress — the open record's own words.
        Assert.Contains(contract.MustInclude, clause => clause.Contains("her hand on his cock", StringComparison.Ordinal));

        // And with no act open, the act's own rule is untouched: the pre-D-142 contract, byte for byte.
        var unopened = Build(storylet, open: null).Positions.Single(position => position.AgentId == Wife).Contract;
        Assert.Contains(ContractBuilder.OneActClause, unopened.MustInclude);
        Assert.Contains(ContractBuilder.NewActProhibition, unopened.MustNot);
        Assert.DoesNotContain(
            unopened.MustInclude,
            clause => clause.StartsWith(ContractBuilder.ContinuityClauseBody, StringComparison.Ordinal));
    }

    [Fact]
    public void OpenAct_EscalatingBeat_DoesNotNameTheEarlierAct()
    {
        // Acceptance night 7ca0db16, step 13: the beat escalated 1f -> 3b and the continuity clause still named the old
        // act ("his hands on her through her clothes"), so the contract contradicted the new act's own clause.
        var storylet = ActStorylet(); // 3a
        var open = new OpenAct(Wife, Other, "2b", "his hands on her through her clothes", StartedStep: 2, Scene: 1);

        var escalated = Build(storylet, open).Positions.Single(position => position.AgentId == Wife).Contract;

        Assert.Contains(
            escalated.MustInclude,
            clause => clause.StartsWith(ContractBuilder.EscalatedContinuityClauseBody, StringComparison.Ordinal));
        Assert.DoesNotContain(
            escalated.MustInclude,
            clause => clause.Contains("his hands on her through her clothes", StringComparison.Ordinal));

        // A same-act beat still names the open act's words: nothing changed for the continuation case.
        var same = Build(storylet, new OpenAct(Wife, Other, "3a", "her hand on him", StartedStep: 2, Scene: 1))
            .Positions.Single(position => position.AgentId == Wife).Contract;
        Assert.Contains(same.MustInclude, clause => clause.Contains("her hand on him", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("2b", true)]
    [InlineData("3a", false)]
    public void OpenEncounter_ContinueClause_AllowsTheSelectedAct(string openCode, bool changesAct)
    {
        var brief = BriefWith("muffled") with { SceneOpen = true, SceneNumber = 1 };
        var open = new OpenAct(Wife, Other, openCode, "the current act", StartedStep: 2, Scene: 1);
        var contract = Build(ActStorylet(), open, brief).Positions.Single(position => position.AgentId == Wife).Contract;

        Assert.Contains(contract.MustInclude, clause => clause.StartsWith(ContractBuilder.ContinueClausePrefix, StringComparison.Ordinal)
            && !clause.Contains("same act", StringComparison.OrdinalIgnoreCase)
            && clause.Contains("not a restart", StringComparison.Ordinal));
        Assert.Contains(contract.MustInclude, clause => clause.StartsWith(
            changesAct ? ContractBuilder.EscalatedContinuityClauseBody : ContractBuilder.ContinuityClauseBody,
            StringComparison.Ordinal));
    }

    /// <summary>
    /// §10.6 <c>HusbandPosition_NeverReceivesTheNamedAct</c>: the husband's position carries the soft clause and never the
    /// act's name or its mechanics. A facade beat binds him, so this is the position that must not be told what he cannot
    /// know.
    /// </summary>
    [Fact]
    public void HusbandPosition_NeverReceivesTheNamedAct()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "publicfacade.slip-aside",
            tags: ["ladder", "agenda:pursue"],
            roles:
            [
                DramaFixtures.Role("wife", order: 0),
                DramaFixtures.Role("other", order: 1),
                DramaFixtures.Role("husband", order: 2),
            ],
            effects: [$"fact('intimacy-step', {{a: wife, b: other, code: '3a', scene: world.scene.number}})"],
            contract: new StoryletContract(
                [ContractBuilder.OneActClause],
                [ContractBuilder.NewActProhibition],
                "stop at the act",
                []));

        var open = new OpenAct(Wife, Other, "3a", "her hand on his cock", StartedStep: 2, Scene: 1);
        var positions = Build(storylet, open).Positions;

        foreach (var position in positions)
        {
            var all = string.Join("\n", position.Contract.MustInclude);
            if (position.AgentId == Husband)
            {
                Assert.Contains(ContractBuilder.HusbandContinuityClause, position.Contract.MustInclude);
                Assert.DoesNotContain("her hand on his cock", all, StringComparison.Ordinal);
                Assert.DoesNotContain(ContractBuilder.ContinuityClauseBody, all, StringComparison.Ordinal);
            }
            else
            {
                Assert.Contains(ContractBuilder.ContinuityClauseBody, all, StringComparison.Ordinal);
                Assert.DoesNotContain(ContractBuilder.HusbandContinuityClause, position.Contract.MustInclude);
            }
        }
    }

    /// <summary>
    /// §8: the dressing is derived from the PLACE (its label and the audibility the brief read), never a fixed "party
    /// audible" phrase. A quiet room and a place the party carries into are written differently, and both name the place.
    /// </summary>
    [Fact]
    public void ContinuityDressing_IsDerivedFromThePlace_NotFixedWords()
    {
        var storylet = ActStorylet();
        var open = new OpenAct(Wife, Other, "3a", "her hand on his cock", StartedStep: 2, Scene: 1);

        var quiet = ContinuityFor(storylet, open, placeLabel: "The Den", audibility: "quiet");
        Assert.Contains("The Den", quiet, StringComparison.Ordinal);
        Assert.Contains("quiet", quiet, StringComparison.Ordinal);
        Assert.DoesNotContain("audible", quiet, StringComparison.OrdinalIgnoreCase);

        var carrying = ContinuityFor(storylet, open, placeLabel: "The Garden", audibility: "carries");
        Assert.Contains("The Garden", carrying, StringComparison.Ordinal);
        Assert.Contains("audible", carrying, StringComparison.OrdinalIgnoreCase);

        // The indoor phrase never reaches the garden: the two dressings are not the same sentence with a swapped noun.
        Assert.NotEqual(quiet, carrying);
    }

    // ── §9: the record ────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// §10.7 <c>GroupScene_RecordsTheActingPair</c>: the record carries its subject args, so a group scene names WHOSE act
    /// is open. A second pair's record does not close the first one's.
    /// </summary>
    [Fact]
    public void GroupScene_RecordsTheActingPair()
    {
        const string Sam = "sam";
        var facts = new List<Fact>
        {
            InProgress(Wife, Other, "3a"),
            InProgress(Sam, "dana", "2e"),
        };

        var hers = ActContinuity.Open(facts, Wife, Other);
        Assert.NotNull(hers);
        Assert.Equal("3a", hers!.Code);

        var groupPair = ActContinuity.Open(facts, Sam, "dana");
        Assert.NotNull(groupPair);
        Assert.Equal("2e", groupPair!.Code);

        // Closing one pair's act leaves the other's open: the record is per pair, not a single global slot.
        facts.Add(Closed(Wife, Other, "3a", ActContinuity.EscalatedHow));
        Assert.Null(ActContinuity.Open(facts, Wife, Other));
        Assert.NotNull(ActContinuity.Open(facts, Sam, "dana"));

        // And the pair is matched in either order: a group act may name the same two people its own way round.
        Assert.NotNull(ActContinuity.Open(facts, "dana", Sam));
    }

    // ── §4/§5: the budget promotion ───────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// §10.2 <c>BudgetSpent_PromotesTheMatchingFinish</c>: on a budget-spent beat the eligible finish is the top-ranked
    /// candidate. Acceptance asserts RANKING (finding 2/3), and the multiplier is the product the spec fixes:
    /// <see cref="StoryletSelector.FinishAtCeilingInterestMultiplier"/> × <see cref="StoryletSelector.BudgetFinishBonus"/>,
    /// applied BELOW the intensity ceiling (LadderDepth 1 &lt; ceiling 5) — Amendment 1.
    /// </summary>
    [Fact]
    public void BudgetSpent_PromotesTheMatchingFinish()
    {
        var outcome = SelectBrief(spent: true, finishEligible: true);

        var finish = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "finish.manual.her");
        var act = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.manual.her");

        Assert.True(finish.Eligible, $"finish ineligible: [{string.Join(", ", finish.Failed)}]");
        Assert.Equal(
            10m * StoryletSelector.FinishAtCeilingInterestMultiplier * StoryletSelector.BudgetFinishBonus,
            finish.Interest);
        Assert.True(
            finish.Salience > act.Salience,
            $"the promoted finish must outrank the rung: finish {finish.Salience} vs act {act.Salience}");

        Assert.NotNull(outcome.Result!.Budget);
        Assert.True(outcome.Result!.Budget!.Spent);
        Assert.True(outcome.Result!.Budget!.FinishPromoted);
        Assert.Equal("brief", outcome.Result!.Budget!.ActKind);
        Assert.Equal(2, outcome.Result!.Budget!.ActBudget);
        Assert.Equal(2, outcome.Result!.Budget!.ActsLanded);

        // The multiplier is applied ONCE: the ceiling term is not stacked on top of it even when both could apply.
        var atCeiling = SelectBrief(spent: true, finishEligible: true, ladderDepth: 5);
        var ceilingFinish = atCeiling.Report.Candidates.Single(candidate => candidate.StoryletId == "finish.manual.her");
        Assert.Equal(finish.Interest, ceilingFinish.Interest);
    }

    /// <summary>
    /// D-368 (2026-12-14): the plan carries the budget on EVERY open-scene beat, not only the spend beat. Session
    /// 668beaf9 journaled `budget: null` on all ten acts; the encounter read as if it had no budget until too late.
    /// </summary>
    [Fact]
    public void AnUnspentBudget_IsStillRecordedOnThePlan()
    {
        var outcome = SelectBrief(spent: false, finishEligible: true);

        Assert.NotNull(outcome.Result!.Budget);
        Assert.False(outcome.Result!.Budget!.Spent);
        Assert.Equal("brief", outcome.Result!.Budget!.ActKind);
        Assert.Equal(2, outcome.Result!.Budget!.ActBudget);
        Assert.Equal(1, outcome.Result!.Budget!.ActsLanded);
    }

    /// <summary>
    /// D-379 S2 / D-382 (session c4d1f1fe steps 10-18): a spent budget with an OPEN ACT must still let the promoted
    /// finish own the beat. <c>IsLadderBeat</c> includes finishes, so the open-act pass used to zero the finish before
    /// <c>ApplyFinishReservation</c>/<c>ApplyBudgetAllocation</c> could promote it; the lateral rung acts stayed
    /// drawable and the encounter repeated <c>act.penetrative.lap</c>/<c>act.penetrative.legs-up</c> forever.
    /// </summary>
    [Fact]
    public void OpenAct_AfterBudgetSpent_ThePromotedFinishOwnsTheBeat()
    {
        var outcome = SelectBrief(
            spent: true,
            finishEligible: true,
            openActCode: "3c",
            finishTags: ["finish", "finish-him", "finish-renderer", "agenda:intimacy"]);

        Assert.NotNull(outcome.Result);
        Assert.Equal("finish.manual.her", outcome.Result!.Storylet.Id);
        Assert.True(outcome.Result.Budget!.FinishPromoted);
        var finish = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "finish.manual.her");
        Assert.True(finish.Eligible);
        Assert.True(finish.Salience > 0m);
        var act = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.manual.her");
        Assert.Contains("finish:reserved-for-the-encounter", act.Failed);
        Assert.False(act.Eligible);
        Assert.Equal(0m, act.Salience);
    }

    /// <summary>
    /// §10.3 <c>BudgetSpent_NoEligibleFinish_ClosesWithTheReturn</c>: the budget cannot make an ineligible finish
    /// eligible (finding 2). With no eligible finish the promotion reports that it promoted nothing — the brief closes with
    /// the return (spec §4) — and selection still succeeds on the rung.
    /// </summary>
    [Fact]
    public void BudgetSpent_NoEligibleFinish_ClosesWithTheReturn()
    {
        var outcome = SelectBrief(spent: true, finishEligible: false);

        var finish = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "finish.manual.her");
        Assert.False(finish.Eligible);
        Assert.Equal(0m, finish.Interest);

        Assert.NotNull(outcome.Result!.Budget);
        Assert.True(outcome.Result!.Budget!.Spent);
        Assert.False(outcome.Result!.Budget!.FinishPromoted);

        // The beat is not a finish: the rung is what happens, and the return will close the act (recorded, not a failure).
        Assert.NotNull(outcome.Result);
        Assert.Equal("act.manual.her", outcome.Result!.Storylet.Id);
    }

    /// <summary>
    /// D-518: budget-spent promotion does not reserve the beat for one act or exclude the legal acts. The man's finish
    /// still owns the terminal beat, but through the finish reservation, not by forcing/excluding the act menu.
    /// </summary>
    [Fact]
    public void BudgetSpent_PromotesTheFinish_WithoutExcludingTheActMenu()
    {
        var first = SelectBrief(
            spent: true,
            finishEligible: true,
            beatsInScene: 3,
            actInterest: "1000",
            openActCode: "3b",
            finishTags: ["finish", "finish-him", "finish-renderer", "agenda:intimacy"]);
        var firstFinish = first.Report.Candidates.Single(candidate => candidate.StoryletId == "finish.manual.her");
        var firstAct = first.Report.Candidates.Single(candidate => candidate.StoryletId == "act.manual.her");
        Assert.NotNull(first.Result!.Budget);
        Assert.True(first.Result!.Budget!.Spent);
        Assert.True(firstFinish.Eligible);
        Assert.False(firstAct.Eligible);
        Assert.DoesNotContain(StoryletSelector.EscalationReservedFailure, firstFinish.Failed);
        Assert.DoesNotContain(StoryletSelector.EscalationReservedFailure, firstAct.Failed);
        // The man's finish owns the terminal beat. That is the encounter's designed ending, not a forced act menu.
        Assert.Contains("finish:reserved-for-the-encounter", firstAct.Failed);
        Assert.Equal(0m, firstAct.Salience);
        Assert.True(firstFinish.Salience > firstAct.Salience);
        Assert.Equal("finish.manual.her", first.Result.Storylet.Id);

        // Even after a committed finish no bogus escalation-reservation exclusion is invented for the legal act.
        var second = SelectBrief(
            spent: true,
            finishEligible: true,
            beatsInScene: 6,
            finishesInScene: [new SceneFinish(Other, Wife, "On Thighs")],
            actInterest: "1000",
            openActCode: "3b",
            finishTags: ["finish", "finish-him", "finish-renderer", "agenda:intimacy"]);
        var secondFinish = second.Report.Candidates.Single(candidate => candidate.StoryletId == "finish.manual.her");
        var secondAct = second.Report.Candidates.Single(candidate => candidate.StoryletId == "act.manual.her");
        Assert.DoesNotContain(StoryletSelector.EscalationReservedFailure, secondFinish.Failed);
        Assert.DoesNotContain(StoryletSelector.EscalationReservedFailure, secondAct.Failed);
        Assert.True(secondFinish.Eligible);
        Assert.False(secondAct.Eligible);
        Assert.Contains("finish:reserved-for-the-encounter", secondAct.Failed);
    }

    /// <summary>
    /// §10.10: the debug event carries the id, the kind, the budget and the acts landed, and the plan carries the same
    /// record — the per-beat budget decision is a journal line, not an inference.
    /// </summary>
    [Fact]
    public void BudgetEvent_CarriesTheKindBudgetAndActsLanded()
    {
        var promotion = new BudgetPromotion(
            ActKind: "brief", ActBudget: 2, ActsLanded: 3, Spent: true, FinishAllowed: true, FinishPromoted: true, FinishExempted: true);

        var record = DramaDebugEvents.BudgetSpentEvent("session-1", "step-7", 7, promotion);

        Assert.Equal(DramaDebugEvents.BudgetSpent, record.EventKind);
        Assert.Equal("step-7", record.CorrelationId);
        Assert.Contains("brief", record.Summary, StringComparison.Ordinal);

        using var metadata = JsonDocument.Parse(record.MetadataJson);
        var root = metadata.RootElement;
        Assert.Equal(7, root.GetProperty("stepIndex").GetInt32());
        Assert.Equal("brief", root.GetProperty("actKind").GetString());
        Assert.Equal(2, root.GetProperty("actBudget").GetInt32());
        Assert.Equal(3, root.GetProperty("actsLanded").GetInt32());
        Assert.True(root.GetProperty("spent").GetBoolean());
        Assert.True(root.GetProperty("finishPromoted").GetBoolean());
        Assert.True(root.GetProperty("finishExempted").GetBoolean());
    }

    // ── §1/§7: the schema's fail-fast rules ───────────────────────────────────────────────────────────────────────

    /// <summary>
    /// §1: the kind's payload is validated by name. A row that breaks a rule is refused with the kind, the entry and the
    /// field — never defaulted. Missing fields are refused by the required-property contract.
    /// </summary>
    [Fact]
    public void ActSituation_IsRefusedWhenARuleIsBroken()
    {
        // Wrong entry id for the kind: the table is read by kind, so the id and the kind must agree.
        var wrongId = Assert.Throws<DramaConfigurationException>(() =>
            PayloadSchemaValidator.Validate(
                CatalogKinds.ActSituation,
                "actsituation.open",
                """{"kind":"Brief","actBudget":2,"finishAllowed":true,"privacyFloor":0}"""));
        Assert.Equal("DRAMA-SEED-001", wrongId.Code);
        Assert.Contains("Field='kind'", wrongId.Message, StringComparison.Ordinal);

        // A budget outside 0..ActBudgetCeiling (8).
        var budget = Assert.Throws<DramaConfigurationException>(() =>
            PayloadSchemaValidator.Validate(
                CatalogKinds.ActSituation,
                "actsituation.brief",
                """{"kind":"Brief","actBudget":9,"finishAllowed":true,"privacyFloor":0}"""));
        Assert.Contains("Field='actBudget'", budget.Message, StringComparison.Ordinal);

        // A privacy floor outside 0..100.
        var floor = Assert.Throws<DramaConfigurationException>(() =>
            PayloadSchemaValidator.Validate(
                CatalogKinds.ActSituation,
                "actsituation.private",
                """{"kind":"Private","actBudget":3,"finishAllowed":true,"privacyFloor":101}"""));
        Assert.Contains("Field='privacyFloor'", floor.Message, StringComparison.Ordinal);

        // A finish with no act budget could never be eligible: a finish needs the matching act's rung.
        var incoherent = Assert.Throws<DramaConfigurationException>(() =>
            PayloadSchemaValidator.Validate(
                CatalogKinds.ActSituation,
                "actsituation.open",
                """{"kind":"Open","actBudget":0,"finishAllowed":true,"privacyFloor":0}"""));
        Assert.Contains("Field='finishAllowed'", incoherent.Message, StringComparison.Ordinal);

        // A MISSING field is refused rather than defaulted to 0/false.
        Assert.ThrowsAny<DramaConfigurationException>(() =>
            PayloadSchemaValidator.Validate(
                CatalogKinds.ActSituation,
                "actsituation.brief",
                """{"kind":"Brief","finishAllowed":true,"privacyFloor":0}"""));
    }

    /// <summary>§1/§7: all four rows are authored in the pack and the table is total.</summary>
    [Fact]
    public void ThePackAuthorsAllFourRows_AndTheTableIsTotal()
    {
        Assert.Equal(4, DramaFixtures.ActSituations().Count);
        foreach (var kind in Enum.GetValues<ActSituationKind>())
        {
            var row = Table.Of(kind);
            Assert.Equal(kind, row.Kind);
            Assert.Equal(ActSituation.EntryIdOf(kind), ActSituation.EntryIdOf(row.Kind));
        }

        // A table missing a kind is a configuration error, not a default.
        var missing = DramaFixtures.ActSituations()
            .Where(pair => pair.Payload.Kind != ActSituationKind.Private)
            .ToDictionary(pair => pair.Id, pair => pair.Payload, StringComparer.Ordinal);
        var error = Assert.Throws<DramaConfigurationException>(() => ActSituationTable.From(missing));
        Assert.Contains("actsituation.private", error.Message, StringComparison.Ordinal);
    }

    // ── fixtures ─────────────────────────────────────────────────────────────────────────────────────────────────

    private static StoryletEntry ActStorylet()
        => DramaFixtures.MakeStorylet(
            "act.manual.him",
            tags: ["ladder", "agenda:pursue"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: "true",
            interest: "10",
            effects: [$"fact('intimacy-step', {{a: wife, b: other, code: '3a', scene: world.scene.number}})"],
            contract: new StoryletContract(
                [ContractBuilder.OneActClause, "Her hand on his cock, opening him, taking him out."],
                [ContractBuilder.NewActProhibition],
                "stop at the act",
                []));

    private static ContractSet Build(StoryletEntry storylet, OpenAct? open, SceneBrief? brief = null)
        => ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = Wife,
                ["other"] = Other,
                ["husband"] = Husband,
            },
            [],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            2,
            [],
            DramaFixtures.Settings().AgentControl,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                [Wife] = "Becky",
                [Other] = "Dean",
                [Husband] = "Ken",
            },
            SceneLocationLabel: "The Den",
            Brief: brief,
            ActInProgress: open));

    private static string ContinuityFor(StoryletEntry storylet, OpenAct open, string placeLabel, string audibility)
    {
        var brief = BriefWith(audibility);
        var request = new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = Wife, ["other"] = Other },
            [],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            2,
            [],
            DramaFixtures.Settings().AgentControl,
            SceneLocationLabel: placeLabel,
            Brief: brief,
            ActInProgress: open);

        var clause = ContractBuilder.ContinuityClause(open, request);
        Assert.Equal(clause, request.Brief!.Render().Length > 0 ? clause : clause);
        return clause;
    }

    /// <summary>A real brief (the builder's own output) with the audibility the test wants, for the dressing. The place is
    /// an authored den so the builder can read every affordance a place must declare.</summary>
    private static SceneBrief BriefWith(string audibility)
    {
        var place = new LocationDefinition(
            "den",
            "The Den",
            "den",
            90m,
            ["living-room"],
            "A snug room off the hall, the door shut, the party on the other side of it.",
            Surfaces: ["sofa", "wall", "floor"],
            UndressLimit: "full",
            Facilities: ["lock"],
            Sound: "muffled",
            WalkIn: true,
            Opportunity: "long");
        var environment = new ScenarioEnvironment("party", "The party", "high", "critical", "long", "true");
        var setup = new ScenarioSetup(
            "timeframe.test",
            "style.test",
            [],
            [],
            [],
            null,
            [place],
            [],
            [],
            [],
            [],
            null,
            "A party in a house, on the night it begins.",
            Environments: [environment],
            DefaultEnvironmentId: environment.Id);

        var brief = SceneBriefBuilder.Build(new SceneFrame(
            setup,
            place,
            environment,
            DramaFixtures.PacingBudgets().Single(pair => pair.Id == "pacing.normal").Payload,
            [],
            [Wife, Other],
            [],
            false,
            0,
            0,
            2,
            null,
            false,
            Situation: new ActSituation(ActSituationKind.Private, 3, true, 67)));

        return brief with { Audibility = audibility };
    }

    /// <summary>
    /// A brief-scene selection: an act already landed (3b), the budget spent or not, and a finish whose eligibility the
    /// test decides. The blend is a real <c>SelectionRequest</c> over the fixture catalog, so the ranking asserted is the
    /// draw's own ranking.
    /// </summary>
    private static SelectionOutcome SelectBrief(
        bool spent,
        bool finishEligible,
        int beatsInScene = 4,
        int ladderDepth = 1,
        IReadOnlyList<SceneFinish>? finishesInScene = null,
        string actInterest = "10",
        string? openActCode = null,
        IReadOnlyList<string>? finishTags = null)
    {
        var act = DramaFixtures.MakeStorylet(
            "act.manual.her",
            tags: ["ladder", "agenda:pursue"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: "true",
            interest: actInterest,
            effects: [$"fact('intimacy-step', {{a: wife, b: other, code: '3c', scene: world.scene.number}})"],
            contract: new StoryletContract([], [], "stop at the act", []));

        var finish = DramaFixtures.MakeStorylet(
            "finish.manual.her",
            tags: finishTags ?? ["finish", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: finishEligible ? "true" : "false",
            interest: "10",
            checks: []);

        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact("open", "scene-open", clockMinute: 100, args: [("a", (object)Wife), ("b", (object)Other), ("scene", (object)1m)]),
            DramaFixtures.MakeFact("step", "intimacy-step", clockMinute: 110, args: [("a", (object)Wife), ("b", (object)Other), ("code", (object)"3b"), ("scene", (object)1m)]),
        };

        var acceptingTarget = DramaFixtures.Agent(Other, "other");
        acceptingTarget = acceptingTarget with
        {
            Dims = new SortedDictionary<string, decimal>(acceptingTarget.Dims, StringComparer.Ordinal)
            {
                ["sex.libido"] = 100m,
                ["affect.arousal"] = 100m,
                ["disposition.conscience"] = 0m,
                ["disposition.boundaryFirmness"] = 0m,
                ["affect.guilt"] = 0m,
            },
        };
        var agents = new List<AgentRuntime>
        {
            WithWillingness(DramaFixtures.Agent(Wife, "wife", arousal: 70m), 40m),
            acceptingTarget,
            DramaFixtures.Agent(Husband, "husband"),
        };
        var state = DramaFixtures.State(
            agents: agents,
            dyads: [DramaFixtures.Dyad(Wife, Other, attraction: 100m)],
            facts: facts);
        var view = DramaFixtures.View(state);
        var storylets = new List<StoryletEntry> { act, finish };

        var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
        {
            Encounter = new EncounterIdentity(1, true, 1),
            BeatsInScene = beatsInScene,
            LadderDepth = ladderDepth,
            Finishes = finishesInScene ?? [],
            ActKind = "brief",
            ActBudget = 2,
            ActFinishAllowed = true,
            ActsLanded = spent ? 2 : 1,
            FinishPending = openActCode is not null && spent && finishEligible,
            OpenActCode = openActCode,
        };

        return StoryletSelector.TrySelect(new SelectionRequest(
            storylets,
            agents,
            IntentionCalculator.Compute(agents, storylets, view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            2,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            scene,
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy()));
    }

    private static AgentRuntime WithWillingness(AgentRuntime agent, decimal boundaryAndConscience)
    {
        var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
        {
            ["disposition.boundaryFirmness"] = boundaryAndConscience,
            ["disposition.conscience"] = boundaryAndConscience,
        };
        return agent with { Dims = dims };
    }

    private static Fact InProgress(string a, string b, string code)
        => new(
            $"f-{a}-{b}-{code}",
            ActContinuity.InProgressFactType,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = a,
                ["b"] = b,
                ["code"] = code,
                ["what"] = "the act",
                ["started"] = 2m,
                ["scene"] = 1m,
            },
            "Engine",
            "Private",
            Truth: true,
            ClockMinute: 100,
            StepIndex: 2,
            IsMilestone: false,
            PlannedCheckId: null,
            EvidenceSpan: null);

    private static Fact Closed(string a, string b, string code, string how)
        => new(
            $"c-{a}-{b}-{code}",
            ActContinuity.ClosedFactType,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = a,
                ["b"] = b,
                ["code"] = code,
                ["how"] = how,
                ["scene"] = 1m,
            },
            "Engine",
            "Private",
            Truth: true,
            ClockMinute: 120,
            StepIndex: 3,
            IsMilestone: false,
            PlannedCheckId: null,
            EvidenceSpan: null);
    /// <summary>
    /// D-291 (2026-12-09, session a3290526): the slip is a durable fact whose end was tied to `returned-composed` - a
    /// composure beat that can be skipped. The pair returned at step 13 and stayed "brief" through the hot tub and the
    /// bunkie. The return itself ends the slip; a later slip re-opens it.
    /// </summary>
    [Fact]
    public void TheReturn_EndsTheSlip_EvenWithoutTheComposure()
    {
        var slip = DramaFixtures.MakeFact("s1", "slipped-away", 10, ("a", Wife));
        Assert.True(ActSituationDerivation.SlipIsLive([slip], Wife));

        var composed = DramaFixtures.MakeFact("s2", "returned-composed", 12, ("a", Wife));
        Assert.False(ActSituationDerivation.SlipIsLive([slip, composed], Wife));

        var slippedAgain = DramaFixtures.MakeFact("s3", "slipped-away", 14, ("a", Wife));
        Assert.True(ActSituationDerivation.SlipIsLive([slip, composed, slippedAgain], Wife));

        var returned = DramaFixtures.MakeFact("s4", "aftermath", 16, ("a", Wife), ("kind", "return"));
        Assert.False(ActSituationDerivation.SlipIsLive([slip, composed, slippedAgain, returned], Wife));
        Assert.False(ActSituationDerivation.SlipIsLive([returned], Wife));
    }
}
