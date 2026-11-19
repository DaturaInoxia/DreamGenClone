using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.ModelManager;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.BackgroundJobs;
using DreamGenClone.Web.Application.ModelManager;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Editing;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// Operator request 2026-09-23: "it should allow for identity as reference images". A model can carry identity
/// WITHOUT a configured IP-Adapter/PuLID mechanism, by taking the approved face as a reference IMAGE — Qwen-Image-2.1
/// declares NativeMultiReference and no IdentityMechanism at all.
///
/// These tests pin the render handler's half of that contract: the approved face reaches the reference client as
/// request DATA (not as a re-derived path), the IP-Adapter path is left exactly as it was, and the two mechanisms are
/// never silently swapped — the same fail-fast rule the scene-image native-reference path follows.
/// </summary>
public sealed class SceneAssetGenerationJobHandlerIdentityReferenceTests
{
    [Fact]
    public async Task HandleAsync_NativeReferenceIdentity_SendsTheApprovedFaceAsTheOnlyReference()
    {
        var world = new World();
        var referenceClient = new RecordingReferenceClient();
        var handler = world.CreateHandler(referenceClient: referenceClient, identityClient: new NeverCalledIdentityClient());

        await handler.HandleAsync(world.JobFor(packId: "pack-1", faceAssetId: "face-1"), CancellationToken.None);

        var request = Assert.Single(referenceClient.Requests);
        var reference = Assert.Single(request.References);
        Assert.Equal(world.FaceBytes, reference.Content);
        Assert.Contains("face-1", reference.FileName, StringComparison.Ordinal);
        Assert.Contains("Front", reference.SemanticRole, StringComparison.Ordinal);
        Assert.Equal("qwen-native", world.RequestedModelId);
        Assert.Equal("1024x1536", request.Size);
        Assert.Equal(world.ImageId, request.CorrelationId);

        // The render must NEVER fall back to a prompt-only client: an unconditioned image is indistinguishable from a
        // conditioned one in the candidate list.
        Assert.Equal(0, world.PromptOnlyClient.Calls);
    }

    /// <summary>
    /// A native-reference model carries the pose as a reference image (measured 2026-09-23: 2.1 follows the
    /// skeleton's geometry even when the prompt says otherwise), so identity and pose travel in ONE call — the
    /// skeleton is appended after the face rather than refused or dropped.
    /// </summary>
    [Fact]
    public async Task HandleAsync_PoseWithNativeReferenceIdentity_AppendsTheSkeletonInsteadOfDroppingIt()
    {
        var world = new World();
        var referenceClient = new RecordingReferenceClient();
        var handler = world.CreateHandler(referenceClient: referenceClient, identityClient: new NeverCalledIdentityClient());

        await handler.HandleAsync(
            world.JobFor(packId: "pack-1", faceAssetId: "face-1", poseStance: "Standing"),
            CancellationToken.None);

        var request = Assert.Single(referenceClient.Requests);
        Assert.Equal(2, request.References.Count);
        Assert.Equal(world.FaceBytes, request.References[0].Content);
        Assert.Equal(World.SkeletonBytes, request.References[1].Content);
        Assert.Contains("pose reference", request.References[1].SemanticRole, StringComparison.Ordinal);
    }

    /// <summary>
    /// The character's BUILD travels beside the face as a second reference image: the approved face first, then the
    /// state-matched body reference. Neither is a substitute for the other, so both the count and the ORDER are
    /// asserted on the bytes the client received.
    /// </summary>
    [Fact]
    public async Task HandleAsync_NativeReferenceWithABodyReference_SendsTheFaceThenTheBody()
    {
        var world = new World();
        var referenceClient = new RecordingReferenceClient();
        var handler = world.CreateHandler(referenceClient: referenceClient, identityClient: new NeverCalledIdentityClient());

        await handler.HandleAsync(
            world.JobForBodyReference(packId: "pack-1", faceAssetId: "face-1", bodyAssetId: "body-1"),
            CancellationToken.None);

        var request = Assert.Single(referenceClient.Requests);
        Assert.Equal(2, request.References.Count);
        Assert.Equal(world.FaceBytes, request.References[0].Content);
        Assert.Equal(World.BodyBytes, request.References[1].Content);
        Assert.Contains("body-1", request.References[1].FileName, StringComparison.Ordinal);
        Assert.Contains("Front", request.References[1].SemanticRole, StringComparison.Ordinal);
        Assert.Contains("Clothed", request.References[1].SemanticRole, StringComparison.Ordinal);
        Assert.Equal(0, world.PromptOnlyClient.Calls);
    }

    /// <summary>
    /// Two references have to be NAMED. Qwen-Image-2.1's own prompt rule requires <c>&lt;image1&gt;</c>,
    /// <c>&lt;image2&gt;</c> … for N &gt;= 2 ("mandatory and non-negotiable"), ComfyUI's encoder passes the prompt
    /// through unchanged, and the live report of 2026-10-03 was exactly this pair reaching the model unlabelled and
    /// being averaged. The tags are numbered in SEND order, so the face the model receives first is
    /// <c>&lt;image1&gt;</c>.
    /// </summary>
    [Fact]
    public async Task HandleAsync_TwoReferences_NamesEachImageByItsSendSlot()
    {
        var world = new World();
        var referenceClient = new RecordingReferenceClient();
        var handler = world.CreateHandler(referenceClient: referenceClient, identityClient: new NeverCalledIdentityClient());

        await handler.HandleAsync(
            world.JobForBodyReference(packId: "pack-1", faceAssetId: "face-1", bodyAssetId: "body-1"),
            CancellationToken.None);

        var request = Assert.Single(referenceClient.Requests);
        var faceTag = request.PositivePrompt.IndexOf("<image1>", StringComparison.Ordinal);
        var bodyTag = request.PositivePrompt.IndexOf("<image2>", StringComparison.Ordinal);
        Assert.True(faceTag >= 0, "the face the model receives first must be tagged <image1>");
        Assert.True(bodyTag > faceTag, "the body the model receives second must be tagged <image2>");
        Assert.Contains("FACE reference", request.PositivePrompt[faceTag..bodyTag], StringComparison.Ordinal);
        Assert.Contains("BODY reference", request.PositivePrompt[bodyTag..], StringComparison.Ordinal);
    }

