using System.Text.Json.Nodes;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.ModelManager;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Infrastructure.Models;
using DreamGenClone.Web.Application.RolePlay;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// An extraction has to store a LIBRARY pose, not just a set of numbers. The difference is the metadata a pack
/// declares: the direction picks which angle of the character a render conditions on and the rating picks the prompt's
/// subject and the body reference's state, so a pose with neither is stored and then refused by the render
/// (<see cref="PoseReferenceRequirement"/>). These pin the three facts that make the difference — the declaration is
/// carried through, the facing is MEASURED rather than asked for, and a partial figure is still stored.
/// </summary>
public sealed class PoseExtractionMetadataTests
{
    /// <summary>
    /// The keypoints of the all-fours candidate the review deck's own extractor returned on 2026-11-17, in the source
    /// plate's 1024x1024 pixels. Kept verbatim as the fixture because this pose IS the evidence: a folded body whose
    /// shoulder line is edge-on (a profile), with the far leg, one eye and one ear unresolved and both hand channels
    /// landing on the forearms. A "clean" synthetic figure would have tested the wiring against a pose the estimator
    /// never actually produces.
    /// </summary>
    private static readonly double[] AllFoursInPixels =
    [
        //  x      y      confidence
        262, 683, 1,     // 0  nose
        416, 678, 1,     // 1  neck
        397, 676, 1,     // 2  right shoulder
        271, 747, 1,     // 3  right elbow
        144, 739, 1,     // 4  right wrist
        429, 683, 1,     // 5  left shoulder
        294, 780, 1,     // 6  left elbow
        106, 809, 1,     // 7  left wrist
        703, 469, 1,     // 8  right hip
        703, 733, 1,     // 9  right knee
        892, 734, 1,     // 10 right ankle
        687, 483, 1,     // 11 left hip
        0, 0, 0,         // 12 left knee   - not resolved
        0, 0, 0,         // 13 left ankle  - not resolved
        0, 0, 0,         // 14 right eye   - not resolved
        274, 658, 1,     // 15 left eye
        0, 0, 0,         // 16 right ear   - not resolved
        340, 654, 1      // 17 left ear
    ];

