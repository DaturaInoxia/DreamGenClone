using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

public sealed class ActiveEncounterRegistryTests
{
    [Fact]
    public void Build_RejectsAnAgentActiveInTwoEncounters()
    {
        var facts = new[]
        {
            LifecycleFact("open-1", SceneBoundary.OpenFactType, "enc:1:1", 1, ("a", "wife-1"), ("b", "dean-1")),
            LifecycleFact("open-2", SceneBoundary.OpenFactType, "enc:2:2", 2, ("a", "wife-2"), ("b", "dean-1")),
        };

        var error = Assert.Throws<DramaConfigurationException>(() => ActiveEncounterRegistry.Build(facts));

        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains("dean-1", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_KeepsOneEncounterIdentityAcrossJoinPartialLeaveAndClose()
    {
        const string encounterId = "enc:4:1";
        var open = LifecycleFact(
            "open",
            SceneBoundary.OpenFactType,
            encounterId,
            1,
            ("a", "wife-1"),
            ("b", "dean-1"));
        var frame0 = FrameFact("frame-0", encounterId, 1, 0);
        var joined = LifecycleFact(
            "join",
            ActiveEncounterRegistry.JoinedFactType,
            encounterId,
            1,
            ("agent", "sam-1"));
        var frame1 = FrameFact("frame-1", encounterId, 1, 1);
        var left = LifecycleFact(
            "left",
            ActiveEncounterRegistry.LeftFactType,
            encounterId,
            1,
            ("agent", "dean-1"));
        var frame2 = FrameFact("frame-2", encounterId, 1, 2);

        var active = Assert.Single(ActiveEncounterRegistry.Build([open, frame0, joined, frame1, left, frame2]));

        Assert.Equal(encounterId, active.EncounterId);
        Assert.Equal(1, active.SceneNumber);
        Assert.Equal(2, active.FrameRevision);
        Assert.Equal(new[] { "sam-1", "wife-1" }, active.ActiveParticipants.Order(StringComparer.Ordinal));
        Assert.Equal(new[] { "dean-1", "sam-1", "wife-1" }, active.Participants.Order(StringComparer.Ordinal));

        var close = LifecycleFact(
            "close",
            SceneBoundary.CloseFactType,
            encounterId,
            1,
            ("a", "wife-1"),
            ("b", "dean-1"),
            ("c", "sam-1"));
        Assert.Empty(ActiveEncounterRegistry.Build([open, frame0, joined, frame1, left, frame2, close]));
    }

    private static Fact LifecycleFact(
        string id,
        string factType,
        string encounterId,
        int scene,
        params (string Key, string Value)[] values)
    {
        var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            [ActiveEncounterRegistry.EncounterIdArgument] = encounterId,
            ["scene"] = (decimal)scene,
        };
        foreach (var (key, value) in values)
        {
            args[key] = value;
        }

        return Fact(id, factType, args);
    }

    private static Fact FrameFact(string id, string encounterId, int scene, int revision)
        => Fact(
            id,
            EncounterFrame.FactType,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                [ActiveEncounterRegistry.EncounterIdArgument] = encounterId,
                [EncounterFrame.Args.Scene] = (decimal)scene,
                [ActiveEncounterRegistry.FrameRevisionArgument] = (decimal)revision,
            });

    private static Fact Fact(string id, string factType, SortedDictionary<string, object> args)
        => new(id, factType, args, "Engine", FactChannels.Private, true, 300, 1, false, null, null);
}