    /// <summary>
    /// A view from directly behind has NO face in frame, so the render is routed by the BODY reference alone. Without
    /// this the cell would fall through to the prompt-only branch and be rendered with no conditioning at all while
    /// still reporting success.
    /// </summary>
    [Fact]
    public async Task HandleAsync_BodyReferenceWithoutAFace_StillTravelsAsAReference()
    {
        var world = new World();
        var referenceClient = new RecordingReferenceClient();
        var handler = world.CreateHandler(referenceClient: referenceClient, identityClient: new NeverCalledIdentityClient());

        await handler.HandleAsync(
            world.JobForBodyReference(packId: "pack-1", faceAssetId: null, bodyAssetId: "body-1"),
            CancellationToken.None);

        var request = Assert.Single(referenceClient.Requests);
        var reference = Assert.Single(request.References);
        Assert.Equal(World.BodyBytes, reference.Content);
        Assert.Equal(0, world.PromptOnlyClient.Calls);
    }

    /// <summary>
    /// A mechanism with ONE reference slot refuses a second reference by name rather than dropping it: an image that
    /// silently lost the build reference looks exactly like a conditioned one in the deck.
    /// </summary>
    [Fact]
    public async Task HandleAsync_BodyReferenceOnAModelWithOneReferenceSlot_RefusesAndNamesTheModel()
    {
        var world = new World(modelId: "juggernaut-ipadapter");
        var referenceClient = new RecordingReferenceClient();
        var identityClient = new RecordingIdentityClient();
        var handler = world.CreateHandler(referenceClient: referenceClient, identityClient: identityClient);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => handler.HandleAsync(
            world.JobForBodyReference(packId: "pack-1", faceAssetId: "face-1", bodyAssetId: "body-1"),
            CancellationToken.None));

