using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-570 (session <c>14f907b0</c>): the camera goes where the husband expects the encounter, not automatically where he
/// is standing. A known Public plan he saw names the place; with no usable evidence he guesses the room he is in. The
/// target must be a declared, reachable place with an authored surface.
/// </summary>
public sealed class CameraPlacementTests
{
    private const string Husband = "ken";
    private const string Wife = "becky";
    private const string Other = "dean";

    [Fact]
    public void AKnownPublicMeeting_NamesTheTarget_EvenWhenHeIsInAnotherRoom()
    {
        var state = State(
            F("plan-1", "secret-meeting", 7, 117, "Public", ("a", Other), ("b", Wife), ("place", "garden"), ("atMinute", 120m)),
            F("seen-1", "seen", 7, 117, "Private", ("observer", Husband), ("target", Wife)));

        Assert.Equal("garden", Target(state));
    }

    [Fact]
    public void APrivateMeeting_IsNotKnown_SoHeGuessesTheRoomHeIsIn()
    {
        var state = State(
            F("plan-1", "secret-meeting", 7, 117, "Private", ("a", Other), ("b", Wife), ("place", "garden"), ("atMinute", 120m)),
            F("seen-1", "seen", 7, 117, "Private", ("observer", Husband), ("target", Wife)));

        Assert.Equal(DramaFixtures.LivingRoom, Target(state));
    }

    [Fact]
    public void APublicMeeting_HeDidNotSee_DoesNotNameTheTarget()
    {
        var state = State(
            F("plan-1", "secret-meeting", 7, 117, "Public", ("a", Other), ("b", Wife), ("place", "garden"), ("atMinute", 120m)));

        Assert.Equal(DramaFixtures.LivingRoom, Target(state));
    }

    [Fact]
    public void HisOwnEvidenceNote_NamesThePlace()
    {
        var state = State(
            F("evidence-1", "evidence-found", 5, 67, "Public", ("a", Husband), ("b", Wife), ("what", "Two chairs. The garden. 9.30.")));

        Assert.Equal(DramaFixtures.Garden, Target(state));
    }

    [Fact]
    public void APastMeeting_IsNotATarget()
    {
        var state = State(
            F("plan-1", "secret-meeting", 7, 117, "Public", ("a", Other), ("b", Wife), ("place", "garden"), ("atMinute", 100m)),
            F("seen-1", "seen", 7, 117, "Private", ("observer", Husband), ("target", Wife)));

        Assert.Equal(DramaFixtures.LivingRoom, Target(state));
    }

    [Fact]
    public void AnAmbiguousEvidenceText_DoesNotPickOne()
    {
        var state = State(
            F("evidence-1", "evidence-found", 5, 67, "Public", ("a", Husband), ("b", Wife), ("what", "The garden or the kitchen.")));

        Assert.Equal(DramaFixtures.LivingRoom, Target(state));
    }

    [Fact]
    public void WithNoEvidence_HeGuessesTheRoomHeIsIn()
    {
        var state = State();

        Assert.Equal(DramaFixtures.LivingRoom, Target(state));
    }

    [Fact]
    public void TheSessionsKnownPlanAndNote_BothPointAtTheGarden()
    {
        // The session's own step 7 had the plan, the note at 5, and a Public secret-meeting at 7. Both the structured
        // plan and the evidence point at the garden; the newest known plan wins.
        var state = State(
            F("secret-meeting-1", "secret-meeting", 7, 117, "Public", ("a", Other), ("b", Wife), ("place", "garden"), ("atMinute", 120m)),
            F("seen-1", "seen", 7, 117, "Private", ("observer", Husband), ("target", Other)),
            F("evidence-1", "evidence-found", 5, 67, "Public", ("a", Husband), ("b", Wife), ("what", "Two chairs. The garden. 9.30.")));

        Assert.Equal("garden", Target(state));
    }

    private static string? Target(DramaState state)
        => CameraPlacement.AnticipatedPlace(
            DramaFixtures.View(state),
            DramaFixtures.LocationMap(),
            Husband,
            Wife,
            Other);

    private static DramaState State(params Fact[] facts)
        => DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Husband, "husband", location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent(Wife, "wife", location: DramaFixtures.Garden),
                DramaFixtures.Agent(Other, "other", location: DramaFixtures.Garden),
            ],
            facts: facts,
            clockMinute: 117,
            stepIndex: 7);

    private static Fact F(string id, string type, int step, int clock, string channel, params (string Key, object Value)[] args)
        => DramaFixtures.MakeFact(id, type, clock, args) with { StepIndex = step, Channel = channel };
}
