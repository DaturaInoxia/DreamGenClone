using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors;

namespace DreamGenClone.Tests.RolePlay.Drama.Editors;

/// <summary>
/// T-S2-51/52 source contracts (the project has no bUnit harness, so the rendered contract is pinned in source). Each
/// purpose-built editor composes the framework renderers and the preview panel, switches on its own purpose-built card
/// ids, and never prints a catalog id as text. The hard-limits lock is pinned structurally as well: a
/// <see cref="CharacterPreset"/> has no hard-limits property, so only the character definition can carry one (O-16).
/// </summary>
public sealed class PurposeBuiltEditorContractTests
{
    private static readonly string DramaFolder = Path.Combine(
        TestRepositoryRoot.Find(), "DreamGenClone.Web", "Components", "Shared", "Drama");

    private static readonly (string File, string Kind, string[] Cards, string PurposeBuiltMarker)[] Editors =
    {
        (
            "StoryletEditor.razor",
            CatalogKinds.Storylet,
            new[]
            {
                PurposeBuiltCardIds.WhoStarts,
                PurposeBuiltCardIds.Participants,
                PurposeBuiltCardIds.Tags,
                PurposeBuiltCardIds.Checks,
                PurposeBuiltCardIds.Pacing,
                PurposeBuiltCardIds.Repetition,
                PurposeBuiltCardIds.StoryletMilestones,
                PurposeBuiltCardIds.Closing,
            },
            "OnInitiatorChanged"),
        (
            "ArcRecognizerEditor.razor",
            CatalogKinds.ArcRecognizer,
            new[]
            {
                PurposeBuiltCardIds.RecognizerMilestones,
                PurposeBuiltCardIds.Episodes,
                PurposeBuiltCardIds.Basins,
                PurposeBuiltCardIds.UnnamedBasin,
            },
            "Achieved once"),
        (
            "TendencyEditor.razor",
            CatalogKinds.TendencyBundle,
            new[] { PurposeBuiltCardIds.TagWeights, PurposeBuiltCardIds.InfluenceCap },
            "Tendency influence cap"),
        (
            "PresetEditor.razor",
            CatalogKinds.CharacterPreset,
            new[] { PurposeBuiltCardIds.Ranges, PurposeBuiltCardIds.Couple },
            "Couple bands"),
        (
            "CharacterDefinitionEditor.razor",
            CatalogKinds.CharacterDefinition,
            new[] { PurposeBuiltCardIds.Presets, PurposeBuiltCardIds.HardLimits, PurposeBuiltCardIds.StatedFacts },
            "Locked elsewhere"),
    };

