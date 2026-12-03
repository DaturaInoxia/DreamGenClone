using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;

namespace DreamGenClone.Tests.RolePlay.Drama.World;

/// <summary>
/// ARCHITECTURE-V2 section 16.1 rule 4 (amended 2026-11-10): prose movement needs an address the state has. The live
/// step 8 of session <c>fe293606</c> wrote <c>moved{loc:"the garden"}</c> while the scenario's id is <c>garden</c>, so the
/// committer refused both prose moves as <c>DRAMA-PRES-002</c> and they moved nobody. These tests pin the two changes that
/// make that addressable:
/// <list type="bullet">
/// <item>the extraction request carries the scenario's location vocabulary (id + label) and the prompt requires a
/// <c>loc</c> argument to be one of those ids;</item>
/// <item>a label or article ("The Garden", "  THE   GARDEN  ") resolves to the id at exactly one place, the committer;
/// an unknown or ambiguous written place is refused with a named reason and moves nobody.</item>
/// </list>
/// It also pins the replay half: a fact carries a presence EFFECT, never a presence MOVE. Replay applies the journaled
/// <c>deltas.moves</c> only, so appending a <c>moved</c> fact cannot relocate anyone even when the fact is present.
/// </summary>
public sealed class PresenceLocationVocabularyTests
{
    private const string Becky = "becky";
    private const string Dean = "dean";
    private const string Ken = "ken";

