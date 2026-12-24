using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Components.Shared;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// The journaled step prose (ARCHITECTURE-V2 12.1a): the scene render is the step's only writer of the public channel, so
/// <c>DramaSteps.RendersJson</c> stores it ONCE and every position keeps only the material it alone owns. These tests pin
/// the payload shape, the operator position's own text, the scene-render-failure case, and the strict read.
/// </summary>
public sealed class StepProseTests
{
    private const string Scene = "She sets the glass down and the room goes quiet.";
    private const string Summary = "The room holds its breath while the moment settles between them.";

    [Fact]
    public void From_JournalsTheSharedSceneOnceAndKeepsEachPositionsCovertPrivateAndCalls()
    {
        var prose = StepProse.From(
            Scene,
            Positions(("becky", AgentControl.Engine), ("dean", AgentControl.Engine)),
            [
                Record("becky", Scene, [new CovertSegment("watch-husband", "She checks where Ken is.")], "She is thinking about the promise.", ["call-1"]),
                Record("dean", Scene, [], "He notices the ring.", ["call-2"]),
            ],
            Summary);

        var json = prose.ToJson();
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        Assert.Equal(Scene, root.GetProperty("scene").GetString());
        Assert.False(root.TryGetProperty("renders", out _), "the old renders array is gone; the scene is stored once.");
        Assert.Equal(1, json.Split(Scene, StringSplitOptions.None).Length - 1);

        var positions = root.GetProperty("positions");
        Assert.Equal(2, positions.GetArrayLength());

        var becky = positions[0];
        Assert.Equal("becky", becky.GetProperty("agentId").GetString());
        Assert.False(becky.TryGetProperty("public", out _), "an engine position's public is the shared scene.");
        Assert.Equal("watch-husband", becky.GetProperty("covert")[0].GetProperty("actionId").GetString());
        Assert.Equal("She checks where Ken is.", becky.GetProperty("covert")[0].GetProperty("text").GetString());
        Assert.Equal("She is thinking about the promise.", becky.GetProperty("private").GetString());
        Assert.Equal("call-1", becky.GetProperty("callIds")[0].GetString());
        Assert.Equal(Summary, root.GetProperty("summary").GetString());
    }

    [Fact]
    public void From_OperatorPosition_KeepsItsOwnTextAsItsPublic()
    {
        const string operatorText = "He leans against the doorframe and says nothing at all.";

        var prose = StepProse.From(
            Scene,
            Positions(("becky", AgentControl.Engine), ("ken", AgentControl.Operator)),
            [
                Record("becky", Scene, [], "She is thinking about the promise.", ["call-1"]),
                new RenderRecord("ken", operatorText, [], string.Empty, []),
            ],
            Summary);

        using var document = JsonDocument.Parse(prose.ToJson());
        var positions = document.RootElement.GetProperty("positions");
        Assert.Equal(2, positions.GetArrayLength());
        Assert.False(positions[0].TryGetProperty("public", out _));

        var ken = positions[1];
        Assert.Equal("ken", ken.GetProperty("agentId").GetString());
        Assert.Equal(operatorText, ken.GetProperty("public").GetString());
        Assert.Equal(0, ken.GetProperty("callIds").GetArrayLength());
    }

