using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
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
/// D-494 (operator, 2026-12-19): the wife's two-men knowledge block carries BOTH men's full physical descriptions -
/// endowment and sexual-performance bands included - once she has crossed with the other man. Before that crossing she
/// knows her husband in full and only what she can see of the other man; his bands are not handed to her.
/// </summary>
public sealed class WifeCharacterKnowledgeTests
{
    [Fact]
    public void BeforeTheCrossing_OnlyTheHusbandIsKnownInFull()
    {
        var block = WifeCharacterKnowledge.Build(
            crossed: false,
            wifeDisplayName: "Becky",
            otherDisplayName: "Dean",
            other: Load("char.dean"),
            husbandDisplayName: "Ken",
            husband: Load("char.party-husband"));

        var otherLine = Line(block, "Dean (other):");
        Assert.Contains("6'1", otherLine, StringComparison.Ordinal);
        Assert.Contains("Caucasian", otherLine, StringComparison.Ordinal);
        Assert.Contains("has not yet been with Dean", otherLine, StringComparison.Ordinal);
        Assert.DoesNotContain("a long, thick cock", otherLine, StringComparison.Ordinal);
        Assert.DoesNotContain("sexual skill", otherLine, StringComparison.Ordinal);
        Assert.DoesNotContain("stamina", otherLine, StringComparison.Ordinal);

        var husbandLine = Line(block, "Ken (husband):");
        Assert.Contains("a below average length, slender cock", husbandLine, StringComparison.Ordinal);
        Assert.Contains("sexual skill Below average", husbandLine, StringComparison.Ordinal);
        Assert.Contains("sexual confidence Shyly submissive", husbandLine, StringComparison.Ordinal);
        Assert.Contains("oral skill Below average", husbandLine, StringComparison.Ordinal);
    }

    [Fact]
    public void AfterTheCrossing_BothMenAreKnownInFull()
    {
        var block = WifeCharacterKnowledge.Build(
            crossed: true,
            wifeDisplayName: "Becky",
            otherDisplayName: "Dean",
            other: Load("char.dean"),
            husbandDisplayName: "Ken",
            husband: Load("char.party-husband"));

        var otherLine = Line(block, "Dean (other):");
        Assert.Contains("a long, thick cock", otherLine, StringComparison.Ordinal);
        Assert.Contains("sexual skill Virtuoso", otherLine, StringComparison.Ordinal);
        Assert.Contains("sexual confidence Confidently assertive", otherLine, StringComparison.Ordinal);
        Assert.Contains("oral skill Exceptional", otherLine, StringComparison.Ordinal);
        Assert.Contains("stamina Tireless", otherLine, StringComparison.Ordinal);
        Assert.Contains("recovery Near-instant", otherLine, StringComparison.Ordinal);
        Assert.Contains("ejaculation Massive", otherLine, StringComparison.Ordinal);
        Assert.DoesNotContain("has not yet been with", block, StringComparison.Ordinal);

        var husbandLine = Line(block, "Ken (husband):");
        Assert.Contains("a below average length, slender cock", husbandLine, StringComparison.Ordinal);
        Assert.Contains("sexual confidence Shyly submissive", husbandLine, StringComparison.Ordinal);
        Assert.Contains("oral skill Below average", husbandLine, StringComparison.Ordinal);
    }

    [Fact]
    public void AfterTheCrossing_ThePairInstructionCarriesBothBodiesAndHerOrgams()
    {
        var block = WifeCharacterKnowledge.Build(
            crossed: true,
            wifeDisplayName: "Becky",
            otherDisplayName: "Dean",
            other: Load("char.dean"),
            husbandDisplayName: "Ken",
            husband: Load("char.party-husband"),
            wife: Load("char.becky"));

        Assert.Contains("When Dean and Becky are together", block, StringComparison.Ordinal);
        Assert.Contains("he feels how tight and wet she is and knows what a good pussy she has", block, StringComparison.Ordinal);
        Assert.Contains("she can come easily and again and again with a lover this skilled", block, StringComparison.Ordinal);
    }

    [Fact]
    public void BeforeTheCrossing_ThePairInstructionIsAbsent()
    {
        var block = WifeCharacterKnowledge.Build(
            crossed: false,
            wifeDisplayName: "Becky",
            otherDisplayName: "Dean",
            other: Load("char.dean"),
            husbandDisplayName: "Ken",
            husband: Load("char.party-husband"),
            wife: Load("char.becky"));

        Assert.DoesNotContain("When Dean and Becky are together", block, StringComparison.Ordinal);
    }