    [Fact]
    public void ExtractionPrompt_CarriesTheScenariosLocationIdsAndLabels_AndRequiresAnId()
    {
        var request = Request();

        var prompt = ExtractionPromptTemplate.BuildUserPrompt(request);

        // The list is on the request as (id, label) pairs, so the model can map what the prose calls a place to the id
        // the state records. A label on its own would let the live "the garden" shape recur.
        Assert.Contains(
            "\"locations\":[{\"id\":\"living-room\",\"label\":\"Living room\"},"
            + "{\"id\":\"kitchen\",\"label\":\"Kitchen\"},{\"id\":\"garden\",\"label\":\"Garden\"}]",
            prompt,
            StringComparison.Ordinal);
        Assert.Contains("\"id\":\"garden\",\"label\":\"Garden\"", prompt, StringComparison.Ordinal);
        Assert.Contains("A location argument must be one of the ids", prompt, StringComparison.Ordinal);
        Assert.Contains("Never write a label", prompt, StringComparison.Ordinal);

        // The amended rule 4 (2026-11-17) removed the non-place destination from the extraction vocabulary entirely: the
        // prompt no longer offers "off-stage", and prose may not take a principal out of the story.
        Assert.DoesNotContain("off-stage", prompt, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("off-stage", ExtractionPromptTemplate.SystemPrompt, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("never treat a character leaving the room as leaving the story", prompt, StringComparison.Ordinal);
        Assert.Contains("Never express a character leaving the story", ExtractionPromptTemplate.SystemPrompt, StringComparison.Ordinal);

        // The system message states the same rule; the id is the only address the state can record.
        Assert.Contains("A \"loc\" argument is a place, not a phrase.", ExtractionPromptTemplate.SystemPrompt, StringComparison.Ordinal);
        Assert.Contains("Use one of the ids in the step's \"locations\" list", ExtractionPromptTemplate.SystemPrompt, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-153 (2026-12-01): a relocation is one fact per WALKER. Measured: session `882f9755` step 5 - the prose walked
    /// three characters out to the patio and the extraction reported ONE `arrived` (the other man); the pair's walk-out
    /// became a `following` fact with no place, which moves nobody, so the next beat's map still held the pair indoors
    /// and every `together`-gated arc beat was refused (94/266 candidates). The prompt now states the every-walker rule
    /// in both messages, and the `moved`/`following`/`arrived` hints carry it too.
    /// </summary>
    [Fact]
    public void ExtractionPrompt_RelocationRuleNamesEveryWalker()
    {
        var prompt = ExtractionPromptTemplate.BuildUserPrompt(Request());

        Assert.Contains("A relocation is one fact per WALKER", ExtractionPromptTemplate.SystemPrompt, StringComparison.Ordinal);
        Assert.Contains("every character who makes that move gets their own \"moved\"", ExtractionPromptTemplate.SystemPrompt, StringComparison.Ordinal);
        Assert.Contains("is two relocations, not one", ExtractionPromptTemplate.SystemPrompt, StringComparison.Ordinal);
        Assert.Contains("report a separate moved or arrived fact for EVERY walker", prompt, StringComparison.Ordinal);
        Assert.Contains("One arrival does not carry the people who walked with them", prompt, StringComparison.Ordinal);
    }

    [Fact]
    public void ExtractionRequest_WithoutALocationVocabulary_FailsByName()
    {
        var request = Request(withLocations: false);

        var exception = Assert.Throws<DramaConfigurationException>(
            () => ExtractionPromptTemplate.BuildUserPrompt(request));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("location vocabulary", exception.Message, StringComparison.Ordinal);
        Assert.Contains("ScenarioSetup.locations", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("garden")]
    [InlineData("Garden")]
    [InlineData("The Garden")]
    [InlineData("the garden")]
    [InlineData("  THE   GARDEN  ")]
    public void ExtractionParser_StoresTheAuthoredId_ForEveryUnambiguousWrittenForm(string written)
    {
        var json = """
            {"facts":[
              {"agentId":"becky","factTypeId":"moved","plannedCheckId":null,
               "args":{"a":"becky","loc":"WRITTEN"},"channel":"Public","confidence":0.9,
               "evidenceSpan":"she walks out into the garden"}
            ]}
            """.Replace("WRITTEN", written, StringComparison.Ordinal);

        var parsed = ExtractionOutputParser.Parse(json, Context(), out var error);

        Assert.True(string.IsNullOrEmpty(error), error);
        var fact = Assert.Single(parsed!.Facts);
        Assert.Equal("garden", fact.Args["loc"]);
    }

    [Theory]
    [InlineData("garden")]
    [InlineData("Garden")]
    [InlineData("The Garden")]
    [InlineData("  THE   GARDEN  ")]
    public void PresenceResolver_ResolvesAWrittenLabelOrArticle_AndMovesTheAgent(string written)
    {
        var result = Apply(written);

        var move = Assert.Single(result.Moves);
        Assert.Equal(Becky, move.AgentId);
        Assert.Equal(DramaFixtures.Garden, move.LocationId);
        Assert.Empty(result.Rejections);
    }

    [Fact]
    public void PresenceResolver_RefusesAnUnknownPlace_WithTheNamedReason_AndMovesNobody()
    {
        var result = Apply("the hedge maze");

        Assert.Empty(result.Moves);
        var rejection = Assert.Single(result.Rejections);
        Assert.Equal(PresenceCodes.UnknownLocation, rejection.Code);
        Assert.Equal("DRAMA-PRES-002", rejection.Code);
        Assert.Contains("the hedge maze", rejection.Reason, StringComparison.Ordinal);
        Assert.Contains("nobody moved", rejection.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void PresenceResolver_RefusesAnAmbiguousLabel_WithTheNamedReason_AndNeverGuesses()
    {
        // Two declared places share the label "Garden" and neither id is "garden": the written place resolves to two
        // candidates, and the world model must refuse rather than pick one.
        var ambiguous = LocationMap.From(
        [
            new LocationDefinition("garden-a", "Garden", null, 10m, [], "one"),
            new LocationDefinition("garden-b", "Garden", null, 10m, [], "two"),
        ]);

        var result = Apply("The Garden", ambiguous);

        Assert.Empty(result.Moves);
        var rejection = Assert.Single(result.Rejections);
        Assert.Equal(PresenceCodes.AmbiguousLocation, rejection.Code);
        Assert.Equal("DRAMA-PRES-005", rejection.Code);
        Assert.Contains("garden-a", rejection.Reason, StringComparison.Ordinal);
        Assert.Contains("garden-b", rejection.Reason, StringComparison.Ordinal);
        Assert.Contains("never guesses", rejection.Reason, StringComparison.Ordinal);

        // The replay half: the refused fact still commits as an event, and because the committer journaled no move the
        // replay of the same delta leaves the agent where it was. Both paths end on the same state.
        var state = DramaFixtures.State();
        var fact = DramaFixtures.MakeFact("f:1", "moved", args: [("a", Becky), ("loc", "The Garden")]);
        var replayed = StateCommitter.ApplyDelta(
            state,
            new StateDelta([], [fact], [], [], [], []),
            2,
            301,
            state.Arcs,
            state.Completion,
            []);
        Assert.Equal(DramaFixtures.LivingRoom, replayed.Agents[Becky].LocationId);
        Assert.Contains(replayed.Facts, recorded => string.Equals(recorded.FactId, "f:1", StringComparison.Ordinal));
    }

    /// <summary>
    /// FIX 1, structural half: the committer applies a presence fact to the same <c>MoveUpdate</c> list the journal
    /// records. Replay therefore gets the move through <c>deltas.moves</c> and never by re-reading the fact. Appending a
    /// <c>moved</c> fact with no journaled move leaves every agent exactly where it was.
    /// </summary>
    [Fact]
    public void ApplyDelta_AppendsAMovedFact_ButOnlyAJournaledMoveRelocatesAnyone()
    {
        var state = DramaFixtures.State();
        var moved = DramaFixtures.MakeFact(
            "f:1",
            "moved",
            args: [("a", Becky), ("loc", DramaFixtures.Garden)]);

        var factOnly = StateCommitter.ApplyDelta(
            state,
            new StateDelta([], [moved], [], [], [], []),
            2,
            301,
            state.Arcs,
            state.Completion,
            []);

        Assert.Equal(DramaFixtures.LivingRoom, factOnly.Agents[Becky].LocationId);
        Assert.Contains(factOnly.Facts, fact => string.Equals(fact.FactId, "f:1", StringComparison.Ordinal));

        var withMove = StateCommitter.ApplyDelta(
            state,
            new StateDelta([], [moved], [], [], [], [new MoveUpdate(Becky, DramaFixtures.Garden)]),
            2,
            301,
            state.Arcs,
            state.Completion,
            []);

        Assert.Equal(DramaFixtures.Garden, withMove.Agents[Becky].LocationId);
    }

    /// <summary>
    /// The commit half of the ambiguity rule, through the real committer: a prose fact naming a place that could be
    /// either of two declared locations is journaled as a rejected movement (<c>DRAMA-PRES-005</c>), the fact still
    /// commits as an event, and no move is written. The replay half then applies the journaled (empty) move list.
    /// </summary>
    [Fact]
    public void Committer_RejectsAnAmbiguousWrittenPlace_AndJournalsNoMove()
    {
        var locations = LocationMap.From(
        [
            new LocationDefinition("garden-a", "Garden", null, 10m, [], "one"),
            new LocationDefinition("garden-b", "Garden", null, 10m, [], "two"),
        ]);
        var state = DramaFixtures.State(
            agents: [DramaFixtures.Agent("becky", "wife", location: "garden-a")]);
        var storylet = DramaFixtures.MakeStorylet(
            "beat.one",
            roles: [DramaFixtures.Role("wife")],
            effects: []);
        var moved = DramaFixtures.MakeFact(
            "f:1",
            "moved",
            args: [("a", Becky), ("loc", "The Garden")]);

        var result = StateCommitter.Commit(
            new CommitInput(
                state,
                DramaFixtures.Plan("beat.one", sceneLocationId: "garden-a"),
                storylet,
                [new FactTypeEntry("moved", MovedFactType())],
                [],
                [storylet],
                [],
                DramaFixtures.Timeframe(),
                DramaFixtures.Settings(),
                new SortedDictionary<string, decimal>(StringComparer.Ordinal)
                {
                    ["garden-a"] = 10m,
                    ["garden-b"] = 10m,
                },
                locations,
                new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
                "garden-a",
                DramaFixtures.FactIds()),
            [moved]);

        Assert.Empty(result.Moves);
        var rejection = Assert.Single(result.PresenceRejections);
        Assert.Equal(PresenceCodes.AmbiguousLocation, rejection.Code);
        Assert.Equal("garden-a", result.State.Agents[Becky].LocationId);
        Assert.Contains(result.State.Facts, fact => string.Equals(fact.FactId, "f:1", StringComparison.Ordinal));

        // Replaying the journaled result (no move) reproduces the committed state.
        var replayed = StateCommitter.ApplyDelta(
            state,
            new StateDelta(result.DimensionUpdates, result.NewFacts, result.BeliefUpdates, [], result.Cooldowns, result.Moves),
            result.State.StepIndex,
            result.State.Clock.Minute,
            result.Arcs,
            result.Completion,
            []);
        Assert.Equal(StateHasher.Compute(result.State), StateHasher.Compute(replayed));
        Assert.Equal(result.State.Agents[Becky].LocationId, replayed.Agents[Becky].LocationId);
    }

    private static ExtractionRequest Request(bool withLocations = true)
        => new(
            "session-1",
            "step-2",
            2,
            300,
            [new ExtractionPosition(Becky, "Becky", AgentControl.Engine, "prose", string.Empty, "prose")],
            [DramaVerifyFixtures.Check()],
            [new FactTypeEntry("moved", MovedFactType())],
            Aspects: null,
            SceneText: "She walks out into the garden.",
            Locations: withLocations ? DramaFixtures.Locations() : null);

    private static ExtractionParseContext Context()
        => new(
            [new ExtractionAgentContext(Becky, "Becky", FactProvenance.Prose)],
            [new FactTypeEntry("moved", MovedFactType())],
            [],
            null,
            DramaFixtures.Locations());

    private static PresenceResolution Apply(string written, LocationMap? locations = null)
    {
        var working = new SortedDictionary<string, string?>(StringComparer.Ordinal)
        {
            [Becky] = DramaFixtures.LivingRoom,
            [Dean] = DramaFixtures.LivingRoom,
            [Ken] = DramaFixtures.LivingRoom,
        };
        var fact = DramaFixtures.MakeFact(
            "f:1",
            "moved",
            args: [("a", Becky), ("loc", written)]);

        return PresenceResolver.Apply(
            [fact],
            working,
            DramaFixtures.LivingRoom,
            locations ?? DramaFixtures.LocationMap(),
            (factTypeId, _) => string.Equals(factTypeId, "moved", StringComparison.Ordinal) ? MovedFactType() : null);
    }

    private static FactType MovedFactType()
        => new(
            FactCategory.LoadBearing,
            FactObservability.Observable,
            OutcomeClass.Presence,
            [new FactArg("a", FactArgType.Agent, true), new FactArg("loc", FactArgType.Location, false)],
            [],
            [],
            true,
            "A character moves to the named place.",
            PresenceEffect: PresenceEffect.Move);
}
