using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// STEP 7 — MULTIPLE OTHER MEN (the structural change) and COMPETITION, complete (2026-11-23, THEME-MODEL §4 and §2 #8).
/// <para>
/// <b>The claim under test.</b> More than one other man does not mean a threesome or multiple lovers: it means more than
/// one man is trying to seduce her. The Party's cast holds two suitors; a storylet's <c>other</c>/<c>other2</c> slots bind
/// whichever eligible man fits (never a fixed id); one man acting <i>because</i> the other did writes a fact the other's
/// selection reads; and theme 8 is a pair of one-on-one courtships plus rivalry, with NO group act anywhere.
/// </para>
/// </summary>
public sealed class MultiOtherMenCompleteTests
{
    private const string Wife = "becky";
    private const string Husband = "ken";
    private const string Dean = "dean";
    private const string Sam = "sam";
    private const string LivingRoom = "living-room";
    private const string Kitchen = "kitchen";
    private const string PartyScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";

    private static readonly IReadOnlyList<string> GroupProhibitions =
    [
        "both other men in an intimate act with her at once",
        "a threesome or any group act",
        "contact between the two other men",
        "the beat staged as her being with both men at the same time",
    ];

    // ── level proof (a): one man is valid; a second scenario other man fills slot 2 ───────────────────────────────

    [Fact]
    public void LevelProofA_TheCastHoldsOneOtherMan_AndASecondScenarioOtherManFillsSlotTwo()
    {
        // E1 (2026-12-01, O-CD-7): the Party casts TWO other men, and both are PROPER scenario characters
        // (Becky / Ken / Dean / Sam) - not pack-authored principals. Cast order is the slot index: the first other man
        // is Dean (slot 1), the second is Sam (slot 2).
        var party = PartyScenario();
        var suitors = party.Cast
            .Where(member => DramaRoles.IsOtherMan(member.Role))
            .ToList();
        Assert.Equal(2, suitors.Count);
        Assert.All(suitors, member => Assert.Equal(DramaRoles.Other, member.Role));
        Assert.Equal(
            ["Dean", "Sam"],
            suitors.Select(member => member.DisplayName)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray());
        Assert.All(suitors, member => Assert.True(member.Principal));
        Assert.Equal(["char.dean", "char.sam"], suitors.Select(member => member.CharacterDefinitionId).ToArray());
        Assert.DoesNotContain(
            "char.party-other2",
            Kind<CharacterDefinition>("CharacterDefinition").Keys,
            StringComparer.Ordinal);

        // The genesis draft - the line the review screen and the planner read - carries BOTH with their own
        // definitions and their own presets.
        var input = GenesisInputFor(party);
        var draft = GenesisDraftBuilder.Build(input);
        var draftSuitors = draft.Seed.Agents
            .Where(agent => DramaRoles.IsOtherMan(agent.Role))
            .ToList();
        Assert.Equal(2, draftSuitors.Count);
        // The DRAFT is ordered by agent id (deterministic), not by cast order; the slot order is the cast order.
        Assert.Equal(
            ["Dean", "Sam"],
            draftSuitors.Select(agent => agent.DisplayName).OrderBy(name => name, StringComparer.Ordinal).ToArray());
        Assert.Equal(
            ["char.dean", "char.sam"],
            draftSuitors.Select(agent => agent.CharacterDefinitionId)
                .OrderBy(definition => definition, StringComparer.Ordinal)
                .ToArray());
        foreach (var agent in draftSuitors)
        {
            Assert.Contains("sex.oralSkill", agent.Dimensions.Keys);
            Assert.Contains("sex.sexualConfidence", agent.Dimensions.Keys);
        }

        // Capacity is not capped at two: the same pool rule names a third (and more) the moment a scenario casts one.
        Assert.True(DramaRoles.IsOtherMan("other3"));
        Assert.Equal(["other", "other2", "other3"], DramaRoles.PoolSlots(3));
    }

    // ── level proof (a2): the one-other-man Party plays its one-man content, second-man beats are absent ───────────

    [Fact]
    public void LevelProof_OneOtherManParty_PlaysOneManContent_AndSecondManBeatsAreAbsent()
    {
        var agents = new[]
        {
            AgentThen(Wife, "wife", LivingRoom),
            AgentThen(Husband, "husband", LivingRoom),
            AgentThen(Dean, "other", LivingRoom),
        };

        // One-man content is unchanged: the courted entry binds Dean (OtherMan 1) and is selectable.
        var courted = TrySelectAct(Act("compete.courted"), Wife, agents, ThemeLive());
        Assert.True(courted.Result is not null, "courted is ineligible: " + string.Join(" | ", courted.Report.Candidates.SelectMany(candidate => candidate.Failed)));
        Assert.Equal(Dean, courted.Result!.Bindings["other"]);

        // A beat that declares OtherMan 2 is simply ineligible: no second other-man character exists, and that is not a
        // missing-cast error.
        var compare = TrySelectAct(Act("compete.compare"), Wife, agents, ThemeLive());
        Assert.Null(compare.Result);
        Assert.Contains(
            compare.Report.Candidates.SelectMany(candidate => candidate.Failed),
            failure => failure.Contains("other2", StringComparison.Ordinal));
    }

