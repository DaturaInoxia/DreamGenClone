using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-316 W6b (operator 2026-12-11: "they should not be moving, the wife and other actors … it should not … try to move
/// them to be private area"). An act never relocates the pair; the commitment move belongs to the beat that opens the
/// encounter. The rule is GENERAL — it reads no cast, no concealment and no watcher — so the pair stay because an act
/// does not move them, not because an observer is present.
/// </summary>
public sealed class ActRelocationTests
{
    [Fact]
    public void AnActNeverMovesThePair()
    {
        var act = DramaFixtures.MakeStorylet(
            "act.oral.mutual",
            tags: ["ladder", "agenda:intimacy"],
            relocation: StoryletRelocations.PrivateIfNeeded);

        Assert.True(StoryletRelocations.IsActThatNeverMoves(act.Payload));
    }

    [Fact]
    public void TheCommitmentWorldBeat_StillRelocates()
    {
        var commitment = DramaFixtures.MakeStorylet(
            "world.commit.a-private-room",
            initiatorRole: null,
            world: true,
            tags: ["world", "agenda:intimacy"],
            relocation: StoryletRelocations.PrivateRoom);

        Assert.False(StoryletRelocations.IsActThatNeverMoves(commitment.Payload));
        Assert.Equal(StoryletRelocations.PrivateRoom, commitment.Payload.Relocation);
    }

    [Fact]
    public void ANonActBeatThatRelocates_IsNotAnAct()
    {
        var brief = DramaFixtures.MakeStorylet(
            "brief.slip-away",
            tags: ["agenda:intimacy", "content:brief"],
            relocation: StoryletRelocations.PrivateIfNeeded);

        Assert.False(StoryletRelocations.IsActThatNeverMoves(brief.Payload));
    }

    [Fact]
    public void AnActWithNoRelocation_IsStillAnAct()
    {
        // The tag is the rule, not the declaration: an act that declares nothing cannot move anyone anyway.
        var act = DramaFixtures.MakeStorylet("act.bare-skin", tags: ["ladder"]);

        Assert.True(StoryletRelocations.IsActThatNeverMoves(act.Payload));
        Assert.Null(act.Payload.Relocation);
    }
}
