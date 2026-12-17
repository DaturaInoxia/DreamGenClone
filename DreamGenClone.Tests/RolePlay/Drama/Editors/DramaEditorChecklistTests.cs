using System.Globalization;
using System.Reflection;
using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors;

namespace DreamGenClone.Tests.RolePlay.Drama.Editors;

/// <summary>
/// B-170 EDITORS-S2 section 8 (I-16, G2 check 7): the mechanical editor checklist. Every S2 kind has a descriptor and a
/// template; every field has help and a resolvable example; references use pickers; CEL fields use the CEL editor; and
/// the descriptor's top-level field set equals the payload record's JSON properties (nothing missing, nothing extra).
/// </summary>
public sealed class DramaEditorChecklistTests
{
    private static readonly IReadOnlyList<string> CatalogKindNames = typeof(CatalogKinds)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(field => field.IsLiteral && field.FieldType == typeof(string))
        .Select(field => (string)field.GetRawConstantValue()!)
        .OrderBy(name => name, StringComparer.Ordinal)
        .ToList();

    private static readonly HashSet<string> CatalogKindSet = new(CatalogKindNames, StringComparer.Ordinal);

    [Fact]
    public void EveryCatalogKind_HasADescriptor()
    {
        // 22 kinds from DATA-MODEL 3.2 plus S2's PacingBudget (SCENE-FRAMING DESIGN E.1(c)) plus D-142's ActSituation
        // (spec v2 §1/§7, operator choice (a) 2026-11-29: the scene-kind table is its own kind beside the pacing table),
        // plus D-379's ActBudgetPolicy and D-379B's ActBudgetPolicyPacket. (The ArcRecognizer registration is a
        // separate in-flight change; its missing descriptor is a pre-existing red, reported separately.)
        Assert.Equal(26, CatalogKindNames.Count);
        var registered = DramaKindDescriptors.All.Keys.OrderBy(name => name, StringComparer.Ordinal).ToList();
        Assert.Equal(CatalogKindNames, registered);
    }

    [Fact]
    public void EveryField_HasHelpAndAResolvableExample()
    {
        foreach (var descriptor in DramaKindDescriptors.All.Values)
        {
            var fields = TopLevelFields(descriptor).ToList();
            Assert.NotEmpty(fields);
            foreach (var field in fields)
            {
                AssertField(field, descriptor.Kind);
            }
        }
    }

    [Fact]
    public void ReferenceFields_UsePickers()
    {
        foreach (var descriptor in DramaKindDescriptors.All.Values)
        {
            foreach (var (path, field) in Flatten(descriptor))
            {
                if (field.IsReference)
                {
                    Assert.False(string.IsNullOrWhiteSpace(field.ReferenceKind), $"{descriptor.Kind}/{path}: picker without a reference kind.");
                    Assert.True(
                        CatalogKindSet.Contains(field.ReferenceKind!),
                        $"{descriptor.Kind}/{path}: reference kind '{field.ReferenceKind}' is not a catalog kind.");
                    Assert.True(
                        field.Editor is DramaFieldEditor.Picker or DramaFieldEditor.PickerList,
                        $"{descriptor.Kind}/{path}: a reference must render as a picker.");
                }

                if (!string.IsNullOrWhiteSpace(field.ReferenceKind))
                {
                    Assert.True(field.IsReference, $"{descriptor.Kind}/{path}: a reference kind is only valid on a picker field.");
                }
            }
        }

        // The real references in the payloads must be pickers, not free-text ids.
        var requiredReferences = new (string Kind, string Path, string Target)[]
        {
            (CatalogKinds.Storylet, "tempo", CatalogKinds.TempoBounds),
            (CatalogKinds.Storylet, "milestones.recognizerId", CatalogKinds.ArcRecognizer),
            (CatalogKinds.TendencyBundle, "recognizers", CatalogKinds.ArcRecognizer),
            (CatalogKinds.ReasonDefinition, "progress.factTypeId", CatalogKinds.FactType),
            (CatalogKinds.CharacterPreset, "ranges.path", CatalogKinds.DimensionDefinition),
            (CatalogKinds.CharacterDefinition, "narrow.path", CatalogKinds.DimensionDefinition),
            (CatalogKinds.CharacterDefinition, "presets.personality.options.presetId", CatalogKinds.CharacterPreset),
            (CatalogKinds.CharacterDefinition, "presets.sexualSelf.options.presetId", CatalogKinds.CharacterPreset),
            (CatalogKinds.CharacterDefinition, "presets.circumstance.options.presetId", CatalogKinds.CharacterPreset),
            (CatalogKinds.CharacterDefinition, "statedFacts.factTypeId", CatalogKinds.FactType),
            (CatalogKinds.RoleDefinition, "dimensionRanges.path", CatalogKinds.DimensionDefinition),
            (CatalogKinds.OriginType, "backstoryFacts.factTypeId", CatalogKinds.FactType),
            (CatalogKinds.CompatibilityRule, "effects.dimension", CatalogKinds.DimensionDefinition),
            (CatalogKinds.GenesisRule, "target", CatalogKinds.DimensionDefinition),
            (CatalogKinds.ScenarioSetup, "timeframeId", CatalogKinds.TimeframeProfile),
            (CatalogKinds.ScenarioSetup, "writingStyleId", CatalogKinds.WritingStyle),
            (CatalogKinds.ScenarioSetup, "cast.characterDefinitionId", CatalogKinds.CharacterDefinition),
            (CatalogKinds.ScenarioSetup, "cast.statedFacts.factTypeId", CatalogKinds.FactType),
            (CatalogKinds.ScenarioSetup, "pairs.originTypeId", CatalogKinds.OriginType),
            (CatalogKinds.ScenarioSetup, "pairs.statedFacts.factTypeId", CatalogKinds.FactType),
            (CatalogKinds.ScenarioSetup, "couples.marriage.options.presetId", CatalogKinds.CharacterPreset),
            (CatalogKinds.ScenarioSetup, "openingStoryletIds", CatalogKinds.Storylet),
            (CatalogKinds.ScenarioSetup, "tendencies.tendencyId", CatalogKinds.TendencyBundle),
            (CatalogKinds.ScenarioSetup, "boundaryRuleIds", CatalogKinds.BoundaryRule),
        };

        foreach (var (kind, path, target) in requiredReferences)
        {
            var field = FindField(kind, path);
            Assert.True(field.IsReference, $"{kind}/{path}: a reference field must use a picker.");
            Assert.Equal(target, field.ReferenceKind);
        }
    }