    // ── level proof (b): a pool-bound beat binds whichever eligible suitor fits, and never mixes the two ───────────

    [Fact]
    public void LevelProofB_AnOtherBoundBeatBindsBySlotIndex_AndNeverMixesTheTwo()
    {
        // OPERATOR CORRECTION (2026-11-24): `other` is OtherMan 1 by CAST ORDER, not whichever suitor is handiest.
        // Case 1: Dean (1st) is in the kitchen; Sam (2nd) is with her. The beat bound to `other` must NOT slip to Sam —
        // it is ineligible because slot 1's man is not with her.
        var elsewhere = TrySelectCourted(deanLocation: Kitchen, samLocation: LivingRoom);
        Assert.Null(elsewhere.Result);

        // Case 1b: the 1st man is with her; the `other` slot binds Dean, and the one-on-one entry does not also bind
        // the second man.
        var withFirst = TrySelectCourted(deanLocation: LivingRoom, samLocation: Kitchen);
        Assert.NotNull(withFirst.Result);
        Assert.Equal(Dean, withFirst.Result!.Bindings["other"]);
        Assert.DoesNotContain("other2", withFirst.Result.Bindings.Keys);

        // Case 2, INELIGIBLE AFTER THE RIVAL'S WITHDRAWAL: Sam (the 2nd man) has withdrawn from Dean (the 1st), so the
        // one-on-one contest is over — the `not exists(rival-withdraw {b: other})` guard refuses it.
        var withdrawn = TrySelectCourted(
            deanLocation: LivingRoom,
            samLocation: Kitchen,
            extraFacts: [("rival-withdraw", [("a", Sam), ("b", Dean), ("what", "withdrew")])]);
        Assert.Null(withdrawn.Result);

        // A beat bound to one man cannot silently act on the other: the contract names the bound suitor, states that no
        // second suitor acts in his place, and carries the prohibition that keeps the two men from being merged.
        var payload = Act("compete.courted");
        var controls = new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
        {
            [Wife] = AgentControl.Engine,
            [Dean] = AgentControl.Engine,
        };
        var names = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [Wife] = "Becky", [Dean] = "Dean", [Sam] = "Sam", [Husband] = "Ken",
        };
        var contracts = ContractBuilder.Build(new ContractRequest(
            new StoryletEntry("compete.courted", 1, payload),
            withFirst.Result!.Bindings,
            [],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            3,
            [],
            controls,
            names,
            OtherManNames: ["Dean", "Sam"]));
        Assert.NotEmpty(contracts.Positions);
        Assert.Contains(
            contracts.Positions,
            position => position.Contract.MustInclude.Any(clause => clause.Contains("Dean", StringComparison.Ordinal)));
        Assert.All(
            contracts.Positions,
            position => Assert.Contains(
                ContractBuilder.OtherManBindingProhibition, position.Contract.MustNot));
    }

    // ── E4: the +1 topology, unit proof ─────────────────────────────────────────
    /// <summary>
    /// E4 (2026-12-01): adding the second man CHANGES THE TOPOLOGY. With one other man the <c>other2</c>-bound acts are
    /// ineligible (reported by name), and with two they are reachable - the same seed and the same state cannot play the
    /// same night, because a whole act family exists only in the two-man world. The second half of E4 (flipping the
    /// second man's OWN preset changes the beats he initiates) is measured by
    /// <c>ProfileDrivenDivergenceTests.SecondOtherManDivergence_HisOwnBeatsDiverge</c>; the night-level comparison still
    /// needs a one-suitor session harness (see D-150).
    /// </summary>
    [Fact]
    public void E4_OneOtherManCannotReachTheOther2Acts_AndTwoCan()
    {
        var compare = Act("compete.compare");
        var oneSuitor = TrySelectAct(
            compare,
            Wife,
            [
                AgentThen(Wife, "wife", LivingRoom),
                AgentThen(Husband, "husband", LivingRoom),
                AgentThen(Dean, "other", LivingRoom),
            ],
            ThemeLive());
        Assert.Null(oneSuitor.Result);
        Assert.Contains(
            oneSuitor.Report.Candidates.SelectMany(candidate => candidate.Failed),
            failure => failure.Contains("other2", StringComparison.Ordinal));

        Assert.True(
            Evaluate(compare.Preconditions, CompareState()),
            "with two suitors the comparison act is reachable in its own state");
    }

    // ── level proof (c): other2 beats require both suitors present ─────────────────────────────────────────────────

    [Fact]
    public void LevelProofC_Other2BeatsRequireBothSuitorsPresent()
    {
        // A beat declaring BOTH pool slots cannot bind with one other man in the cast: the binder reports the unfilled
        // slot by name instead of assigning the same man twice.
        var compare = Act("compete.compare");
        var oneSuitor = TrySelectAct(
            compare,
            wife: Wife,
            agents:
            [
                AgentThen(Wife, "wife", LivingRoom),
                AgentThen(Husband, "husband", LivingRoom),
                AgentThen(Dean, "other", LivingRoom),
            ],
            facts: ThemeLive());
        Assert.Null(oneSuitor.Result);
        Assert.Contains(
            oneSuitor.Report.Candidates.SelectMany(candidate => candidate.Failed),
            failure => failure.Contains("other2", StringComparison.Ordinal));

        // The precondition is also false when the second suitor is not on stage, even with the slot bound: the beat
        // needs BOTH men present (not necessarily in the same room).
        Assert.False(Evaluate(compare.Preconditions, RivalryState(withSam: false)));

        // With two suitors the pool binds both, and the comparison beat becomes reachable in its own state.
        Assert.Equal(2, DramaRoles.OtherBindings(new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = Wife, ["other"] = Dean, ["other2"] = Sam, ["husband"] = Husband,
        }).Count);
        Assert.True(Evaluate(compare.Preconditions, CompareState()));
    }

    // ── level proof (d): rivalry beats fire because the other man acted, and are ineligible when he did not ────────

    [Fact]
    public void LevelProofD_RivalryBeatsFireWhenTheOtherManActed_AndAreIneligibleWhenHeDidNot()
    {
        // One suitor interrupts the other because the other man got there first: READ `courted{a: other}`.
        var interrupts = Act("rival.interrupts");
        Assert.True(Evaluate(interrupts.Preconditions, WithFact(RivalryState(), "courted", [("a", Dean), ("b", Wife), ("what", "courted")])));
        Assert.False(Evaluate(interrupts.Preconditions, RivalryState()));
        Assert.Contains(
            "rival-interrupt",
            interrupts.Effects.SelectMany(FactTypes).ToList());

        // One makes his move while the other is away: READ `courted{a: other}` and the other man's ABSENCE.
        var opportunity = Act("rival.opportunity");
        var opportunityState = WithFact(
            RivalryState(deanLocation: Kitchen),
            "courted",
            [("a", Dean), ("b", Wife), ("what", "courted")]);
        Assert.True(Evaluate(opportunity.Preconditions, opportunityState));
        Assert.False(Evaluate(opportunity.Preconditions, RivalryState(deanLocation: Kitchen)));
        Assert.False(
            Evaluate(opportunity.Preconditions, WithFact(
                RivalryState(),
                "courted",
                [("a", Dean), ("b", Wife), ("what", "courted")])),
            "the other man must be AWAY for the opportunity beat");
        Assert.Contains("rival-opportunity", opportunity.Effects.SelectMany(FactTypes).ToList());

        // One ups the other because the other man interrupted/moved first: READ the other man's rival fact.
        var oneUps = Act("rival.one-ups");
        Assert.True(Evaluate(oneUps.Preconditions, WithFact(RivalryState(), "rival-interrupt", [("a", Dean), ("b", Sam), ("what", "walked-in")])));
        Assert.False(Evaluate(oneUps.Preconditions, RivalryState()));
        Assert.Contains("rival-one-up", oneUps.Effects.SelectMany(FactTypes).ToList());

        // One withdraws because the other outdid him: READ the other man's one-up / the comparison.
        var withdraws = Act("rival.withdraws");
        Assert.True(Evaluate(withdraws.Preconditions, WithFact(RivalryState(), "rival-one-up", [("a", Dean), ("b", Sam), ("what", "raised-the-offer")])));
        Assert.False(Evaluate(withdraws.Preconditions, RivalryState()));
        Assert.Contains("rival-withdraw", withdraws.Effects.SelectMany(FactTypes).ToList());

        // The rule is symmetric: the same four acts fire in the other orientation, so either man can be the one who
        // acts because the other did. `other`/`other2` are pool slots, not fixed men.
        var symmetric = WithFact(RivalryState(), "courted", [("a", Sam), ("b", Wife), ("what", "courted")]);
        Assert.True((bool)CelEvaluator.Evaluate(
            CelParser.Parse(interrupts.Preconditions),
            symmetric,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["wife"] = Wife, ["other"] = Sam, ["other2"] = Dean, ["husband"] = Husband,
            }));
    }

    // ── level proof (e): the competition spark ignites with two suitors, never with one ───────────────────────────

    [Fact]
    public void LevelProofE_TheCompetitionSparkIgnitesWithTwoSuitors_AndNotWithOne()
    {
        var spark = Act("theme.competition.spark");
        var view = CompetitionView();

        // The formula reads BOTH men, which is what makes one suitor a zero rather than a weaker competition.
        Assert.True(SparkFormulas.For("competition").ReadsOther);
        Assert.True(SparkFormulas.For("competition").ReadsSecondOther);

        // SPARK PRESENCE FIX (2026-11-24, changed expectation): the spark no longer carries a presence clause at all.
        // The second man is required by the FORMULA (ReadsSecondOther makes one suitor a zero), and the acts/capability
        // gate are what refuse a competition that cannot happen; the precondition is the world's `true` test.
        Assert.True(Evaluate(spark.Preconditions, RivalryState()));
        Assert.True(Evaluate(spark.Preconditions, RivalryState(withSam: false)));
        Assert.Equal("true", spark.Preconditions);

        // With two suitors bound the probability is positive and the real ignition pass catches it on a real roll.
        var two = SparkCandidateOf(spark, "sam");
        var plan = FirstIgnition(two, view);
        Assert.Equal("competition", plan.Report.IgnitedTheme);
        Assert.True(plan.Report.Sparks[0].Probability > 0m);

        // With one suitor the formula scores 0 on every beat: nothing can make the theme ignite, which is exactly the
        // operator's rule that competition needs more than one man courting her.
        var one = SparkCandidateOf(spark, other2: null);
        for (var beat = 1; beat <= 100; beat++)
        {
            var single = ThemeIgnition.Plan([one], ThemeState.None, view, sceneOpen: false, Weights(), beat, 7UL);
            Assert.Equal(0m, single.Report.Sparks[0].Probability);
            Assert.Null(single.Report.IgnitedTheme);
        }

        // Discovery is the branch where he stops being unaware/amused; competition is a concealment-adjacent theme.
        // THEME-MODEL MIGRATION (2026-11-24, changed expectation): the branch holds no slot, so the old allowlisted pair is
        // gone — the pair is neither compatible nor incompatible (there is no theme to pair with).
        Assert.False(ThemeIgnition.Compatible("competition", "public-discovery"));
        Assert.DoesNotContain(
            ThemeIgnition.CompatibleTable(),
            pair => pair.Contains("public-discovery", StringComparison.Ordinal));
    }

    // ── level proof (f): no competition act requires or produces group contact ───────────────────────────────────

    [Fact]
    public void LevelProofF_NoCompetitionActRequiresOrProducesGroupContact()
    {
        var acts = CompetitionActs();
        // E2 (2026-12-01): the men-only status exchange is a competition act too. EROTIC-ARC PHASE 3 (2026-12-02) adds
        // the eight opposed register rows of the four competition/rivalry pivots, so eleven -> nineteen.
        Assert.Equal(19, acts.Count);

        var contactFacts = new[] { "intimacy-step", "consensual-contact", "desire-spoken", "shared-pleasure", "finish" };
        foreach (var entry in acts)
        {
            var payload = entry.Payload;
            var gate = payload.Preconditions;

            // Co-presence is explicitly allowed, but the men never touch each other and no act makes them one lover. A
            // positive `together(other, other2)` would be the group shape — EXCEPT in a men-only act (no wife bound),
            // which is the E2 status exchange and not a group scene with her.
            if (payload.Roles.Any(role => string.Equals(role.Name, "wife", StringComparison.Ordinal)))
            {
                Assert.DoesNotContain(
                    "together(other, other2)",
                    gate.Replace("not together(other, other2)", string.Empty, StringComparison.Ordinal),
                    StringComparison.Ordinal);
            }
            foreach (var factType in contactFacts)
            {
                Assert.DoesNotContain(
                    $"fact('{factType}'",
                    string.Join(" ", payload.Effects.Concat(payload.Checks.SelectMany(check => check.Outcomes).SelectMany(outcome => outcome.Effects))),
                    StringComparison.Ordinal);
            }

            foreach (var clause in GroupProhibitions)
            {
                Assert.Contains(clause, payload.Contract.MustNot);
            }

            // At most ONE other man is a rendering position in any beat: she is never staged with both men at once.
            var renderingSuitors = payload.Roles
                .Where(role => role.Renders && DramaRoles.IsOtherMan(role.Name))
                .ToList();
            Assert.True(renderingSuitors.Count <= 1, entry.Id + " renders both other men");
        }

        // The co-presence beats exist (the interruption needs both men in the room), which is the model's "the engine
        // needs the rivals co-present without a group act".
        var interrupts = Act("rival.interrupts");
        Assert.Contains("together(wife, other)", interrupts.Preconditions, StringComparison.Ordinal);
        Assert.Contains("together(wife, other2)", interrupts.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("together(other, other2)", interrupts.Preconditions, StringComparison.Ordinal);
    }

    // ── COMPETITION START FIX (2026-11-24): the entry is a one-on-one courtship ────────────────────────────────────

    [Fact]
    public void LevelProofG_CourtedEntryNeedsOneSuitorInTheRoom_AndRefusesWithdrawalOrChoice()
    {
        var courted = Act("compete.courted");

        // The second suitor is no longer a role of the entry and neither of his presence clauses is in the gate.
        Assert.DoesNotContain(courted.Roles, role => string.Equals(role.Name, "other2", StringComparison.Ordinal));
        Assert.DoesNotContain("present(other2)", courted.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("not together(other2, wife)", courted.Preconditions, StringComparison.Ordinal);

        // ONE suitor in the room, the other off stage: the entry is eligible.
        var one = RivalryState(withSam: false);
        one.AddFact("theme-ignited", Args(new (string, object)[] { ("theme", "competition") }), clockMinute: 20);
        Assert.True(Evaluate(courted.Preconditions, one), "a one-on-one courtship must start with the rival off stage");
        Assert.False(one.IsPresent(Sam));

        // The RIVAL has withdrawn from him: the entry is refused by name.
        var rivalGone = WithFact(one, "rival-withdraw", new (string, object)[] { ("a", Sam), ("b", Dean), ("what", "withdrew") });
        Assert.False(Evaluate(courted.Preconditions, rivalGone), "a withdrawn rival ends the competition entry");

        // She has chosen: the entry is refused.
        var chosen = WithFact(one, "chose", new (string, object)[] { ("a", Wife), ("b", Dean), ("unchosen", Sam) });
        Assert.False(Evaluate(courted.Preconditions, chosen), "a choice ends the courtship");

        // The acting suitor's own withdrawal also refuses it.
        var ownGone = WithFact(one, "rival-withdraw", new (string, object)[] { ("a", Dean), ("b", Sam), ("what", "withdrew") });
        Assert.False(Evaluate(courted.Preconditions, ownGone), "the acting suitor cannot court after withdrawing");
    }

    // ── the act table (4 rivalry + 6 competition, each with a fact and a consumer outside its writer) ─────────────

    [Fact]
    public void TheActTable_IsFourRivalryActsAndSixCompetitionActs_EachWithAFactItsRivalReads()
    {
        var acts = CompetitionActs();
        var rivalry = acts.Where(entry => entry.Id.StartsWith("rival.", StringComparison.Ordinal)).ToList();
        var competition = acts.Where(entry => entry.Id.StartsWith("compete.", StringComparison.Ordinal)).ToList();
        // E2 (2026-12-01): five rivalry acts now - the men-only status exchange was added. EROTIC-ARC PHASE 3
        // (2026-12-02): the two rivalry pivots' four register rows (one-ups.scornful/desperate,
        // opportunity.calculating/impulsive) and the two competition pivots' four (compare.confident/ashamed,
        // keep-guessing.enjoying/anxious) join their bases — nine rivalry and ten competition.
        Assert.Equal(9, rivalry.Count);
        Assert.Equal(10, competition.Count);
        Assert.All(acts, entry => Assert.Contains("theme:competition", entry.Payload.Tags));

        // Each rivalry act writes its own fact, and the OTHER acts read it (a consumer outside its writer).
        var expected = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["rival.interrupts"] = "rival-interrupt",
            ["rival.opportunity"] = "rival-opportunity",
            ["rival.one-ups"] = "rival-one-up",
            ["rival.withdraws"] = "rival-withdraw",
            ["rival.status"] = "rival-status",
        };
        foreach (var (actId, factType) in expected)
        {
            var act = Act(actId);
            Assert.Contains(factType, act.Effects.SelectMany(FactTypes).ToList());
            // The consumer may be another rivalry act (one-ups reads the interruption) or a competition act (the loser's
            // reaction and the withdrawn man's own courting both read the withdrawal). The rule is "outside its writer".
            Assert.Contains(
                acts.Where(other => other.Id != actId),
                other => other.Payload.Preconditions.Contains($"fact('{factType}'", StringComparison.Ordinal));
        }

        // The competition chain: he courts, the second takes his turn, she compares, keeps them guessing, chooses, and
        // the unchosen man reacts. Every step reads the previous one.
        Assert.Contains("courted", Act("compete.courted").Effects.SelectMany(FactTypes).ToList());
        Assert.Contains("courted", Act("compete.courted-again").Effects.SelectMany(FactTypes).ToList());
        Assert.Contains("compared", Act("compete.compare").Effects.SelectMany(FactTypes).ToList());
        Assert.Contains("kept-guessing", Act("compete.keep-guessing").Effects.SelectMany(FactTypes).ToList());
        Assert.Contains("chose", Act("compete.chooses").Effects.SelectMany(FactTypes).ToList());
        Assert.Contains("rival-withdraw", Act("compete.after-choice").Effects.SelectMany(FactTypes).ToList());
        Assert.Contains("fact('courted'", Act("compete.compare").Preconditions, StringComparison.Ordinal);
        Assert.Contains("fact('compared'", Act("compete.keep-guessing").Preconditions, StringComparison.Ordinal);
        Assert.Contains("fact('kept-guessing'", Act("compete.chooses").Preconditions, StringComparison.Ordinal);
        Assert.Contains("fact('chose'", Act("compete.after-choice").Preconditions, StringComparison.Ordinal);

        // The choice is ONE man and the other left out: the fact carries both, and no act writes a both-lovers fact.
        var chose = Act("compete.chooses").Effects.Single(effect => effect.Contains("fact('chose'", StringComparison.Ordinal));
        Assert.Contains("b: other", chose, StringComparison.Ordinal);
        Assert.Contains("unchosen: other2", chose, StringComparison.Ordinal);
    }

    // ── EROTIC-ARC PHASE 3: the competition and rivalry pivots' opposed registers ─────────────────────────────────

    /// <summary>
    /// The competition and rivalry pivots' register rows are ALTERNATIVES for the same moment, not a ladder. Each register
    /// row is its base act's whole beat — the exact same precondition (so the same theme/presence requirement, the same
    /// committed fact and its one-shot guard), the same committed fact(s), the same roles, tags and must-not list — with
    /// its own interest and one state delta. Because the committed fact is the base's, the base's existence guard spends
    /// the whole pivot once any of the rows has fired, and every downstream read is unchanged.
    /// </summary>
    [Fact]
    public void TheCompetitionAndRivalryPivots_HaveOpposedRegistersThatAreAlternativesForTheSameMoment()
    {
        foreach (var (pivot, registers) in new[]
                 {
                     ("compete.compare", new[] { "confident", "ashamed" }),
                     ("compete.keep-guessing", new[] { "enjoying", "anxious" }),
                     ("rival.one-ups", new[] { "scornful", "desperate" }),
                     ("rival.opportunity", new[] { "calculating", "impulsive" }),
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

                // Same moment: the base's ENTIRE precondition — theme gate, presence and the committed fact's one-shot
                // guard — is unchanged on the register row.
                Assert.Equal(baseAct.Preconditions, payload.Preconditions);

                // Same committed fact(s): every fact the base writes, the register writes too, so the guard spends the
                // whole pivot and every downstream read is the same. One register state delta is added.
                foreach (var fact in baseFacts)
                {
                    Assert.Contains(fact, payload.Effects);
                }

                Assert.Equal(baseAct.Effects.Count + 1, payload.Effects.Count);

                // Same act shape and family tags.
                Assert.Equal(baseAct.Tags, payload.Tags);
                Assert.Equal(
                    baseAct.Roles.Select(role => role.Name),
                    payload.Roles.Select(role => role.Name));

                // The register is priced on its own dims and named in the contract, so the page shows HOW he does it.
                Assert.NotEqual(baseAct.Interest, payload.Interest);
                Assert.Contains(
                    "The register is " + register + ": ",
                    string.Join(" ", payload.Contract.MustInclude),
                    StringComparison.Ordinal);
            }
        }
    }

    // ── helpers: the real pack ────────────────────────────────────────────────────────────────────────────────────

    private static Storylet Act(string id) => Payload<Storylet>("Storylet", id);

    private static IReadOnlyList<StoryletEntry> CompetitionActs()
        => Directory.EnumerateFiles(
                Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet"), "compete.*.md")
            .Concat(Directory.EnumerateFiles(
                Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet"), "rival.*.md"))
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

    private static CharacterDefinition CharacterDefinition(string id) => Payload<CharacterDefinition>("CharacterDefinition", id);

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

    /// <summary>
    /// The slot-model fixture: add a SECOND scenario other man to the Party setup. Both other men carry the family role
    /// `other`; the cast order (Dean, then the added man) is the slot index. Nothing here invents a pack character: the
    /// added man is a scenario-cast member with a pack character definition that already exists.
    /// </summary>
    private static ScenarioSetup WithOtherMan(ScenarioSetup setup, string agentId, string displayName)
    {
        var wife = setup.Cast.Single(member => member.Role == DramaRoles.Wife).AgentId;
        var husband = setup.Cast.Single(member => member.Role == DramaRoles.Husband).AgentId;
        var firstOther = setup.Cast.First(member => DramaRoles.IsOtherMan(member.Role)).AgentId;

        var cast = setup.Cast
            .Append(new CastMember(agentId, displayName, "char.dean", DramaRoles.Other, CastControl.Engine, true, []))
            .ToList();
        var pairs = setup.Pairs
            .Append(new PairDefinition(wife, agentId, null, []))
            .Append(new PairDefinition(husband, agentId, null, []))
            .Append(new PairDefinition(firstOther, agentId, null, []))
            .ToList();
        var presence = setup.StartPresence
            .Append(new Presence(agentId, LivingRoom))
            .ToList();

        return setup with { Cast = cast, Pairs = pairs, StartPresence = presence };
    }

    private static SortedDictionary<string, T> Kind<T>(string kind)
        where T : class
    {
        var result = new SortedDictionary<string, T>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(
                     Path.Combine(TestRepositoryRoot.Find(), "content", "drama", kind), "*.md"))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            result[entry.EntryId] = (T)payload;
        }

        return result;
    }

    private static GenesisInput GenesisInputFor(ScenarioSetup setup)
    {
        var engine = Kind<EngineSettings>("EngineSettings").Values.Single();
        return new GenesisInput(
            SessionId: "session-multi-other",
            ScenarioId: setup.OpeningStoryletIds.FirstOrDefault() ?? "party",
            SetupVersion: 1,
            PinnedCatalog: new SortedDictionary<string, SortedDictionary<string, int>>(StringComparer.Ordinal),
            SeedValue: 4242,
            Mode: GenesisSeedMode.Review,
            Setup: setup,
            Session: DramaFixtures.Settings(),
            Characters: Kind<CharacterDefinition>("CharacterDefinition"),
            Presets: Kind<CharacterPreset>("CharacterPreset"),
            OriginTypes: Kind<OriginType>("OriginType"),
            GenesisRules: Kind<GenesisRule>("GenesisRule"),
            CompatibilityRules: Kind<CompatibilityRule>("CompatibilityRule"),
            FactTypes: Kind<FactType>("FactType"),
            Roles: Kind<RoleDefinition>("RoleDefinition"),
            Reasons: Kind<ReasonDefinition>("ReasonDefinition"),
            Engine: engine,
            BoundRoleIds: ["wife", "husband", "other", "other2"]);
    }

    // ── helpers: the CEL state ────────────────────────────────────────────────────────────────────────────────────

    private static readonly string[] AgentDimensions =
    [
        "need.attention", "need.sexual", "need.climax", "affect.guilt", "affect.tension", "affect.jealousy", "affect.arousal",
        "affect.thrill", "affect.confidence", "disposition.assertiveness", "disposition.boundaryFirmness", "disposition.warmth",
        "disposition.conscience", "disposition.attentiveness", "disposition.compersion", "drive.persistence",
        "drive.pursuit",
    ];

    private static FakeCelState RivalryState(
        bool withSam = true,
        string deanLocation = LivingRoom,
        string samLocation = LivingRoom)
    {
        var state = new FakeCelState();
        state.SetPresence(Wife, LivingRoom);
        state.SetPresence(Husband, LivingRoom);
        state.SetPresence(Dean, deanLocation);
        if (withSam)
        {
            state.SetPresence(Sam, samLocation);
        }

        foreach (var agent in withSam ? new[] { Wife, Husband, Dean, Sam } : new[] { Wife, Husband, Dean })
        {
            foreach (var dimension in AgentDimensions)
            {
                state.SetAgentDimension(agent, dimension, 50m);
            }
        }

        state.SetAgentDimension(Wife, "need.attention", 60m);
        state.SetAgentDimension(Wife, "need.sexual", 55m);
        state.SetAgentDimension(Sam, "affect.jealousy", 45m);
        state.SetAgentDimension(Sam, "affect.tension", 30m);
        state.SetAgentDimension(Sam, "disposition.conscience", 40m);
        state.SetAgentDimension(Dean, "affect.jealousy", 45m);
        state.SetDyadDimension(Wife, Dean, "attraction", 60m);
        state.SetDyadDimension(Wife, Sam, "attraction", 55m);
        state.SetDyadDimension(Dean, Sam, "rivalry", 20m);
        state.AddFact(
            "theme-ignited",
            Args([("theme", "competition"), ("slot", "dominant"), ("class", "scene-transforming"), ("step", 1m)]),
            clockMinute: 10);
        return state;
    }

    private static FakeCelState CompareState()
    {
        var state = WithFact(
            RivalryState(samLocation: Kitchen),
            "courted",
            [("a", Dean), ("b", Wife), ("what", "courted")]);
        return WithFact(state, "courted", [("a", Sam), ("b", Wife), ("what", "took-his-turn")]);
    }

    private static FakeCelState CompetitionView()
    {
        var state = RivalryState();
        foreach (var dimension in new[] { "disposition.selfRegard", "disposition.impulseControl" })
        {
            state.SetAgentDimension(Wife, dimension, 50m);
        }

        state.SetAgentDimension(Husband, "disposition.attentiveness", 20m);
        state.SetAgentDimension(Husband, "disposition.compersion", 50m);
        return state;
    }

    private static FakeCelState WithFact(
        FakeCelState state,
        string factType,
        (string Key, object Value)[] args)
    {
        state.AddFact(factType, Args(args), clockMinute: 20);
        return state;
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
            ["wife"] = Wife, ["other"] = Dean, ["other2"] = Sam, ["husband"] = Husband,
        };

    private static bool Evaluate(string precondition, FakeCelState state)
        => (bool)CelEvaluator.Evaluate(CelParser.Parse(precondition), state, Bindings());

    // ── helpers: selection through the real binder and selector ─────────────────────────────────────────────────

    private static SelectionOutcome TrySelectCourted(
        string deanLocation,
        string samLocation,
        IReadOnlyList<(string Type, (string Key, object Value)[] Args)>? extraFacts = null)
        => TrySelectAct(
            Act("compete.courted"),
            Wife,
            [
                AgentThen(Wife, "wife", LivingRoom),
                AgentThen(Husband, "husband", LivingRoom),
                AgentThen(Dean, "other", deanLocation),
                AgentThen(Sam, "other2", samLocation),
            ],
            ThemeLive(extraFacts));

    private static SelectionOutcome TrySelectAct(
        Storylet payload,
        string wife,
        IReadOnlyList<AgentRuntime> agents,
        IReadOnlyList<Fact> facts)
    {
        var storylet = new StoryletEntry("test", 1, payload);
        var state = DramaFixtures.State(
            agents: agents,
            dyads:
            [
                DramaFixtures.Dyad(Wife, Dean, attraction: 60m),
                DramaFixtures.Dyad(Wife, Sam, attraction: 55m),
                DramaFixtures.Dyad(Dean, Sam),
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
            [],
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
                     ("drive.pursuit", 60m), ("affect.jealousy", 45m), ("affect.tension", 20m),
                     ("disposition.conscience", 45m), ("disposition.assertiveness", 55m), ("drive.persistence", 50m),
                     ("need.sexual", 55m), ("need.attention", 60m), ("affect.arousal", 40m),
                 })
        {
            agent.Dims[dimension] = value;
        }

        return agent;
    }

    private static List<Fact> ThemeLive(
        IReadOnlyList<(string Type, (string Key, object Value)[] Args)>? extra = null)
    {
        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact(
                "f-theme",
                "theme-ignited",
                args: [("theme", "competition"), ("slot", "dominant"), ("class", "scene-transforming"), ("step", 1m)]),
        };

        if (extra is not null)
        {
            foreach (var (type, args) in extra)
            {
                facts.Add(DramaFixtures.MakeFact("f-" + type, type, args: args));
            }
        }

        return facts;
    }

    // ── helpers: ignition ─────────────────────────────────────────────────────────────────────────────────────────

    private static SparkCandidate SparkCandidateOf(Storylet payload, string? other2)
        => new(
            new StoryletEntry("theme.competition.spark", 1, payload),
            "competition",
            "scene-transforming",
            payload.ThemeCondition,
            true,
            null,
            Wife,
            Dean,
            Husband,
            ActCapability.Now,
            other2);

    private static IReadOnlyDictionary<string, decimal> Weights()
        => new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["competition"] = 1m };

    private static ThemeIgnitionPlan FirstIgnition(SparkCandidate spark, FakeCelState view)
    {
        for (var beat = 1; beat <= 200; beat++)
        {
            var plan = ThemeIgnition.Plan([spark], ThemeState.None, view, sceneOpen: false, Weights(), beat, 7UL);
            if (plan.Report.IgnitedTheme is not null)
            {
                return plan;
            }
        }

        throw new InvalidOperationException("the competition spark did not ignite in 200 beats");
    }

    // ── helpers: effects ─────────────────────────────────────────────────────────────────────────────────────────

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
