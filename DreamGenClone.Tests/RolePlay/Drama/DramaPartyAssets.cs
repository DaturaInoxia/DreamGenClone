using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Editing;
using DreamGenClone.Web.Domain.Scenarios;
using System.Text.Json;

namespace DreamGenClone.Tests.RolePlay.Drama;

/// <summary>
/// OPERATOR RULING B (2026-11-30): a Drama session's places are PROJECTED from the scenario-linked Asset Manager tree,
/// and the pack's <c>ScenarioSetup.locations[]</c> carries only drama-only places (The Party and the Campground author
/// none). The real-pack tests therefore cannot read a runnable setup from the pack file alone: they must run the same
/// projection the app runs at session creation. This fixture carries the Party's REAL asset tree - the seven
/// scenario-linked nodes and their sub-spaces, with the six place affordances and the owner role authored on each row -
/// mirroring the dev database after the one-time data migration.
/// <para>
/// Narratives are shortened (the tests assert behaviour, not prose); everything the engine reads - ids, links,
/// privacy, adjacency topology and the affordances - matches the shipped tree.
/// </para>
/// </summary>
internal static class DramaPartyAssets
{
    internal const string PartyScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";

    // The dev database's Party location node ids (stable; the scenario links and the asset tree agree on them).
    private const string LivingRoomNode = "a1b2c3d4e5f6478899aabbccddeeff01";
    private const string KitchenNode = "b2c3d4e5f6a7489900aabbccddeeff02";
    private const string GameRoomNode = "7f12b3288b4647619a40bb79f2f47906";
    private const string GuestRoomNode = "930bde5e5c3b4674ae5ed60ba1c3e7a6";
    private const string DenNode = "d80dd80e401c477a91dbfcab4f114c04";
    private const string BunkiesNode = "0418de7f155a4544a9ac65bbbecdb14a";
    private const string GardenNode = "9ad981cc7450441ca0ca7ad39c6dfb08";
    private const string HallwayNode = "7a1f3c9e5b2d4f6081a2b3c4d5e6f708";
    private const string HotTubNode = "c3d4e5f6a7b849aa11aabbccddeeff03";
    private const string BunkieOneNode = "d4e5f6a7b8c94abb22aabbccddeeff04";
    private const string BunkieTwoNode = "e5f6a7b8c9da4bcc33aabbccddeeff05";
    private const string BunkieThreeNode = "f6a7b8c9daeb4cdd44aabbccddeeff06";

    /// <summary>Adds the Party's seven location links to a test scenario, exactly as the dev database's scenario row carries them.</summary>
    internal static void Link(Scenario scenario)
    {
        scenario.Locations =
        [
            LinkRow("8f2c4a61-3b7d-4e95-9c08-6a1d2e3f4b5c", "Living and Dining Room", LivingRoomNode),
            LinkRow("d2e4f6a8-1b3c-4d5e-9f70-8192a3b4c5d6", "Hallway", HallwayNode),
            LinkRow("f396764c-4584-4612-b6e5-918a4196054a", "Game Room", GameRoomNode),
            LinkRow("7c08e220-e1ea-4786-99a1-30f1273d4051", "Secluded Garden — Hot Tub Overlook", GardenNode),
            LinkRow("f3d6db69-2ee8-4cf3-938d-f0684e146029", "Bunkie's — Tiny Cabins on the Property", BunkiesNode),
            LinkRow("92ae907b-2411-436f-ae99-7637dfefe4ec", "The Den — Other Man's Overnight Room", DenNode),
            LinkRow("591db697-f95e-4aff-b8b6-34ad4c53d3e8", "Guest Room", GuestRoomNode),
        ];
    }