        Assert.Contains("juggernaut-ipadapter", error.Message, StringComparison.Ordinal);
        Assert.Contains("single reference slot", error.Message, StringComparison.Ordinal);
        Assert.Contains("NOT submitted", error.Message, StringComparison.Ordinal);
        Assert.Empty(referenceClient.Requests);
        Assert.Empty(identityClient.Requests);
        Assert.Equal(0, world.PromptOnlyClient.Calls);
    }

    /// <summary>An unapproved body reference is refused rather than rendered without it.</summary>
    [Fact]
    public async Task HandleAsync_AnUnapprovedBodyReference_RefusesRatherThanRenderingWithoutIt()
    {
        var world = new World(bodyApproved: false);
        var referenceClient = new RecordingReferenceClient();
        var handler = world.CreateHandler(referenceClient: referenceClient, identityClient: new NeverCalledIdentityClient());

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => handler.HandleAsync(
            world.JobForBodyReference(packId: "pack-1", faceAssetId: "face-1", bodyAssetId: "body-1"),
            CancellationToken.None));

        Assert.Contains("APPROVED full-body reference", error.Message, StringComparison.Ordinal);
        Assert.Empty(referenceClient.Requests);
    }

    /// <summary>
    /// A configured mechanism is used when the model has one, so adding the native path cannot reroute it.
    /// </summary>
    [Fact]
    public async Task HandleAsync_IpAdapterIdentity_StillUsesTheIdentityClientAndTheMechanism()
    {
        var world = new World(modelId: "juggernaut-ipadapter");
        var identityClient = new RecordingIdentityClient();
        var handler = world.CreateHandler(referenceClient: new RecordingReferenceClient(), identityClient: identityClient);

        await handler.HandleAsync(world.JobFor(packId: "pack-1", faceAssetId: "face-1"), CancellationToken.None);

        var request = Assert.Single(identityClient.Requests);
        Assert.Equal(world.FaceBytes, request.ReferenceImageBytes);
        Assert.Equal("juggernaut-ipadapter", world.RequestedModelId);
    }

    /// <summary>
    /// A model that can carry identity by NEITHER mechanism fails in the render rather than producing an
    /// unconditioned image, and the reason is the resolver's own reason.
    /// </summary>
    [Fact]
    public async Task HandleAsync_IdentityOnAModelWithNoQualifiedStrategy_RefusesAndNamesTheReason()
    {
        var world = new World(modelId: "no-identity-model");
        var handler = world.CreateHandler(referenceClient: new RecordingReferenceClient(), identityClient: new NeverCalledIdentityClient());

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => handler.HandleAsync(
            world.JobFor(packId: "pack-1", faceAssetId: "face-1"),
            CancellationToken.None));

        Assert.Contains("cannot carry it", error.Message, StringComparison.Ordinal);
        Assert.Contains("does not declare support for", error.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// A canonical angle is RENDERED from two references — the accepted body (the build) and the committed angle
    /// skeleton (the turn) — in that measured order. This is the app-side half of the proof in
    /// <c>specs/image-generator-tests/qwen-21-native-reference/RUNBOOK.md</c> (cases body-angle-34-*, body-profile-*).
    /// </summary>
    [Fact]
    public async Task HandleAsync_BodyAngle_SendsTheAcceptedBodyThenTheAngleSkeleton()
    {
        var world = new World();
        var referenceClient = new RecordingReferenceClient();
        var handler = world.CreateHandler(referenceClient: referenceClient, identityClient: new NeverCalledIdentityClient());

        await handler.HandleAsync(
            world.JobForBodyAngle(SceneImageReferenceBodyView.ProfileLeft),
            CancellationToken.None);

        var request = Assert.Single(referenceClient.Requests);
        Assert.Equal(2, request.References.Count);
        Assert.Equal(World.SourceBodyBytes, request.References[0].Content);
        Assert.Equal(World.AngleSkeletonBytes, request.References[1].Content);
        Assert.Contains("accepted body", request.References[0].SemanticRole, StringComparison.Ordinal);
        Assert.Contains("angle reference", request.References[1].SemanticRole, StringComparison.Ordinal);
        Assert.Contains("ProfileLeft", request.References[1].SemanticRole, StringComparison.Ordinal);

        // No identity reference and no stance skeleton: an angle render's identity IS its accepted body and its pose
        // IS the angle skeleton, so a third input would be an input the render does not use.
        Assert.Equal(0, world.PromptOnlyClient.Calls);
    }

    /// <summary>
    /// An angle render names no accepted body: it is a refusal, never a text-to-image render that would invent a body
    /// wearing the angle's label.
    /// </summary>
    [Fact]
    public async Task HandleAsync_BodyAngleWithoutASource_RefusesRatherThanInventingABody()
    {
        var world = new World();
        var handler = world.CreateHandler(referenceClient: new RecordingReferenceClient(), identityClient: new NeverCalledIdentityClient());

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => handler.HandleAsync(
            world.JobForBodyAngle(SceneImageReferenceBodyView.ThreeQuarterLeft, sourceImageId: null),
            CancellationToken.None));

        Assert.Contains("names no accepted source body", error.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// A model that carries references through an applied mechanism has no slot for a BODY image, so the render refuses
    /// with that reason instead of rendering an unconditioned image that would look like a successful angle.
    /// </summary>
    [Fact]
    public async Task HandleAsync_BodyAngleOnAModelWithoutReferenceSlots_RefusesAndNamesTheMechanism()
    {
        var world = new World(modelId: "juggernaut-ipadapter");
        var handler = world.CreateHandler(referenceClient: new RecordingReferenceClient(), identityClient: new NeverCalledIdentityClient());

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => handler.HandleAsync(
            world.JobForBodyAngle(SceneImageReferenceBodyView.ThreeQuarterRight),
            CancellationToken.None));

        Assert.Contains("nowhere to go", error.Message, StringComparison.Ordinal);
        Assert.Contains(ReferenceStrategyResolver.IdentityReferenceConditioning, error.Message, StringComparison.Ordinal);
    }

    /// <summary>An angle whose skeleton is not committed is refused, and the refusal names the committed set.</summary>
    [Fact]
    public async Task HandleAsync_BodyAngleWithNoCommittedSkeleton_RefusesAndNamesTheSet()
    {
        var world = new World();
        var handler = world.CreateHandler(referenceClient: new RecordingReferenceClient(), identityClient: new NeverCalledIdentityClient());

        // The FRONT is a real canonical view but not an angle: it is the base, generated from the body card. The
        // refusal has to come from the angle library, not from a stub that happens to return bytes for any view.
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => handler.HandleAsync(
            world.JobForBodyAngle(SceneImageReferenceBodyView.Front),
            CancellationToken.None));

        Assert.Contains("has no committed angle skeleton", error.Message, StringComparison.Ordinal);
        Assert.Contains("ThreeQuarterLeft", error.Message, StringComparison.Ordinal);
    }

    /// <summary>An angle value that is not a body view at all is refused before any resolution is attempted.</summary>
    [Fact]
    public async Task HandleAsync_BodyAngleThatIsNotAView_RefusesNamingTheCommittedSet()
    {
        var world = new World();
        var handler = world.CreateHandler(referenceClient: new RecordingReferenceClient(), identityClient: new NeverCalledIdentityClient());

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => handler.HandleAsync(
            world.JobForBodyAngle(SceneImageReferenceBodyView.Front, angleView: "Sideways"),
            CancellationToken.None));

        Assert.Contains("is not a canonical body view", error.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// One asset, one prompt-generated image, an approved pack, an approved face, and a strategy resolver keyed by
    /// <summary>
    /// A bound approved reference must REACH the model. It used to be written into the image's metadata and then
    /// dropped by the render dispatch, so binding the shed's approved front view and asking for another angle
    /// produced a completely different shed (reported live 2026-10-03: "did not work totally different shed").
    /// </summary>
    [Fact]
    public async Task HandleAsync_WithABoundApprovedLocationReference_SendsItInsteadOfRenderingPromptOnly()
    {
        var world = new World();
        var referenceClient = new RecordingReferenceClient();
        var handler = world.CreateHandler(referenceClient: referenceClient, identityClient: new NeverCalledIdentityClient());

        await handler.HandleAsync(world.JobForLocationReference(), CancellationToken.None);

        var request = Assert.Single(referenceClient.Requests);
        var reference = Assert.Single(request.References);
        // The role names the location AND the view the operator picked, because a location holds several accepted
        // images and "location continuity" alone would not say which one conditioned the render.
        Assert.Contains("location continuity", reference.SemanticRole, StringComparison.Ordinal);
        Assert.Contains("Outdoor Front", reference.SemanticRole, StringComparison.Ordinal);
        Assert.Equal($"{world.LocationImageId}.png", reference.FileName);

        // ONE reference gets no <imageN> tags — Qwen's own rule for N = 1 ("do NOT use tags"), and the behaviour
        // every single-reference render already had.
        Assert.DoesNotContain("<image1>", request.PositivePrompt, StringComparison.Ordinal);

        // The whole point of the route: a bound reference is never traded for an unconditioned render.
        Assert.Equal(0, world.PromptOnlyClient.Calls);
    }

    /// <summary>
    /// Two bound views of the SAME location — the shed's front and a second accepted view — reach the model as two
    /// NAMED references, in the order they are sent. This is the operator's own workflow ("I will use the first
    /// approved image as reference to create the other sides"), and it is the case Qwen's multi-image rule makes
    /// mandatory: untagged, the two views were averaged and the model changed the windows and the surroundings.
    /// </summary>
    [Fact]
    public async Task HandleAsync_TwoBoundLocationViews_NamesEachImageByItsSendSlot()
    {
        var world = new World();
        var referenceClient = new RecordingReferenceClient();
        var handler = world.CreateHandler(referenceClient: referenceClient, identityClient: new NeverCalledIdentityClient());

        await handler.HandleAsync(world.JobForTwoLocationReferences(), CancellationToken.None);

        var request = Assert.Single(referenceClient.Requests);
        Assert.Equal(2, request.References.Count);
        Assert.Equal($"{world.LocationImageId}.png", request.References[0].FileName);
        Assert.Equal($"{world.LocationBackImageId}.png", request.References[1].FileName);

        // The operator's names for the two images are what the clause says, so the model is told which is which.
        var frontTag = request.PositivePrompt.IndexOf("<image1>", StringComparison.Ordinal);
        var backTag = request.PositivePrompt.IndexOf("<image2>", StringComparison.Ordinal);
        Assert.True(frontTag >= 0, "the first sent image must be tagged <image1>");
        Assert.True(backTag > frontTag, "the second sent image must be tagged <image2>");
        Assert.Contains("(Outdoor Front)", request.PositivePrompt[frontTag..backTag], StringComparison.Ordinal);
        Assert.Contains("(Workbench Back)", request.PositivePrompt[backTag..], StringComparison.Ordinal);
        // Each place is stated as the place it is; the caption-writer's instructions stay out of the picture prompt
        // (operator, 2026-10-22).
        Assert.Contains("this image IS the room", request.PositivePrompt, StringComparison.Ordinal);
        Assert.DoesNotContain("Frame the shot inside that room", request.PositivePrompt, StringComparison.Ordinal);
        Assert.Equal(0, world.PromptOnlyClient.Calls);
    }

    /// <summary>
    /// Nothing bound means nothing changes. The plain text-to-image route is still the one a reference-less render
    /// takes, so this fix cannot have moved the renders that were already correct.
    /// </summary>
    [Fact]
    public async Task HandleAsync_WithNoBoundReference_StillRendersPromptOnly()
    {
        var world = new World();
        var referenceClient = new RecordingReferenceClient();
        var handler = world.CreateHandler(referenceClient: referenceClient, identityClient: new NeverCalledIdentityClient());

        await handler.HandleAsync(world.JobFor(packId: "none", faceAssetId: null), CancellationToken.None);

        Assert.Equal(1, world.PromptOnlyClient.Calls);
        Assert.Empty(referenceClient.Requests);
    }

    /// <summary>
    /// A model that does not qualify the native multi-reference graph cannot carry the bound image, and SAYING SO is
    /// the only honest answer: rendering anyway would produce an unconditioned image that looks exactly like a
    /// conditioned one — which is precisely how a different shed got rendered in the first place.
    /// </summary>
    [Fact]
    public async Task HandleAsync_WhenTheModelCannotCarryTheBoundReference_RefusesInsteadOfDroppingIt()
    {
        var world = new World(modelId: "juggernaut-ipadapter");
        var referenceClient = new RecordingReferenceClient();
        var handler = world.CreateHandler(referenceClient: referenceClient, identityClient: new NeverCalledIdentityClient());

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.HandleAsync(world.JobForLocationReference(), CancellationToken.None));

        Assert.Contains("NativeMultiReference", error.Message, StringComparison.Ordinal);
        Assert.Equal(0, world.PromptOnlyClient.Calls);
        Assert.Empty(referenceClient.Requests);
    }

    /// <summary>
    /// The body-angle route carries the accepted body and the angle skeleton only, so a bound reference cannot ride
    /// it. Refusing names the conflict rather than silently dropping whichever the dispatch happened to skip.
    /// </summary>
    [Fact]
    public async Task HandleAsync_BoundReferenceOnAnAngleRender_RefusesNamingTheConflict()
    {
        var world = new World();
        var handler = world.CreateHandler(referenceClient: new RecordingReferenceClient(), identityClient: new NeverCalledIdentityClient());

        var job = world.JobForBodyAngle(SceneImageReferenceBodyView.ThreeQuarterLeft);
        var payload = JsonSerializer.Deserialize<SceneAssetGenerationJobPayload>(job.PayloadJson, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        payload.ReferenceApplicationsJson = JsonSerializer.Serialize(new[]
        {
            new ReferenceApplicationSelection
            {
                ElementKey = "Location",
                Kind = nameof(ImageStepSlotKind.Location),
                SemanticRole = "location continuity",
                Source = nameof(ImageStepReferenceSourceKind.ApprovedSceneAsset),
                Strategy = ReferenceStrategyResolver.IdentityNativeMultiReference,
                SceneAssetId = world.LocationAssetId,
                SceneAssetImageId = world.LocationImageId,
                SceneAssetVersion = 1,
                SceneAssetSha256 = world.LocationImageSha,
                Ordinal = 1
            }
        });
        var conflicted = new BackgroundJobEnvelope
        {
            JobType = BackgroundJobTypes.SceneAssetGeneration,
            PayloadJson = JsonSerializer.Serialize(payload)
        };

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.HandleAsync(conflicted, CancellationToken.None));

        Assert.Contains("bound reference would be dropped", error.Message, StringComparison.Ordinal);
        Assert.Equal(0, world.PromptOnlyClient.Calls);
    }

    /// <summary>
    /// model id — the smallest world in which the render path's own decisions are visible.
    /// </summary>
    private sealed class World
    {
        public World(string modelId = "qwen-native", bool bodyApproved = true)
        {
            RequestedModelId = modelId;
            AssetId = $"asset-{Guid.NewGuid():N}";
            ImageId = $"image-{Guid.NewGuid():N}";
            SourceImageId = $"source-{Guid.NewGuid():N}";
            LocationAssetId = $"location-{Guid.NewGuid():N}";
            LocationImageId = $"location-image-{Guid.NewGuid():N}";
            LocationImageSha = new string('a', 64);
            LocationBackImageId = $"location-back-{Guid.NewGuid():N}";
            LocationBackImageSha = new string('b', 64);
            Repository = new StubSceneAssetRepository(
                new SceneAsset { Id = AssetId, Type = SceneAssetType.CharacterBody },
                new SceneAssetImage
                {
                    Id = ImageId,
                    AssetId = AssetId,
                    Kind = SceneAssetKind.PromptGenerated,
                    Status = SceneAssetStatus.Pending,
                    Prompt = "Full-body photograph of a middle-aged woman.",
                    // A named compiler means the prompt is already model-ready, so this test is about the identity
                    // reference rather than about prompt compilation.
                    PromptCompilerId = "body-reference-v1"
                },
                // The ACCEPTED body an angle render is based on: a complete image with a stored file, which is what
                // the render re-reads rather than trusting the queued id.
                new SceneAssetImage
                {
                    Id = SourceImageId,
                    AssetId = AssetId,
                    Kind = SceneAssetKind.PromptGenerated,
                    Status = SceneAssetStatus.Complete,
                    Prompt = "Full-body photograph of a middle-aged woman.",
                    PromptCompilerId = "body-reference-v1",
                    FileRelativePath = $"assets/{SourceImageId}.png"
                },
                // The APPROVED location view a bound reference points at. Seeded unconditionally: a job with no
                // ReferenceApplicationsJson never reaches the resolver, so every other test in this file is untouched
                // by its presence.
                new SceneAssetImage
                {
                    Id = LocationImageId,
                    AssetId = LocationAssetId,
                    Kind = SceneAssetKind.PromptGenerated,
                    Status = SceneAssetStatus.Complete,
                    DisplayName = "Outdoor Front",
                    Prompt = "A weathered maintenance shed.",
                    FileRelativePath = $"assets/{LocationImageId}.png",
                    ProductionApprovalStatus = SceneAssetProductionApprovalStatus.Approved,
                    ProductionVersion = 1,
                    Sha256 = LocationImageSha,
                    ByteLength = 4
                },
                // A SECOND approved view of the same location. Locations hold many accepted images, so this is the
                // two-reference case the operator actually works in.
                new SceneAssetImage
                {
                    Id = LocationBackImageId,
                    AssetId = LocationAssetId,
                    Kind = SceneAssetKind.PromptGenerated,
                    Status = SceneAssetStatus.Complete,
                    DisplayName = "Workbench Back",
                    Prompt = "A weathered maintenance shed, seen from behind.",
                    FileRelativePath = $"assets/{LocationBackImageId}.png",
                    ProductionApprovalStatus = SceneAssetProductionApprovalStatus.Approved,
                    ProductionVersion = 1,
                    Sha256 = LocationBackImageSha,
                    ByteLength = 4
                });
            IdentityRepository = new StubIdentityRepository(
                new CharacterImageIdentityPack
                {
                    Id = "pack-1",
                    Status = CharacterImageIdentityPackStatus.Approved,
                    Version = 3
                },
                new SceneImageReferenceAsset
                {
                    Id = "face-1",
                    IdentityPackId = "pack-1",
                    AssetKind = SceneImageReferenceAssetKind.Face,
                    FaceView = SceneImageReferenceFaceView.Front,
                    IsApproved = true,
                    FileRelativePath = "identity/becky/face-1.png",
                    Sha256 = "FACE1HASH"
                },
                // The approved full-body reference the character's BUILD comes from. Its view and state are declared,
                // because a body reference that cannot be matched to a cell is not usable as one.
                new SceneImageReferenceAsset
                {
                    Id = "body-1",
                    IdentityPackId = "pack-1",
                    AssetKind = SceneImageReferenceAssetKind.FullBody,
                    BodyView = SceneImageReferenceBodyView.Front,
                    BodyState = SceneImageReferenceBodyState.Clothed,
                    IsApproved = bodyApproved,
                    FileRelativePath = "identity/becky/body-1.png",
                    Sha256 = "BODY1HASH"
                });
            IdentityStorage = new StubIdentityStorage(
                FaceBytes,
                new Dictionary<string, byte[]>(StringComparer.Ordinal) { ["identity/becky/body-1.png"] = BodyBytes });
        }

        public string RequestedModelId { get; }

        public string AssetId { get; }

        public string ImageId { get; }

        public string SourceImageId { get; }

        public string LocationAssetId { get; }

        public string LocationImageId { get; }

        public string LocationImageSha { get; }

        /// <summary>A second approved view of the same location, for the two-reference cases.</summary>
        public string LocationBackImageId { get; }

        public string LocationBackImageSha { get; }

        public byte[] FaceBytes { get; } = [9, 9, 9, 9];

        /// <summary>The body reference's bytes, distinct from the face's, so the two references are told apart.</summary>
        public static readonly byte[] BodyBytes = [3, 3, 3, 3];

        public static readonly byte[] SkeletonBytes = [4, 4, 4, 4];

        /// <summary>The accepted body the angle render is based on — distinct bytes, so the order of the two references
        /// is asserted rather than assumed.</summary>
        public static readonly byte[] SourceBodyBytes = [7, 7, 7, 7];

        public static readonly byte[] AngleSkeletonBytes = [5, 5, 5, 5];

        public StubSceneAssetRepository Repository { get; }

        public StubIdentityRepository IdentityRepository { get; }

        public StubIdentityStorage IdentityStorage { get; }

        public RecordingPromptOnlyClient PromptOnlyClient { get; } = new();

        public BackgroundJobEnvelope JobFor(string packId, string faceAssetId, string? poseStance = null)
            => new()
            {
                JobType = BackgroundJobTypes.SceneAssetGeneration,
                PayloadJson = JsonSerializer.Serialize(new SceneAssetGenerationJobPayload
                {
                    AssetId = AssetId,
                    ImageId = ImageId,
                    ModelId = RequestedModelId,
                    ImageSize = "1024x1536",
                    IdentityPackId = packId,
                    IdentityFaceAssetId = faceAssetId,
                    PoseStance = poseStance,
                    PoseStrength = poseStance is null ? null : 0.6
                })
            };

        /// <summary>
        /// A cell render's request: the face that carries identity (null for a view from directly behind) and the
        /// approved body reference that carries the build.
        /// </summary>
        public BackgroundJobEnvelope JobForBodyReference(string packId, string? faceAssetId, string bodyAssetId)
            => new()
            {
                JobType = BackgroundJobTypes.SceneAssetGeneration,
                PayloadJson = JsonSerializer.Serialize(new SceneAssetGenerationJobPayload
                {
                    AssetId = AssetId,
                    ImageId = ImageId,
                    ModelId = RequestedModelId,
                    ImageSize = "1024x1536",
                    IdentityPackId = faceAssetId is null ? null : packId,
                    IdentityFaceAssetId = faceAssetId,
                    BodyReferencePackId = packId,
                    BodyReferenceAssetId = bodyAssetId
                })
            };

        /// <summary>
        /// An angle render's request: the accepted body it is based on, and the canonical angle asked for. The source
        /// is passed as a null to exercise the refusal for a request that names none.
        /// </summary>
        public BackgroundJobEnvelope JobForBodyAngle(
            SceneImageReferenceBodyView view, string? sourceImageId = "source", string? angleView = null)
            => new()
            {
                JobType = BackgroundJobTypes.SceneAssetGeneration,
                PayloadJson = JsonSerializer.Serialize(new SceneAssetGenerationJobPayload
                {
                    AssetId = AssetId,
                    ImageId = ImageId,
                    ModelId = RequestedModelId,
                    ImageSize = "1024x1536",
                    BodyAngleView = angleView ?? view.ToString(),
                    BodyAngleSourceImageId = sourceImageId == "source" ? SourceImageId : sourceImageId
                })
            };

        /// <summary>
        /// A generate that bound an APPROVED location view as its reference — the shape the Asset Studio composer
        /// sends when an operator binds "Maintenance Shed — Outdoor Front" and asks for another angle.
        /// </summary>
        public BackgroundJobEnvelope JobForLocationReference()
            => LocationReferenceJob([(LocationImageId, LocationImageSha, 1)]);

        /// <summary>
        /// Two approved views of the SAME location, both bound: the operator's own "front, then the other sides"
        /// workflow, and the N = 2 case where the role tags are mandatory.
        /// </summary>
        public BackgroundJobEnvelope JobForTwoLocationReferences()
            => LocationReferenceJob([(LocationImageId, LocationImageSha, 1), (LocationBackImageId, LocationBackImageSha, 2)]);

        private BackgroundJobEnvelope LocationReferenceJob(
            IReadOnlyList<(string ImageId, string Sha, int Ordinal)> images)
            => new()
            {
                JobType = BackgroundJobTypes.SceneAssetGeneration,
                PayloadJson = JsonSerializer.Serialize(new SceneAssetGenerationJobPayload
                {
                    AssetId = AssetId,
                    ImageId = ImageId,
                    ModelId = RequestedModelId,
                    ImageSize = "1024x1536",
                    ReferenceApplicationsJson = JsonSerializer.Serialize(images.Select(image =>
                        new ReferenceApplicationSelection
                        {
                            ElementKey = "Location",
                            Kind = nameof(ImageStepSlotKind.Location),
                            SemanticRole = "location continuity",
                            Source = nameof(ImageStepReferenceSourceKind.ApprovedSceneAsset),
                            Strategy = ReferenceStrategyResolver.IdentityNativeMultiReference,
                            SceneAssetId = LocationAssetId,
                            SceneAssetImageId = image.ImageId,
                            SceneAssetVersion = 1,
                            SceneAssetSha256 = image.Sha,
                            Ordinal = image.Ordinal
                        }).ToArray())
                })
            };

        public SceneAssetGenerationJobHandler CreateHandler(
            IReferenceConditionedImageClient referenceClient,
            IIdentityConditionedImageClient identityClient)
            => new(
                Repository,
                new StubSceneAssetStorage(),
                new StubModelResolution(RequestedModelId),
                PromptOnlyClient,
                // Pose clients are unreachable on the native path (the skeleton travels as a reference image), so
                // leaving them null is the assertion that no ControlNet work happens. The skeleton PROVIDER is real
                // for this path, because the committed stance skeleton is what gets appended.
                poseClient: null!,
                poseResolver: null!,
                skeletons: new StubSkeletons(),
                // The angle skeletons answer a different question (which VIEW) and are only read by an angle render.
                angleSkeletons: new StubAngleSkeletons(),
                identityClient,
                referenceClient,
                new StubReferenceStrategies(),
                // B-135 D10: the asset path takes its negative from the checkpoint profile, like the render path.
                new TestImageCompilerProfileResolver(),
                IdentityRepository,
                IdentityStorage,
                NullLogger<SceneAssetGenerationJobHandler>.Instance,
                // The shared pack -> approved face resolver, constructed over the same stub repository so the
                // production validation (approval, ownership, face kind) is the code under test.
                new IdentityFaceReferenceResolver(IdentityRepository),
                // The body twin, over the same repository, so which body reference a pack contributes is validated by
                // the production rules rather than by the test's own copy of them.
                new IdentityBodyReferenceResolver(IdentityRepository),
                // The ONE approved-reference resolver, over the same doubles, so the validation that a bound
                // reference is still the approved immutable selection is the production code under test.
                assetReferenceResolver: new MediaEditReferenceResolver(
                    Repository, new StubSceneAssetStorage(), new StubReferenceStrategies()));
    }

    private sealed class StubSceneAssetRepository(SceneAsset asset, params SceneAssetImage[] images) : ISceneAssetRepository
    {
        public Task<SceneAsset?> GetAsync(string assetId, CancellationToken cancellationToken = default)
            => Task.FromResult<SceneAsset?>(asset.Id == assetId ? asset : null);

        public Task<SceneAssetImage?> GetImageAsync(string imageId, CancellationToken cancellationToken = default)
            => Task.FromResult(images.FirstOrDefault(candidate => candidate.Id == imageId));

        public Task UpsertImageAsync(SceneAssetImage value, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task SetImagePromptAsync(string imageId, string prompt, string promptCompilerId, string? negativePrompt, string? associationMetadataJson, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task UpdateCandidateFieldsAsync(
            string assetId, string? candidateBatchId, SceneAssetCandidateDecision? candidateDecision,
            string? candidateNotes, string? candidateSourceAssetId, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<IReadOnlyList<SceneAsset>> ListAsync(CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<SceneAsset?> GetCharacterPosesContainerAsync(string characterProfileId, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<SceneAsset>> ListByPackAsync(string identityPackId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<SceneAsset>> ListByCandidateBatchAsync(string candidateBatchId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<SceneAssetImage>> ListImagesAsync(string assetId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<SceneAssetImage>> ListImagesByCandidateBatchAsync(string candidateBatchId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task SetImageCandidateDecisionAsync(
            string imageId, SceneAssetCandidateDecision decision, string? notes, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        /// <summary>
        /// The handler ADDS the tags it derived when the render completes, so this double has to accept them: a throw
        /// here would fail a render that succeeded, over its tags. The union is returned the way the real repository
        /// returns it, and the merged list is written back onto the row the test can read.
        /// </summary>
        public Task<IReadOnlyList<string>> AddImageTagsAsync(
            string imageId, IReadOnlyList<string> tags, CancellationToken cancellationToken = default)
        {
            var image = images.FirstOrDefault(candidate => candidate.Id == imageId)
                ?? throw new InvalidOperationException($"Image '{imageId}' was not seeded into this double.");
            var merged = DreamGenClone.Web.Application.RolePlay.ImageTagCatalog
                .Parse(image.TagsJson)
                .Concat(tags)
                .Distinct(StringComparer.Ordinal)
                .ToList();
            image.TagsJson = DreamGenClone.Web.Application.RolePlay.ImageTagCatalog.Serialize(merged);
            return Task.FromResult<IReadOnlyList<string>>(merged);
        }

        public Task SetImageTagsAsync(
            string imageId, IReadOnlyList<string> tags, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<SceneAssetImage>> SearchImagesByTagAsync(
            IReadOnlyList<string> tagTerms, int maxResults = 200, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task DeleteImageAsync(string imageId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<SceneAssetImage> ApproveImageForProductionAsync(
            string imageId, string sourceProvenanceJson, SceneAssetConsentState consentState,
            SceneAssetLicenseState licenseState, string licenseLabel, SceneAssetApprovedUseScope approvedUseScope,
            string contentPolicyKey, string compatibilityMetadataJson, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task UpsertAsync(SceneAsset value, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<SceneAsset> ApproveForProductionAsync(
            string assetId, string sourceProvenanceJson, SceneAssetConsentState consentState,
            SceneAssetLicenseState licenseState, string licenseLabel, SceneAssetApprovedUseScope approvedUseScope,
            string contentPolicyKey, string compatibilityMetadataJson, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task CreatePromotedAsync(SceneAsset value, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task RenameAsync(string assetId, string name, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task DeleteAsync(string assetId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<int> CountByFilePathAsync(string fileRelativePath, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private sealed class StubSceneAssetStorage : ISceneAssetStorageService
    {
        public Task<StoredSceneAsset> SaveAsync(string fileName, Stream content, CancellationToken cancellationToken = default)
            => Task.FromResult(new StoredSceneAsset($"assets/{fileName}", 4, "SHA", "image/png", 8, 8));

        // The accepted body an angle render is based on is read back through this service, so it returns the same
        // bytes the world holds as its source body.
        public Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken = default)
            => Task.FromResult<Stream>(new MemoryStream(World.SourceBodyBytes));

        public Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private sealed class StubSkeletons : IStancePoseSkeletonProvider
    {
        public Task<byte[]> ReadAsync(BodyReferenceStance stance, CancellationToken cancellationToken = default)
            => Task.FromResult(World.SkeletonBytes);

        public string FileNameFor(BodyReferenceStance stance) => $"{stance}.png";
    }

    private sealed class StubAngleSkeletons : IBodyAngleSkeletonProvider
    {
        public Task<byte[]> ReadAsync(SceneImageReferenceBodyView view, CancellationToken cancellationToken = default)
            => Task.FromResult(World.AngleSkeletonBytes);

        public string FileNameFor(SceneImageReferenceBodyView view) => $"angle-{view}.png";
    }

    private sealed class StubIdentityRepository(
        CharacterImageIdentityPack pack,
        params SceneImageReferenceAsset[] assets) : ICharacterImageIdentityRepository
    {
        public Task<CharacterImageIdentityPack?> GetPackAsync(string packId, CancellationToken cancellationToken = default)
            => Task.FromResult<CharacterImageIdentityPack?>(pack.Id == packId ? pack : null);

        public Task<SceneImageReferenceAsset?> GetAssetAsync(string assetId, CancellationToken cancellationToken = default)
            => Task.FromResult(assets.FirstOrDefault(asset => asset.Id == assetId));

        public Task<IReadOnlyList<CharacterImageIdentityPack>> ListPacksAsync(
            string characterProfileId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<CharacterImageIdentityPack>> ListApprovedPacksAsync(
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<CharacterImageIdentityPack?> GetLatestApprovedPackAsync(
            string characterProfileId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<CharacterImageIdentityPack> UpsertDraftAsync(
            CharacterImageIdentityPack value, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<CharacterImageIdentityPack> ApproveAsync(
            string packId, string descriptorSnapshotJson, string canonicalFaceAssetId,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<CharacterImageIdentityPack> SupersedeAsync(string packId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task DeletePackAsync(string packId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task AddAssetAsync(SceneImageReferenceAsset value, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<SceneImageReferenceAsset>> ListAssetsAsync(
            string packId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task UpdateAssetProvenanceAsync(
            string assetId, string sourceLabel, SceneImageReferenceConsentState consentState,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task SetAssetApprovalAsync(
            string assetId, bool isApproved, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task UpdateAssetQualityAsync(
            string assetId, SceneImageReferenceQuality qualityRating, string qualityNotes,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<int> CountAssetsByFilePathAsync(string fileRelativePath, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task DeleteAssetAsync(string assetId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private sealed class StubIdentityStorage(byte[] bytes, Dictionary<string, byte[]>? perPath = null) : ICharacterImageAssetStorageService
    {
        public Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken = default)
            => Task.FromResult<Stream>(new MemoryStream(
                perPath is not null && perPath.TryGetValue(relativePath, out var specific) ? specific : bytes));

        public Task<StoredCharacterImageAsset> SaveAsync(
            string characterProfileId, string fileName, Stream content, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private sealed class StubModelResolution(string modelId) : IModelResolutionService
    {
        public Task<ResolvedImageModel> ResolveImageModelByIdAsync(
            string requestedModelId, CancellationToken cancellationToken = default)
            => Task.FromResult(new ResolvedImageModel(
                "http://localhost",
                "/prompt",
                300,
                null,
                "qwen_image_2.1_int8_convrot.safetensors",
                ImageContentPolicy.AdultAllowed,
                "Local",
                false,
                SceneImageModelFamily.QwenImage21,
                SceneImagePromptDialect.NaturalLanguage,
                ImageProtocol.ComfyUi));

        /// <summary>
        /// A native-reference model has NO mechanism, so asking for one here is the mistake the feature exists to
        /// avoid: the failure is loud, which is how these tests prove the native path never consults it.
        /// </summary>
        public Task<ResolvedIdentityImageModel> ResolveIdentityImageModelByIdAsync(
            string requestedModelId, CancellationToken cancellationToken = default)
            => requestedModelId == "juggernaut-ipadapter"
                ? Task.FromResult(new ResolvedIdentityImageModel(
                    "http://localhost",
                    300,
                    "juggernautXL_ragnarok.safetensors",
                    ImageContentPolicy.AdultAllowed,
                    "Local",
                    SceneImageIdentityMechanism.IpAdapter,
                    "PLUS FACE (portraits)",
                    null,
                    0.8))
                : throw new ModelResolutionException(
                    $"Identity mechanism not configured or unknown for model '{requestedModelId}'.");

        public Task<ResolvedModel> ResolveAsync(
            AppFunction function, string? sessionModelId = null, double? sessionTemperature = null,
            double? sessionTopP = null, int? sessionMaxTokens = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<ResolvedModel> ResolveImagePromptModelAsync(
            string? sessionOverrideId = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<ResolvedImageModel> ResolveImageModelAsync(
            string? sessionOverrideId = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<ResolvedIdentityImageModel> ResolveIdentityImageModelAsync(
            string? sessionOverrideId = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<SceneImageModelChoice>> ListSceneImageModelsAsync(
            bool identityCapableOnly, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    /// <summary>
    /// The strategy contract, as a model row declares it: "qwen-native" carries identity by native references and
    /// "juggernaut-ipadapter" by a configured mechanism, and anything else declares neither.
    /// </summary>
    private sealed class StubReferenceStrategies : IReferenceStrategyResolver
    {
        public Task<ReferenceStrategyResolution> ResolveAsync(
            string modelId, string strategy, CancellationToken cancellationToken = default)
        {
            var available = (modelId, strategy) switch
            {
                ("qwen-native", ReferenceStrategyResolver.IdentityNativeMultiReference) => true,
                ("juggernaut-ipadapter", ReferenceStrategyResolver.IdentityReferenceConditioning) => true,
                _ => false
            };

            return Task.FromResult(new ReferenceStrategyResolution(
                available ? ReferenceStrategyResolutionStatus.Possible : ReferenceStrategyResolutionStatus.Unqualified,
                strategy,
                available
                    ? $"'{strategy}' is declared and qualified for model '{modelId}'."
                    : $"Model '{modelId}' does not declare support for '{strategy}' in Model Manager."));
        }
    }

    private sealed class RecordingReferenceClient : IReferenceConditionedImageClient
    {
        public List<ReferenceConditionedImageRequest> Requests { get; } = [];

        public Task<byte[]> GenerateWithReferencesAsync(
            ResolvedImageModel model, ReferenceConditionedImageRequest request, CancellationToken cancellationToken = default)
        {
            Requests.Add(request);
            return Task.FromResult<byte[]>([1, 2, 3]);
        }
    }

    private sealed class RecordingIdentityClient : IIdentityConditionedImageClient
    {
        public List<IdentityControlledImageRequest> Requests { get; } = [];

        public Task<byte[]> GenerateAsync(
            ResolvedIdentityImageModel model, IdentityControlledImageRequest request, CancellationToken cancellationToken = default)
        {
            Requests.Add(request);
            return Task.FromResult<byte[]>([1, 2, 3]);
        }
    }

    private sealed class NeverCalledIdentityClient : IIdentityConditionedImageClient
    {
        public Task<byte[]> GenerateAsync(
            ResolvedIdentityImageModel model, IdentityControlledImageRequest request, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException(
                "The IP-Adapter client must not be reached for a native-reference identity render.");
    }

    private sealed class RecordingPromptOnlyClient : IImageGenerationClient
    {
        public int Calls { get; private set; }

        public Task<byte[]> GenerateAsync(
            ResolvedImageModel model, string prompt, string? negativePrompt, string? size,
            long? seed, CancellationToken cancellationToken = default, SceneImageGenerationOptions? options = null)
        {
            Calls++;
            return Task.FromResult<byte[]>([1, 2, 3]);
        }

        public Task<(bool Success, string Message)> CheckImageModelHealthAsync(
            string baseUrl, string modelIdentifier, int timeoutSeconds, string? apiKey,
            string endpoint, ImageContentPolicy contentPolicy, CancellationToken cancellationToken = default,
            ImageProtocol protocol = ImageProtocol.ComfyUi)
            => throw new NotSupportedException();
    }
}
