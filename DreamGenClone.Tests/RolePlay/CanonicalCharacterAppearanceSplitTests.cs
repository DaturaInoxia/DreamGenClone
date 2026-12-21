using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.Templates;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.ImageStep;
using DreamGenClone.Web.Application.RolePlay.Models;
using DreamGenClone.Web.Domain.Scenarios;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// B-166 D10 — appearance is TWO ownable elements. A face reference supplies the FACE and says nothing about the
/// BUILD, so a face-only binding must not delete the build prose (the operator's "the characters are off a little").
/// </summary>
public sealed class CanonicalCharacterAppearanceSplitTests
{
    [Fact]
    public void BuildBlock_WithNoElementOverrides_EmitsTheLegacySingleLine()
    {
        var block = CanonicalCharacterAppearance.BuildBlock(
            Brief(), SceneImagePovFramer.Omniscient, Characters(), canonicalAppearance: null);

        Assert.Contains("- Becky: Appearance —", block, StringComparison.Ordinal);
        Assert.DoesNotContain("FACE:", block, StringComparison.Ordinal);
        // A block that lists traits but never asks for them is how a fully-described character was named in a caption
        // and then not described at all (measured live 2026-10-20, production group 449e9148).
        Assert.Contains("Describe each person listed above in the caption", block, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildBlock_WithTheFaceSuppliedByAReference_StillDescribesTheBuild()
    {
        var block = CanonicalCharacterAppearance.BuildBlock(
            Brief(), SceneImagePovFramer.Omniscient, Characters(), canonicalAppearance: null,
            appearanceElementOverrides: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["c0|face"] = string.Empty
            });

        Assert.DoesNotContain("FACE:", block, StringComparison.Ordinal);
        Assert.Contains("BUILD:", block, StringComparison.Ordinal);
        Assert.Contains("Physique", block, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildBlock_WithTheBuildSuppliedByAReference_StillDescribesTheFace()
    {
        var block = CanonicalCharacterAppearance.BuildBlock(
            Brief(), SceneImagePovFramer.Omniscient, Characters(), canonicalAppearance: null,
            appearanceElementOverrides: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["c0|build"] = string.Empty
            });

        Assert.Contains("FACE:", block, StringComparison.Ordinal);
        Assert.DoesNotContain("BUILD:", block, StringComparison.Ordinal);
        Assert.Contains("Hair", block, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildBlock_WithBothSuppliedByReferences_DropsTheCharacterEntirely()
    {
        var block = CanonicalCharacterAppearance.BuildBlock(
            Brief(), SceneImagePovFramer.Omniscient, Characters(), canonicalAppearance: null,
            appearanceElementOverrides: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["c0|face"] = string.Empty,
                ["c0|build"] = string.Empty
            });

        Assert.DoesNotContain("Becky:", block, StringComparison.Ordinal);
    }

    /// <summary>
    /// The DETERMINISTIC appearance statement appended after the caption must obey the same ownership as the block the
    /// compiler reads. It used to ignore element overrides, so a face reference (and later a character LoRA) was
    /// supplied by the image AND written out in the prompt beside it (reported live 2026-11-06).
    /// </summary>
    [Fact]
    public void ResolveByProfileKey_WithTheFaceSupplied_ReturnsOnlyTheBuild()
    {
        var resolved = CanonicalCharacterAppearance.ResolveByProfileKey(
            Brief(), SceneImagePovFramer.Omniscient, Characters(), appearanceOverrides: null,
            canonicalAppearance: null,
            appearanceElementOverrides: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["c0|face"] = string.Empty
            });

        var appearance = Assert.Single(resolved).Value;

        Assert.DoesNotContain("Hair", appearance, StringComparison.Ordinal);
        Assert.DoesNotContain("Iris", appearance, StringComparison.Ordinal);
        Assert.Contains("Build —", appearance, StringComparison.Ordinal);
        Assert.Contains("Physique", appearance, StringComparison.Ordinal);
    }

    [Fact]
    public void ResolveByProfileKey_WithBothSupplied_DropsTheCharacter()
    {
        var resolved = CanonicalCharacterAppearance.ResolveByProfileKey(
            Brief(), SceneImagePovFramer.Omniscient, Characters(), appearanceOverrides: null,
            canonicalAppearance: null,
            appearanceElementOverrides: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["c0|face"] = string.Empty,
                ["c0|build"] = string.Empty
            });

        Assert.Empty(resolved);
    }

    /// <summary>
    /// The live shape of the defect: an identity-pack FACE binding on the participant key. Both the block the compiler
    /// reads and the deterministic statement appended after it must stop describing the face — the prompt input shows
    /// that element as "supplied by reference", so writing its traits into the prompt is describing something the
    /// request removed (reported live 2026-11-06).
    /// </summary>
    [Fact]
    public void AnIdentityPackFaceBinding_RemovesTheFaceFromBothAppearanceCarriers()
    {
        var binding = new ReferenceApplicationSelection
        {
            ElementKey = "Identity",
            Kind = nameof(ImageStepSlotKind.Face),
            ActorKey = "p0",
            Strategy = ReferenceStrategyResolver.IdentityNativeMultiReference,
            IdentityPackId = "pack-becky",
            ReferenceAssetId = "asset-front"
        };

        var overrides = ReferenceBindingPromptRemoval.Merge(null, [binding]);
        var payload = ScenePromptOverridesApplier.Apply(Brief(), overrides);

        var block = CanonicalCharacterAppearance.BuildBlock(
            payload.Brief, SceneImagePovFramer.Omniscient, Characters(), payload.AppearanceOverrides,
            canonicalAppearance: null, payload.AppearanceElementOverrides);
        Assert.DoesNotContain("Hair", block, StringComparison.Ordinal);
        Assert.DoesNotContain("Iris", block, StringComparison.Ordinal);
        Assert.Contains("BUILD:", block, StringComparison.Ordinal);

        var statement = CanonicalCharacterAppearance.ResolveByProfileKey(
            payload.Brief, SceneImagePovFramer.Omniscient, Characters(), payload.AppearanceOverrides,
            canonicalAppearance: null, payload.AppearanceElementOverrides);
        var appearance = Assert.Single(statement).Value;
        Assert.DoesNotContain("Hair", appearance, StringComparison.Ordinal);
        Assert.DoesNotContain("Iris", appearance, StringComparison.Ordinal);
        Assert.Contains("Physique", appearance, StringComparison.Ordinal);
    }

    private static IReadOnlyList<Character> Characters() =>
    [
        new()
        {
            Id = "c0",
            Name = "Becky",
            PhysicalAttributes = new PhysicalAttributes
            {
                Age = "28",
                Height = "5'6\"",
                HairStyle = "long wavy",
                HairColour = "auburn",
                EyeColour = "green",
                SkinTone = "fair",
                BodyBuild = "slim",
                BustSize = "full"
            }
        }
    ];

    private static CompiledMediaBrief Brief() => new(
        Id: "brief-split",
        MediaKind: MediaProductionKind.StillImage,
        TargetProfileId: "canonical-still",
        TargetProfileVersion: "2",
        FamilyKey: "canonical",
        CompilerKey: "deterministic",
        CompilerVersion: "1",
        ProviderRequestContractVersion: "canonical-request-v1",
        Lineage: new CompiledMediaLineage("cat1", "beat1", "plan1", 1, "momset1", 1, "m2", "enr1", 1),
        CanonicalSourceIds: ["src1"],
        SemanticInputSnapshotJson: """
            {"frozenState":{"visualDescription":"x","characters":[
              {"profileKey":"p0","characterId":"c0","name":"Becky","involvement":"active","physicalLocation":"the shed","position":"Kneeling","actionOrObservation":"Kneeling","sightline":"forward","visibleCharacterNames":[],"clothing":"Nude"}],
              "location":"Shed","timeOfDay":"Morning","lighting":"x","environment":"x","mood":"x","objects":[],"continuityState":"stable"}}
            """,
        ProviderRequestSnapshotJson: """{"contract":"canonical-request-v1"}""",
        RequiredIntentCoverageJson: """{"entries":[]}""",
        Status: MediaCompilerStatus.Complete,
        ErrorCode: null,
        ErrorMessage: null,
        CreatedUtc: DateTime.UtcNow.AddMinutes(-1),
        CompletedUtc: DateTime.UtcNow);
}
