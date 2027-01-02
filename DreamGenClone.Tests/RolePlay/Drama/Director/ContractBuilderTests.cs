using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

public sealed class ContractBuilderTests
{
    private static readonly SortedDictionary<string, string> Bindings = new(StringComparer.Ordinal)
    {
        ["wife"] = "becky",
        ["other"] = "dean",
        ["husband"] = "ken",
    };

    [Fact]
    public void Build_ProducesOnePositionPerRenderingRoleInRoleOrder()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "ladder.1c",
            roles:
            [
                DramaFixtures.Role("other", order: 1),
                DramaFixtures.Role("wife", order: 0),
                DramaFixtures.Role("husband", order: 2, renders: false),
            ]);

        var positions = Build(storylet).Positions;

        Assert.Equal(2, positions.Count);
        Assert.Equal("becky", positions[0].AgentId);
        Assert.Equal("dean", positions[1].AgentId);
        Assert.Equal(AgentControl.Engine, positions[0].Control);
    }

    [Fact]
    public void Build_AddsTheCommittedOutcomeClausesToTheSubjectsPositionOnly()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "ladder.1c",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            checks:
            [
                DramaFixtures.Check(
                    "crossing",
                    outcomes:
                    [
                        DramaFixtures.Outcome("cross", mustInclude: ["her hand settles on his"], mustNot: ["explicit anatomy"]),
                        DramaFixtures.Outcome("resist", mustInclude: ["she steps back"]),
                    ]),
            ]);

        var positions = Build(
            storylet,
            checks: [new ResolvedCheck("crossing", OutcomeClass.Crossing, "becky", new PropensityTerms(0.5m, 1m, 0.5m), 0.25m, "cross")]).Positions;

        var wife = positions.Single(position => position.AgentId == "becky");
        var otherMan = positions.Single(position => position.AgentId == "dean");

        Assert.Contains("her hand settles on his", wife.Contract.MustInclude);
        Assert.Contains("explicit anatomy", wife.Contract.MustNot);
        Assert.DoesNotContain("her hand settles on his", otherMan.Contract.MustInclude);
    }

    [Fact]
    public void Build_GivesTheActorItsCovertActionAndTheObserverWhatItNoticed()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "ladder.1c",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1), DramaFixtures.Role("husband", order: 2)],
            contract: new StoryletContract(
                [],
                [],
                "stop at the touch",
                [DramaFixtures.Covert("knee", "other", noticing: [new Noticing("husband", "0.5")])]));

        var positions = Build(
            storylet,
            noticing: [new ResolvedNoticing("knee", "ken", 0.5m, 0.1m, true)]).Positions;

        var dean = positions.Single(position => position.AgentId == "dean");
        var ken = positions.Single(position => position.AgentId == "ken");

        Assert.Equal(new[] { "knee" }, dean.Contract.CovertActionIds);
        Assert.Empty(dean.Contract.NoticedActionIds);
        Assert.Empty(ken.Contract.CovertActionIds);
        Assert.Equal(new[] { "knee" }, ken.Contract.NoticedActionIds);
    }

    [Fact]
    public void Build_CarriesTheTempoBandTheRungAndTheBoundaryIds()
    {
        var storylet = DramaFixtures.MakeStorylet("ladder.1c", roles: [DramaFixtures.Role("wife")]);

        var position = Assert.Single(Build(storylet, rung: 3, boundaryRuleIds: ["boundary.no-same-sex"]).Positions);

        Assert.Equal("tempo.steady", position.Contract.TempoId);
        Assert.Equal(3, position.Contract.IntensityCeiling);
        Assert.Equal(200, position.Contract.WordTarget.Min);
        Assert.Equal(400, position.Contract.WordTarget.Max);
        Assert.Equal(new[] { "boundary.no-same-sex" }, position.Contract.BoundaryRuleIds);
    }

    [Fact]
    public void Build_KeepsTheOperatorControlForAnOperatorAgent()
    {
        var storylet = DramaFixtures.MakeStorylet("couple.time", roles: [DramaFixtures.Role("husband")]);

        var position = Assert.Single(Build(storylet).Positions);

        Assert.Equal("ken", position.AgentId);
        Assert.Equal(AgentControl.Operator, position.Control);
    }

    [Fact]
    public void Build_ThrowsWhenARenderingRoleIsUnbound()
    {
        var storylet = DramaFixtures.MakeStorylet("ladder.1c", roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("host", order: 1)]);

        var ex = Assert.Throws<DramaConfigurationException>(() => Build(storylet));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("host", ex.Message);
    }

    [Fact]
    public void Render_IsDeterministicTextWithTheContractClauses()
    {
        var storylet = DramaFixtures.MakeStorylet("ladder.1c", roles: [DramaFixtures.Role("wife")]);

        var contract = Assert.Single(Build(storylet).Positions).Contract;
        var first = ContractBuilder.Render(contract);
        var second = ContractBuilder.Render(contract);

        Assert.Equal(first, second);
        Assert.DoesNotContain("position becky", first);
        Assert.Contains("Pace: ", first);
        Assert.Contains("Words: 200-400", first);
        Assert.Contains("Stop when: stop when the beat is done", first);
    }

    [Fact]
    public void Build_FallsFlat_ReplacesTheSuccessClauseWithTheFailureInstruction()
    {
        const string success = "Get him alone for a few minutes and remember why she married him.";
        const string failure = "the attempt is made and it goes nowhere";
        var storylet = CoupleTime(success, failure);

        var position = Assert.Single(Build(
            storylet,
            checks: [Check("falls-flat")]).Positions);

        // The template's action clause is the attempt as it reads when it succeeds. A resolved failure replaces it; it
        // is not appended beside it, so the writer is never told to land an attempt the engine decided did not land.
        Assert.DoesNotContain(success, position.Contract.MustInclude);
        Assert.Contains(failure, position.Contract.MustInclude);

        var rendered = ContractBuilder.Render(position.Contract);
        Assert.DoesNotContain(success, rendered);
        Assert.Contains(failure, rendered);
        Assert.Contains("This branch does NOT land", rendered);
        Assert.DoesNotContain("This branch lands", rendered);
        Assert.Contains("falls-flat", rendered);
    }

    [Fact]
    public void Build_Lands_KeepsTheSuccessClauseAndStatesThatItLanded()
    {
        const string success = "Get him alone for a few minutes and remember why she married him.";
        const string failure = "the attempt is made and it goes nowhere";
        var storylet = CoupleTime(success, failure);

        var position = Assert.Single(Build(
            storylet,
            checks: [Check("lands")]).Positions);

        Assert.Contains(success, position.Contract.MustInclude);
        Assert.DoesNotContain(failure, position.Contract.MustInclude);

        var rendered = ContractBuilder.Render(position.Contract);
        Assert.Contains(success, rendered);
        Assert.DoesNotContain(failure, rendered);
        Assert.Contains("This branch lands", rendered);
        Assert.DoesNotContain("does NOT land", rendered);
    }

    [Theory]
    // Acceptance: a lands contract for every class states the action AND the success. The action is no longer dropped
    // for any class (the live wife.keep-distance failure was a Perception contract with no behaviour at all).
    [InlineData(OutcomeClass.Crossing)]
    [InlineData(OutcomeClass.Disclosure)]
    [InlineData(OutcomeClass.Perception)]
    [InlineData(OutcomeClass.Commitment)]
    [InlineData(OutcomeClass.Presence)]
    public void Build_Lands_EveryClassCarriesTheActionAndTheSuccess(OutcomeClass outcomeClass)
    {
        const string action = "Say the thing that makes it allowed.";
        var storylet = ClassStorylet(outcomeClass);

        var position = Assert.Single(Build(
            storylet,
            checks: [ClassCheck(outcomeClass, "lands")],
            agentNames: Names).Positions);
        var rendered = ContractBuilder.Render(position.Contract);

        Assert.Contains(action, position.Contract.MustInclude);
        Assert.Contains(action, rendered, StringComparison.Ordinal);
        var outcome = Assert.Single(position.Contract.ResolvedOutcomes!);
        Assert.True(outcome.Lands);
        Assert.NotEmpty(outcome.PlayableClauses!);
        Assert.Contains("This branch lands", rendered, StringComparison.Ordinal);
    }

    [Theory]
    // Every load-bearing class, on both branches, must render a playable instruction that is specific to the decision.
    // The expected fragment must appear and the other branch's fragment must not. An ATTEMPT class's non-landing
    // fragments say the attempt IS made and goes nowhere: the clause cannot be satisfied by writing no attempt at all.
    // Perception and Presence are decided states, not attempts: their fragments never say "attempt". A Crossing that
    // does not land says only that the line holds; the branch's own must-include names WHY (a refusal, or the actor's
    // own resolve - the temptation shape), so the generic clause never asserts a refusal the beat did not author.
    [InlineData(OutcomeClass.Crossing, true, "crosses the line", "does not cross the line")]
    [InlineData(OutcomeClass.Crossing, false, "does not cross the line with Ken", "the physical step the branch names is shown")]
    [InlineData(OutcomeClass.Disclosure, true, "the disclosure is actually made", "tries to tell Ken")]
    [InlineData(OutcomeClass.Disclosure, false, "tries to tell Ken and is refused", "the disclosure is actually made")]
    [InlineData(OutcomeClass.Perception, true, "notices something about Ken", "does not notice")]
    [InlineData(OutcomeClass.Perception, false, "Ken does not notice", "notices something about Ken")]
    [InlineData(OutcomeClass.Commitment, true, "commits to Ken", "tries to commit to Ken")]
    [InlineData(OutcomeClass.Commitment, false, "tries to commit to Ken and is refused", "commits to Ken")]
    [InlineData(OutcomeClass.Presence, true, "is present in the moment", "is not present")]
    [InlineData(OutcomeClass.Presence, false, "is not present in the moment the beat establishes", "is present in the moment")]
    public void Build_EveryClassAndBranch_RendersABranchSpecificClause(
        OutcomeClass outcomeClass,
        bool lands,
        string expected,
        string opposite)
    {
        var outcomeId = lands ? "lands" : "falls-flat";
        var storylet = ClassStorylet(outcomeClass);

        var position = Assert.Single(Build(
            storylet,
            checks: [ClassCheck(outcomeClass, outcomeId)],
            agentNames: Names).Positions);
        var rendered = ContractBuilder.Render(position.Contract);

        // The resolved-outcome line and the lands/does-not-land line are unchanged and additive.
        Assert.Contains($"Resolved outcome: check 'beat' took branch '{outcomeId}'", rendered, StringComparison.Ordinal);
        Assert.Contains(lands ? "This branch lands" : "This branch does NOT land", rendered, StringComparison.Ordinal);
        Assert.Contains(expected, rendered, StringComparison.Ordinal);
        Assert.DoesNotContain(opposite, rendered, StringComparison.Ordinal);

        // No must-not forbids the thing the resolved branch requires.
        Assert.DoesNotContain(position.Contract.MustNot, ForbidsNoticing);
    }

    /// <summary>
    /// A Perception check whose subject is the ACTOR (this fixture's action is the behaviour "Say the thing that makes
    /// it allowed.", so the subject is not a watcher). A non-landing Perception branch is not a failed attempt - the
    /// perceiver simply does not notice - and the perceiver is the counterpart (Ken), never the actor the check's
    /// subject names (Becky). The clause composes Becky's action with Ken's non-noticing: neither half is dropped.
    /// </summary>
    [Fact]
    public void Build_PerceptionFallsFlat_StatesTheNonEventAndKeepsItPlayable()
    {
        var storylet = ClassStorylet(OutcomeClass.Perception);

        var position = Assert.Single(Build(
            storylet,
            checks: [ClassCheck(OutcomeClass.Perception, "falls-flat")],
            agentNames: Names).Positions);
        var rendered = ContractBuilder.Render(position.Contract);

        Assert.Contains(
            "What Becky does: Say the thing that makes it allowed. Ken does not notice; the moment passes unremarked "
            + "and nothing about Becky registers.",
            rendered,
            StringComparison.Ordinal);
        // A non-landing Perception NEGATES its action ("the perceiver does not notice"), so the action must not be a
        // verifier-checked must-include: "Say the thing that makes it allowed" beside "Ken does not notice" is the
        // contradiction that killed the 2026-11-19 session at step 7 with two mutually exclusive must-include misses on
        // one branch. The action still travels as a rendered playable clause, where the writer sees it.
        Assert.DoesNotContain("Say the thing that makes it allowed.", position.Contract.MustInclude);
        Assert.DoesNotContain("Becky does not notice", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("attempt", rendered, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("goes nowhere", rendered, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(position.Contract.MustNot, ForbidsNoticing);
    }

    /// <summary>
    /// The branch's must-include (written by the Agenda/Theme converters through <see cref="BranchWording"/>) and the
    /// contract builder's playable clause must state the SAME decision for every class and branch. The live
    /// DRAMA-VER-001 case disagreed: the must-include said "the attempt is made and it goes nowhere" while the
    /// Perception clause said Becky did not notice - two opposite instructions to the writer. Since iteration 10 an
    /// attempt class's refusal is anchored on "does not land" and NAMES the act, so that is the agreement marker.
    /// </summary>
    [Theory]
    [InlineData(OutcomeClass.Crossing, "does not land")]
    [InlineData(OutcomeClass.Disclosure, "does not land")]
    [InlineData(OutcomeClass.Commitment, "does not land")]
    [InlineData(OutcomeClass.Perception, "notic")]
    [InlineData(OutcomeClass.Presence, "not present")]
    public void Build_MustIncludeAndPlayableClause_AgreeForEveryClassAndBranch(OutcomeClass outcomeClass, string failureMarker)
    {
        foreach (var lands in new[] { true, false })
        {
            var outcomeId = lands ? "lands" : "falls-flat";
            var position = Assert.Single(Build(
                ClassStorylet(outcomeClass),
                checks: [ClassCheck(outcomeClass, outcomeId)],
                agentNames: Names).Positions);
            var outcome = Assert.Single(position.Contract.ResolvedOutcomes!);
            var clauses = outcome.PlayableClauses!;
            var rendered = ContractBuilder.Render(position.Contract);

            Assert.Equal(lands, outcome.Lands);
            if (lands)
            {
                // The landing half states the class's positive outcome and never the non-landing wording.
                Assert.DoesNotContain("goes nowhere", rendered, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("does not notice", rendered, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("not present", rendered, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("the concealment holds", rendered, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("The attempt IS made", rendered, StringComparison.Ordinal);
            }
            else
            {
                // The clause and the must-include state the class's own failure, in the class's own vocabulary.
                Assert.Contains(clauses, clause => clause.Contains(failureMarker, StringComparison.OrdinalIgnoreCase));
                if (BranchWording.IsAttemptClass(outcomeClass))
                {
                    // Attempt classes keep the attempt wording on BOTH sides: the must-include and the headline, and since
                    // iteration 10 both NAME the act the refusal forbids.
                    Assert.Contains(
                        position.Contract.MustInclude,
                        must => must.StartsWith("The attempt IS made and it does not land:", StringComparison.Ordinal)
                            && must.Contains("Do not write", StringComparison.Ordinal));
                    Assert.Contains(
                        clauses,
                        clause => clause.StartsWith("The attempt IS made and it does not land:", StringComparison.Ordinal));
                    Assert.Contains("The attempt IS made and it does not land:", rendered, StringComparison.Ordinal);
                    Assert.Contains("Do not write", rendered, StringComparison.Ordinal);
                }
                else
                {
                    // Perception and Presence say their own decision on both sides, and never say "attempt".
                    var clause = Assert.Single(clauses);
                    Assert.Contains(failureMarker, clause, StringComparison.OrdinalIgnoreCase);
                    Assert.Contains(
                        position.Contract.MustInclude,
                        must => must.Contains(failureMarker, StringComparison.OrdinalIgnoreCase));
                    Assert.DoesNotContain("attempt", rendered, StringComparison.OrdinalIgnoreCase);
                    Assert.DoesNotContain("goes nowhere", rendered, StringComparison.OrdinalIgnoreCase);
                }
            }
        }
    }

    /// <summary>
    /// FIX 1 (live DRAMA-VER-001, step 3bd4af41:step:7:1, storylet husband.encourage): the branch clause read "the attempt
    /// lands on nobody", the writer satisfied it by having nothing happen ("Ken draws a breath to say it but Becky stands
    /// up and leaves; no attempt is made"), and the verifier correctly rejected it. A decided non-landing branch must
    /// instruct the writer to MAKE the attempt and show it failing, and the branch's must-include must agree.
    /// </summary>
    [Fact]
    public void Build_FallsFlatDisclosure_RequiresTheAttemptAndItsFailure()
    {
        const string success = "Say the thing that makes it allowed.";
        const string failure = "the attempt is made and it goes nowhere";
        var storylet = Encourage(success, failure);

        var position = Assert.Single(Build(storylet, checks: [Check("falls-flat")], agentNames: Names).Positions);
        var rendered = ContractBuilder.Render(position.Contract);

        // The instruction names the subject, the action the beat was trying to reach, and the failure.
        Assert.Contains(
            "The attempt IS made and it does not land: Becky tries to say the thing that makes it allowed and it goes "
            + "nowhere.",
            rendered,
            StringComparison.Ordinal);

        // The class clause says what the attempt looks like when it is refused, not what does not happen.
        Assert.Contains("tries to tell Ken and is refused", rendered, StringComparison.Ordinal);
        Assert.Contains("the words do not come", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("does not make the disclosure", rendered, StringComparison.Ordinal);

        // The must-include and the playable instruction agree: both say the attempt is made and it fails.
        Assert.Contains(failure, position.Contract.MustInclude);
        var outcome = Assert.Single(position.Contract.ResolvedOutcomes!);
        Assert.False(outcome.Lands);
        Assert.Contains(failure, outcome.Clauses!);
    }

    /// <summary>
    /// FIX 2, live DRAMA-EXT-001 (session <c>456bbd83-0ac1-41fe-b565-27e33e106dea</c> step 5): the success branch's
    /// must-include was the STATE "The fantasy is raised", and the attempt instruction spliced it into the verb slot —
    /// <c>"Ken tries to the fantasy is raised and it goes nowhere."</c>. A clause that is not an action phrase uses the
    /// grammatical generic form, which names the beat's action without embedding the clause.
    /// </summary>
    [Fact]
    public void Build_FallsFlat_WithTheLiveNounPhraseSuccessClause_UsesTheGenericAttempt()
    {
        // The live storylet's success branch: theme.threesome-exclusion.spark's Crossing check, bound husband → Ken.
        var storylet = DramaFixtures.MakeStorylet(
            "theme.threesome-exclusion.spark",
            roles:
            [
                DramaFixtures.Role("husband"),
                DramaFixtures.Role("wife", order: 1, renders: false),
            ],
            tags: ["agenda:encourage"],
            checks:
            [
                DramaFixtures.Check(
                    "beat",
                    subjectRole: "husband",
                    outcomeClass: OutcomeClass.Crossing,
                    propensity: "0.45",
                    outcomes:
                    [
                        DramaFixtures.Outcome("lands", mustInclude: ["The fantasy is raised"]),
                        DramaFixtures.Outcome("falls-flat", mustInclude: ["the attempt is made and it goes nowhere"]),
                    ]),
            ],
            contract: new StoryletContract([], [], "Stop when the moment has passed.", []));

        var position = Assert.Single(Build(
            storylet,
            checks: [new ResolvedCheck("beat", OutcomeClass.Crossing, "ken", new PropensityTerms(0.45m, 1m, 0.45m), 0.65m, "falls-flat")],
            agentNames: Names).Positions);
        var rendered = ContractBuilder.Render(position.Contract);

        // The generic form names the action without splicing the state clause into "tries to".
        Assert.Contains(
            "The attempt IS made and it does not land: Ken tries to make the move the beat names and it goes nowhere.",
            rendered,
            StringComparison.Ordinal);
        Assert.DoesNotContain("tries to the", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("tries to the fantasy", rendered, StringComparison.Ordinal);
    }

    /// <summary>
    /// FIX 2: the attempt clause is grammatical for either shape of success clause — an action phrase embeds cleanly,
    /// a state or noun phrase uses the generic form — and neither produces "tries to the".
    /// </summary>
    [Theory]
    [InlineData(
        "Get him alone for a few minutes and remember why she married him.",
        "The attempt IS made and it does not land: Becky tries to get him alone for a few minutes and remember why she "
        + "married him and it goes nowhere.")]
    [InlineData("The fantasy is raised", "The attempt IS made and it does not land: Becky tries to make the move the beat names and it goes nowhere.")]
    [InlineData("a kiss", "The attempt IS made and it does not land: Becky tries to make the move the beat names and it goes nowhere.")]
    [InlineData("Say the thing that makes it allowed.", "The attempt IS made and it does not land: Becky tries to say the thing that makes it allowed and it goes nowhere.")]
    public void Build_FallsFlat_AttemptClause_IsGrammaticalForEverySuccessClause(string success, string expected)
    {
        var storylet = CoupleTime(success, "the attempt is made and it goes nowhere");

        var position = Assert.Single(Build(storylet, checks: [Check("falls-flat")], agentNames: Names).Positions);
        var rendered = ContractBuilder.Render(position.Contract);

        Assert.Contains(expected, rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("tries to the", rendered, StringComparison.Ordinal);
    }

    private static StoryletEntry Encourage(string success, string failure)
        => DramaFixtures.MakeStorylet(
            "husband.encourage",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("husband", order: 1, renders: false)],
            checks:
            [
                DramaFixtures.Check(
                    "beat",
                    outcomeClass: OutcomeClass.Disclosure,
                    propensity: "0",
                    outcomes:
                    [
                        DramaFixtures.Outcome("lands", mustInclude: [success]),
                        DramaFixtures.Outcome("falls-flat", mustInclude: [failure]),
                    ]),
            ],
            contract: new StoryletContract([success], [], "Stop when the moment has passed.", []));

    private static readonly SortedDictionary<string, string> Names = new(StringComparer.Ordinal)
    {
        ["becky"] = "Becky",
        ["ken"] = "Ken",
    };

    private static readonly IReadOnlyList<string> ScopedMustNots =
    [
        "a kiss",
        "a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)",
        "a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)",
    ];

    /// <summary>
    /// A must-not contradicts a resolved perception when it forbids noticing without scoping that prohibition to
    /// unfounded noticing and exempting the resolved branch.
    /// </summary>
    private static bool ForbidsNoticing(string clause)
        => clause.Contains("notic", StringComparison.OrdinalIgnoreCase)
            && !clause.Contains("did not establish", StringComparison.OrdinalIgnoreCase)
            && !clause.Contains("unfounded", StringComparison.OrdinalIgnoreCase)
            && !clause.Contains("resolved perception is exempt", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// EROTIC-ARC-PLAN Phase 1 (2026-12-02): an ACCEPTANCE must name its reason, exactly as a refusal does. When the beat's
    /// propensity IS the two-sided acceptance formula, the branch the dice took carries the clause the formula can name:
    /// what moved her when she lands, what stopped her when she refuses. Before this, the formula decided the night and the
    /// page was never told why, which is the difference between erotica and mechanics.
    /// </summary>
    [Theory]
    [InlineData("lands", "does not give in because he argued well")]
    [InlineData("falls-flat", "does not refuse because he said it badly")]
    public void Build_AcceptanceFormulaBeat_NamesTheReasonOnTheTakenBranch(string outcome, string expected)
    {
        var storylet = DramaFixtures.MakeStorylet(
            "wife.keep-distance",
            roles:
            [
                DramaFixtures.Role("wife"),
                DramaFixtures.Role("other", order: 1, renders: false),
                DramaFixtures.Role("husband", order: 2, renders: false),
            ],
            checks:
            [
                DramaFixtures.Check(
                    "temptation",
                    subjectRole: "wife",
                    outcomeClass: OutcomeClass.Crossing,
                    propensity: DesireAcceptance.Cel("wife", "other", "husband"),
                    outcomes:
                    [
                        DramaFixtures.Outcome("lands", effects: [], mustInclude: ["She closes the distance."]),
                        DramaFixtures.Outcome(
                            "falls-flat",
                            effects: ["fact('advance-refused', {a: wife, b: other, beat: 'agenda:keep-distance'}, channel: 'Private')"],
                            mustInclude: ["She keeps the distance."]),
                    ]),
            ],
            contract: new StoryletContract(["She closes the distance."], [], "stop when she decides.", []));

        var checks = new[]
        {
            new ResolvedCheck(
                "temptation",
                OutcomeClass.Crossing,
                "becky",
                new PropensityTerms(0.8m, 1m, 0.8m),
                outcome == "lands" ? 0.1m : 0.9m,
                outcome),
        };

        var set = Build(storylet, checks);
        var mustInclude = set.Positions[0].Contract.MustInclude;
        Assert.Contains(mustInclude, clause => clause.Contains(expected, StringComparison.Ordinal));
    }

    private static StoryletEntry ClassStorylet(OutcomeClass outcomeClass)
        => DramaFixtures.MakeStorylet(
            "class.beat",
            roles:
            [
                DramaFixtures.Role("wife"),
                DramaFixtures.Role("husband", order: 1, renders: false),
            ],
            checks:
            [
                DramaFixtures.Check(
                    "beat",
                    subjectRole: "wife",
                    outcomeClass: outcomeClass,
                    propensity: "0.5",
                    outcomes:
                    [
                        DramaFixtures.Outcome(
                            "lands",
                            effects: LandsEffects(outcomeClass),
                            mustInclude: ["Say the thing that makes it allowed."]),
                        DramaFixtures.Outcome(
                            "falls-flat",
                            effects:
                            [
                                "fact('advance-refused', {a: wife, b: husband, beat: 'agenda:class'}, channel: 'Private')",
                            ],
                            // The converters write this through BranchWording; the fixture reads the same table so the
                            // agreement theory below tests the production wording, not a copy of it.
                            mustInclude:
                            [
                                BranchWording.FallsFlatMustInclude(
                                    outcomeClass,
                                    LandsEffects(outcomeClass),
                                    3),
                            ]),
                    ]),
            ],
            contract: new StoryletContract(
                ["Say the thing that makes it allowed."],
                ScopedMustNots,
                "stop when the moment has passed.",
                []));

    private static IReadOnlyList<string> LandsEffects(OutcomeClass outcomeClass)
        => outcomeClass switch
        {
            OutcomeClass.Crossing =>
                ["fact('intimacy-step', {a: wife, b: husband, code: '1c'}, channel: 'Private')"],
            OutcomeClass.Disclosure =>
                ["fact('told', {a: wife, b: husband}, channel: 'Private')"],
            OutcomeClass.Perception =>
                ["fact('noticed', {a: wife, b: husband}, channel: 'Private')"],
            OutcomeClass.Commitment =>
                ["fact('agreed', {a: wife, b: husband}, channel: 'Private')"],
            OutcomeClass.Presence =>
                ["fact('stepped-out', {a: wife}, channel: 'Public')"],
            _ => [],
        };

    private static ResolvedCheck ClassCheck(OutcomeClass outcomeClass, string outcome)
        => new(
            "beat",
            outcomeClass,
            "becky",
            new PropensityTerms(0.5m, 1m, 0.5m),
            outcome == "lands" ? 0.1m : 0.9m,
            outcome);

    private static StoryletEntry CoupleTime(string success, string failure)
        => DramaFixtures.MakeStorylet(
            "wife.couple-time",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("husband", order: 1, renders: false)],
            checks:
            [
                DramaFixtures.Check(
                    "beat",
                    outcomeClass: OutcomeClass.Disclosure,
                    propensity: "0",
                    outcomes:
                    [
                        DramaFixtures.Outcome("lands", mustInclude: [success]),
                        DramaFixtures.Outcome("falls-flat", mustInclude: [failure]),
                    ]),
            ],
            contract: new StoryletContract([success], [], "stop when the moment has passed.", []));

    private static ResolvedCheck Check(string outcome)
        => new(
            "beat",
            OutcomeClass.Disclosure,
            "becky",
            new PropensityTerms(0.5m, 1m, 0.5m),
            0.9m,
            outcome);

    /// <summary>
    /// ARCHITECTURE-V2 section 16.1 rule 3: when the plan records that the beat's own declared movement brought a bound
    /// agent into the scene, that agent's contract stages the arrival as an event of the beat. A silent teleport is
    /// exactly what the live session <c>3d22aa48</c> never had a chance to show, because the beat was never eligible.
    /// </summary>
    [Fact]
    public void Build_StagesTheArrivalOnlyForTheAgentTheBeatBroughtIn()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "husband.check-in",
            roles: [DramaFixtures.Role("husband"), DramaFixtures.Role("wife", order: 1)]);

        var positions = Build(
            storylet,
            agentNames: new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["ken"] = "Ken",
                ["becky"] = "Becky",
            },
            arrived: ["ken"]).Positions;

        var ken = positions.Single(position => position.AgentId == "ken");
        var becky = positions.Single(position => position.AgentId == "becky");
        Assert.Contains(
            ken.Contract.MustInclude,
            clause => clause.Contains("comes into this scene", StringComparison.Ordinal)
                && clause.Contains("Ken", StringComparison.Ordinal));
        Assert.DoesNotContain(
            becky.Contract.MustInclude,
            clause => clause.Contains("comes into this scene", StringComparison.Ordinal));
    }

    /// <summary>
    /// B2 (2026-11-28, session 4b579265): an act whose own clause says the character STAYS cannot also be told to stage an
    /// arrival. Beat 6 carried both - "show him not moving while the room moves around him" and "Ken arrives in this scene" -
    /// and the writer obeyed the arrival, replaying the party arrival six beats after the prologue staged it.
    /// </summary>
    [Fact]
    public void Build_AddsNoArrivalClauseToAnActThatSaysTheCharacterStays()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "world.movement.stays-in-conversation",
            roles: [DramaFixtures.Role("husband"), DramaFixtures.Role("wife", order: 1)],
            contract: new StoryletContract(
                ["The husband stays where he is, held by the conversation he is in: show him not moving."],
                [],
                "nothing",
                [],
                null));

        var positions = Build(storylet, arrived: ["ken"]).Positions;

        foreach (var position in positions)
        {
            Assert.DoesNotContain(
                position.Contract.MustInclude,
                clause => clause.Contains("comes into this scene", StringComparison.Ordinal));
        }
    }

    /// <summary>
    /// B2 part three: a man already in the house does not arrive at the party a second time. The clause says the move is room
    /// to room, and never uses the word "arrives", which is what the writer read as a party arrival.
    /// </summary>
    [Fact]
    public void Build_AnAgentAlreadyInTheHouse_GetsARoomToRoomClause()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "world.movement.join-the-room",
            roles: [DramaFixtures.Role("husband"), DramaFixtures.Role("wife", order: 1)]);

        var positions = Build(
            storylet,
            agentNames: new SortedDictionary<string, string>(StringComparer.Ordinal) { ["ken"] = "Ken" },
            arrived: ["ken"],
            alreadyInTheHouse: ["ken"]).Positions;

        var ken = positions.Single(position => position.AgentId == "ken");
        var clause = Assert.Single(
            ken.Contract.MustInclude,
            candidate => candidate.Contains("from elsewhere in the house", StringComparison.Ordinal));
        Assert.Contains("coming to the house again", clause, StringComparison.Ordinal);
        Assert.Contains("already here", clause, StringComparison.Ordinal);
        Assert.DoesNotContain("arrives", clause, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Build_AddsNoArrivalClauseWhenTheBeatMovedNobody()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "husband.check-in",
            roles: [DramaFixtures.Role("husband"), DramaFixtures.Role("wife", order: 1)]);

        foreach (var position in Build(storylet, arrived: []).Positions)
        {
            Assert.DoesNotContain(
                position.Contract.MustInclude,
                clause => clause.Contains("comes into this scene", StringComparison.Ordinal));
        }
    }

    /// <summary>
    /// 2026-12-08 (operator, session deabdb94): a scene-frame beat is world texture, not a teleport. The phone frame put
    /// the husband on the road and the last-guest frame emptied a house the state still had him in; the next beat
    /// contradicted both. Every frame beat carries the prohibition and the positive instruction.
    /// </summary>
    [Fact]
    public void Build_ASceneFrameBeat_CarriesTheNoTeleportClause()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "frame.window.shrinks.phone",
            initiatorRole: null,
            world: true,
            tags: ["content:frame", "agenda:frame"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);

        var contract = Build(storylet).Positions[0].Contract;

        Assert.Contains(ContractBuilder.FrameContinuityProhibition, contract.MustNot);
        Assert.Contains(ContractBuilder.FrameContinuityClause, contract.MustInclude);
    }

    [Fact]
    public void Build_AnOrdinaryBeat_DoesNotCarryTheFrameNoTeleportClause()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "ladder.1c",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);

        var contract = Build(storylet).Positions[0].Contract;

        Assert.DoesNotContain(ContractBuilder.FrameContinuityProhibition, contract.MustNot);
        Assert.DoesNotContain(ContractBuilder.FrameContinuityClause, contract.MustInclude);
    }

    /// <summary>
    /// 2026-12-08 (operator): the facade is an encounter in the household's presence, and its beats may not retreat to a
    /// private room (D-236's no-force rule is about the act, not about walking the pair out of the facade).
    /// </summary>
    /// <summary>
    /// D-453 (2026-12-18, session 123e86c7 step 12): the finish over an open penetration withdraws to a Facial landing
    /// by the hand the mechanics name. The finish's own open-act clause says so and still opens with the open-act prefix
    /// so ActDefiningClauses treats it as act-defining.
    /// </summary>
    [Fact]
    public void TheFinishOpenActClause_CarriesTheWithdrawalToANonInsideLanding()
    {
        var open = new OpenAct(Bindings["wife"], Bindings["other"], "5a", "him inside her", StartedStep: 11, Scene: 1);

        var clause = ContractBuilder.OpenActFinishClause(open);

        Assert.StartsWith(ContractBuilder.OpenActAroundPrefix, clause, StringComparison.Ordinal);
        Assert.Contains(ContractBuilder.FinishWithdrawalClause, clause, StringComparison.Ordinal);
        Assert.Contains("withdraws", clause, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_AFacadeSceneBeat_ForbidsRetreatingToAPrivateRoom()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "om.flirt",
            roles:
            [
                DramaFixtures.Role("wife"),
                DramaFixtures.Role("other", order: 1),
                DramaFixtures.Role("husband", order: 2),
            ]);

        var contract = Build(storylet, brief: FacadeBrief()).Positions[0].Contract;

        Assert.Contains(ContractBuilder.FacadeSharedSpaceProhibition, contract.MustNot);
    }

    [Fact]
    public void Build_APrivateSceneBeat_DoesNotCarryTheFacadeProhibition()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "act.gaze",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);

        var contract = Build(storylet, brief: FacadeBrief(privateScene: true)).Positions[0].Contract;

        Assert.DoesNotContain(ContractBuilder.FacadeSharedSpaceProhibition, contract.MustNot);
    }

    [Fact]
    public void Build_AFacadeRouteBeat_DoesNotCarryTheFacadeProhibition()
    {
        var storylet = LoadStorylet("brief.slip-away.hungry");

        var contract = Build(storylet, brief: FacadeBrief()).Positions[0].Contract;

        Assert.DoesNotContain(ContractBuilder.FacadeSharedSpaceProhibition, contract.MustNot);
        Assert.Contains(contract.MustInclude, clause => clause.Contains("She leaves the room", StringComparison.Ordinal));
    }

    [Fact]
    public void Build_TheOtherInitiatedClothedTouch_DoesNotGetTheWifePalmPrivate()
    {
        var agents = new Dictionary<string, AgentRuntime>(StringComparer.Ordinal)
        {
            ["dean"] = DramaFixtures.Agent("dean", "other"),
        };

        var otherTouch = Build(LoadStorylet("act.touch.clothed.other.hungry"), brief: FacadeBrief(), agents: agents);
        var otherWife = otherTouch.Positions.Single(position => position.AgentId == "becky");
        Assert.DoesNotContain(
            otherWife.Contract.PrivateDirectives ?? [],
            clause => clause.Contains("Her palm is on the front of his trousers", StringComparison.Ordinal));

        var wifeTouch = Build(LoadStorylet("act.touch.clothed.hungry"), brief: FacadeBrief(), agents: agents);
        var wife = wifeTouch.Positions.Single(position => position.AgentId == "becky");
        Assert.Contains(
            wife.Contract.PrivateDirectives ?? [],
            clause => clause.Contains("Her palm is on the front of his trousers", StringComparison.Ordinal));
    }

    [Fact]
    public void Build_TheOtherInitiatedGrind_IsHisActAndHisRhythm()
    {
        var storylet = LoadStorylet("act.grind.her.other.hungry");

        var contract = Build(storylet, brief: FacadeBrief()).Positions
            .Single(position => position.AgentId == "becky").Contract;

        Assert.Contains(contract.MustInclude, clause => clause.Contains("He sets the rhythm.", StringComparison.Ordinal));
        Assert.DoesNotContain(contract.MustInclude, clause => clause.Contains("She sets the rhythm.", StringComparison.Ordinal));
        Assert.Contains(contract.MustInclude, clause => clause.Contains("The act: grinding her on him", StringComparison.Ordinal));
    }

    [Fact]
    public void ContradictionGuard_RejectsAFacadeProhibitionOnARouteBeat()
    {
        var storylet = LoadStorylet("brief.slip-away.hungry");

        var error = Assert.Throws<DramaConfigurationException>(() => ContractContradictionGuard.Validate(
            storylet,
            [],
            [ContractBuilder.FacadeSharedSpaceProhibition],
            []));

        Assert.Equal(ContractContradictionGuard.Code, error.Code);
    }

    [Fact]
    public void ContradictionGuard_RejectsTheWifePalmOnAnOtherInitiatedTouch()
    {
        var storylet = LoadStorylet("act.touch.clothed.other.hungry");

        var error = Assert.Throws<DramaConfigurationException>(() => ContractContradictionGuard.Validate(
            storylet,
            [],
            [],
            ["Her palm is on the front of his trousers in this beat: she can feel the shape of him."]));

        Assert.Equal(ContractContradictionGuard.Code, error.Code);
    }

    [Fact]
    public void ContradictionGuard_RejectsTheWifeRhythmOnAnOtherInitiatedGrind()
    {
        var storylet = LoadStorylet("act.grind.her.other.hungry");

        var error = Assert.Throws<DramaConfigurationException>(() => ContractContradictionGuard.Validate(
            storylet,
            ["She sets the rhythm."],
            [],
            []));

        Assert.Equal(ContractContradictionGuard.Code, error.Code);
    }

    [Fact]
    public void PrivateRoomCommitment_PartialTable_AddsOnlyWifePrivateDirectiveAndNeverLeaksToOtherOrScene()
    {
        var storylet = LoadStorylet("world.commit.a-private-room");
        var contract = Build(
            storylet,
            sceneLocationLabel: "Garden",
            privateRoomAdmittedFamilies: ["warm-up", "manual"],
            privateRoomFinishPermitted: false);

        var wife = contract.Positions.Single(position => position.AgentId == "becky").Contract;
        var other = contract.Positions.Single(position => position.AgentId == "dean").Contract;
        Assert.Contains(wife.PrivateDirectives ?? [], clause =>
            clause.Contains("warm-up, manual", StringComparison.Ordinal)
            && clause.Contains("Finishing him is not currently", StringComparison.Ordinal));
        Assert.DoesNotContain(wife.MustInclude, clause =>
            clause.Contains("warm-up", StringComparison.Ordinal));
        Assert.DoesNotContain(
            "warm-up",
            ContractBuilder.Render(ContractBuilder.SceneContractFor(wife, wife.WordTarget)),
            StringComparison.Ordinal);
        Assert.DoesNotContain(other.MustInclude, clause =>
            clause.Contains("warm-up", StringComparison.Ordinal) || clause.Contains("willing to do", StringComparison.Ordinal));
        Assert.DoesNotContain(other.PrivateDirectives ?? [], clause =>
            clause.Contains("warm-up", StringComparison.Ordinal) || clause.Contains("willing to do", StringComparison.Ordinal));
    }

    [Fact]
    public void PrivateRoomCommitment_FullTableWithFinish_NamesAllFamiliesAndFinishOnlyInWifePrivateDirective()
    {
        var storylet = LoadStorylet("world.commit.a-private-room");
        var contract = Build(
            storylet,
            sceneLocationLabel: "Garden",
            privateRoomAdmittedFamilies: ["warm-up", "manual", "oral", "penetrative"],
            privateRoomFinishPermitted: true);

        var wife = contract.Positions.Single(position => position.AgentId == "becky").Contract;
        var other = contract.Positions.Single(position => position.AgentId == "dean").Contract;
        Assert.Contains(wife.PrivateDirectives ?? [], clause =>
            clause.Contains("warm-up, manual, oral, penetrative", StringComparison.Ordinal)
            && clause.Contains("A permitted finishing move is currently on her table.", StringComparison.Ordinal));
        Assert.DoesNotContain(
            "penetrative",
            ContractBuilder.Render(ContractBuilder.SceneContractFor(wife, wife.WordTarget)),
            StringComparison.Ordinal);
        Assert.DoesNotContain(other.MustInclude, clause =>
            clause.Contains("penetrative", StringComparison.Ordinal) || clause.Contains("letting him finish", StringComparison.Ordinal));
        Assert.DoesNotContain(other.PrivateDirectives ?? [], clause =>
            clause.Contains("penetrative", StringComparison.Ordinal) || clause.Contains("letting him finish", StringComparison.Ordinal));
    }

    [Fact]
    public void ContradictionGuard_RejectsTheOldTakesTheActTargetWording()
    {
        var storylet = LoadStorylet("act.grind.her.other.hungry");

        var error = Assert.Throws<DramaConfigurationException>(() => ContractContradictionGuard.Validate(
            storylet,
            ["The wife takes the act: The wife is a willing participant and the act lands."],
            [],
            []));

        Assert.Equal(ContractContradictionGuard.Code, error.Code);
    }

    // D-621 R3 (session 3018b7e7 step 15): facilitate.give-the-room.reluctant carries withdraw('husband'). The composer
    // must not pair that with the generic stay-put place clause ("do not move anyone out of it"): the withdrawal clause
    // is the place anchor for these beats, and the guard rejects the contradictory pair.
    [Fact]
    public void ContradictionGuard_RejectsAStayPutClauseOnAWithdrawalBeat()
    {
        var storylet = LoadStorylet("facilitate.give-the-room.reluctant");

        var error = Assert.Throws<DramaConfigurationException>(() => ContractContradictionGuard.Validate(
            storylet,
            [ContractBuilder.ScenePlaceClause("Living and Dining Room", movement: false)],
            [],
            []));

        Assert.Equal(ContractContradictionGuard.Code, error.Code);
    }

    [Fact]
    public void Build_AWithdrawalBeat_CarriesTheDeparturePlaceClause_NotTheStayPutClause()
    {
        var storylet = LoadStorylet("facilitate.give-the-room.reluctant");

        var contract = Build(
            storylet,
            agentNames: new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["becky"] = "Becky",
                ["dean"] = "Dean",
                ["ken"] = "Ken",
            },
            sceneLocationLabel: "Living and Dining Room").Positions[0].Contract;

        Assert.Contains(
            ContractBuilder.SceneWithdrawalPlaceClause("Living and Dining Room", "Ken"),
            contract.MustInclude);
        Assert.DoesNotContain(
            contract.MustInclude,
            clause => clause.Contains("do not move anyone out of it", StringComparison.Ordinal));
    }

    private static SceneBrief FacadeBrief(bool privateScene = false)
    {
        var setup = DramaFixtures.Setup();
        var place = setup.Locations[0];
        var environment = setup.Environments![0];
        var pacing = DramaFixtures.PacingBudgets().First(budget => budget.Id == "pacing.normal").Payload;
        return SceneBriefBuilder.Build(new SceneFrame(
            setup,
            place,
            environment,
            pacing,
            [],
            ["becky", "dean"],
            [],
            HasOpenScene: false,
            SceneNumber: 0,
            BeatsCommittedInScene: 0,
            Rung: 2,
            CoverKind: null,
            PairConcealed: false,
            Situation: privateScene
                ? new ActSituation(ActSituationKind.Private, 3, true, 67)
                : new ActSituation(ActSituationKind.Facade, 2, true, 0),
            FinishMoves:
            [
                new FinishMove("finish-locations", "On Thighs", ["manual", "grinding"], "nothing", 1, false, "him", null, null),
            ]));
    }

    /// <summary>
    /// 2026-12-10 (session 6b17084d step 11): the husband's concealed-watcher beat says "He gets himself out of their
    /// sight..." and never names the bound husband, so a present background guest (Marcus) took the watch and Ken was
    /// sent to the hall. The husband's position now names him before the generic sentence and forbids the substitute;
    /// the wife's position does not carry the naming clause (she does not know he is watching).
    /// </summary>
    [Fact]
    public void AHusbandWatcher_NamesTheBoundHusband_AndForbidsABackgroundSubstitute()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "conceal.watcher.take.reluctant",
            initiatorRole: "husband",
            tags: ["agenda:watchful", "content:concealment"],
            roles:
            [
                DramaFixtures.Role("husband"),
                DramaFixtures.Role("wife", order: 1),
                DramaFixtures.Role("other", order: 2),
            ],
            contract: new StoryletContract(
                ["He gets himself out of their sight without either of them noticing."],
                [],
                "stop once he is hidden",
                []));

        var positions = Build(
            storylet,
            agentNames: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["ken"] = "Ken",
                ["becky"] = "Becky",
                ["dean"] = "Dean",
            }).Positions;

        var husband = positions.Single(position => position.AgentId == "ken");
        Assert.Contains(
            husband.Contract.MustInclude,
            clause => clause.Contains("Ken is the watcher", StringComparison.Ordinal));
        Assert.Contains(
            husband.Contract.MustInclude,
            clause => clause.Contains(
                "He gets himself out of their sight without either of them noticing.",
                StringComparison.Ordinal));
        Assert.Contains(
            husband.Contract.MustNot,
            clause => clause.Contains("background guest", StringComparison.Ordinal));

        var wife = positions.Single(position => position.AgentId == "becky");
        Assert.DoesNotContain(
            wife.Contract.MustInclude,
            clause => clause.Contains("Ken is the watcher", StringComparison.Ordinal));
    }

    /// <summary>
    /// D-589 (session ec027a37 step 5): the camera plant is the husband's action. The authored contract says "He hides a
    /// phone..." and with the other man present the writer gave the camera to Dean while the device effect was the
    /// husband's. The husband's position now names him as the camera's owner and actor and forbids the other man from
    /// taking his part; the view beat gets the same treatment for the footage.
    /// </summary>
    [Theory]
    [InlineData("frame.camera.plant", "Ken is the one who plants the camera")]
    [InlineData("frame.camera.found", "Ken is the one who watches the footage back")]
    public void AHusbandCameraBeat_NamesTheBoundHusband_AndForbidsTheOtherManFromTakingIt(string id, string expected)
    {
        var storylet = DramaFixtures.MakeStorylet(
            id,
            initiatorRole: "husband",
            tags: ["content:frame", "agenda:watchful", "content:camera"],
            roles:
            [
                DramaFixtures.Role("husband"),
                DramaFixtures.Role("wife", order: 1, renders: false),
                DramaFixtures.Role("other", order: 2, renders: false),
            ],
            contract: new StoryletContract(
                ["He uses the camera."],
                [],
                "stop once the camera beat is done",
                []));

        var positions = Build(
            storylet,
            agentNames: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["ken"] = "Ken",
                ["becky"] = "Becky",
                ["dean"] = "Dean",
            }).Positions;

        var husband = positions.Single(position => position.AgentId == "ken");
        Assert.Contains(
            husband.Contract.MustInclude,
            clause => clause.Contains(expected, StringComparison.Ordinal));
        Assert.Contains(
            husband.Contract.MustNot,
            clause => clause.Contains("the other man taking Ken's part", StringComparison.Ordinal));
    }

    /// <summary>
    /// D-505 (session cfaf5d9f step 5): an open act already in the same staging continues in it. The move-into-staging
    /// clause ("show the small move ... do not open already in this staging") contradicted the Continue: clause and made
    /// the writer replay the previous page.
    /// </summary>
    /// <summary>
    /// D-506 (session cfaf5d9f step 9:2): an open act carries ONE consistent stop instruction on the scene and every
    /// position, never the authored base stop ("the act is on the page and finished"), never the mechanics "not finished"
    /// Stop at line, and never the authored one-act sentence as a second stop instruction.
    /// </summary>
    [Fact]
    public void OpenAct_ContractHasOneConsistentStopInstruction_AndNeverSaysFinished()
    {
        var storylet = LoadStorylet("act.manual.him");

        var positions = Build(storylet).Positions;
        Assert.NotEmpty(positions);
        foreach (var position in positions)
        {
            Assert.Equal(ContractBuilder.OpenActStopClause, position.Contract.StopCondition);
            var rendered = ContractBuilder.Render(position.Contract);
            Assert.DoesNotContain("the act is on the page and finished", rendered, StringComparison.Ordinal);
            Assert.DoesNotContain("Stop at:", rendered, StringComparison.Ordinal);
            Assert.DoesNotContain("This beat covers this act only", rendered, StringComparison.Ordinal);
            Assert.DoesNotContain("finished", rendered, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("still in progress", rendered, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(1, rendered.Split("Stop when:", StringSplitOptions.None).Length - 1);
        }

        var scene = ContractBuilder.Render(positions[0].Contract);
        Assert.Contains("Stop when: " + ContractBuilder.OpenActStopClause, scene, StringComparison.Ordinal);
        Assert.Contains("continues while it is in progress", scene, StringComparison.Ordinal);
        Assert.Contains("stop the beat before his orgasm or finish", scene, StringComparison.Ordinal);
        Assert.Contains("do not repeat the act or advance to another act", scene, StringComparison.Ordinal);
    }

    [Fact]
    public void FinishContract_NeverContainsTheOpenActStopInstruction()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "finish.him",
            tags: ["finish", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            contract: new StoryletContract(
                ["It ends inside her, and the encounter is over."],
                [],
                "the finish lands and ends the encounter",
                []));

        var contract = Build(storylet).Positions[0].Contract;
        var rendered = ContractBuilder.Render(contract);

        Assert.Equal("the finish lands and ends the encounter", contract.StopCondition);
        Assert.DoesNotContain(ContractBuilder.OpenActStopClause, rendered, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_AContinuingActInTheSameStaging_ContinuesInIt_InsteadOfAskingForTheMove()
    {
        var storylet = LoadStorylet("act.grind.through-cloth");
        var brief = FacadeBrief();
        var open = new OpenAct("wife", "other", "1g", "grinding against him clothed", 4, 1);

        var first = Build(storylet, brief: brief, actInProgress: open);
        Assert.NotNull(first.Staging);
        var position = first.Staging!.Position;

        var continuing = Build(storylet, brief: brief, actInProgress: open, previousStagingPosition: position);
        var continuingClauses = string.Join(" | ", continuing.Positions[0].Contract.MustInclude);
        Assert.Contains(ActStaging.StagingContinuationClause, continuingClauses, StringComparison.Ordinal);
        Assert.DoesNotContain(
            "Get them into it from where the previous page left them",
            continuingClauses,
            StringComparison.Ordinal);

        var moving = Build(storylet, brief: brief, actInProgress: open, previousStagingPosition: "Some other position");
        var movingClauses = string.Join(" | ", moving.Positions[0].Contract.MustInclude);
        Assert.Contains(ActStaging.StagingEntryClause, movingClauses, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-606 (session 9aed5daa step 27): the same act continuing from the previous page must not re-require the
    /// response and pacing the previous page already showed, or the writer replays that page. The ongoing contact
    /// (hands/bodies/sound) stays required, and a different act keeps its full mechanics.
    /// </summary>
    [Fact]
    public void Build_ASameActContinuation_DropsTheAlreadyPlayedResponseAndPacing_ButKeepsTheContact()
    {
        var storylet = LoadStorylet("act.manual.mutual");
        var open = new OpenAct("wife", "other", "3c", "both hands at once", 4, 1);

        var continuing = Build(storylet, actInProgress: open);
        var clauses = string.Join(" | ", continuing.Positions[0].Contract.MustInclude);
        Assert.Contains(ContractBuilder.SameActContinuationClause, clauses, StringComparison.Ordinal);
        Assert.DoesNotContain("her response:", clauses, StringComparison.Ordinal);
        Assert.DoesNotContain("pacing:", clauses, StringComparison.Ordinal);
        Assert.Contains("hands:", clauses, StringComparison.Ordinal);

        var different = Build(LoadStorylet("act.grind.bare"), actInProgress: open);
        var differentClauses = string.Join(" | ", different.Positions[0].Contract.MustInclude);
        Assert.DoesNotContain(ContractBuilder.SameActContinuationClause, differentClauses, StringComparison.Ordinal);
        Assert.Contains("her response:", differentClauses, StringComparison.Ordinal);
        Assert.Contains("pacing:", differentClauses, StringComparison.Ordinal);
    }

    [Fact]
    public void MultiFinishMemory_NamesBothDeanAndSamDistinctly_InWatcherReturnAndWifeReturnClauses()
    {
        var multiFinish = new FinishMemory(
            "Creampie",
            "penetrative",
            120,
            "hold",
            FinisherName: "Dean",
            AdditionalFinishes:
            [
                new FinishMemory("Facial", "oral", 123, "wipe", FinisherName: "Sam"),
            ]);

        var husbandClause = ContractBuilder.HusbandFinishMemoryClause(multiFinish);
        Assert.Contains("Dean finished Creampie, during penetrative", husbandClause, StringComparison.Ordinal);
        Assert.Contains("she held it in, keeping the cum inside her", husbandClause, StringComparison.Ordinal);
        Assert.Contains("Sam finished Facial, during oral", husbandClause, StringComparison.Ordinal);
        Assert.Contains("she wiped the cum away", husbandClause, StringComparison.Ordinal);
        Assert.Contains("never merge", husbandClause, StringComparison.OrdinalIgnoreCase);

        var wifeClause = ContractBuilder.WifeReturnResidueClause(multiFinish);
        Assert.Contains("Dean finished Creampie", wifeClause, StringComparison.Ordinal);
        Assert.Contains("she held it in, keeping the cum inside her", wifeClause, StringComparison.Ordinal);
        Assert.Contains("Sam finished Facial", wifeClause, StringComparison.Ordinal);
        Assert.Contains("she wiped the cum away", wifeClause, StringComparison.Ordinal);
        Assert.Contains("never merge", wifeClause, StringComparison.OrdinalIgnoreCase);

        // Full contract build for both conceal.watcher.return (husband private) and finishresolve.return (wife + husband privates).
        var names = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["becky"] = "Becky",
            ["dean"] = "Dean",
            ["sam"] = "Sam",
            ["ken"] = "Ken",
        };
        var watcherReturnStorylet = LoadStorylet("conceal.watcher.return");
        var watcherReturn = ContractBuilder.Build(new ContractRequest(
            watcherReturnStorylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                [DramaRoles.Husband] = "ken",
                [DramaRoles.Wife] = "becky",
                [DramaRoles.Other] = "dean",
            },
            [],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            2,
            [],
            DramaFixtures.Settings().AgentControl,
            names,
            Knowledge: KnowledgeState.Secret,
            WatchedEncounter: true,
            FinishMemory: multiFinish,
            PrivateTarget: DramaFixtures.PrivateTargetPolicy()));
        var watcherPrivate = watcherReturn.Positions.Single(p => p.AgentId == "ken").Contract.PrivateDirectives;
        Assert.NotNull(watcherPrivate);
        Assert.Contains(watcherPrivate!, clause =>
            clause.Contains("Dean finished Creampie", StringComparison.Ordinal)
            && clause.Contains("Sam finished Facial", StringComparison.Ordinal));

        var wifeReturnStorylet = LoadStorylet("finishresolve.return");
        var wifeReturn = ContractBuilder.Build(new ContractRequest(
            wifeReturnStorylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                [DramaRoles.Wife] = "becky",
                [DramaRoles.Husband] = "ken",
            },
            [],
            [],
            DramaFixtures.Tempo(),
            "tempo.linger",
            2,
            [],
            DramaFixtures.Settings().AgentControl,
            names,
            Knowledge: KnowledgeState.Secret,
            WatchedEncounter: true,
            FinishMemory: multiFinish,
            PrivateTarget: DramaFixtures.PrivateTargetPolicy()));
        var wifePrivate = wifeReturn.Positions.Single(p => p.AgentId == "becky").Contract.PrivateDirectives;
        Assert.NotNull(wifePrivate);
        Assert.Contains(wifePrivate!, clause =>
            clause.Contains("Dean finished Creampie", StringComparison.Ordinal)
            && clause.Contains("Sam finished Facial", StringComparison.Ordinal));
        var husbandReturnPrivate = wifeReturn.Positions.Single(p => p.AgentId == "ken").Contract.PrivateDirectives;
        Assert.NotNull(husbandReturnPrivate);
        Assert.Contains(husbandReturnPrivate!, clause =>
            clause.Contains("Dean finished Creampie", StringComparison.Ordinal)
            && clause.Contains("Sam finished Facial", StringComparison.Ordinal));
    }

    [Fact]
    public void MultiFinishMemory_MissingFinisherName_FailsFast_AndLegacyJsonStaysByteCompatible()
    {
        var namelessMulti = new FinishMemory(
            "Creampie",
            "penetrative",
            120,
            "hold",
            FinisherName: null,
            AdditionalFinishes: [new FinishMemory("Facial", "oral", 123, "wipe", FinisherName: "Sam")]);

        var husbandError = Assert.Throws<DramaConfigurationException>(() => ContractBuilder.HusbandFinishMemoryClause(namelessMulti));
        Assert.Equal("DRAMA-CFG-003", husbandError.Code);
        var wifeError = Assert.Throws<DramaConfigurationException>(() => ContractBuilder.WifeReturnResidueClause(namelessMulti));
        Assert.Equal("DRAMA-CFG-003", wifeError.Code);

        // Existing single-finish FinishMemory serializes without FinisherName or AdditionalFinishes keys.
        var single = new FinishMemory("Pearl Necklace", "grinding", 70, "clean");
        var json = System.Text.Json.JsonSerializer.Serialize(single);
        Assert.DoesNotContain("FinisherName", json, StringComparison.Ordinal);
        Assert.DoesNotContain("AdditionalFinishes", json, StringComparison.Ordinal);
    }

    // D-532 (session 9f3b8f38 step 17): a mouth landing from an open act that is not already her mouth on him is a
    // cross-family landing and carries the transition clause; 5b/6a already have her mouth on him, so they do not.
    [Theory]
    [InlineData("5a", true)]
    [InlineData("3a", true)]
    [InlineData("5b", false)]
    [InlineData("6a", false)]
    public void Finish_MouthLanding_FromACrossFamilyOpenAct_CarriesTheTransitionClause(string openActCode, bool expected)
    {
        var storylet = LoadStorylet("finish.him");
        var finish = new FinishChoice(
            new FinishMove(
                "finish-locations",
                "In Mouth Swallow",
                ["manual", "oral", "penetrative", "grinding"],
                "nothing",
                3,
                false,
                "Leads",
                null,
                null),
            "oral",
            "willing",
            "Leads",
            "eager",
            null,
            true,
            false);
        var openAct = new OpenAct("becky", "dean", openActCode, "his mouth on her", 5, 1);

        var positions = ContractBuilder.Build(new ContractRequest(
            storylet,
            Bindings,
            [],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            5,
            [],
            DramaFixtures.Settings().AgentControl,
            Finish: finish,
            ActInProgress: openAct,
            PrivateTarget: DramaFixtures.PrivateTargetPolicy())).Positions;

        var wife = positions.Single(position => position.AgentId == "becky");
        Assert.Equal(expected, wife.Contract.MustInclude.Contains(ContractBuilder.MouthLandingTransitionClause));
        Assert.Equal(expected, wife.Contract.MustNot.Contains(ContractBuilder.MouthLandingSimultaneityProhibition));
    }

    // D-532 (session 9f3b8f38 steps 17-18): a finish/resolve beat has no rung code, so the watch frame never composes;
    // a watching husband who is not bound still gets his watcher position instead of free dialogue.
    [Fact]
    public void FinishBeat_WithAWatchingUnboundHusband_AppendsTheWatcherPosition()
    {
        var storylet = LoadStorylet("finish.him");

        var positions = ContractBuilder.Build(new ContractRequest(
            storylet,
            Bindings,
            [],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            5,
            [],
            DramaFixtures.Settings().AgentControl,
            WatcherAgentId: "ken",
            WatcherControl: AgentControl.Engine,
            PrivateTarget: DramaFixtures.PrivateTargetPolicy())).Positions;

        var watcher = positions.Single(position => position.AgentId == "ken");
        Assert.Equal(PositionKind.Watcher, watcher.Kind);
        Assert.Contains(watcher.Contract.MustInclude, clause => clause.Contains("he is not spoken to", StringComparison.Ordinal));
    }

    // D-630: the return storylets' contracts reach the shared scene, so they carry public direction only.
    [Theory]
    [InlineData("finishresolve.return")]
    [InlineData("brief.return-composed")]
    [InlineData("conceal.watcher.return")]
    public void ReturnBeat_AuthoredContractCarriesNoPrivateDirection(string entryId)
    {
        var contract = LoadStorylet(entryId).Payload.Contract;

        Assert.DoesNotContain(
            contract.MustInclude.Concat(contract.MustNot),
            clause => clause.Contains("private", StringComparison.OrdinalIgnoreCase)
                || clause.Contains("room's words", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("lands", true)]
    [InlineData("falls-flat", false)]
    public void ComposureCheck_SendsItsPrivateLineToHerPromptOnly(string outcomeId, bool expected)
    {
        var storylet = LoadStorylet("wife.composes");

        var wife = ContractBuilder.Build(new ContractRequest(
            storylet,
            Bindings,
            [new ResolvedCheck(
                "composure",
                OutcomeClass.Disclosure,
                "becky",
                new PropensityTerms(0.5m, 1m, 0.5m),
                0.25m,
                outcomeId)],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            2,
            [],
            DramaFixtures.Settings().AgentControl,
            PrivateTarget: DramaFixtures.PrivateTargetPolicy())).Positions.Single(position => position.AgentId == "becky");

        Assert.Equal(
            expected,
            wife.Contract.PrivateDirectives?.Contains(ContractBuilder.WifeComposesPrivateClause) ?? false);
        Assert.DoesNotContain(
            "private",
            ContractBuilder.Render(ContractBuilder.SceneContractFor(wife.Contract, wife.Contract.WordTarget)),
            StringComparison.OrdinalIgnoreCase);
    }

    private static StoryletEntry LoadStorylet(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return new StoryletEntry(
            entry.EntryId,
            1,
            Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson)));
    }

    [Fact]
    public void Build_PopulatesPersistedPrivateTargetsOnEveryProducedPosition()
    {
        var customTarget = new PrivateTargetSettings(25, 95, 3);
        var storylet = DramaFixtures.MakeStorylet(
            "ladder.1c",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);

        var ordinary = ContractBuilder.Build(new ContractRequest(
            storylet,
            Bindings,
            [],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            2,
            [],
            DramaFixtures.Settings().AgentControl,
            WatcherPovAgentId: "ken",
            WatcherPovControl: AgentControl.Engine,
            PrivateTarget: customTarget));

        foreach (var scenePosition in ordinary.Positions.Where(position => position.Kind == PositionKind.Scene))
        {
            Assert.Equal(new WordRange(25, 95), scenePosition.Contract.PrivateWordTarget);
            Assert.Equal(new WordRange(1, 3), scenePosition.Contract.PrivateSentenceTarget);
        }

        var watcherPov = ordinary.Positions.Single(position => position.Kind == PositionKind.WatcherPov);
        Assert.Equal(ContractBuilder.WatcherPrivateWordTarget, watcherPov.Contract.PrivateWordTarget);
        Assert.Equal(new WordRange(1, 3), watcherPov.Contract.PrivateSentenceTarget);
    }

    [Theory]
    [InlineData(0, 80, 2)]
    [InlineData(30, 20, 2)]
    [InlineData(20, 80, 0)]
    public void Build_InvalidPrivateTarget_FailsCfg002(int minWords, int maxWords, int maxSentences)
    {
        var storylet = DramaFixtures.MakeStorylet("ladder.1c", roles: [DramaFixtures.Role("wife")]);

        var error = Assert.Throws<DramaConfigurationException>(() => ContractBuilder.Build(new ContractRequest(
            storylet,
            Bindings,
            [],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            2,
            [],
            DramaFixtures.Settings().AgentControl,
            PrivateTarget: new PrivateTargetSettings(minWords, maxWords, maxSentences))));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("EngineSettings.privateTarget", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void OtherManBindingProhibition_UsesGestureInsteadOfTouch()
    {
        Assert.Contains("an act, line or gesture staged for one suitor", ContractBuilder.OtherManBindingProhibition, StringComparison.Ordinal);
        Assert.DoesNotContain("touch", ContractBuilder.OtherManBindingProhibition, StringComparison.OrdinalIgnoreCase);
    }

    private static ContractSet Build(
        StoryletEntry storylet,
        IReadOnlyList<ResolvedCheck>? checks = null,
        IReadOnlyList<ResolvedNoticing>? noticing = null,
        int rung = 2,
        IReadOnlyList<string>? boundaryRuleIds = null,
        IReadOnlyDictionary<string, string>? agentNames = null,
        IReadOnlyList<string>? arrived = null,
        IReadOnlyCollection<string>? alreadyInTheHouse = null,
        SceneBrief? brief = null,
        string? previousStagingPosition = null,
        OpenAct? actInProgress = null,
        IReadOnlyDictionary<string, AgentRuntime>? agents = null,
        string? sceneLocationLabel = null,
        IReadOnlyList<string>? privateRoomAdmittedFamilies = null,
        bool? privateRoomFinishPermitted = null)
        => ContractBuilder.Build(new ContractRequest(
            storylet,
            Bindings,
            checks ?? [],
            noticing ?? [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            rung,
            boundaryRuleIds ?? [],
            DramaFixtures.Settings().AgentControl,
            agentNames,
            null,
            arrived,
            AlreadyInTheHouseAgentIds: alreadyInTheHouse,
            SceneLocationLabel: sceneLocationLabel,
            Brief: brief,
            ActInProgress: actInProgress,
            PreviousStagingPosition: previousStagingPosition,
            PrivateTarget: DramaFixtures.PrivateTargetPolicy(),
            Agents: agents,
            PrivateRoomAdmittedFamilies: privateRoomAdmittedFamilies,
            PrivateRoomFinishPermitted: privateRoomFinishPermitted));
}