    [Fact]
    public void MultiMan_OneOtherMan_MatchesSingleManKnowledgeAndFitsSelfBudget()
    {
        var catalog = CatalogWithDefinitions(
            cast:
            [
                new CastMember("becky", "Becky", "char.becky", DramaRoles.Wife, CastControl.Engine, true, []),
                new CastMember("ken", "Ken", "char.party-husband", DramaRoles.Husband, CastControl.Engine, true, []),
                new CastMember("dean", "Dean", "char.dean", DramaRoles.Other, CastControl.Engine, true, []),
            ],
            definitions: new Dictionary<string, CharacterDefinition>(StringComparer.Ordinal)
            {
                ["char.becky"] = Load("char.becky"),
                ["char.party-husband"] = Load("char.party-husband"),
                ["char.dean"] = Load("char.dean"),
            });

        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", DramaRoles.Wife, characterDefinitionId: "char.becky") with { DisplayName = "Becky" },
                DramaFixtures.Agent("ken", DramaRoles.Husband, characterDefinitionId: "char.party-husband") with { DisplayName = "Ken" },
                DramaFixtures.Agent("dean", DramaRoles.Other, characterDefinitionId: "char.dean") with { DisplayName = "Dean" },
            ],
            facts: [DramaFixtures.MakeFact("x-1", "crossed", 100, ("a", "becky"), ("b", "dean"))]);

        var block = WifeCharacterKnowledge.Build(catalog, state);
        Assert.NotNull(block);
        Assert.Contains("Dean (other):", block!, StringComparison.Ordinal);
        Assert.Contains("a long, thick cock", block!, StringComparison.Ordinal);
        Assert.Contains("When Dean and Becky are together", block!, StringComparison.Ordinal);
        Assert.Contains("Ken (husband):", block!, StringComparison.Ordinal);
        Assert.True(block!.Length < catalog.Engine.SectionBudgets.Self,
            $"1-man knowledge block is {block.Length} chars (self budget {catalog.Engine.SectionBudgets.Self}).");
    }

    [Fact]
    public void MultiMan_TwoOtherMen_CrossedWithSamOnly_GivesSamFullAndDeanAppearanceOnly_InCastOrder()
    {
        // Use real-GUID-style inverted IDs so Sam sorts before Dean by ordinal AgentId while Dean is cast #1.
        const string deanId = "a9e0-dean";
        const string samId = "28d6-sam";
        var catalog = CatalogWithDefinitions(
            cast:
            [
                new CastMember("becky", "Becky", "char.becky", DramaRoles.Wife, CastControl.Engine, true, []),
                new CastMember("ken", "Ken", "char.party-husband", DramaRoles.Husband, CastControl.Engine, true, []),
                new CastMember(deanId, "Dean", "char.dean", DramaRoles.Other, CastControl.Engine, true, []),
                new CastMember(samId, "Sam", "char.sam", DramaRoles.Other, CastControl.Engine, true, []),
            ],
            definitions: new Dictionary<string, CharacterDefinition>(StringComparer.Ordinal)
            {
                ["char.becky"] = Load("char.becky"),
                ["char.party-husband"] = Load("char.party-husband"),
                ["char.dean"] = Load("char.dean"),
                ["char.sam"] = Load("char.sam"),
            });

        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", DramaRoles.Wife, characterDefinitionId: "char.becky") with { DisplayName = "Becky" },
                DramaFixtures.Agent("ken", DramaRoles.Husband, characterDefinitionId: "char.party-husband") with { DisplayName = "Ken" },
                DramaFixtures.Agent(samId, DramaRoles.Other, characterDefinitionId: "char.sam") with { DisplayName = "Sam" },
                DramaFixtures.Agent(deanId, DramaRoles.Other, characterDefinitionId: "char.dean") with { DisplayName = "Dean" },
            ],
            facts: [DramaFixtures.MakeFact("x-sam", "crossed", 100, ("a", "becky"), ("b", samId))]);

        var block = WifeCharacterKnowledge.Build(catalog, state);
        Assert.NotNull(block);

        // Deterministic cast order: Dean (cast #1) precedes Sam (cast #2).
        var deanIndex = block!.IndexOf("Dean (other):", StringComparison.Ordinal);
        var samIndex = block.IndexOf("Sam (other):", StringComparison.Ordinal);
        Assert.True(deanIndex >= 0 && samIndex > deanIndex, "Cast order must place Dean before Sam.");

        var deanSection = EntrySection(block, "Dean (other):");
        Assert.Contains("has not yet been with Dean", deanSection, StringComparison.Ordinal);
        Assert.DoesNotContain("a long, thick cock", deanSection, StringComparison.Ordinal);
        Assert.DoesNotContain("sexual skill", deanSection, StringComparison.Ordinal);
        Assert.DoesNotContain("When Dean and Becky are together", block, StringComparison.Ordinal);

        var samSection = EntrySection(block, "Sam (other):");
        Assert.Contains("sexual skill Skilled", samSection, StringComparison.Ordinal);
        Assert.Contains("stamina Good", samSection, StringComparison.Ordinal);
        Assert.DoesNotContain("has not yet been with Sam", samSection, StringComparison.Ordinal);
        Assert.Contains("When Sam and Becky are together", block, StringComparison.Ordinal);

        var husbandSection = EntrySection(block, "Ken (husband):");
        Assert.Contains("a below average length, slender cock", husbandSection, StringComparison.Ordinal);

        var shippedBudgets = LoadEngineSettings().SectionBudgets;
        Assert.True(block.Length < shippedBudgets.Self,
            $"2-man knowledge block is {block.Length} chars (self budget {shippedBudgets.Self}).");
    }

    [Fact]
    public void MultiMan_ThreeOtherMen_AllCrossed_EmitsEveryManAndFitsSelfBudgetComfortably()
    {
        var catalog = CatalogWithDefinitions(
            cast:
            [
                new CastMember("becky", "Becky", "char.becky", DramaRoles.Wife, CastControl.Engine, true, []),
                new CastMember("ken", "Ken", "char.party-husband", DramaRoles.Husband, CastControl.Engine, true, []),
                new CastMember("dean", "Dean", "char.dean", DramaRoles.Other, CastControl.Engine, true, []),
                new CastMember("sam", "Sam", "char.sam", DramaRoles.Other, CastControl.Engine, true, []),
                new CastMember("marcus", "Marcus", "char.campground-dean", DramaRoles.Other, CastControl.Engine, true, []),
            ],
            definitions: new Dictionary<string, CharacterDefinition>(StringComparer.Ordinal)
            {
                ["char.becky"] = Load("char.becky"),
                ["char.party-husband"] = Load("char.party-husband"),
                ["char.dean"] = Load("char.dean"),
                ["char.sam"] = Load("char.sam"),
                ["char.campground-dean"] = Load("char.campground-dean"),
            });

        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", DramaRoles.Wife, characterDefinitionId: "char.becky") with { DisplayName = "Becky" },
                DramaFixtures.Agent("ken", DramaRoles.Husband, characterDefinitionId: "char.party-husband") with { DisplayName = "Ken" },
                DramaFixtures.Agent("dean", DramaRoles.Other, characterDefinitionId: "char.dean") with { DisplayName = "Dean" },
                DramaFixtures.Agent("sam", DramaRoles.Other, characterDefinitionId: "char.sam") with { DisplayName = "Sam" },
                DramaFixtures.Agent("marcus", DramaRoles.Other, characterDefinitionId: "char.campground-dean") with { DisplayName = "Marcus" },
            ],
            facts:
            [
                DramaFixtures.MakeFact("x-dean", "crossed", 100, ("a", "becky"), ("b", "dean")),
                DramaFixtures.MakeFact("x-marcus", "crossed", 110, ("a", "becky"), ("b", "marcus")),
            ]);

        var block = WifeCharacterKnowledge.Build(catalog, state);
        Assert.NotNull(block);
        Assert.Contains("Dean (other):", block!, StringComparison.Ordinal);
        Assert.Contains("Sam (other):", block!, StringComparison.Ordinal);
        Assert.Contains("Marcus (other):", block!, StringComparison.Ordinal);
        Assert.Contains("Ken (husband):", block!, StringComparison.Ordinal);

        Assert.Contains("When Dean and Becky are together", block!, StringComparison.Ordinal);
        Assert.DoesNotContain("When Sam and Becky are together", block!, StringComparison.Ordinal);
        var samSection = EntrySection(block!, "Sam (other):");
        Assert.Contains("has not yet been with Sam", samSection, StringComparison.Ordinal);
        Assert.DoesNotContain("sexual skill", samSection, StringComparison.Ordinal);
        Assert.Contains("When Marcus and Becky are together", block!, StringComparison.Ordinal);

        var shippedBudgets = LoadEngineSettings().SectionBudgets;
        Assert.True(block!.Length < shippedBudgets.Self,
            $"3-man mixed-crossing knowledge block is {block.Length} chars (self budget {shippedBudgets.Self}).");

        // When all 3 men are crossed, every man gets full Text + SexualTraitGuide.Pair, and engine.md's
        // sectionBudgets.self (15000) holds the full 3-man block cleanly without DRAMA-BUD-001.
        var allCrossed = state with
        {
            Facts =
            [
                .. state.Facts,
                DramaFixtures.MakeFact("x-sam", "crossed", 120, ("a", "becky"), ("b", "sam")),
            ],
        };
        var fullBlock = WifeCharacterKnowledge.Build(catalog, allCrossed);
        Assert.NotNull(fullBlock);
        Assert.Contains("When Dean and Becky are together", fullBlock!, StringComparison.Ordinal);
        Assert.Contains("When Sam and Becky are together", fullBlock!, StringComparison.Ordinal);
        Assert.Contains("When Marcus and Becky are together", fullBlock!, StringComparison.Ordinal);
        Assert.True(fullBlock!.Length < shippedBudgets.Self,
            $"3-man all-crossed knowledge block is {fullBlock.Length} chars (self budget {shippedBudgets.Self}).");
    }

    [Fact]
    public void MultiMan_ReturnsNullWhenCastLacksPrincipalsOrDefinitions()
    {
        var catalog = CatalogWithDefinitions(
            cast:
            [
                new CastMember("becky", "Becky", "char.becky", DramaRoles.Wife, CastControl.Engine, true, []),
                new CastMember("ken", "Ken", "char.party-husband", DramaRoles.Husband, CastControl.Engine, true, []),
            ],
            definitions: new Dictionary<string, CharacterDefinition>(StringComparer.Ordinal)
            {
                ["char.becky"] = Load("char.becky"),
                ["char.party-husband"] = Load("char.party-husband"),
            });

        var noOther = DramaFixtures.State(agents:
        [
            DramaFixtures.Agent("becky", DramaRoles.Wife, characterDefinitionId: "char.becky") with { DisplayName = "Becky" },
            DramaFixtures.Agent("ken", DramaRoles.Husband, characterDefinitionId: "char.party-husband") with { DisplayName = "Ken" },
        ]);

        Assert.Null(WifeCharacterKnowledge.Build(catalog, noOther));
    }

    private static string Line(string block, string prefix)
        => block.Split('\n').Single(line => line.StartsWith(prefix, StringComparison.Ordinal));

    private static string EntrySection(string block, string prefix)
    {
        var lines = block.Split('\n');
        var start = Array.FindIndex(lines, line => line.StartsWith(prefix, StringComparison.Ordinal));
        Assert.True(start >= 0, $"Missing section '{prefix}'.");
        var collected = new List<string> { lines[start] };
        for (var i = start + 1; i < lines.Length; i++)
        {
            if (lines[i].Contains(" (other):", StringComparison.Ordinal)
                || lines[i].Contains(" (husband):", StringComparison.Ordinal)
                || lines[i].StartsWith("When ", StringComparison.Ordinal))
            {
                break;
            }

            collected.Add(lines[i]);
        }

        return string.Join("\n", collected);
    }

    private static DramaStepCatalog CatalogWithDefinitions(
        IReadOnlyList<CastMember> cast,
        IReadOnlyDictionary<string, CharacterDefinition> definitions)
    {
        var engine = LoadEngineSettings();
        var setup = DramaFixtures.Setup() with { Cast = cast, MaxOtherMen = Math.Max(1, cast.Count(m => DramaRoles.IsOtherMan(m.Role))) };
        var prologue = DramaFixtures.MakeStorylet("prologue", roles: []);
        return new DramaStepCatalog(
            engine,
            setup,
            DramaFixtures.Timeframe(),
            new WritingStyle(["keep the prose tactile"], "third", "past", []),
            new VerifierPolicy(1, new SortedDictionary<string, VerifierAction>(StringComparer.Ordinal),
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
            new Prologue("prologue", prologue, DramaFixtures.LivingRoom, [], [], new Dictionary<string, string>(StringComparer.Ordinal)),
            LocationMap.From(setup.Locations),
            CharacterDefinitions: definitions);
    }

    private static EngineSettings LoadEngineSettings()
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "EngineSettings", "engine.md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<EngineSettings>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static CharacterDefinition Load(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "CharacterDefinition", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<CharacterDefinition>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
