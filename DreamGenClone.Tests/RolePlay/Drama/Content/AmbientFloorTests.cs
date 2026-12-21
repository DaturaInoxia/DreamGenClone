using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Migration;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// The ambient floor: four low-interest, no-cooldown, no-precondition party events that keep a step playable when every
/// real beat is blocked, without ever outranking an eligible character beat.
/// </summary>
public sealed class AmbientFloorTests
{
    [Fact]
    public void AmbientBeats_ProvideACandidateWhenEveryRealBeatIsBlocked()
    {
        var storylets = new List<StoryletEntry>(Ambient());
        storylets.Add(DramaFixtures.MakeStorylet(
            "wife.blocked",
            preconditions: "false",
            roles: [DramaFixtures.Role("wife")]));

        var result = Select(storylets);

        Assert.NotNull(result);
        Assert.StartsWith("ambient.", result!.Storylet.Id, StringComparison.Ordinal);
        Assert.Contains(
            result.Report.Candidates,
            candidate => candidate.Eligible
                && candidate.StoryletId.StartsWith("ambient.", StringComparison.Ordinal));
    }

    [Fact]
    public void AmbientBeats_NeverOutrankAnEligibleCharacterBeat()
    {
        var character = DramaFixtures.MakeStorylet(
            "wife.socialize",
            interest: "8",
            roles: [DramaFixtures.Role("wife")]);
        var storylets = new List<StoryletEntry>(Ambient()) { character };

        var result = Select(storylets);

        Assert.NotNull(result);
        Assert.Equal("wife.socialize", result!.Storylet.Id);

        var characterRow = result.Report.Candidates.Single(candidate => candidate.StoryletId == "wife.socialize");
        var bestAmbient = result.Report.Candidates
            .Where(candidate => candidate.StoryletId.StartsWith("ambient.", StringComparison.Ordinal))
            .Select(candidate => candidate.Salience)
            .DefaultIfEmpty(0m)
            .Max();
        Assert.True(characterRow.Salience > bestAmbient, $"character {characterRow.Salience} vs ambient {bestAmbient}");
    }

    [Fact]
    public async Task ThinEligibleSet_IsJournaledAsADiagnosticNotAFailure()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            [DramaStepHarness.SmallTalk()],
            "<public>She holds his gaze across the table and says nothing at all.</public>",
            "{\"violations\":[]}",
            "{\"facts\":[]}",
            "The room holds its breath while the moment settles between them.");

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.Equal(DramaStepStatus.Committed, result.Status);
        Assert.Contains(harness.Sink.Events, evt => evt.EventKind == "DramaEligibilityThin");
        Assert.DoesNotContain(harness.Sink.Events, evt => evt.EventKind == "DramaStepFailed");
    }

    private static IReadOnlyList<StoryletEntry> Ambient()
    {
        var entries = new List<StoryletEntry>();
        foreach (var entry in AmbientStoryletConverter.Convert())
        {
            var payload = JsonSerializer.Deserialize<Storylet>(entry.PayloadJson, DramaJson.Options);
            Assert.NotNull(payload);
            entries.Add(new StoryletEntry(entry.EntryId, 1, payload!));
        }

        Assert.Equal(4, entries.Count);
        return entries;
    }

    private static SelectionResult? Select(IReadOnlyList<StoryletEntry> storylets)
    {
        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent("becky", "wife"),
            DramaFixtures.Agent("dean", "other"),
            DramaFixtures.Agent("ken", "husband"),
            DramaFixtures.Agent("host", "background"),
        };
        var state = DramaFixtures.State(agents: agents);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, storylets, view);

        var outcome = StoryletSelector.TrySelect(new SelectionRequest(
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
            1,
            42UL,
            0,
            0,
            DramaFixtures.Locations()));

        return outcome.Result;
    }
}