    [Fact]
    public async Task ExtractAsync_StoresTheDeclaredMetadataASkeletonCannotCarry()
    {
        using var fixture = new PoseLibraryTestFixture();

        var preset = await ExtractAsync(
            fixture, PoseStance.AllFours, PoseCameraAngle.EyeLevel, PoseContentRating.Nsfw);

        Assert.Equal(PoseStance.AllFours, preset.Stance);
        Assert.Equal(PoseCameraAngle.EyeLevel, preset.CameraAngle);
        Assert.Equal(PoseContentRating.Nsfw, preset.ContentRating);

        // The prompt is the pose's own, composed from the declaration — the same wording a pack pose carries, so a
        // render driven by this pose asks for what the pose actually is. Pinned verbatim: this is the string the row
        // stores, so a change to the wording here is a change to what every render of this pose asks for.
        Assert.Equal(
            "A full-body photograph of a naked woman on all fours side view, her left side toward the camera, "
            + "natural skin texture, photorealistic, plain studio background, 85mm.",
            preset.MetadataPrompt);

        // The metadata is the operator's declaration, which is what keeps a pack re-import and the backfill away from
        // a row they could otherwise "fill" with a pack's wording.
        Assert.True(preset.MetadataOperatorEdited);

        // And it is still an EXTRACTED pose, with the provenance that says what was measured.
        Assert.Contains("extracted", preset.ProvenanceJson!, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExtractAsync_MeasuresTheFacingDirectionInsteadOfAskingForIt()
    {
        using var fixture = new PoseLibraryTestFixture();

        var preset = await ExtractAsync(fixture);

        // The shoulders are edge-on and the head points away from the neck: a profile, read from the keypoints.
        Assert.Equal(PoseFacingDirection.ProfileLeft, preset.Direction);
        Assert.Equal(PoseFaceAngle.ProfileLeft, preset.FaceAngle);
        Assert.Contains("side view, her left side toward the camera", preset.MetadataPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExtractAsync_ProducesAPoseARenderCanBeConditionedOn()
    {
        using var fixture = new PoseLibraryTestFixture();

        var preset = await ExtractAsync(fixture);

        // The reason this whole path exists: a stored pose with a direction and a rating resolves a body reference and
        // a body state, which is exactly what "it can be used" means. This is the assertion that fails if the
        // declarations stop reaching the row — the pose would still store, and still be unusable.
        var plan = PoseMetadataPrompt.ReferencePlan(preset);
        var refusal = PoseReferenceRequirement.Unplannable(preset.Name, plan);

        Assert.Null(refusal);
        Assert.Equal(SceneImageReferenceBodyView.ProfileLeft, plan.BodyView);
        Assert.Equal(SceneImageReferenceBodyState.Unclothed, plan.BodyState);
        Assert.Equal(SceneImageReferenceFaceView.ProfileLeft, plan.FaceView);
    }

    [Fact]
    public async Task ExtractAsync_StoresAPartialFigureRatherThanRefusingIt()
    {
        using var fixture = new PoseLibraryTestFixture();

        var preset = await ExtractAsync(fixture);

        var stored = OpenPosePoseJson.Parse(preset.KeypointsJson, "the extracted pose");

        // Four of the eighteen joints are unresolved — the far leg and one eye and ear — and the pose is still
        // stored: a leg the picture never showed is the picture's fact, not a reason to throw the pose away.
        Assert.Equal(4, stored.Body.Count(point => point.Confidence <= OpenPosePoseJson.VisibilityFloor));
        Assert.Equal(0, stored.Body[12].Confidence);
        Assert.Equal(0, stored.Body[13].Confidence);

        // The head rule is the one completeness gate, and it is satisfied: the nose, the neck and both shoulders.
        OpenPosePoseJson.RequireHeadKeypoints(stored, "the extracted pose", minimumFacePoints: 35);
    }

    [Fact]
    public async Task ExtractAsync_WithoutAStanceOnAFoldedBody_SaysTheDirectionIsNotDeclared()
    {
        using var fixture = new PoseLibraryTestFixture();

        // Nothing in a skeleton says what a folded body is DOING, and the turn measurement only reads a folded body's
        // facing on its all-fours terms. So an undeclared stance stores the pose with no direction — and the deck's
        // warning is what tells the operator which field to set, rather than a made-up angle reaching a render.
        var preset = await ExtractAsync(fixture, stance: PoseStance.Unknown);

        Assert.Equal(PoseFacingDirection.Unknown, preset.Direction);
        Assert.Equal(PoseFaceAngle.Unknown, preset.FaceAngle);
        Assert.NotNull(PoseReferenceRequirement.Unplannable(
            preset.Name, PoseMetadataPrompt.ReferencePlan(preset)));
    }

    [Fact]
    public async Task ExtractAsync_WithoutARating_StoresNoComposedPrompt()
    {
        using var fixture = new PoseLibraryTestFixture();

        var preset = await ExtractAsync(fixture, rating: PoseContentRating.Unrated);

        // The subject clause is "a naked woman" or "a clothed woman"; choosing between them without a declared rating
        // would be the app deciding what the picture contains.
        Assert.Equal(PoseContentRating.Unrated, preset.ContentRating);
        Assert.Equal(string.Empty, preset.MetadataPrompt);

        // The direction was still measured — only the two facts a skeleton cannot carry are missing.
        Assert.Equal(PoseFacingDirection.ProfileLeft, preset.Direction);
    }

    [Fact]
    public async Task ExtractAsync_RefusesAnImageWithNoBytes()
    {
        using var fixture = new PoseLibraryTestFixture();
        var service = ExtractionService(fixture);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => service.ExtractAsync(
            new PoseExtractionRequest(
                [], "local-comfy", "All Fours", "extracted", null, PoseLibraryIds.Authored,
                "review-deck b3ba41", false, PoseStance.AllFours, PoseCameraAngle.EyeLevel,
                PoseContentRating.Nsfw)));

        Assert.Contains("no image", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Runs one extraction into the fixture's real library, so what these tests read is what the repository wrote
    /// rather than a request captured in memory.
    /// </summary>
    private static async Task<PosePreset> ExtractAsync(
        PoseLibraryTestFixture fixture,
        PoseStance stance = PoseStance.AllFours,
        PoseCameraAngle camera = PoseCameraAngle.EyeLevel,
        PoseContentRating rating = PoseContentRating.Nsfw)
    {
        await fixture.Service.EnsureAuthoredLibraryAsync();

        return await ExtractionService(fixture).ExtractAsync(new PoseExtractionRequest(
            Image: [0x89, 0x50, 0x4E, 0x47],
            ModelId: "local-comfy",
            Name: "All Fours",
            Category: "extracted",
            Keywords: null,
            LibraryId: PoseLibraryIds.Authored,
            SourceImageLabel: "review-deck b3ba41fef8a44c0d9c17a8626c3549d3",
            HeadOnly: false,
            Stance: stance,
            Camera: camera,
            Rating: rating));
    }

    private static PoseExtractionService ExtractionService(PoseLibraryTestFixture fixture) => new(
        new StubExtractor(),
        new StubModels(),
        fixture.Service,
        Options.Create(new PoseStudioOptions { FaceMinimumVisiblePoints = 35 }));

    /// <summary>The estimator, answering with the recorded pose. It records nothing: the request is not what is under test.</summary>
    private sealed class StubExtractor : IPoseKeypointExtractor
    {
        public Task<PoseKeypointExtractionResult> ExtractAsync(
            PoseKeypointExtractionRequest request, CancellationToken cancellationToken = default)
        {
            var body = new JsonArray();
            foreach (var value in AllFoursInPixels) body.Add(JsonValue.Create(value));

            var person = new JsonObject { ["pose_keypoints_2d"] = body };

            return Task.FromResult(new PoseKeypointExtractionResult(
                person.ToJsonString(),
                ComfyUIPoseKeypointExtractor.NodeName,
                "detect_body=enable;detect_face=enable;detect_hand=enable;resolution=1024",
                ComfyUIPoseKeypointExtractor.WorkflowVersion));
        }
    }

    /// <summary>Only the pinned-model resolution an extraction needs; everything else fails loudly rather than defaulting.</summary>
    private sealed class StubModels : IModelResolutionService
    {
        public Task<ResolvedImageModel> ResolveImageModelByIdAsync(
            string modelId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ResolvedImageModel(
                ProviderBaseUrl: "http://192.168.0.10:8188",
                ImageGenerationPath: string.Empty,
                ProviderTimeoutSeconds: 300,
                ApiKeyEncrypted: null,
                ModelIdentifier: "noctQUncensoredRealismBuiltOn_v40Base_3260131.safetensors",
                ContentPolicy: ImageContentPolicy.AdultAllowed,
                ProviderName: "Local ComfyUI",
                IsSessionOverride: false,
                SceneImageModelFamily: SceneImageModelFamily.Sdxl,
                PromptDialect: SceneImagePromptDialect.NaturalLanguage,
                ImageProtocol: ImageProtocol.ComfyUi,
                ComfyUiUrl: "http://192.168.0.10:8188"));

        public Task<ResolvedImageModel> ResolveImageModelAsync(
            string? sessionOverrideId = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ResolvedModel> ResolveAsync(
            AppFunction function,
            string? sessionModelId = null,
            double? sessionTemperature = null,
            double? sessionTopP = null,
            int? sessionMaxTokens = null,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ResolvedModel> ResolveImagePromptModelAsync(
            string? sessionOverrideId = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ResolvedIdentityImageModel> ResolveIdentityImageModelAsync(
            string? sessionOverrideId = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ResolvedIdentityImageModel> ResolveIdentityImageModelByIdAsync(
            string modelId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<SceneImageModelChoice>> ListSceneImageModelsAsync(
            bool identityCapableOnly, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