    [Fact]
    public void From_SceneRenderProducedNoText_KeepsEachPositionsOwnPublic()
    {
        var prose = StepProse.From(
            string.Empty,
            Positions(("becky", AgentControl.Engine), ("dean", AgentControl.Engine)),
            [
                Record("becky", "Becky's own account of the beat.", [], "She is thinking about the promise.", ["call-1"]),
                Record("dean", "Dean's own account of the beat.", [], "He decides not to say anything yet.", ["call-2"]),
            ],
            Summary);

        var json = prose.ToJson();
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        Assert.Equal(string.Empty, root.GetProperty("scene").GetString());
        Assert.Equal("Becky's own account of the beat.", root.GetProperty("positions")[0].GetProperty("public").GetString());
        Assert.Equal("Dean's own account of the beat.", root.GetProperty("positions")[1].GetProperty("public").GetString());

        // The positions' own prose survives the read and reaches the reader: nothing disappears when the scene did not parse.
        var transcript = DramaTranscriptBuilder.Build(
            [Step(json, "becky", "dean")],
            State("becky", "dean"),
            DramaFixtures.Timeframe());
        var entries = transcript.Where(line => line.Entry is not null).Select(line => line.Entry!).ToList();
        var becky = Assert.Single(entries, entry => string.Equals(entry.ActorName, "becky", StringComparison.Ordinal));
        Assert.Contains(becky.Segments, segment => segment.Text == "Becky's own account of the beat.");
        var dean = Assert.Single(entries, entry => string.Equals(entry.ActorName, "dean", StringComparison.Ordinal));
        Assert.Contains(dean.Segments, segment => segment.Text == "Dean's own account of the beat.");
    }

    [Fact]
    public void From_OperatorTextIdenticalToTheScene_IsStillKeptAsTheOperatorsOwnPublic()
    {
        // An operator's contribution is its own prose even when it happens to read exactly like the scene; it must never
        // be mistaken for the shared scene and dropped.
        var prose = StepProse.From(
            Scene,
            Positions(("becky", AgentControl.Engine), ("ken", AgentControl.Operator)),
            [
                Record("becky", Scene, [], "She is thinking about the promise.", ["call-1"]),
                new RenderRecord("ken", Scene, [], string.Empty, []),
            ],
            Summary);

        using var document = JsonDocument.Parse(prose.ToJson());
        var positions = document.RootElement.GetProperty("positions");
        Assert.False(positions[0].TryGetProperty("public", out _));
        Assert.Equal(Scene, positions[1].GetProperty("public").GetString());
    }

    [Fact]
    public void Build_SceneAndSummary_RendersTheSceneThenPositionsThenTheSummaryLine()
    {
        var json = StepProse.From(
            Scene,
            Positions(("becky", AgentControl.Engine), ("dean", AgentControl.Engine)),
            [
                Record("becky", Scene, [], "She is thinking about the promise.", ["call-1"]),
                Record("dean", Scene, [], "He notices the ring.", ["call-2"]),
            ],
            Summary).ToJson();

        var entries = Transcript(Step(json, "becky", "dean"), "becky", "dean");

        // D-192: the scene is its own narrative block; the summary is a separate actor line AFTER the actors' internals.
        var narrative = Assert.Single(
            entries,
            entry => entry.Kind == TranscriptEntryKind.Narrative
                && string.Equals(entry.ActorName, DramaTranscriptBuilder.NarrativeActorName, StringComparison.Ordinal));
        Assert.Equal(Scene, Assert.Single(narrative.Segments).Text);

        var summary = Assert.Single(
            entries,
            entry => string.Equals(entry.ActorName, DramaTranscriptBuilder.SummaryActorName, StringComparison.Ordinal));
        Assert.Equal(TranscriptEntryKind.Narrative, summary.Kind);
        Assert.Equal(Summary, Assert.Single(summary.Segments).Text);

        // The positions read between the scene and the summary.
        var ordered = entries.ToList();
        var becky = Assert.Single(entries, entry => string.Equals(entry.ActorName, "becky", StringComparison.Ordinal));
        var dean = Assert.Single(entries, entry => string.Equals(entry.ActorName, "dean", StringComparison.Ordinal));
        Assert.True(ordered.IndexOf(summary) > ordered.IndexOf(becky));
        Assert.True(ordered.IndexOf(summary) > ordered.IndexOf(dean));
        Assert.True(ordered.IndexOf(narrative) < ordered.IndexOf(becky));
    }

