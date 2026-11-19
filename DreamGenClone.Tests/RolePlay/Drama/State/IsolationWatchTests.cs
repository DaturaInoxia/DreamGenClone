using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.State;

/// <summary>
/// FIX 2 (live session <c>3d22aa48</c>): the <see cref="IsolationWatch"/> diagnostic that notices a principal who is ON
/// stage but alone in their room for beat after beat - the shape the off-stage guard cannot see. These are the pure
/// predicate cases; <c>HusbandApproachTests</c> drives the same guard through the real orchestrator.
/// </summary>
public sealed class IsolationWatchTests
{
    private static readonly CastMember[] Cast =
    [
        Member("becky", "Becky", "wife", principal: true),
        Member("dean", "Dean", "other", principal: true),
        Member("ken", "Ken", "husband", principal: true),
        Member("host", "Graham", "background", principal: false),
    ];

    [Fact]
    public void Alerts_FiresWhenTheStreakIsLongerThanTheThreshold()
    {
        var beats = new List<BeatPresence>
        {
            // Before the strand: he is in the guest room with his wife.
            Beat(("becky", "guest-room"), ("dean", "kitchen"), ("ken", "guest-room")),
            Beat(("becky", "kitchen"), ("dean", "kitchen"), ("ken", "hallway")),
            Beat(("becky", "kitchen"), ("dean", "kitchen"), ("ken", "hallway")),
            Beat(("becky", "kitchen"), ("dean", "kitchen"), ("ken", "hallway")),
            Beat(("becky", "kitchen"), ("dean", "kitchen"), ("ken", "hallway")),
        };

        var alert = Assert.Single(IsolationWatch.Alerts(beats, Cast));

        Assert.Equal("ken", alert.AgentId);
        Assert.Equal("Ken", alert.DisplayName);
        Assert.Equal("hallway", alert.LocationId);
        Assert.Equal(4, alert.ConsecutiveBeats);
        Assert.False(alert.AtLeast);
    }

    [Fact]
    public void Alerts_DoesNotFireAtTheThreshold_AndFiresOneBeatLater()
    {
        var three = Enumerable.Range(0, 3)
            .Select(_ => Beat(("becky", "kitchen"), ("dean", "kitchen"), ("ken", "hallway")))
            .ToList();
        Assert.Empty(IsolationWatch.Alerts(three, Cast));

        var four = new List<BeatPresence>(three)
        {
            Beat(("becky", "kitchen"), ("dean", "kitchen"), ("ken", "hallway")),
        };
        Assert.Single(IsolationWatch.Alerts(four, Cast));
    }

    [Fact]
    public void Alerts_BreaksTheStreakWhenHeIsWithAnotherPrincipal()
    {
        var beats = new List<BeatPresence>
        {
            Beat(("becky", "kitchen"), ("dean", "kitchen"), ("ken", "hallway")),
            Beat(("becky", "kitchen"), ("dean", "kitchen"), ("ken", "hallway")),
            Beat(("becky", "kitchen"), ("dean", "kitchen"), ("ken", "hallway")),
            // He joins them, so the run ends here.
            Beat(("becky", "kitchen"), ("dean", "kitchen"), ("ken", "kitchen")),
            Beat(("becky", "kitchen"), ("dean", "kitchen"), ("ken", "hallway")),
        };

        Assert.Empty(IsolationWatch.Alerts(beats, Cast));
    }

    [Fact]
    public void Alerts_BreaksTheStreakWhenHeIsOffStage()
    {
        var beats = new List<BeatPresence>
        {
            Beat(("becky", "kitchen"), ("dean", "kitchen"), ("ken", "hallway")),
            Beat(("becky", "kitchen"), ("dean", "kitchen"), ("ken", "hallway")),
            Beat(("becky", "kitchen"), ("dean", "kitchen"), ("ken", null)),
            Beat(("becky", "kitchen"), ("dean", "kitchen"), ("ken", "hallway")),
            Beat(("becky", "kitchen"), ("dean", "kitchen"), ("ken", "hallway")),
        };

        Assert.Empty(IsolationWatch.Alerts(beats, Cast));
    }