    [Fact]
    public void CelFields_AreMarkedCel()
    {
        foreach (var descriptor in DramaKindDescriptors.All.Values)
        {
            foreach (var (path, field) in Flatten(descriptor))
            {
                if (field.IsCel)
                {
                    Assert.NotNull(field.CelContext);
                }

                if (field.CelContext is not null)
                {
                    Assert.True(field.IsCel, $"{descriptor.Kind}/{path}: a CEL context is only valid on a CEL field.");
                }
            }
        }

        var requiredCel = new (string Kind, string Path)[]
        {
            (CatalogKinds.Storylet, "intention.predicate"),
            (CatalogKinds.Storylet, "intention.strength"),
            (CatalogKinds.Storylet, "roles.eligibility"),
            (CatalogKinds.Storylet, "preconditions"),
            (CatalogKinds.Storylet, "interest"),
            (CatalogKinds.Storylet, "checks.propensity"),
            (CatalogKinds.Storylet, "effects"),
            (CatalogKinds.Storylet, "checks.outcomes.effects"),
            (CatalogKinds.Storylet, "contract.covertActions.noticing.propensity"),
            (CatalogKinds.ArcRecognizer, "roles.eligibility"),
            (CatalogKinds.ArcRecognizer, "basins.predicate"),
            (CatalogKinds.ArcRecognizer, "episode.start"),
            (CatalogKinds.ArcRecognizer, "episode.end"),
            (CatalogKinds.ReasonDefinition, "entry"),
            (CatalogKinds.ReasonDefinition, "exit"),
            (CatalogKinds.ReasonDefinition, "progress.condition"),
            (CatalogKinds.ReasonDefinition, "progress.amount"),
            (CatalogKinds.ReasonDefinition, "driftPerHour"),
            (CatalogKinds.DriftRule, "applies"),
            (CatalogKinds.DriftRule, "perHour"),
            (CatalogKinds.BoundaryRule, "predicate"),
            (CatalogKinds.CompatibilityRule, "applies"),
            (CatalogKinds.CompatibilityRule, "effects.amount"),
            (CatalogKinds.GenesisRule, "value"),
            (CatalogKinds.GenesisRule, "predicate"),
            (CatalogKinds.FactType, "effects"),
            (CatalogKinds.FactType, "influence.effects"),
        };

        foreach (var (kind, path) in requiredCel)
        {
            var field = FindField(kind, path);
            Assert.True(field.IsCel, $"{kind}/{path}: a CEL field must use the CEL editor.");
        }
    }

    [Fact]
    public void DescriptorFieldSet_MatchesPayloadJsonProperties()
    {
        foreach (var descriptor in DramaKindDescriptors.All.Values)
        {
            var payloadProperties = DramaJson.Options
                .GetTypeInfo(descriptor.PayloadType)
                .Properties
                .Select(property => property.Name)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();

            var sectionFields = descriptor.Sections.SelectMany(section => section.Fields).ToList();
            var descriptorProperties = sectionFields
                .Select(field => DramaFieldPath.Root(field.JsonPath))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();

            Assert.Equal(payloadProperties, descriptorProperties);

            // Each top-level payload property is edited exactly once (dotted paths may supply several fields for one object).
            foreach (var property in payloadProperties)
            {
                var count = sectionFields.Count(field => string.Equals(DramaFieldPath.Root(field.JsonPath), property, StringComparison.Ordinal));
                Assert.True(count > 0, $"{descriptor.Kind}: payload property '{property}' has no editor field.");
            }

            var duplicateRoots = sectionFields
                .GroupBy(field => DramaFieldPath.Root(field.JsonPath), StringComparer.Ordinal)
                .Where(group => group.GroupBy(field => field.JsonPath, StringComparer.Ordinal).Any(set => set.Count() > 1))
                .Select(group => group.Key)
                .ToList();
            Assert.Empty(duplicateRoots);
        }
    }