    [Fact]
    public void Build_SceneWithoutASummary_ProducesOneNarrativeEntryWithTheSceneOnly()
    {
        var json = StepProse.From(
            Scene,
            Positions(("becky", AgentControl.Engine)),
            [Record("becky", Scene, [], "She is thinking about the promise.", ["call-1"])],
            summary: null).ToJson();

        var entries = Transcript(Step(json, "becky"), "becky");

        var narrative = Assert.Single(entries, entry => entry.Kind == TranscriptEntryKind.Narrative);
        Assert.Equal(Scene, Assert.Single(narrative.Segments).Text);
        Assert.DoesNotContain(entries, entry => string.Equals(entry.ActorName, DramaTranscriptBuilder.SummaryActorName, StringComparison.Ordinal));
    }

    [Fact]
    public void Build_SceneRenderProducedNoText_StillHasTheOwnBeatAndTheSummaryLine()
    {
        const string ownBeat = "Becky's own account of the beat.";
        var json = StepProse.From(
            string.Empty,
            Positions(("becky", AgentControl.Engine)),
            [Record("becky", ownBeat, [], "She is thinking about the promise.", ["call-1"])],
            Summary).ToJson();

        var entries = Transcript(Step(json, "becky"), "becky");

        // No scene narrative, but the position's own public survives and the summary is still its own line.
        Assert.DoesNotContain(entries, entry => string.Equals(entry.ActorName, DramaTranscriptBuilder.NarrativeActorName, StringComparison.Ordinal));
        var becky = Assert.Single(entries, entry => string.Equals(entry.ActorName, "becky", StringComparison.Ordinal));
        Assert.Contains(becky.Segments, segment => segment.Text == ownBeat);
        var summary = Assert.Single(entries, entry => string.Equals(entry.ActorName, DramaTranscriptBuilder.SummaryActorName, StringComparison.Ordinal));
        Assert.Equal(Summary, Assert.Single(summary.Segments).Text);
    }

    [Fact]
    public void Build_SilentPosition_StillBuildsTheSceneAndSummaryWithoutThrowing()
    {
        // A character with nothing public, covert, or private to say is silent in the beat, not corrupt (live session
        // 94b8af25 step 2): the scene and the summary already carry the beat, so the step is readable without that position.
        var json = StepProse.From(
            Scene,
            Positions(("becky", AgentControl.Engine)),
            [new RenderRecord("becky", string.Empty, [], string.Empty, ["call-1"])],
            Summary).ToJson();

        var entries = Transcript(Step(json, "becky"), "becky");

        Assert.Equal(2, entries.Count);
        Assert.Equal(Scene, Assert.Single(entries[0].Segments).Text);
        Assert.Equal(Summary, Assert.Single(entries[1].Segments).Text);
        Assert.Equal(DramaTranscriptBuilder.SummaryActorName, entries[1].ActorName);
    }

