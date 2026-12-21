using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.Templates;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Models;
using DreamGenClone.Web.Domain.RolePlay;
using DreamGenClone.Web.Domain.Scenarios;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// Pony canonical (CompiledMediaBrief) prompt tests. The key regression guard: the canonical Pony
/// path MUST inject each depicted character's fixed physical appearance (age, height, body type,
/// iris colour, figure) so the Composition Composer Pony prompt carries per-character likeness.
/// This mirrors the SDXL canonical appearance tests and shares CanonicalCharacterAppearance.
/// </summary>
public sealed class PonySceneImagePromptBuilderTests
{
    private readonly PonySceneImagePromptBuilder _preprocessor = new();

    private static CompiledMediaBrief MakeCanonicalStillBrief() => new(
        Id: "brief1",
        MediaKind: MediaProductionKind.StillImage,
        TargetProfileId: "pony-profile",
        TargetProfileVersion: "1.0",
        FamilyKey: "pony",
        CompilerKey: "pony-v6",
        CompilerVersion: "1.0",
        ProviderRequestContractVersion: "still-v1",
        Lineage: new CompiledMediaLineage("cat1", "beat1", "plan1", 1, "momset1", 1, "mom1", "enr1", 1),
        CanonicalSourceIds: ["src1"],
        SemanticInputSnapshotJson: """
            {
              "lineage": {},
              "moment": {},
              "frozenState": {
                "visualDescription": "Becky reclines on a flat stone before Dean in a pine clearing",
                "characters": [
                  { "profileKey": "becky", "characterId": "char-becky", "name": "Becky", "involvement": "active", "physicalLocation": "flat stone", "position": "reclining, knees parted", "actionOrObservation": "fingers at her sex", "sightline": "toward Dean", "visibleCharacterNames": ["Dean"], "clothing": "blue swimsuit" },
                  { "profileKey": "dean", "characterId": "char-dean", "name": "Dean", "involvement": "active", "physicalLocation": "flat stone", "position": "kneeling before her", "actionOrObservation": "fist around his cock", "sightline": "toward Becky", "visibleCharacterNames": ["Becky"], "clothing": "bare from the waist down" }
                ],
                "location": "secluded rest shelter in a pine clearing",
                "timeOfDay": "afternoon",
                "lighting": "low warm sunlight filtering through pines",
                "environment": "sun-warmed flat stone",
                "mood": "desire",
                "objects": ["blue swimsuit"],
                "continuityState": "stable"
              },
              "continuity": {},
              "typedReferences": [],
              "videoKeyState": {}
            }
            """,
        ProviderRequestSnapshotJson: """{"contract":"still-v1"}""",
        RequiredIntentCoverageJson: """{"entries":[]}""",
        Status: MediaCompilerStatus.Complete,
        ErrorCode: null,
        ErrorMessage: null,
        CreatedUtc: DateTime.UtcNow.AddMinutes(-1),
        CompletedUtc: DateTime.UtcNow);

    private static Character MakeBecky() => new()
    {
        Id = "char-becky",
        Name = "Becky",
        Gender = "Female",
        PhysicalAttributes = new PhysicalAttributes
        {
            Age = "50",
            HairStyle = "bun",
            HairColour = "brown",
            EyeColour = "blue",
            SkinTone = "fair",
            BodyBuild = "average frame",
            Adiposity = "average weight",
            FatDistribution = "fuller rear with a soft belly",
            BustSize = "full",
            HipSize = "wide",
            ButtSize = "plump"
        }
    };

    private static Character MakeDean() => new()
    {
        Id = "char-dean",
        Name = "Dean",
        Gender = "Male",
        PhysicalAttributes = new PhysicalAttributes
        {
            Age = "45",
            HairStyle = "short",
            HairColour = "brown",
            MuscleMass = "muscular"
        }
    };