    [Fact]
    public void EveryKind_HasATemplate()
    {
        foreach (var descriptor in DramaKindDescriptors.All.Values)
        {
            Assert.NotEmpty(descriptor.TemplateEntryIds);
            foreach (var templateId in descriptor.TemplateEntryIds)
            {
                Assert.False(string.IsNullOrWhiteSpace(templateId), $"{descriptor.Kind}: a template entry id is empty.");
            }

            Assert.Equal(descriptor.TemplateEntryIds.Count, descriptor.TemplateEntryIds.Distinct(StringComparer.Ordinal).Count());
        }
    }

    private static void AssertField(DramaFieldDescriptor field, string kind)
    {
        Assert.False(string.IsNullOrWhiteSpace(field.Label), $"{kind}/{field.JsonPath}: field has no label.");
        Assert.False(string.IsNullOrWhiteSpace(field.Help), $"{kind}/{field.JsonPath}: field has no help text.");
        Assert.False(string.IsNullOrWhiteSpace(field.Example), $"{kind}/{field.JsonPath}: field has no example.");

        switch (field.Editor)
        {
            case DramaFieldEditor.Number:
                Assert.True(
                    decimal.TryParse(field.Example, NumberStyles.Number, CultureInfo.InvariantCulture, out var number),
                    $"{kind}/{field.JsonPath}: example '{field.Example}' is not a number.");
                if (field.Min is decimal min)
                {
                    Assert.True(number >= min, $"{kind}/{field.JsonPath}: example {number} is below the minimum {min}.");
                }

                if (field.Max is decimal max)
                {
                    Assert.True(number <= max, $"{kind}/{field.JsonPath}: example {number} is above the maximum {max}.");
                }

                break;

            case DramaFieldEditor.Bool:
                Assert.True(bool.TryParse(field.Example, out _), $"{kind}/{field.JsonPath}: example '{field.Example}' is not a boolean.");
                break;

            case DramaFieldEditor.Enum:
                Assert.NotNull(field.EnumValues);
                Assert.NotEmpty(field.EnumValues);
                Assert.Contains(field.Example, field.EnumValues);
                break;

            case DramaFieldEditor.Cel:
            case DramaFieldEditor.CelList:
                Assert.NotNull(field.CelContext);
                CelParser.Parse(field.Example);
                break;

            case DramaFieldEditor.Json:
                using (var document = JsonDocument.Parse(field.Example))
                {
                    Assert.Equal(JsonValueKind.Object, document.RootElement.ValueKind);
                }

                break;

            case DramaFieldEditor.Picker:
            case DramaFieldEditor.PickerList:
                Assert.False(string.IsNullOrWhiteSpace(field.ReferenceKind), $"{kind}/{field.JsonPath}: picker has no target kind.");
                var target = DramaKindDescriptors.Get(field.ReferenceKind!);
                Assert.Contains(field.Example, target.TemplateEntryIds);
                break;

            case DramaFieldEditor.List:
                Assert.NotNull(field.Fields);
                Assert.NotEmpty(field.Fields);
                foreach (var child in field.Fields)
                {
                    AssertField(child, kind);
                }

                break;

            case DramaFieldEditor.Tags:
                foreach (var part in field.Example.Split(','))
                {
                    Assert.False(string.IsNullOrWhiteSpace(part), $"{kind}/{field.JsonPath}: example has an empty value.");
                }

                break;
        }
    }

    private static IEnumerable<DramaFieldDescriptor> TopLevelFields(DramaKindDescriptor descriptor)
        => descriptor.Sections.SelectMany(section => section.Fields);

    private static IEnumerable<(string Path, DramaFieldDescriptor Field)> Flatten(DramaKindDescriptor descriptor)
    {
        foreach (var field in TopLevelFields(descriptor))
        {
            foreach (var pair in Flatten(field, field.JsonPath))
            {
                yield return pair;
            }
        }
    }

    private static IEnumerable<(string Path, DramaFieldDescriptor Field)> Flatten(DramaFieldDescriptor field, string path)
    {
        yield return (path, field);
        if (field.Fields is null)
        {
            yield break;
        }

        foreach (var child in field.Fields)
        {
            foreach (var pair in Flatten(child, path + "." + child.JsonPath))
            {
                yield return pair;
            }
        }
    }

    private static DramaFieldDescriptor FindField(string kind, string path)
    {
        foreach (var (fieldPath, field) in Flatten(DramaKindDescriptors.Get(kind)))
        {
            if (string.Equals(fieldPath, path, StringComparison.Ordinal))
            {
                return field;
            }
        }

        throw new InvalidOperationException($"No descriptor field '{path}' exists for kind '{kind}'.");
    }
}
