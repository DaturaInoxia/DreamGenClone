using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// ARCHITECTURE-V2 section 14 (amended 2026-11-10), end to end: a prose-originated load-bearing fact that merely ADDS an
/// event the plan did not mention is recorded, applied, and the step commits - while a fact that shows an outcome a
/// decided branch refused still ends the step with <c>DRAMA-EXT-001</c>.
/// <para>
/// The live failure this fixes is session <c>adfcc9a2</c> step 4: <c>DRAMA-EXT-001 ... proseLoadBearing: the prose
/// originated the load-bearing Disclosure fact 'asked' that the plan did not decide (evidence: "Ken didn't move.
/// "Who?")</c>. The step's plan had decided a Disclosure check for Becky that LANDED; Ken asking a question is another
/// role and another event, so the fact is an addition rather than a contradiction of Becky's branch.
/// </para>
/// </summary>
public sealed class ContradictionVsAdditionTests
{

    /// <summary>
    /// The live step's beat: a Disclosure check for the wife that always takes the landing branch (propensity 1), so the
    /// scene shows her telling the husband.
    /// </summary>
    private static StoryletEntry ConfessionBeat()
        => DramaFixtures.MakeStorylet(
            "wife.confess",
            roles:
            [
                DramaFixtures.Role("wife"),
                DramaFixtures.Role("husband", order: 1),
            ],
            tags: ["agenda:disclose"],
            checks:
            [
                DramaFixtures.Check(
                    "beat",
                    subjectRole: "wife",
                    outcomeClass: OutcomeClass.Disclosure,
                    propensity: "1",
                    outcomes:
                    [
                        DramaFixtures.Outcome(
                            "lands",
                            effects: ["fact('told', {a: wife, b: husband}, channel: 'Private')"],
                            mustInclude: ["She decides to tell him what happened."]),
                        DramaFixtures.Outcome("falls-flat", mustInclude: ["the words do not leave her"]),
                    ]),
            ],
            contract: new StoryletContract([], [], "Stop when the moment has passed.", []));

    /// <summary>A Crossing check that always takes the refused branch (propensity 0), so the plan refused the crossing.</summary>
    private static StoryletEntry RefusedCrossingBeat()
        => DramaFixtures.MakeStorylet(
            "wife.advance",
            roles:
            [
                DramaFixtures.Role("wife"),
                // The refusal fact names the husband; the role is bound but does not render, so it needs no position.
                DramaFixtures.Role("husband", order: 1, renders: false),
            ],
            tags: ["agenda:advance"],
            checks:
            [
                DramaFixtures.Check(
                    "beat",
                    subjectRole: "wife",
                    outcomeClass: OutcomeClass.Crossing,
                    propensity: "0",
                    outcomes:
                    [
                        DramaFixtures.Outcome("lands", mustInclude: ["She crosses the line."]),
                        DramaFixtures.Outcome(
                            "falls-flat",
                            effects:
                            [
                                "fact('advance-refused', {a: wife, b: husband, beat: 'agenda:advance'}, channel: 'Private')",
                            ],
                            mustInclude: ["the attempt lands on nobody"]),
                    ]),
            ],
            contract: new StoryletContract([], [], "Stop when the moment has passed.", []));

    /// <summary>The live fact: a question, Disclosure class, whose declared effect and influence prove the addition applies.</summary>
    private static FactTypeEntry AskedFactType()
        => DramaFixtures.MakeFactType(
            "asked",
            effects: ["add(agent(a).affect.tension, 4)"],
            influence:
            [
                new FactInfluence(
                    "b",
                    ["believe(perceiver, fact('asked', {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: '')"]),
            ],
            outcomeClass: OutcomeClass.Disclosure,
            observability: FactObservability.Observable);

    /// <summary>The refused-crossing fact the prose shows: a touch the plan did not decide.</summary>
    private static FactTypeEntry ForbiddenTouchFactType()
        => DramaFixtures.MakeFactType(
            "forbidden-touch",
            effects: ["add(agent(a).affect.arousal, 9)"],
            outcomeClass: OutcomeClass.Crossing,
            observability: FactObservability.Observable);
}
