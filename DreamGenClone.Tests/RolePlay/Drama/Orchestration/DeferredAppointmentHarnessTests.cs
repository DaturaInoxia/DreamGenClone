using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// D-298 FORCED PROOF (no randomness): seed a <c>secret-meeting</c> with an <c>atMinute</c> before the session plays, then
/// play four beats. The phase must be
/// <see cref="EncounterPhase.Deferred"/> on every beat before the minute, the advance three beats later must declare the
/// skip and land on the appointment minute, and the beat after it must start there. This is the same path a night takes
/// when a proposal is deferred - the harness only removes the randomness of whether a night makes an appointment.
/// </summary>
public sealed class DeferredAppointmentHarnessTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";
    private const int AppointmentMinute = 600;

    [Fact]
    public async Task ASeededAppointment_DeclaresTheSkip_AndLandsOnTheMinute()
    {
        var responses = new List<string>();
        for (var i = 0; i < 4; i++)
        {
            responses.AddRange(
            [
                DramaStepHarness.RenderText,
                DramaStepHarness.VerifierPass,
                DramaStepHarness.ExtractionEmpty,
                DramaStepHarness.CloseText,
            ]);
        }

        var head = Head();

        // The head as the orchestrator will load it (snapshot round-trip) must already derive the deferred phase.
        var context = SceneSelectionContext.For(head.Facts, head.Agents.Values.ToList(), 2, DramaFixtures.PostEncounterPolicy());
        Assert.Equal(EncounterPhase.Deferred, context?.Phase);
        Assert.Equal(AppointmentMinute, context?.DeferredAtMinute);

        await using var harness = await DramaStepHarness.CreateWithStateAndFactTypesAsync(
            maxRepairs: 0,
            storylets: [DramaStepHarness.SmallTalk(), DramaStepHarness.AltSmallTalk(), Pursuit()],
            factTypes: [LoadFactType("secret-meeting"), LoadFactType("time-jump")],
            head: head,
            responses: [.. responses]);

        var replayed = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, 1);
        var replayedState = replayed.State;
        var replayedContext = SceneSelectionContext.For(
            replayedState.Facts,
            replayedState.Agents.Values.ToList(),
            2,
            DramaFixtures.PostEncounterPolicy());
        Assert.Equal(EncounterPhase.Deferred, replayedContext?.Phase);

        for (var i = 0; i < 4; i++)
        {
            var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
            Assert.True(
                result.Status == DramaStepStatus.Committed,
                $"step {i + 2}: {result.FailureCode} {result.FailureMessage}");
        }

        var steps = (await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId))
            .OrderBy(step => step.StepIndex)
            .ToList();
        Assert.Equal(4, steps.Count);

        // D-300: the selector (the path this harness runs) refuses an approach in the deferred phase, not only the director.
        Assert.Contains("phase:not-the-encounter", steps[0].EligibilityJson ?? string.Empty, StringComparison.Ordinal);
        Assert.Contains("test.pursuit", steps[0].EligibilityJson ?? string.Empty, StringComparison.Ordinal);
        using (var firstPlan = JsonDocument.Parse(steps[0].PlanJson!))
        {
            Assert.StartsWith("party.smalltalk", firstPlan.RootElement.GetProperty("storyletId").GetString()!, StringComparison.Ordinal);
        }

        // Three beats after the appointment was made, the advance declares the skip and lands on the minute.
        var skip = Assert.Single(steps, step =>
            step.PlanJson is not null && step.PlanJson.Contains("\"source\":\"Skip\"", StringComparison.Ordinal));
        Assert.Equal(AppointmentMinute, skip.ClockEnd);

        using (var skipPlan = JsonDocument.Parse(skip.PlanJson!))
        {
            var time = skipPlan.RootElement.GetProperty("time");
            Assert.Equal("Skip", time.GetProperty("source").GetString());
            Assert.True(time.GetProperty("skipMinutes").GetInt32() > 0);
            Assert.Equal(AppointmentMinute, skip.ClockStart!.Value + time.GetProperty("elapsedMinutes").GetInt32());
        }

        // The beat after the skip starts at the appointment minute; the deferred phase is over.
        var after = steps.Single(step => step.StepIndex == skip.StepIndex + 1);
        Assert.Equal(AppointmentMinute, after.ClockStart);
    }

    private static DramaState Head()
    {
        var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = Wife,
            ["b"] = Other,
            ["atMinute"] = AppointmentMinute,
        };
        var appointment = new Fact(
            "appointment-1",
            "secret-meeting",
            args,
            "Engine",
            "Private",
            Truth: true,
            ClockMinute: 300,
            StepIndex: 1,
            IsMilestone: false,
            PlannedCheckId: null,
            EvidenceSpan: null);

        var head = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Wife, "wife", characterDefinitionId: "char.becky"),
                DramaFixtures.Agent(Other, "other", characterDefinitionId: "char.dean"),
                DramaFixtures.Agent(Husband, "husband", control: AgentControl.Operator, characterDefinitionId: "char.ken"),
            ],
            dyads: [DramaFixtures.Dyad(Wife, Other)],
            couples: [DramaFixtures.Couple(Wife, Husband)],
            facts: [appointment],
            clockMinute: 300,
            stepIndex: 1);

        // The wife must propose a beat each round; the fixture agent's climax need is the OwnPleasure urgency.
        head.Agents[Wife].Dims["need.climax"] = 100m;
        head.Agents[Wife].Dims["affect.arousal"] = 60m;
        return head;
    }

    private static StoryletEntry Pursuit()
        => DramaFixtures.MakeStorylet(
            "test.pursuit",
            initiatorRole: "other",
            roles: [DramaFixtures.Role("other")],
            tags: ["agenda:pursue", "content:om"],
            intentionPredicate: "agent(other).need.attention > 0",
            intentionStrength: "agent(other).need.attention",
            interest: "20");

    private static FactTypeEntry LoadFactType(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "FactType", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var payload = Assert.IsType<FactType>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        return new FactTypeEntry(entry.EntryId, payload);
    }
}