    /// <summary>
    /// The same projection the app runs at session creation: the pack's base setup + the Party's linked asset tree,
    /// resolved through <see cref="DramaLocationsProjector"/>. Real-pack unit tests read their runnable setup here
    /// instead of the pack file, whose locations[] is drama-only only (The Party authors none).
    /// </summary>
    internal static async Task<ScenarioSetup> ProjectAsync(Scenario scenario)
    {
        var path = Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "ScenarioSetup", PartyScenarioId + ".md");
        var entry = ContentPackFormat.ReadEntry(await File.ReadAllTextAsync(path));
        var baseSetup = (ScenarioSetup)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return await DramaLocationsProjector.ProjectAsync(scenario, baseSetup, new TreeAssets());
    }

    /// <summary>The serialized resolved setup a real-pack session is created with (the snapshot the app writes).</summary>
    internal static async Task<string> ProjectedSetupJsonAsync(Scenario scenario)
        => JsonSerializer.Serialize(await ProjectAsync(scenario), DramaJson.Options);

    private static DreamGenClone.Web.Domain.Scenarios.Location LinkRow(string id, string name, string nodeId) => new()
    {
        Id = id,
        Name = name,
        LocationNodeId = nodeId,
    };

    /// <summary>D-240: the encounter risks the dev DB carries for the Party's places (see content/drama/location-risk).</summary>
    private static readonly IReadOnlyDictionary<string, int> EncounterRisks =
        new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["living-room"] = 5,
            ["kitchen"] = 5,
            ["game-room"] = 10,
            ["garden"] = 40,
            ["hot-tub"] = 35,
            ["bunkies"] = 90,
            ["bunkie-one"] = 85,
            ["bunkie-two"] = 80,
            ["bunkie-three"] = 75,
            ["den"] = 20,
            ["guest-room"] = 95,
            ["hallway"] = 10,
        };

    /// <summary>The Party's twelve Drama-included location rows: seven linked nodes plus their sub-spaces.</summary>
    private static readonly SceneAsset[] Tree =
    [
        Node(LivingRoomNode, "Living and Dining Room", parent: null, dramaId: "living-room", legacyId: "8f2c4a61-3b7d-4e95-9c08-6a1d2e3f4b5c", sort: 0,
            narrative: "The party's front room: lamps, the good sofa, the serving hatch to the kitchen.",
            surfaces: ["floor", "seat", "table", "wall"], undress: "none", facilities: [], sound: "carries", walkIn: true, opportunity: "brief", owner: "shared", privacy: 20),
        Node(KitchenNode, "Kitchen", parent: LivingRoomNode, dramaId: "kitchen", legacyId: null, sort: 1,
            narrative: "Bright, tiled, bottles in ranks on the counter.",
            surfaces: ["counter", "floor", "wall"], undress: "none", facilities: ["water"], sound: "carries", walkIn: true, opportunity: "brief", owner: "shared", privacy: 15),
        Node(GameRoomNode, "Game Room", parent: null, dramaId: "game-room", legacyId: "f396764c-4584-4612-b6e5-918a4196054a", sort: 2,
            narrative: "A billiard table under one low lamp; the click of balls carries.",
            surfaces: ["table", "seat", "floor", "wall"], undress: "partial", facilities: [], sound: "carries", walkIn: true, opportunity: "some", owner: "shared", privacy: 25),
        Node(GuestRoomNode, "Guest Room", parent: null, dramaId: "guest-room", legacyId: "591db697-f95e-4aff-b8b6-34ad4c53d3e8", sort: 3,
            narrative: "Their room for the night: a low double bed, the window that sticks.",
            surfaces: ["bed", "wall", "floor", "seat"], undress: "full", facilities: ["mirror", "lock"], sound: "muffled", walkIn: true, opportunity: "long", owner: "husband-wife", privacy: 75),
        Node(DenNode, "The Den", parent: null, dramaId: "den", legacyId: "92ae907b-2411-436f-ae99-7637dfefe4ec", sort: 4,
            narrative: "The other man's own room for the night.",
            surfaces: ["bed", "seat", "floor", "wall"], undress: "full", facilities: ["lock"], sound: "muffled", walkIn: true, opportunity: "long", owner: "other", privacy: 80),
        Node(BunkiesNode, "Bunkie's", parent: null, dramaId: "bunkies", legacyId: "f3d6db69-2ee8-4cf3-938d-f0684e146029", sort: 5,
            narrative: "Three tiny cabins at the garden's end.",
            surfaces: ["bed", "floor", "wall", "bench"], undress: "full", facilities: ["lock"], sound: "muffled", walkIn: true, opportunity: "long", owner: "none", privacy: 85),
        Node(GardenNode, "Secluded Garden — Hot Tub Overlook", parent: null, dramaId: "garden", legacyId: "7c08e220-e1ea-4786-99a1-30f1273d4051", sort: 6,
            narrative: "Gravel, a lit path, the firepit's dead smoke.",
            surfaces: ["bench", "tree", "floor", "wall"], undress: "full", facilities: [], sound: "carries", walkIn: false, opportunity: "long", owner: "shared", privacy: 90),
        Node(HallwayNode, "Hallway", parent: null, dramaId: "hallway", legacyId: "d2e4f6a8-1b3c-4d5e-9f70-8192a3b4c5d6", sort: 7,
            narrative: "The spine of the house: coats on the newel post, every door opening off it.",
            surfaces: ["wall", "floor"], undress: "none", facilities: [], sound: "carries", walkIn: true, opportunity: "brief", owner: "shared", privacy: 10),
        Node(HotTubNode, "Hot Tub Deck", parent: GardenNode, dramaId: "hot-tub", legacyId: null, sort: 0,
            narrative: "Sunken into the decking, steam in slow ropes.",
            surfaces: ["water", "ledge", "floor"], undress: "partial", facilities: ["water"], sound: "carries", walkIn: false, opportunity: "some", owner: "shared", privacy: 85,
            garments: "Swimwear"),
        Node(BunkieOneNode, "Bunkie One", parent: BunkiesNode, dramaId: "bunkie-one", legacyId: null, sort: 0,
            narrative: "The first cabin: a bed, a lock, thin walls.",
            surfaces: ["bed", "floor", "wall", "bench"], undress: "full", facilities: ["lock"], sound: "muffled", walkIn: true, opportunity: "long", owner: "none", privacy: 90),
        Node(BunkieTwoNode, "Bunkie Two", parent: BunkiesNode, dramaId: "bunkie-two", legacyId: null, sort: 1,
            narrative: "The second cabin: the same bed, the same lock.",
            surfaces: ["bed", "floor", "wall", "bench"], undress: "full", facilities: ["lock"], sound: "muffled", walkIn: true, opportunity: "long", owner: "none", privacy: 90),
        Node(BunkieThreeNode, "Bunkie Three", parent: BunkiesNode, dramaId: "bunkie-three", legacyId: null, sort: 2,
            narrative: "The third cabin: the last one out.",
            surfaces: ["bed", "floor", "wall", "bench"], undress: "full", facilities: ["lock"], sound: "muffled", walkIn: true, opportunity: "long", owner: "none", privacy: 90),
    ];

    private static SceneAsset Node(
        string id,
        string name,
        string? parent,
        string dramaId,
        string? legacyId,
        int sort,        string narrative,
        string[] surfaces,
        string undress,
        string[] facilities,
        string sound,
        bool walkIn,
        string opportunity,
        string owner,
        int privacy,
        string? garments = null) => new()
    {
        Id = id,
        Name = name,
        Type = SceneAssetType.Location,
        ParentAssetId = parent,
        ScenarioId = PartyScenarioId,
        ScenarioLocationId = legacyId,
        DramaInclude = true,
        DramaLocationId = dramaId,
        DramaPrivacy = privacy,
        DramaSurfacesJson = JsonSerializer.Serialize(surfaces),
        DramaUndressLimit = undress,
        DramaFacilitiesJson = JsonSerializer.Serialize(facilities),
        DramaSound = sound,
        DramaWalkIn = walkIn,
        DramaOpportunity = opportunity,
        DramaOwnerRole = owner,
        DramaGarmentHints = garments,
        // D-240 (2026-12-08): the fixture mirrors the dev DB, which now authors the encounter risk for every place.
        DramaEncounterRisk = EncounterRisks[dramaId],
        DramaRiskNote = "fixture:" + dramaId,
        LocationNodeKind = parent is null ? LocationNodeKind.Location : LocationNodeKind.SubSpace,
        NarrativeDescription = narrative,
        SortOrder = sort,
    };

    /// <summary>The asset service the projector reads: the Party's tree, nothing else.</summary>
    private sealed class TreeAssets : ISceneAssetService
    {
        public Task<SceneAsset?> GetAssetAsync(string assetId, CancellationToken cancellationToken = default)
            => Task.FromResult(Tree.FirstOrDefault(asset => string.Equals(asset.Id, assetId, StringComparison.Ordinal)));

        public Task<IReadOnlyList<SceneAsset>> ListAssetsAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<SceneAsset>>(Tree);

        public Task<SceneAsset> CreateAssetAsync(string name, SceneAssetType type, string? characterProfileId = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<SceneAssetImage> AddGeneratedImageAsync(string assetId, string prompt, string modelId, string imageSize, CancellationToken cancellationToken = default, IReadOnlyList<ReferenceApplicationSelection>? referenceApplications = null, string? candidateBatchId = null, SceneAssetImageGenerationOptions? options = null) => throw new NotSupportedException();
        public Task<SceneAssetImage> AddUploadedImageAsync(string assetId, string fileName, Stream content, CancellationToken cancellationToken = default, string? candidateBatchId = null) => throw new NotSupportedException();
        public Task<SceneAssetImage> AddDerivedImageAsync(string assetId, string sourceImageId, MediaEditOperationKind operation, string fileName, Stream content, CancellationToken cancellationToken = default, string? candidateBatchId = null) => throw new NotSupportedException();
        public Task<SceneAssetImage> EnqueueImageEditAsync(string assetId, string sourceImageId, string editPrompt, string modelId, CancellationToken cancellationToken = default, string? candidateBatchId = null, IReadOnlyList<ReferenceApplicationSelection>? referenceApplications = null) => throw new NotSupportedException();
        public Task<IReadOnlyList<SceneAssetImage>> ListImagesAsync(string assetId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<SceneAssetImage?> GetImageAsync(string imageId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<SceneAssetImage>> ListImagesByCandidateBatchAsync(string candidateBatchId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task SetImageCandidateDecisionAsync(string imageId, SceneAssetCandidateDecision decision, string? notes, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task SetImageValidationResultAsync(string imageId, string? validationResultJson, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task SetImagePipelineStepsAsync(string imageId, string? pipelineStepsJson, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task DeleteImageAsync(string imageId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<SceneAssetImage> ApproveImageForProductionAsync(string imageId, string sourceProvenanceJson, SceneAssetConsentState consentState, SceneAssetLicenseState licenseState, string licenseLabel, SceneAssetApprovedUseScope approvedUseScope, string contentPolicyKey, string compatibilityMetadataJson, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<(SceneAsset Asset, SceneAssetImage Image, Stream Stream)> OpenImageForDownloadAsync(string imageId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<SceneAsset> CreateFromPromptAsync(string name, string prompt, SceneAssetType type, string modelId, string imageSize, string? candidateBatchId = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<SceneAsset> CreateFromUploadAsync(string name, SceneAssetType type, string fileName, Stream content, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<SceneAsset> EnqueueEditAsync(string sourceAssetId, string name, string editPrompt, string modelId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task EnqueueProfilePackAsync(SceneAssetProfilePackJobPayload payload, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<SceneAsset>> ListAssetsByPackAsync(string identityPackId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<SceneAsset> ApproveForProductionAsync(string assetId, string sourceProvenanceJson, SceneAssetConsentState consentState, SceneAssetLicenseState licenseState, string licenseLabel, SceneAssetApprovedUseScope approvedUseScope, string contentPolicyKey, string compatibilityMetadataJson, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<(SceneAsset Asset, Stream Stream)> OpenForDownloadAsync(string assetId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<SceneAsset> RenameAssetAsync(string assetId, string name, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task DeleteAssetAsync(string assetId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
