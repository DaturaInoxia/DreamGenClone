using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

public sealed class CameraRecordingPassTests
{
    [Fact]
    public void Capture_WritesFootage_WhenThePairCommitAnIntimateActAtTheCamerasPlace()
    {
        var camera = Fact("camera-1", "camera-planted", "Backstory", ("holder", "ken"), ("loc", "living-room"));
        IReadOnlyList<Fact> step =
        [
            Fact("act-1", "intimacy-step", "Private", ("a", "becky"), ("b", "dean"), ("code", "2b")),
        ];

        var footage = Assert.Single(CameraRecordingPass.Capture(
            [camera],
            step,
            "living-room",
            9,
            1200,
            DramaFixtures.FactIds()));

        Assert.Equal("recorded", footage.FactTypeId);
        Assert.Equal("becky", footage.Args["a"]);
        Assert.Equal("dean", footage.Args["b"]);
        Assert.Equal("camera", footage.Args["how"]);
        Assert.Equal("ken", footage.Args["holder"]);
        Assert.Equal("living-room", footage.Args["loc"]);
        Assert.Equal("camera-1", footage.Args["source"]);
        Assert.Equal("Backstory", footage.Channel);
        Assert.Equal(9, footage.StepIndex);
        Assert.Equal(1200, footage.ClockMinute);
    }

    [Fact]
    public void Capture_DoesNothing_WhenTheActIsAtAnotherPlace()
    {
        var camera = Fact("camera-1", "camera-planted", "Backstory", ("holder", "ken"), ("loc", "living-room"));
        IReadOnlyList<Fact> step =
        [
            Fact("act-1", "intimacy-step", "Private", ("a", "becky"), ("b", "dean"), ("code", "2b")),
        ];

        Assert.Empty(CameraRecordingPass.Capture(
            [camera],
            step,
            "kitchen",
            9,
            1200,
            DramaFixtures.FactIds()));
    }

    [Fact]
    public void Capture_WritesOneRecordingForOneCameraAndPair_EvenWithIntimacyAndFinishInTheStep()
    {
        var camera = Fact("camera-1", "camera-planted", "Backstory", ("holder", "ken"), ("loc", "living-room"));
        IReadOnlyList<Fact> step =
        [
            Fact("act-1", "intimacy-step", "Private", ("a", "becky"), ("b", "dean"), ("code", "2b")),
            Fact("finish-1", "finish", "Public", ("a", "dean"), ("b", "becky"), ("act", "manual")),
        ];

        var footage = Assert.Single(CameraRecordingPass.Capture(
            [camera],
            step,
            "living-room",
            9,
            1200,
            DramaFixtures.FactIds()));

        Assert.Equal("becky", footage.Args["a"]);
        Assert.Equal("dean", footage.Args["b"]);
    }

    [Fact]
    public void Capture_DoesNotWriteTheSameCameraAndPairAgain_OnALaterStep()
    {
        var camera = Fact("camera-1", "camera-planted", "Backstory", ("holder", "ken"), ("loc", "living-room"));
        var recorded = Fact(
            "footage-1",
            "recorded",
            "Backstory",
            ("a", "becky"),
            ("b", "dean"),
            ("how", "camera"),
            ("holder", "ken"),
            ("loc", "living-room"),
            ("source", "camera-1"));
        IReadOnlyList<Fact> step =
        [
            Fact("act-2", "intimacy-step", "Private", ("a", "becky"), ("b", "dean"), ("code", "3a")),
        ];

        Assert.Empty(CameraRecordingPass.Capture(
            [camera, recorded],
            step,
            "living-room",
            10,
            1210,
            DramaFixtures.FactIds()));
    }

    [Fact]
    public void Capture_FailsLoudly_ForAMalformedCameraDevice()
    {
        var camera = Fact("camera-1", "camera-planted", "Backstory", ("holder", "ken"));

        var ex = Assert.Throws<DramaConfigurationException>(() => CameraRecordingPass.Capture(
            [camera],
            [],
            "living-room",
            9,
            1200,
            DramaFixtures.FactIds()));

        Assert.Equal("DRAMA-CFG-003", ex.Code);
    }

    private static Fact Fact(string id, string type, string channel, params (string Key, object Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var arg in args)
        {
            values[arg.Key] = arg.Value;
        }

        return new Fact(id, type, values, "Engine", channel, true, 1200, 8, false, null, null);
    }
}