    [Fact]
    public void Alerts_ContinuesTheStreakAcrossRooms_AndNamesTheCurrentOne()
    {
        var beats = new List<BeatPresence>
        {
            Beat(("becky", "kitchen"), ("dean", "kitchen"), ("ken", "hallway")),
            Beat(("becky", "kitchen"), ("dean", "kitchen"), ("ken", "garden")),
            Beat(("becky", "kitchen"), ("dean", "kitchen"), ("ken", "guest-room")),
            Beat(("becky", "kitchen"), ("dean", "kitchen"), ("ken", "hallway")),
        };

        var alert = Assert.Single(IsolationWatch.Alerts(beats, Cast));
        Assert.Equal(4, alert.ConsecutiveBeats);
        Assert.Equal("hallway", alert.LocationId);
        Assert.True(alert.AtLeast);
    }

    [Fact]
    public void Alerts_ReportsAtLeastWhenTheWindowIsExhausted()
    {
        var beats = Enumerable.Range(0, IsolationWatch.DefaultWindowBeats)
            .Select(_ => Beat(("becky", "kitchen"), ("dean", "kitchen"), ("ken", "hallway")))
            .ToList();

        var alert = Assert.Single(IsolationWatch.Alerts(beats, Cast));
        Assert.Equal(IsolationWatch.DefaultWindowBeats, alert.ConsecutiveBeats);
        Assert.True(alert.AtLeast);
    }

    [Fact]
    public void Alerts_TreatsABackgroundRoommateAsIsolation()
    {
        // A host in the hallway does not rescue the husband: the guard is about the scenario's principals, and
        // Capture keeps only them. Reading the state through Capture (the way the orchestrator does) is what proves it.
        var state = DramaFixtures.State(agents:
        [
            DramaFixtures.Agent("becky", "wife", location: "kitchen"),
            DramaFixtures.Agent("dean", "other", location: "kitchen"),
            DramaFixtures.Agent("ken", "husband", location: "hallway"),
            DramaFixtures.Agent("host", "background", location: "hallway", principal: false),
        ]);
        var beats = Enumerable.Range(0, 4)
            .Select(_ => IsolationWatch.Capture(state, Cast))
            .ToList();

        var alert = Assert.Single(IsolationWatch.Alerts(beats, Cast));
        Assert.Equal("ken", alert.AgentId);
        Assert.Equal("hallway", alert.LocationId);
    }

    [Fact]
    public void Capture_KeepsOnlyPrincipals_AndRecordsAMissingPrincipalAsOffStage()
    {
        var state = DramaFixtures.State(agents:
        [
            DramaFixtures.Agent("becky", "wife", location: "kitchen"),
            DramaFixtures.Agent("dean", "other", location: "kitchen"),
            DramaFixtures.Agent("ken", "husband", location: null),
            DramaFixtures.Agent("host", "background", location: "living-room", principal: false),
        ]);

        var presence = IsolationWatch.Capture(state, Cast);

        Assert.Contains("becky", presence.Locations.Keys);
        Assert.Contains("dean", presence.Locations.Keys);
        Assert.Contains("ken", presence.Locations.Keys);
        Assert.DoesNotContain("host", presence.Locations.Keys);
        Assert.Null(presence.Locations["ken"]);

        // A principal the committed state does not hold at all is off stage, never "present somewhere unknown".
        var castWithGhost = Cast.Append(Member("ghost", "Ghost", "guest", principal: true)).ToList();
        var withGhost = IsolationWatch.Capture(state, castWithGhost);
        Assert.Null(withGhost.Locations["ghost"]);
    }

    private static CastMember Member(string agentId, string displayName, string role, bool principal)
        => new(agentId, displayName, "char." + agentId, role, CastControl.Engine, principal, []);

    private static BeatPresence Beat(params (string AgentId, string? LocationId)[] locations)
    {
        var map = new SortedDictionary<string, string?>(StringComparer.Ordinal);
        foreach (var (agentId, locationId) in locations)
        {
            map[agentId] = locationId;
        }

        return new BeatPresence(map);
    }
}
