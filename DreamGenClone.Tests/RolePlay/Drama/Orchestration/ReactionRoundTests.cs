using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// 2026-12-07 (session efa0d961): the two pacing windows the app's agent-directed path now carries.
/// <list type="bullet">
/// <item>D-168 one reaction per round: the scheduler must not let the same agent win every beat; the round is the run
/// of committed beats since the last encounter and resets when every principal has had a turn.</item>
/// <item>The display is the encounter's ENTRY, not the loop: once the wife has displayed since the last scene close,
/// the display family is consumed until the next encounter (the operator's arc: flash, then his flirt, then the act).</item>
/// </list>
/// <para>
/// D-223 (2026-12-07, session 4b3599b7): the round is keyed to the <see cref="EncounterIdentity.Epoch"/> each plan
/// records, never to a pair's open/closed spelling. A close ends the scene, not the night's encounter run, so the beats
/// after a close still form one round Ã¢â‚¬â€ the case that emptied the round and let one agent's approach play every beat.
/// </para>
/// </summary>
public sealed class ReactionRoundTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    private static readonly EncounterIdentity ClosedFirst = new(1, IsOpen: false, Epoch: 1);

    [Fact]
    public void RoundActedAgents_IsTheRunSinceTheReset_AndResetsWhenEveryPrincipalHasActed()
    {
        var two = DramaStepOrchestrator.RoundActedAgents(
            [Step(3, Wife, epoch: 1), Step(4, Other, epoch: 1)],
            ClosedFirst);
        Assert.Equal(new[] { Wife, Other }, two.OrderBy(id => id, StringComparer.Ordinal));

        // A third principal completes the round: the next beat starts a new one (no one is excluded).
        var complete = DramaStepOrchestrator.RoundActedAgents(
            [Step(3, Wife, epoch: 1), Step(4, Other, epoch: 1), Step(5, Husband, epoch: 1)],
            ClosedFirst);
        Assert.Empty(complete);
    }

    [Fact]
    public void RoundActedAgents_EndsAtAWorldBeatAndAtANewEncounter()
    {
        // A world beat (no agent direction) is the boundary; the beat after it starts a new round (only that turn).
        var afterWorld = DramaStepOrchestrator.RoundActedAgents(
            [Step(3, Wife, epoch: 1), Step(4, null, epoch: 1), Step(5, Other, epoch: 1)],
            ClosedFirst);
        Assert.Equal(new[] { Other }, afterWorld);

        // A beat planned in the NEXT encounter (epoch 2) belongs to another round.
        var nextEncounter = DramaStepOrchestrator.RoundActedAgents(
            [Step(3, Wife, epoch: 1), Step(4, Other, epoch: 2)],
            new EncounterIdentity(2, IsOpen: true, Epoch: 2));
        Assert.Equal(new[] { Other }, nextEncounter);
    }

    [Fact]
    public void RoundActedAgents_KeepsTheRoundAcrossASceneClose_D223()
    {
        // D-223: session 4b3599b7's exact shape Ã¢â‚¬â€ the first scene closed at step 8; steps 9 and 10 are planned at the
        // SAME encounter epoch (the close does not advance it), while the live context's SceneNumber used to read 0
        // against the plan's 1, emptying the round on the first walk-back. The round now accumulates.
        var afterClose = DramaStepOrchestrator.RoundActedAgents(
            [Step(9, Husband, epoch: 1), Step(10, Other, epoch: 1)],
            ClosedFirst);
        Assert.Equal(new[] { Other, Husband }, afterClose.OrderBy(id => id, StringComparer.Ordinal));

        // The opener (step 11) is still excluded from these two, so the wife's act is the only proposal that can play.
        Assert.DoesNotContain(Wife, afterClose);
    }

    [Fact]
    public void RoundActedAgents_CountsALegacyBeatThatCarriesNoEpoch()
    {
        // A journal written before the identity existed carries no epoch: it does not break the run, and its agent still counts.
        var legacyThenNew = DramaStepOrchestrator.RoundActedAgents(
            [Step(3, Wife, includeEncounter: false), Step(4, Other, epoch: 1)],
            ClosedFirst);
        Assert.Equal(new[] { Wife, Other }, legacyThenNew.OrderBy(id => id, StringComparer.Ordinal));
    }

    [Fact]
    public void DisplayConsumed_IsPerFamily_AndResetsAtTheSceneClose()
    {
        var wife = WifeAgent();
        Assert.Empty(DramaStepOrchestrator.DisplayConsumedThisEncounter([], [wife]));

        // A display inside the encounter consumes ITS FAMILY ("kneel"), not the whole display layer...
        var afterKneel = DramaStepOrchestrator.DisplayConsumedThisEncounter([Displayed(3)], [wife]);
        Assert.Contains("kneel", afterKneel);
        Assert.DoesNotContain("upskirt", afterKneel);

        // ...a variant of the same family is the same family (D-260: the fact is per `what`, the cap is per family)...
        Assert.Contains("kneel", DramaStepOrchestrator.DisplayConsumedThisEncounter([Displayed(3, "kneel.daring")], [wife]));

        // ...a DIFFERENT family is not consumed - the display repeats per family...
        Assert.Contains("upskirt", DramaStepOrchestrator.DisplayConsumedThisEncounter([Displayed(3, "upskirt")], [wife]));
        var two = DramaStepOrchestrator.DisplayConsumedThisEncounter(
            [Displayed(3), Displayed(4, "upskirt")], [wife]);
        Assert.Equal(new[] { "kneel", "upskirt" }, two.OrderBy(family => family, StringComparer.Ordinal));

        // ...but the close ends that encounter: its display does not carry into the next one...
        Assert.Empty(DramaStepOrchestrator.DisplayConsumedThisEncounter(
            [Displayed(3), Closed(5)], [wife]));

        // ...and a display after the close consumes the new encounter.
        Assert.Contains("kneel", DramaStepOrchestrator.DisplayConsumedThisEncounter(
            [Displayed(3), Closed(5), Displayed(6)], [wife]));
    }

    private static DramaStepRecord Step(
        int index,
        string? chosen,
        int epoch = 0,
        int scene = 0,
        bool isOpen = false,
        bool includeEncounter = true)
    {
        var encounter = $"{{\"number\":{scene},\"isOpen\":{(isOpen ? "true" : "false")},\"epoch\":{epoch}}}";
        var body = chosen is null
            ? string.Empty
            : $",\"agentDirection\":{{\"chosenAgentId\":\"{chosen}\"}}";
        var plan = includeEncounter
            ? $"{{\"encounter\":{encounter}{body}}}"
            : $"{{\"agentDirection\":{{\"chosenAgentId\":\"{chosen}\"}}}}";
        if (!includeEncounter && chosen is null)
        {
            plan = "{}";
        }

        return new DramaStepRecord(
            $"step:{index}",
            "session",
            index,
            1,
            DramaStepStatus.Committed,
            DramaStepKind.Moment,
            ParentStepId: null,
            InputJson: "{}",
            PlanJson: plan,
            IntentionsJson: null,
            EligibilityJson: null,
            DrawsJson: "[]",
            RendersJson: null,
            VerificationJson: null,
            FactsJson: null,
            DeltasJson: null,
            ClockStart: 0,
            ClockEnd: 1,
            StateHashBefore: null,
            StateHashAfter: null,
            FailureJson: null,
            TurnId: null,
            CreatedUtc: DateTime.UtcNow);
    }

    private static Fact Displayed(int step, string what = "kneel") =>
        new(
            $"fact:displayed:{step}:{what}",
            "displayed",
            new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = Wife, ["what"] = what },
            "Engine",
            "Private",
            Truth: true,
            ClockMinute: step,
            StepIndex: step,
            IsMilestone: false,
            PlannedCheckId: null,
            EvidenceSpan: null);

    private static Fact Closed(int step) =>
        new(
            $"fact:close:{step}",
            "scene-close",
            new SortedDictionary<string, object>(StringComparer.Ordinal) { ["reason"] = "declared" },
            "Engine",
            "Public",
            Truth: true,
            ClockMinute: step,
            StepIndex: step,
            IsMilestone: false,
            PlannedCheckId: null,
            EvidenceSpan: null);

    private static AgentRuntime WifeAgent() =>
        new(
            Wife,
            "wife",
            AgentControl.Engine,
            Principal: true,
            DisplayName: Wife,
            CharacterDefinitionId: null,
            LocationId: "living-room",
            Dims: new SortedDictionary<string, decimal>(StringComparer.Ordinal),
            Enums: new SortedDictionary<string, string>(StringComparer.Ordinal),
            Desires: [],
            Fantasies: [],
            Limits: [],
            Attractions: [],
            TraitTags: []);
}