    /// <summary>Element text that is a catalog id property (an allowed attribute value is not text).</summary>
    private static readonly Regex RawIdText = new(
        @">\s*@[A-Za-z_][A-Za-z0-9_]*\.(EntryId|Id|PresetId|TendencyId|FactTypeId|RecognizerId|MilestoneId|BasinId|Key|Path)\s*<",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static string Read(string fileName) => File.ReadAllText(Path.Combine(DramaFolder, fileName));

    [Fact]
    public void EveryPurposeBuiltEditor_ComposesTheFrameworkAndMountsThePreviewPanel()
    {
        foreach (var (file, kind, cards, _) in Editors)
        {
            var source = Read(file);

            Assert.Contains("<DramaField", source, StringComparison.Ordinal);
            Assert.Contains("Model=\"_model\"", source, StringComparison.Ordinal);
            Assert.Contains("Path=\"@field.JsonPath\"", source, StringComparison.Ordinal);
            Assert.Contains("Scope=\"@_model.Scope\"", source, StringComparison.Ordinal);

            Assert.Contains("<DramaPreviewPanel", source, StringComparison.Ordinal);
            Assert.Contains("Snapshot=\"Snapshot\"", source, StringComparison.Ordinal);
            Assert.Contains("EntryLabel=\"@wiring.EntryLabel\"", source, StringComparison.Ordinal);
            Assert.Contains("Previews=\"wiring.Previews\"", source, StringComparison.Ordinal);
            Assert.Contains("EditedEntry=\"wiring.EditedEntry\"", source, StringComparison.Ordinal);
            Assert.Contains("ResolvedCel=\"wiring.ResolvedCel\"", source, StringComparison.Ordinal);
            Assert.Contains("PurposeBuiltPreviews.For(_model", source, StringComparison.Ordinal);

            Assert.Contains("PurposeBuiltCatalog.LoadModelAsync", source, StringComparison.Ordinal);
            Assert.Contains("PurposeBuiltEditorLayout", source, StringComparison.Ordinal);
            Assert.Contains("PurposeBuiltCatalog.ActiveAsync", source, StringComparison.Ordinal);

            Assert.Contains("CatalogKinds." + kind, source, StringComparison.Ordinal);
            foreach (var card in cards)
            {
                Assert.Contains("PurposeBuiltCardIds." + CardConstantName(card), source, StringComparison.Ordinal);
            }
        }
    }

    [Fact]
    public void EveryPurposeBuiltEditor_HasASectionTheGenericFormCannotRender()
    {
        foreach (var (file, _, _, marker) in Editors)
        {
            var source = Read(file);
            Assert.Contains(marker, source, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void RoleBoundCelEditors_PassTheirRoleBindingsToTheFramework()
    {
        var storylet = Read("StoryletEditor.razor");
        Assert.Contains("Bindings=\"RoleNames\"", storylet, StringComparison.Ordinal);

        var recognizer = Read("ArcRecognizerEditor.razor");
        Assert.Contains("Bindings=\"RoleNames\"", recognizer, StringComparison.Ordinal);
        // The milestone fact pattern is CEL (DATA-MODEL 3.2) even though the generic descriptor renders it as text.
        Assert.Contains("PurposeBuiltEditors.FactPatternField(_layout)", recognizer, StringComparison.Ordinal);
    }

    [Fact]
    public void PurposeBuiltEditors_RenderNoRawCatalogIdsAsText()
    {
        foreach (var (file, _, _, _) in Editors)
        {
            var source = Read(file);
            Assert.DoesNotMatch(RawIdText, source);
            Assert.DoesNotContain(">@entry.EntryId<", source, StringComparison.Ordinal);
            Assert.DoesNotContain(">@candidate.EntryId<", source, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void HardLimits_AreEditableOnlyOnTheCharacterDefinition()
    {
        // Structural: a preset payload cannot carry a hard limit at all, so no preset editor could edit one.
        Assert.Null(typeof(CharacterPreset).GetProperty("HardLimits"));
        Assert.NotNull(typeof(CharacterDefinition).GetProperty("HardLimits"));

        var presetLayout = PurposeBuiltEditors.Get(CatalogKinds.CharacterPreset);
        Assert.DoesNotContain("hardLimits", presetLayout.Cards.SelectMany(card => card.FieldPaths));

        var definitionLayout = PurposeBuiltEditors.Get(CatalogKinds.CharacterDefinition);
        var hardLimits = Assert.Single(definitionLayout.Cards, card => card.Id == PurposeBuiltCardIds.HardLimits);
        Assert.Contains("hardLimits", hardLimits.FieldPaths);

        // Source: the preset editor never names the field and the definition editor is the one that renders it.
        var preset = Read("PresetEditor.razor");
        Assert.DoesNotContain("hardLimits", preset, StringComparison.Ordinal);
        Assert.DoesNotContain("HardLimits", preset, StringComparison.Ordinal);

        var definition = Read("CharacterDefinitionEditor.razor");
        Assert.Contains("PurposeBuiltCardIds.HardLimits", definition, StringComparison.Ordinal);
        Assert.Contains("Locked elsewhere", definition, StringComparison.Ordinal);
        Assert.Contains("Hard limits are edited only on this screen", definition, StringComparison.Ordinal);
    }

    [Fact]
    public void EveryPurposeBuiltCardId_IsRegisteredInItsLayout()
    {
        foreach (var (_, kind, cards, _) in Editors)
        {
            var layout = PurposeBuiltEditors.Get(kind);
            foreach (var card in cards)
            {
                Assert.Contains(layout.Cards, candidate => string.Equals(candidate.Id, card, StringComparison.Ordinal));
            }

            Assert.Equal(layout.Cards.Count, layout.Cards.Select(card => card.Id).Distinct(StringComparer.Ordinal).Count());
        }
    }

    private static string CardConstantName(string cardId) => cardId switch
    {
        PurposeBuiltCardIds.WhoStarts => nameof(PurposeBuiltCardIds.WhoStarts),
        PurposeBuiltCardIds.Participants => nameof(PurposeBuiltCardIds.Participants),
        PurposeBuiltCardIds.Tags => nameof(PurposeBuiltCardIds.Tags),
        PurposeBuiltCardIds.Checks => nameof(PurposeBuiltCardIds.Checks),
        PurposeBuiltCardIds.Pacing => nameof(PurposeBuiltCardIds.Pacing),
        PurposeBuiltCardIds.Repetition => nameof(PurposeBuiltCardIds.Repetition),
        PurposeBuiltCardIds.StoryletMilestones => nameof(PurposeBuiltCardIds.StoryletMilestones),
        PurposeBuiltCardIds.Closing => nameof(PurposeBuiltCardIds.Closing),
        PurposeBuiltCardIds.RecognizerMilestones => nameof(PurposeBuiltCardIds.RecognizerMilestones),
        PurposeBuiltCardIds.Episodes => nameof(PurposeBuiltCardIds.Episodes),
        PurposeBuiltCardIds.Basins => nameof(PurposeBuiltCardIds.Basins),
        PurposeBuiltCardIds.UnnamedBasin => nameof(PurposeBuiltCardIds.UnnamedBasin),
        PurposeBuiltCardIds.TagWeights => nameof(PurposeBuiltCardIds.TagWeights),
        PurposeBuiltCardIds.InfluenceCap => nameof(PurposeBuiltCardIds.InfluenceCap),
        PurposeBuiltCardIds.Ranges => nameof(PurposeBuiltCardIds.Ranges),
        PurposeBuiltCardIds.Couple => nameof(PurposeBuiltCardIds.Couple),
        PurposeBuiltCardIds.Presets => nameof(PurposeBuiltCardIds.Presets),
        PurposeBuiltCardIds.HardLimits => nameof(PurposeBuiltCardIds.HardLimits),
        PurposeBuiltCardIds.StatedFacts => nameof(PurposeBuiltCardIds.StatedFacts),
        _ => throw new InvalidOperationException($"No constant name mapping for card id '{cardId}'."),
    };
}