    [Fact]
    public void Build_NoNarrativeAndNoPositionText_StillFailsWithTheJournalIntegrityCode()
    {
        // The guard is kept for the genuine corruption: a committed step that would render nothing at all.
        var json = StepProse.From(
            string.Empty,
            Positions(("becky", AgentControl.Engine)),
            [new RenderRecord("becky", string.Empty, [], string.Empty, ["call-1"])],
            summary: null).ToJson();

        var exception = Assert.Throws<DramaConfigurationException>(
            () => Transcript(Step(json, "becky"), "becky"));

        Assert.Equal("DRAMA-JRN-001", exception.Code);
        Assert.Contains("Committed step 2", exception.Message, StringComparison.Ordinal);
        Assert.Contains("no reader text", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Backward compatibility for stored rows: this is the verbatim <c>RendersJson</c> of session bfb5b3a8 step 1 (dev
    /// database), the row that exposed the duplicated scene. Both position records carry the identical shared scene as
    /// their public, which is why the reader printed it once per character.
    /// </summary>
    [Fact]
    public void Parse_LegacyPayloadFromSessionBfb5b3a8_ShowsTheSceneOnceAndEachPositionsPrivateOnce()
    {
        var json = File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(),
            "DreamGenClone.Tests",
            "RolePlay",
            "Drama",
            "Journal",
            "LegacyPayloads",
            "bfb5b3a8-step-1.json"));

        using var legacy = JsonDocument.Parse(json);
        var legacyRenders = legacy.RootElement.GetProperty("renders");
        Assert.Equal(2, legacyRenders.GetArrayLength());
        var sceneJson = legacyRenders[0].GetProperty("public").GetString();
        Assert.NotNull(sceneJson);
        Assert.Equal(sceneJson, legacyRenders[1].GetProperty("public").GetString());
        var scene = sceneJson!;

        var prose = StepProse.Parse(json, "Step 1");
        Assert.Equal(scene, prose.Scene);
        Assert.Equal(2, prose.Positions.Count);
        foreach (var position in prose.Positions)
        {
            Assert.Null(position.Public);
            Assert.False(string.IsNullOrWhiteSpace(position.Private));
        }

        Assert.Equal(legacyRenders[1].GetProperty("private").GetString(), prose.Positions[1].Private);
        Assert.Equal(legacy.RootElement.GetProperty("close").GetString(), prose.Summary);

        var agentIds = new List<string>(prose.Positions.Count);
        foreach (var position in prose.Positions)
        {
            agentIds.Add(position.AgentId);
        }

        var transcript = DramaTranscriptBuilder.Build(
            [Step(json, agentIds.ToArray())],
            State(agentIds.ToArray()),
            DramaFixtures.Timeframe());
        var entries = transcript.Where(line => line.Entry is not null).Select(line => line.Entry!).ToList();

        // The scene is read ONCE, not once per position.
        Assert.Single(entries, entry => entry.Segments.Any(
            segment => segment.Text.Contains(scene, StringComparison.Ordinal)));

        // Each position's private material appears exactly once, in the entry attributed to its own character.
        foreach (var position in prose.Positions)
        {
            var entry = Assert.Single(
                entries,
                candidate => string.Equals(candidate.ActorName, position.AgentId, StringComparison.Ordinal));
            Assert.Single(
                entry.Segments,
                segment => segment.Style == TranscriptSegmentStyle.Private
                    && string.Equals(segment.Text, position.Private, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Parse_LegacyPayload_DifferingPublicIsKeptAsThePositionsOwnText()
    {
        const string legacy =
            "{\"renders\":["
            + "{\"agentId\":\"becky\",\"public\":\"The shared scene.\",\"covert\":[],\"private\":\"Her thought.\",\"callIds\":[\"call-1\"]},"
            + "{\"agentId\":\"ken\",\"public\":\"He leans in the doorway.\",\"covert\":[],\"private\":\"\",\"callIds\":[]}"
            + "],\"close\":\"The close.\"}";

        var prose = StepProse.Parse(legacy, "Step 2");

        Assert.Equal("The shared scene.", prose.Scene);
        Assert.Null(prose.Positions[0].Public);
        Assert.Equal("He leans in the doorway.", prose.Positions[1].Public);
        Assert.Equal("The close.", prose.Summary);
    }

    [Fact]
    public void Parse_LegacyPayload_NullClose_IsNoClose()
    {
        // The old writer serialized a null close as JSON null; the scene-once writer omits it entirely.
        const string legacy =
            "{\"renders\":[{\"agentId\":\"becky\",\"public\":\"The shared scene.\",\"covert\":[],\"private\":\"Her thought.\",\"callIds\":[\"call-1\"]}],"
            + "\"close\":null}";

        var prose = StepProse.Parse(legacy, "Step 2");
        Assert.Null(prose.Summary);
    }

    [Theory]
    [InlineData("{\"renders\":[{\"agentId\":\"becky\",\"public\":\"x\"}],\"close\":\"c\"}")]
    [InlineData("{\"renders\":[]}")]
    [InlineData("{\"renders\":{}}")]
    [InlineData("{\"renders\":[{\"agentId\":\"becky\",\"covert\":[],\"private\":\"p\",\"callIds\":[]}]}")]
    [InlineData("{\"renders\":[{\"agentId\":\"becky\",\"public\":\"s\",\"covert\":[],\"private\":\"p\",\"callIds\":[]},{\"agentId\":\"becky\",\"public\":\"s\",\"covert\":[],\"private\":\"p\",\"callIds\":[]}]}")]
    [InlineData("{\"renders\":[{\"agentId\":\"becky\",\"public\":\"s\",\"covert\":[],\"private\":\"p\",\"callIds\":[]}],\"close\":\"\"}")]
    [InlineData("{\"renders\":[{\"agentId\":\"becky\",\"public\":\"s\",\"covert\":[],\"private\":\"p\",\"callIds\":[]}],\"scene\":\"s\"}")]
    [InlineData("{\"scene\":\"x\",\"positions\":[]}")]
    [InlineData("{\"scene\":\"x\",\"positions\":[{\"agentId\":\"becky\",\"covert\":[]}]}")]
    [InlineData("{\"scene\":\"x\",\"positions\":[{\"agentId\":\"becky\",\"public\":\"\",\"covert\":[],\"private\":\"\",\"callIds\":[]}]}")]
    [InlineData("")]
    public void Parse_MalformedPayload_FailsFastWithTheNamedConfigurationCode(string json)
    {
        var exception = Assert.Throws<DramaConfigurationException>(() => StepProse.Parse(json, "Step 2"));
        Assert.Equal(StepProse.MalformedCode, exception.Code);
        Assert.Contains("Step 2", exception.Message, StringComparison.Ordinal);
    }

    private static IReadOnlyList<TranscriptEntry> Transcript(DramaStepRecord step, params string[] agentIds)
    {
        var transcript = DramaTranscriptBuilder.Build([step], State(agentIds), DramaFixtures.Timeframe());
        return transcript
            .Where(line => line.Entry is not null)
            .Select(line => line.Entry!)
            .ToList();
    }

    private static RenderRecord Record(
        string agentId,
        string publicText,
        IReadOnlyList<CovertSegment> covert,
        string privateText,
        IReadOnlyList<string> callIds)
        => new(agentId, publicText, covert, privateText, callIds);

    private static IReadOnlyList<PositionPlan> Positions(params (string AgentId, AgentControl Control)[] positions)
    {
        var plans = new List<PositionPlan>(positions.Length);
        foreach (var position in positions)
        {
            plans.Add(new PositionPlan(position.AgentId, position.Control, Contract(position.AgentId)));
        }

        return plans;
    }

    private static BeatContract Contract(string agentId)
        => new(
            agentId,
            [],
            [],
            "stop when the beat is done",
            "tempo.steady",
            2,
            new WordRange(1, 500),
            [],
            [],
            []);

    private static DramaState State(params string[] agentIds)
    {
        var agents = new List<AgentRuntime>(agentIds.Length);
        foreach (var agentId in agentIds)
        {
            agents.Add(DramaFixtures.Agent(agentId, "wife"));
        }

        return DramaFixtures.State(agents: agents, clockMinute: 0, stepIndex: 1);
    }

    private static DramaStepRecord Step(string rendersJson, params string[] agentIds)
    {
        var positions = new List<(string AgentId, AgentControl Control)>(agentIds.Length);
        foreach (var agentId in agentIds)
        {
            positions.Add((agentId, AgentControl.Engine));
        }

        var plan = DramaFixtures.Plan("party.duo", stepIndex: 2, clockEnd: 300) with
        {
            Positions = Positions(positions.ToArray()),
            EncounterId = EncounterId.ForOpening(1, 1),
        };

        return new DramaStepRecord(
            "session-1:step:2:1",
            "session-1",
            2,
            1,
            DramaStepStatus.Committed,
            DramaStepKind.Moment,
            null,
            "{\"kind\":\"Continue\",\"operatorPositions\":{},\"pickedStoryletId\":null,\"granularity\":\"Normal\"}",
            JsonSerializer.Serialize(plan, DramaJson.Options),
            null,
            null,
            "[]",
            rendersJson,
            null,
            null,
            null,
            240,
            300,
            "hash-before",
            "hash-after",
            null,
            null,
            DateTime.UtcNow);
    }
}
