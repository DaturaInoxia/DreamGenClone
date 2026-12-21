using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// W5 end-to-end: a Private fact now reaches the influence pass through the real orchestrator. Before W5 the committer
/// returned no perceivers for a Private fact (<c>StateCommitter.Perceivers</c>), so a session could run its whole length
/// with zero beliefs even though every disclosure/perception fact type declares an influence block.
/// </summary>
public sealed class PrivateFactBeliefTests
{
    [Fact]
    public async Task PlayStep_PrivateToldFact_CreatesABeliefForTheToldWife()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            0,
            [TellStorylet()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        // The harness cast controls ken (the husband) as the operator, so his position is supplied rather than rendered.
        var result = await harness.Orchestrator.PlayStepAsync(new DramaStepRequest(
            DramaStepHarness.SessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["ken"] = "Ken listens without interrupting and lets her finish.",
            },
            PickedStoryletId: null));
        Assert.Equal(DramaStepStatus.Committed, result.Status);

        // Replay from the journal, so the belief row below is the row the step actually committed and journaled.
        var replay = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, result.StepIndex);
        var state = replay.State;

        var fact = Assert.Single(state.Facts, candidate => string.Equals(candidate.FactTypeId, "told", StringComparison.Ordinal));
        Assert.Equal(FactChannels.Private, fact.Channel);
        Assert.Equal("ken", fact.Args["a"].ToString());
        Assert.Equal("becky", fact.Args["b"].ToString());

        // told{a: husband, b: wife} names b as the influence's perceiver: the wife learns it, the husband who told it
        // does not need a new belief of his own disclosure. The belief now carries its EVIDENCE (the fact it came from
        // and the person it is about), and its confidence/level come from that fact's observability - an Observable
        // disclosure is believed at 0.9/level 2, not the flat 0.7/level 2 the converter used to declare.
        var belief = Assert.Single(
            state.Beliefs.Values,
            candidate => candidate.PropositionKey.StartsWith("told(", StringComparison.Ordinal));
        Assert.Equal("becky", belief.HolderId);
        Assert.Equal("told(a=ken,b=becky)", belief.PropositionKey);
        Assert.True(belief.BelievedValue);
        Assert.Equal(0.9m, belief.Confidence);
        Assert.Equal(2, belief.Level);
        Assert.Equal(string.Empty, belief.Pretence);
        Assert.Equal("ken", belief.AboutAgentId);
        Assert.Equal(fact.FactId, belief.SourceFactId);

        // The engine's own sightings of the co-located cast are the other beliefs: one per visible ordered pair.
        Assert.Contains(
            state.Beliefs.Values,
            candidate => candidate.PropositionKey.StartsWith("seen(", StringComparison.Ordinal)
                && candidate.AboutAgentId is not null
                && candidate.SourceFactId is not null);
    }

    private static StoryletEntry TellStorylet()
        => DramaFixtures.MakeStorylet(
            "wife.tell",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("husband", order: 1)],
            tags: ["agenda:disclose"],
            interest: "10",
            effects: ["fact('told', {a: husband, b: wife}, channel: 'Private')"]);
}