    [Fact]
    public void BuildMessages_SystemPrompt_IsPonyExpertAndTeachesPerCharacterTagClusters()
    {
        var (system, _) = _preprocessor.BuildMessages(
            MakeCanonicalStillBrief(), SceneImagePovFramer.Omniscient,
            new SceneImageStudioSettings { Style = "realistic", ImageSize = "1024x1024" },
            ImageContentPolicy.AdultAllowed, null);

        Assert.Contains("PONY DIFFUSION V6 XL", system, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("score_9, score_8_up, score_7_up, score_6_up, score_5_up, score_4_up", system, StringComparison.Ordinal);
        // Per-character clustering + age repetition (Pony/Pony Realism faces skew young).
        Assert.Contains("OWN self-contained cluster", system, StringComparison.Ordinal);
        Assert.Contains("Repeat each person's age token", system, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildMessages_InjectsPerCharacterAppearanceAndExcludesPov()
    {
        var (_, user) = _preprocessor.BuildMessages(
            MakeCanonicalStillBrief(), "Dean",
            new SceneImageStudioSettings { Style = "realistic", ImageSize = "1024x1024" },
            ImageContentPolicy.AdultAllowed, null,
            new List<Character> { MakeBecky(), MakeDean() });

        // Becky (depicted from Dean's POV) carries her full visual identity.
        Assert.Contains("DEPICTED CHARACTER APPEARANCE", user, StringComparison.Ordinal);
        Assert.Contains("- Becky: Appearance —", user, StringComparison.Ordinal);
        Assert.Contains("Age: 50", user, StringComparison.Ordinal);
        Assert.Contains("Iris color: blue", user, StringComparison.Ordinal);
        Assert.Contains("Physique: average frame, average weight, fuller rear with a soft belly", user, StringComparison.Ordinal);
        Assert.Contains("hips wide", user, StringComparison.Ordinal);
        Assert.Contains("rear plump", user, StringComparison.Ordinal);

        // The POV character (Dean) is never in frame: his appearance must not be injected.
        Assert.DoesNotContain("- Dean: Appearance —", user, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildMessages_OmniscientPov_IncludesEveryCharactersAppearance()
    {
        var (_, user) = _preprocessor.BuildMessages(
            MakeCanonicalStillBrief(), SceneImagePovFramer.Omniscient,
            new SceneImageStudioSettings { Style = "realistic", ImageSize = "1024x1024" },
            ImageContentPolicy.AdultAllowed, null,
            new List<Character> { MakeBecky(), MakeDean() });

        Assert.Contains("DEPICTED CHARACTER APPEARANCE", user, StringComparison.Ordinal);
        Assert.Contains("- Becky: Appearance —", user, StringComparison.Ordinal);
        Assert.Contains("- Dean: Appearance —", user, StringComparison.Ordinal);
        Assert.Contains("Physique: muscular", user, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildMessages_NoCharacters_OmitsAppearanceBlock()
    {
        var (_, user) = _preprocessor.BuildMessages(
            MakeCanonicalStillBrief(), "Dean",
            new SceneImageStudioSettings { Style = "realistic", ImageSize = "1024x1024" },
            ImageContentPolicy.AdultAllowed, null);

        Assert.DoesNotContain("DEPICTED CHARACTER APPEARANCE", user, StringComparison.Ordinal);
    }

    /// <summary>
    /// The Pony canonical path carries the same two halves of prompt adaptation the SDXL path carries. Pony is the
    /// family that renders through ComfyUI's NATIVE reference slots, so it needs the reference-role clause MORE than
    /// SDXL does: the encoder passes the prompt through unchanged, so nothing else names the images.
    /// </summary>
    [Fact]
    public void BuildMessages_NamesEveryReferenceImageAndCarriesTheAuthorityRule()
    {
        var face = PackFace(ordinal: 1, label: "Front");
        var location = ApprovedAsset("Location", ordinal: 2, label: "Workbench Back");

        var (system, user) = _preprocessor.BuildMessages(
            MakeCanonicalStillBrief(), "Dean",
            new SceneImageStudioSettings { Style = "realistic", ImageSize = "1024x1024" },
            ImageContentPolicy.AdultAllowed, null,
            new List<Character> { MakeBecky(), MakeDean() },
            null, null, null, [face, location]);

        Assert.Contains("<image1> (Front)", user, StringComparison.Ordinal);
        Assert.Contains("<image2>", user, StringComparison.Ordinal);
        Assert.Contains("is the LOCATION reference", user, StringComparison.Ordinal);
        // A single place's plate NAME is not an element of the picture: the place is named from the brief's PLACE fact,
        // and splicing the plate's display name in is what let a caption call the room "Clothesline Close".
        Assert.DoesNotContain("Workbench Back", user, StringComparison.Ordinal);
        Assert.Contains("USER REMOVALS ARE AUTHORITATIVE", system, StringComparison.Ordinal);
    }

    /// <summary>
    /// The provider-request snapshot restates the brief and hands back elements an override removed — it must not be
    /// sent (debug 052). The DB record keeps it for provenance; only the brief reaches the pre-processor.
    /// </summary>
    [Fact]
    public void BuildMessages_NeverSendsTheProviderRequestSnapshot()
    {
        var (_, user) = _preprocessor.BuildMessages(
            MakeCanonicalStillBrief(), "Dean",
            new SceneImageStudioSettings { Style = "realistic", ImageSize = "1024x1024" },
            ImageContentPolicy.AdultAllowed, null);

        Assert.DoesNotContain("CANONICAL PROVIDER REQUEST SNAPSHOT", user, StringComparison.Ordinal);
        Assert.Contains("CANONICAL STILL BRIEF", user, StringComparison.Ordinal);
    }

    /// <summary>One reference is not tagged: that is 2.1's own rule for N = 1, and it is also the only case Pony's
    /// reference path had ever rendered.</summary>
    [Fact]
    public void BuildMessages_OneReference_AddsNoRoleClause()
    {
        var location = ApprovedAsset("Location", ordinal: 1, label: "Workbench Back");

        var (_, user) = _preprocessor.BuildMessages(
            MakeCanonicalStillBrief(), "Dean",
            new SceneImageStudioSettings { Style = "realistic", ImageSize = "1024x1024" },
            ImageContentPolicy.AdultAllowed, null,
            null, null, null, null, [location]);

        Assert.DoesNotContain("<image1>", user, StringComparison.Ordinal);
    }

    private static ReferenceApplicationSelection ApprovedAsset(string elementKey, int ordinal, string label) => new()
    {
        ElementKey = elementKey,
        Ordinal = ordinal,
        SemanticRole = "location continuity",
        Strategy = "NativeMultiReference",
        SceneAssetId = "6dd275caf4fc47bb9532c66ab2243727",
        SceneAssetImageId = "4371dc7fd21d4344994ea533eca6a33a",
        SceneAssetVersion = 1,
        SceneAssetSha256 = "87B4001C66EEF105CEE7A4D260219A4942814A98D7186F846DE167B5D1E56B6C",
        ReferenceLabel = label
    };

    private static ReferenceApplicationSelection PackFace(int ordinal, string label) => new()
    {
        ElementKey = "Identity",
        Kind = nameof(ImageStepSlotKind.Face),
        Ordinal = ordinal,
        ActorKey = "de351eb3-69d3-421a-a762-79ae8ee183ed",
        SemanticRole = "character identity",
        Strategy = "NativeMultiReference",
        Source = nameof(ImageStepReferenceSourceKind.IdentityPackAsset),
        IdentityPackId = "2d13c667-a690-4b5a-992a-93359591aa41",
        ReferenceAssetId = "282f5b91ba7d4dba85140ae006aa06ee",
        ReferenceLabel = label
    };
}
