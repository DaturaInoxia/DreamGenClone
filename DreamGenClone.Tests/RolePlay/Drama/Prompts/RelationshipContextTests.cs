using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

namespace DreamGenClone.Tests.RolePlay.Drama.Prompts;

/// <summary>
/// D-619 (relationship origins in the writer prompt): the shared scene writer gets the present cast's seeded dyad
/// origins as public writer-facing words - the origin title plus its authored writer note. The technical description is
/// never shown, private facts are never included, the two directed dyad rows for one pair render once, and a present
/// origin pair without a note fails loudly instead of falling back to the description.
/// </summary>
public sealed class RelationshipContextTests
{
    private static readonly PresentAgent Becky = new("becky", "Becky", DramaRoles.Wife);
    private static readonly PresentAgent Dean = new("dean", "Dean", DramaRoles.Other);
    private static readonly PresentAgent Ken = new("ken", "Ken", DramaRoles.Husband);

    [Fact]
    public void PresentOriginPairs_RenderTitleAndWriterNote_OncePerPair()
    {
        var catalog = Catalog(Origins());
        var state = State(
            DramaFixtures.Dyad("becky", "dean") with { OriginTypeId = "origin.wife-friend" },
            DramaFixtures.Dyad("dean", "becky") with { OriginTypeId = "origin.wife-friend" },
            DramaFixtures.Dyad("ken", "dean") with { OriginTypeId = "origin.friends-husband" });

        var text = RelationshipContext.Build(catalog, state, [Becky, Dean, Ken]);

        Assert.NotNull(text);
        var lines = text!.Split('\n');
        Assert.Equal(2, lines.Length);
        Assert.Contains(
            "- Becky and Dean \u2014 The wife's friend: They have known each other for years \u2014 an old friendship, not a first meeting.",
            lines);
        Assert.Single(lines, line => line.StartsWith("- Dean and Ken \u2014 A friend of both:", StringComparison.Ordinal));
        Assert.DoesNotContain("B-193", text, StringComparison.Ordinal);
        Assert.DoesNotContain("technical", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PrivateFacts_AreNotIncludedInTheRelationshipContext()
    {
        var catalog = Catalog(Origins());
        var secret = DramaFixtures.MakeFact(
            "f-secret",
            "noticed",
            120,
            ("a", "ken"),
            ("b", "becky"),
            ("what", "SECRET-PRIVATE-DETAIL"),
            ("source", "discovery"));
        var state = State(
            [secret],
            DramaFixtures.Dyad("becky", "dean") with { OriginTypeId = "origin.wife-friend" },
            DramaFixtures.Dyad("ken", "dean") with { OriginTypeId = "origin.friends-husband" });

        var text = RelationshipContext.Build(catalog, state, [Becky, Dean, Ken]);

        Assert.NotNull(text);
        Assert.DoesNotContain("SECRET-PRIVATE-DETAIL", text, StringComparison.Ordinal);
    }

    [Fact]
    public void AbsentPairs_AndAFixtureWithoutTheOriginMap_RenderNoSection()
    {
        var catalog = Catalog(Origins());
        var state = State(
            DramaFixtures.Dyad("becky", "dean") with { OriginTypeId = "origin.wife-friend" });

        // Dean is not in this scene, so the origin pair is omitted.
        Assert.Null(RelationshipContext.Build(catalog, state, [Becky, Ken]));

        // A fixture catalog with no origin map (the default) renders nothing, never a guessed origin.
        Assert.Null(RelationshipContext.Build(Catalog(null), state, [Becky, Dean, Ken]));
    }

    [Fact]
    public void PresentOriginPair_WithNoWriterNote_FailsLoudly()
    {
        var catalog = Catalog(new SortedDictionary<string, OriginWriterNote>(StringComparer.Ordinal)
        {
            ["origin.wife-friend"] = new OriginWriterNote("origin.wife-friend", "The wife's friend", null),
        });
        var state = State(
            DramaFixtures.Dyad("becky", "dean") with { OriginTypeId = "origin.wife-friend" });

        var missingNote = Assert.Throws<DramaConfigurationException>(
            () => RelationshipContext.Build(catalog, state, [Becky, Dean, Ken]));
        Assert.Equal(RelationshipContext.MissingWriterNoteCode, missingNote.Code);

        var missingOrigin = Assert.Throws<DramaConfigurationException>(
            () => RelationshipContext.Build(
                Catalog(new SortedDictionary<string, OriginWriterNote>(StringComparer.Ordinal)),
                state,
                [Becky, Dean, Ken]));
        Assert.Equal(RelationshipContext.MissingWriterNoteCode, missingOrigin.Code);
    }

    private static SortedDictionary<string, OriginWriterNote> Origins()
        => new(StringComparer.Ordinal)
        {
            ["origin.wife-friend"] = new OriginWriterNote(
                "origin.wife-friend",
                "The wife's friend",
                "They have known each other for years \u2014 an old friendship, not a first meeting."),
            ["origin.friends-husband"] = new OriginWriterNote(
                "origin.friends-husband",
                "A friend of both",
                "They are friends through the husband's own circle \u2014 they already know each other; do not stage a first introduction."),
        };

    private static DramaState State(params DyadRuntime[] dyads)
        => State([], dyads);

    private static DramaState State(IReadOnlyList<Fact> facts, params DyadRuntime[] dyads)
        => DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", DramaRoles.Wife),
                DramaFixtures.Agent("dean", DramaRoles.Other),
                DramaFixtures.Agent("ken", DramaRoles.Husband),
            ],
            dyads: dyads,
            facts: facts);

    private static DramaStepCatalog Catalog(IReadOnlyDictionary<string, OriginWriterNote>? origins)
    {
        var engine = LoadEngineSettings();
        var setup = DramaFixtures.Setup();
        var prologue = DramaFixtures.MakeStorylet("prologue", roles: []);
        return new DramaStepCatalog(
            engine,
            setup,
            DramaFixtures.Timeframe(),
            new WritingStyle(["keep the prose tactile"], "third", "past", []),
            new VerifierPolicy(
                1,
                new SortedDictionary<string, VerifierAction>(StringComparer.Ordinal),
                new DeterministicVerifierSettings(20, true, true)),
            [],
            [],
            [],
            [],
            [],
            [],
            [],
            [],
            new Dictionary<string, TempoBounds>(StringComparer.Ordinal),
            DramaFixtures.PacingBudgets().ToDictionary(pair => pair.Id, pair => pair.Payload, StringComparer.Ordinal),
            ActSituationTable.From(DramaFixtures.ActSituations().ToDictionary(pair => pair.Id, pair => pair.Payload, StringComparer.Ordinal)),
            DramaFixtures.BudgetPolicyTable(),
            [],
            new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal),
            DramaFixtures.DimensionBands(),
            new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, decimal>(StringComparer.Ordinal),
            new Prologue(
                "prologue",
                prologue,
                DramaFixtures.LivingRoom,
                [],
                [],
                new Dictionary<string, string>(StringComparer.Ordinal)),
            LocationMap.From(setup.Locations),
            OriginWriterNotes: origins);
    }

    private static EngineSettings LoadEngineSettings()
    {
        var path = Path.Combine(
            TestRepositoryRoot.Find(),
            "content",
            "drama",
            "EngineSettings",
            "engine.md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<EngineSettings>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
