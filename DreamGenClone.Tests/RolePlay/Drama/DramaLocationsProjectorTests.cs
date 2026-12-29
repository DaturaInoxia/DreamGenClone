using System.Text.Json;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Editing;
using DreamGenClone.Web.Domain.Scenarios;

namespace DreamGenClone.Tests.RolePlay.Drama;

/// <summary>
/// The Drama location bridge: asset-backed locations are projected from the scenario-linked tree every time a new
/// session is created. The tests pin the membership rule (linked nodes + descendants), the prose/voyeur source, the
/// explicit metadata precedence, the documented defaults, and the fail-fast cases. OPERATOR RULING B (2026-11-30):
/// the asset row is the SINGLE AUTHOR of a Drama place - the six affordances and the owner role are read from the
/// asset, a missing one fails by name (never a default), and sub-rooms project without setup authoring.
/// </summary>
public sealed class DramaLocationsProjectorTests
{
    /// <summary>
    /// The editors' place list. It must offer exactly what the projection would create â€” linked nodes plus every
    /// descendant, in the authored order, by the same ids and labels â€” but WITHOUT the projection's content checks:
    /// an authoring form has to list a place whose prose is not written yet, and it must carry each place's legacy id so
    /// a setup written before the place-id rule still shows which place its opening names.
    /// </summary>
    [Fact]
    public void ListPlaces_ListsTheProjectedPlaces_WithoutTheProjectionsContentChecks()
    {
        var scenario = Scenario(Location("loc-living", "Living", "node-living"));
        var assets = new[]
        {
            Node("node-living", "Living", dramaId: "living-room", sort: 0, scenarioLocationId: "loc-living"),
            // No narrative: the projection refuses this place, the picker must still offer it.
            Node("node-kitchen", "Kitchen", parent: "node-living", dramaId: "kitchen", sort: 1, narrative: null),
        };

        var places = DramaLocationsProjector.ListPlaces(scenario, assets);

        Assert.Equal(["living-room", "kitchen"], places.Select(place => place.Id));
        Assert.Equal(["Living", "Kitchen"], places.Select(place => place.Label));
        Assert.Equal("loc-living", places[0].LegacyLocationId);
        Assert.Null(places[1].LegacyLocationId);
    }

    [Fact]
    public async Task ProjectAsync_UsesAssetProseAndVoyeurForScenarioLinkedLocations()
    {
        var scenario = Scenario(
            Location("loc-living", "Living and Dining Room", "node-living"),
            Location("loc-guest", "Guest Room", "node-guest"));
        var assets = new[]
        {
            Node("node-living", "Living and Dining Room", dramaId: "living-room", sort: 0,
                narrative: "The party is loudest in the front room.", scenarioLocationId: "loc-living", privacy: 20),
            Node("node-kitchen", "Kitchen", parent: "node-living", dramaId: "kitchen", sort: 1,
                narrative: "The kitchen is muffled and warm.", voyeur: "From the back hall, the kitchen door is open."),
            Node("node-guest", "Guest Room", dramaId: "guest-room", sort: 2,
                narrative: "A quiet upstairs bedroom.", voyeur: "From the closet, the bed is in a narrow line of sight.",
                scenarioLocationId: "loc-guest", privacy: 75, encounterRisk: 95),
        };
        var setup = DramaFixtures.Setup() with
        {
            StartPresence = [new Presence("becky", "guest-room")],
        };

        var resolved = await DramaLocationsProjector.ProjectAsync(scenario, setup, new StubAssets(assets));

        Assert.Equal(3, resolved.Locations.Count);
        Assert.Equal(["living-room", "kitchen", "guest-room"], resolved.Locations.Select(location => location.Id));
        var living = resolved.Locations[0];
        Assert.Equal("The party is loudest in the front room.", living.Description);
        Assert.Equal("loc-living", living.LegacyLocationId);
        Assert.Equal(20m, living.Privacy);
        var kitchen = resolved.Locations[1];
        Assert.Equal("From the back hall, the kitchen door is open.", kitchen.VoyeurDescription);
        var guest = resolved.Locations[2];
        Assert.Equal(75m, guest.Privacy);
        Assert.Equal("From the closet, the bed is in a narrow line of sight.", guest.VoyeurDescription);
    }

    [Fact]
    public async Task ProjectAsync_SourceOfTruthIsTheScenarioLinks_OrphanAssetIsExcluded()
    {
        var scenario = Scenario(Location("loc-living", "Living", "node-living"));
        var assets = new[]
        {
            Node("node-living", "Living", dramaId: "living-room", narrative: "A room."),
            Node("node-orphan", "Old Bunkie", dramaId: "old-bunkie", narrative: "An orphaned asset row."),
        };

        var resolved = await DramaLocationsProjector.ProjectAsync(scenario, DramaFixtures.Setup(), new StubAssets(assets));

        Assert.Single(resolved.Locations);
        Assert.Equal("living-room", resolved.Locations[0].Id);
    }

    [Fact]
    public async Task ProjectAsync_KeepsAuthoredDramaOnlyLocations()
    {
        var scenario = Scenario(Location("loc-living", "Living", "node-living"));
        var assets = new[] { Node("node-living", "Living", dramaId: "living-room", narrative: "A room.") };
        var setup = DramaFixtures.Setup() with
        {
            Locations =
            [
                new LocationDefinition(
                    "hallway", "Hallway", null, 10m, ["living-room"], "The spine of the house.",
                    Surfaces: ["wall", "floor"], UndressLimit: "none", Facilities: [], Sound: "carries",
                    WalkIn: true, Opportunity: "brief", IsDramaOnly: true),
                DramaFixtures.Setup().Locations[0],
            ],
        };

        var resolved = await DramaLocationsProjector.ProjectAsync(scenario, setup, new StubAssets(assets));

        Assert.Equal(2, resolved.Locations.Count);
        Assert.Contains(resolved.Locations, location => location.Id == "hallway" && location.IsDramaOnly);
    }

    /// <summary>
    /// 2026-11-21: the resolved setup a session actually runs against must carry the place's OWNER, or the escalation's
    /// suitability ranking silently falls back to privacy. OPERATOR RULING B (2026-11-30): the owner is authored on the
    /// ASSET ROW like the six affordances - the authored setup no longer co-authors a place, so the projection is the
    /// only path an owner takes from the asset tree into the session.
    /// </summary>
    [Fact]
    public async Task ProjectAsync_CarriesThePlaceOwnerFromTheAssetRow()
    {
        var scenario = Scenario(
            Location("loc-guest", "Guest room", "node-guest"),
            Location("loc-living", "Living", "node-living"));
        var assets = new[]
        {
            Node("node-guest", "Guest room", dramaId: "guest-room", narrative: "Their room.",
                ownerRole: "husband-wife", undressLimit: "full", opportunity: "long"),
            Node("node-living", "Living", dramaId: "living-room", narrative: "A room.", ownerRole: "shared"),
        };

        var resolved = await DramaLocationsProjector.ProjectAsync(
            scenario,
            DramaFixtures.Setup(),
            new StubAssets(assets));

        Assert.Equal("husband-wife", resolved.Locations.Single(location => location.Id == "guest-room").OwnerRole);
        Assert.Equal("shared", resolved.Locations.Single(location => location.Id == "living-room").OwnerRole);
    }

    [Fact]
    public async Task ProjectAsync_DerivesPrivacyFromPathHintsWhenNoExplicitValue()
    {
        var scenario = Scenario(Location("loc-secret", "Secluded Room", "node-secret"));
        var assets = new[]
        {
            Node("node-secret", "Secluded Room", dramaId: "secret", narrative: "A private room.",
                hints: LocationPathHint.FullySecludedPrivate | LocationPathHint.SafeSecure, encounterRisk: 80),
        };

        var resolved = await DramaLocationsProjector.ProjectAsync(
            scenario,
            DramaFixtures.Setup(),
            new StubAssets(assets));

        Assert.Equal(90m, resolved.Locations[0].Privacy);
    }

    [Fact]
    public async Task ProjectAsync_FailsWhenAStartPresenceLocationIsGone()
    {
        var scenario = Scenario(Location("loc-living", "Living", "node-living"));
        var assets = new[] { Node("node-living", "Living", dramaId: "living-room", narrative: "A room.") };
        var setup = DramaFixtures.Setup() with
        {
            StartPresence = [new Presence("becky", "guest-room")],
        };

        var exception = await Assert.ThrowsAsync<DramaConfigurationException>(() =>
            DramaLocationsProjector.ProjectAsync(scenario, setup, new StubAssets(assets)));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("guest-room", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ProjectAsync_FailsWhenALinkedNodeHasNoProse()
    {
        var scenario = Scenario(Location("loc-living", "Living", "node-living"));
        var assets = new[] { Node("node-living", "Living", dramaId: "living-room", narrative: "") };

        var exception = await Assert.ThrowsAsync<DramaConfigurationException>(() =>
            DramaLocationsProjector.ProjectAsync(scenario, DramaFixtures.Setup(), new StubAssets(assets)));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("no narrative description", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ProjectAsync_FailsWhenTheScenarioHasNoLocations()
    {
        var setup = DramaFixtures.Setup() with { StartPresence = [] };

        var exception = await Assert.ThrowsAsync<DramaConfigurationException>(() =>
            DramaLocationsProjector.ProjectAsync(Scenario(), setup, new StubAssets([])));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("no Drama locations", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// OPERATOR RULING B (2026-11-30) reverses the S2-19 descendant gate: a sub-room of a linked place projects
    /// WITHOUT setup authoring. Authoring the place once in Location Studio is the only step - the pack's locations[]
    /// carries only drama-only places, and a descendant with authored affordances is a Drama place.
    /// </summary>
    [Fact]
    public async Task ProjectAsync_ProjectsASubRoomWithoutSetupAuthoring()
    {
        var scenario = Scenario(Location("loc-living", "Living", "node-living"));
        var assets = new[]
        {
            Node("node-living", "Living", dramaId: "living-room", narrative: "A room."),
            Node("node-pantry", "Pantry", parent: "node-living", dramaId: "pantry",
                narrative: "A shallow room off the kitchen."),
        };

        var resolved = await DramaLocationsProjector.ProjectAsync(
            scenario,
            DramaFixtures.Setup(),
            new StubAssets(assets));

        Assert.Equal(2, resolved.Locations.Count);
        var pantry = resolved.Locations.Single(location => location.Id == "pantry");
        Assert.Equal("wall", pantry.Surfaces[0]);
        Assert.Equal("none", pantry.UndressLimit);
        Assert.Equal("shared", pantry.OwnerRole);
    }

    /// <summary>
    /// OPERATOR RULING B (2026-11-30): the six affordances are REQUIRED on the asset row. A place missing one fails
    /// the projection by name - never a default - so the operator knows exactly which row to author in Location
    /// Studio before the next session can be created.
    /// </summary>
    [Fact]
    public async Task ProjectAsync_FailsWhenTheAssetAuthorsNoSurfaces()
    {
        var scenario = Scenario(Location("loc-living", "Living", "node-living"));
        var assets = new[]
        {
            Node("node-living", "Living", dramaId: "living-room", narrative: "A room.", surfacesJson: null),
        };

        var exception = await Assert.ThrowsAsync<DramaConfigurationException>(() =>
            DramaLocationsProjector.ProjectAsync(scenario, DramaFixtures.Setup(), new StubAssets(assets)));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("surfaces", exception.Message, StringComparison.Ordinal);
        Assert.Contains("node-living", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// OPERATOR RULING B (2026-11-30): the schedule's place check lives in the projection (the pack cannot see the
    /// asset tree). An activity that names a place the projected set does not contain fails session creation by name.
    /// </summary>
    [Fact]
    public async Task ProjectAsync_FailsWhenAnActivityNamesAnUnknownPlace()
    {
        var scenario = Scenario(Location("loc-living", "Living", "node-living"));
        var assets = new[] { Node("node-living", "Living", dramaId: "living-room", narrative: "A room.") };
        var setup = DramaFixtures.Setup() with
        {
            StartPresence = [],
            Activities = [new ActivityArena("drinks", "Drinks", "ballroom", 0, 60, ["wife"], ["social"], 1m)],
        };

        var exception = await Assert.ThrowsAsync<DramaConfigurationException>(() =>
            DramaLocationsProjector.ProjectAsync(scenario, setup, new StubAssets(assets)));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("drinks", exception.Message, StringComparison.Ordinal);
        Assert.Contains("ballroom", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void PrivacyFromPathHints_UsesTheDocumentedPrecedence()
    {
        Assert.Equal(90m, DramaLocationsProjector.PrivacyFromPathHints(LocationPathHint.FullySecludedPrivate));
        Assert.Equal(75m, DramaLocationsProjector.PrivacyFromPathHints(LocationPathHint.SafeSecure));
        Assert.Equal(65m, DramaLocationsProjector.PrivacyFromPathHints(LocationPathHint.CloseQuarters));
        Assert.Equal(50m, DramaLocationsProjector.PrivacyFromPathHints(LocationPathHint.AudibleNeighbours));
        Assert.Equal(35m, DramaLocationsProjector.PrivacyFromPathHints(LocationPathHint.OpenSightline));
        Assert.Equal(25m, DramaLocationsProjector.PrivacyFromPathHints(LocationPathHint.PublicRisk));
        Assert.Equal(50m, DramaLocationsProjector.PrivacyFromPathHints(null));
    }

    /// <summary>
    /// D-135 (2026-12-03): the place's garment hints ride on the asset row like the affordances. An authored mask
    /// projects to <see cref="LocationDefinition.GarmentHints"/>; an absent one stays null (documented absence).
    /// </summary>
    [Fact]
    public void Project_CarriesTheAssetGarmentHints_OntoThePlace()
    {
        var scenario = Scenario(
            Location("loc-tub", "Hot Tub", "node-tub"),
            Location("loc-living", "Living", "node-living"));
        var assets = new[]
        {
            Node("node-tub", "Hot Tub", dramaId: "hot-tub", sort: 0, scenarioLocationId: "loc-tub",
                garmentHints: "Swimwear"),
            Node("node-living", "Living", dramaId: "living-room", sort: 1, scenarioLocationId: "loc-living"),
        };

        var resolved = DramaLocationsProjector.Project(scenario, DramaFixtures.Setup(), assets);

        Assert.Equal(WardrobeGarmentHint.Swimwear,
            resolved.Locations.Single(place => place.Id == "hot-tub").GarmentHints);
        Assert.Null(resolved.Locations.Single(place => place.Id == "living-room").GarmentHints);
    }

    /// <summary>A hint the vocabulary does not know is a named projection failure, never a silently ignored value.</summary>
    [Fact]
    public void Project_WithAnUnknownGarmentHint_FailsByName()
    {
        var scenario = Scenario(Location("loc-tub", "Hot Tub", "node-tub"));
        var assets = new[]
        {
            Node("node-tub", "Hot Tub", dramaId: "hot-tub", sort: 0, scenarioLocationId: "loc-tub",
                garmentHints: "Beachwear"),
        };

        var error = Assert.Throws<DramaConfigurationException>(
            () => DramaLocationsProjector.Project(scenario, DramaFixtures.Setup(), assets));

        Assert.Contains("garment hints", error.Message, StringComparison.Ordinal);
        Assert.Contains("Beachwear", error.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-239 (2026-12-08): the room graph rides on the asset row like the affordances. The three columns project onto
    /// <see cref="LocationDefinition.CoverZones"/>/<see cref="LocationDefinition.Vantages"/>/
    /// <see cref="LocationDefinition.Sightlines"/>; the ids and vocabulary survive exactly.
    /// </summary>
    [Fact]
    public void Project_CarriesTheAuthoredRoomGraph_OntoThePlace()
    {
        var scenario = Scenario(Location("loc-game", "Game Room", "node-game"));
        var assets = new[]
        {
            Node("node-game", "Game Room", dramaId: "game-room", sort: 0, scenarioLocationId: "loc-game",
                coverJson: """[{"id":"game-room.card-table","label":"the card table","kind":"table","height":"waist","opacity":"opaque","fixed":"fixed","covers":["lap","seated-act"],"position":"by the window","note":"Thirty inches","maxCoveredParticipants":3,"discoverRisk":30}]""",
                vantagesJson: """[{"id":"game-room.card-chair","label":"the chair at the card table","kind":"chair","height":"seated","occupiedBy":["husband"],"facing":"the table","position":"the east wall"}]""",
                sightlinesJson: """[{"id":"game-room.card-chair->card-table","from":"game-room.card-chair","to":"game-room.card-table","blockedBy":["game-room.card-table"],"state":"partial","reveals":"faces and hands above the table; the lap hidden","note":"Seated eye at three feet"}]"""),
        };

        var resolved = DramaLocationsProjector.Project(scenario, DramaFixtures.Setup(), assets);
        var place = resolved.Locations.Single(location => location.Id == "game-room");

        var zone = Assert.Single(place.CoverZones!);
        Assert.Equal("game-room.card-table", zone.Id);
        Assert.Equal(["lap", "seated-act"], zone.Covers);
        var vantage = Assert.Single(place.Vantages!);
        Assert.Equal(["husband"], vantage.OccupiedBy);
        var sightline = Assert.Single(place.Sightlines!);
        Assert.Equal("partial", sightline.State);
        Assert.Equal(["game-room.card-table"], sightline.BlockedBy);
    }

    /// <summary>A half-authored graph (cover without vantages/sightlines) is a named projection failure, never a guess.</summary>
    [Fact]
    public void Project_WithHalfARoomGraph_FailsByName()
    {
        var scenario = Scenario(Location("loc-game", "Game Room", "node-game"));
        var assets = new[]
        {
            Node("node-game", "Game Room", dramaId: "game-room", sort: 0, scenarioLocationId: "loc-game",
                coverJson: """[{"id":"game-room.card-table","label":"the card table","kind":"table","height":"waist","opacity":"opaque","fixed":"fixed","covers":["lap"],"position":"by the window"}]"""),
        };

        var error = Assert.Throws<DramaConfigurationException>(
            () => DramaLocationsProjector.Project(scenario, DramaFixtures.Setup(), assets));

        Assert.Contains("three parts", error.Message, StringComparison.Ordinal);
    }

    /// <summary>D-263: the risk is carried onto the place with its authored reason.</summary>
    [Fact]
    public void Project_CarriesTheEncounterRisk_OntoThePlace()
    {
        var scenario = Scenario(Location("loc-den", "Den", "node-den"));
        var assets = new[]
        {
            Node("node-den", "Den", dramaId: "den", sort: 0, scenarioLocationId: "loc-den",
                privacy: 80, ownerRole: "other", encounterRisk: 20,
                riskNote: "his own room; she could be talking to him"),
        };

        var resolved = DramaLocationsProjector.Project(scenario, DramaFixtures.Setup(), assets);
        var place = resolved.Locations.Single(location => location.Id == "den");

        Assert.Equal(20m, place.EncounterRisk);
        Assert.Equal("his own room; she could be talking to him", place.RiskNote);
    }

    /// <summary>
    /// B-200: a graph serialized by the editor helper from the content rows, stored on the asset as the three columns,
    /// projects to the SAME LocationDefinition fields as the file-authored raw strings — the UI-authored row and the
    /// DbQuery-applier row are equivalent for the same data.
    /// </summary>
    [Fact]
    public void Project_AHelperSerializedGraph_ProjectsTheSamePlaceAsTheFileAuthoredStrings()
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "room-graph", "party.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var room = document.RootElement.GetProperty("rooms").EnumerateArray()
            .Single(candidate => candidate.GetProperty("dramaId").GetString() == "living-room");
        var coverText = room.GetProperty("cover").GetRawText();
        var vantagesText = room.GetProperty("vantages").GetRawText();
        var sightlinesText = room.GetProperty("sightlines").GetRawText();

        var readOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var cover = JsonSerializer.Deserialize<List<CoverZone>>(coverText, readOptions)!;
        var vantages = JsonSerializer.Deserialize<List<Vantage>>(vantagesText, readOptions)!;
        var sightlines = JsonSerializer.Deserialize<List<Sightline>>(sightlinesText, readOptions)!;

        Scenario BuildScenario() => Scenario(Location("loc-living", "Living and Dining Room", "node-living"));
        SceneAsset[] FileAuthored() =>
        [
            Node("node-living", "Living and Dining Room", dramaId: "living-room", sort: 0,
                scenarioLocationId: "loc-living", privacy: 90, encounterRisk: 30,
                riskNote: "the party is in the front room",
                coverJson: coverText, vantagesJson: vantagesText, sightlinesJson: sightlinesText),
        ];
        SceneAsset[] HelperAuthored() =>
        [
            Node("node-living", "Living and Dining Room", dramaId: "living-room", sort: 0,
                scenarioLocationId: "loc-living", privacy: 90, encounterRisk: 30,
                riskNote: "the party is in the front room",
                coverJson: DramaRoomGraphEditing.Serialize(cover),
                vantagesJson: DramaRoomGraphEditing.Serialize(vantages),
                sightlinesJson: DramaRoomGraphEditing.Serialize(sightlines)),
        ];

        var fromFile = DramaLocationsProjector.Project(
            BuildScenario(), DramaFixtures.Setup(), FileAuthored()).Locations.Single(p => p.Id == "living-room");
        var fromHelper = DramaLocationsProjector.Project(
            BuildScenario(), DramaFixtures.Setup(), HelperAuthored()).Locations.Single(p => p.Id == "living-room");

        // Compare the projected parts by their canonical serialization: record equality would compare the parsed
        // lists by reference, and the equivalence that matters is the stored data, field for field.
        Assert.Equal(
            JsonSerializer.Serialize(fromFile.CoverZones, DramaJson.Options),
            JsonSerializer.Serialize(fromHelper.CoverZones, DramaJson.Options));
        Assert.Equal(
            JsonSerializer.Serialize(fromFile.Vantages, DramaJson.Options),
            JsonSerializer.Serialize(fromHelper.Vantages, DramaJson.Options));
        Assert.Equal(
            JsonSerializer.Serialize(fromFile.Sightlines, DramaJson.Options),
            JsonSerializer.Serialize(fromHelper.Sightlines, DramaJson.Options));
        Assert.Equal(fromFile.EncounterRisk, fromHelper.EncounterRisk);
        Assert.Equal(fromFile.RiskNote, fromHelper.RiskNote);
    }

    /// <summary>A private place that authors no risk is a named projection failure â€” never ranked as harmless.</summary>
    [Fact]
    public void Project_WithAPrivatePlaceAndNoEncounterRisk_FailsByName()
    {
        var scenario = Scenario(Location("loc-den", "Den", "node-den"));
        var assets = new[]
        {
            Node("node-den", "Den", dramaId: "den", sort: 0, scenarioLocationId: "loc-den",
                privacy: 80, ownerRole: "other"),
        };

        var error = Assert.Throws<DramaConfigurationException>(
            () => DramaLocationsProjector.Project(scenario, DramaFixtures.Setup(), assets));

        Assert.Contains("encounterRisk", error.Message, StringComparison.Ordinal);
    }

    private static Scenario Scenario(params DreamGenClone.Web.Domain.Scenarios.Location[] locations) => new()
    {
        Id = "party",
        Name = "The Party",
        Locations = locations.ToList(),
    };

    private static DreamGenClone.Web.Domain.Scenarios.Location Location(
        string id,
        string name,
        string nodeId) => new()
    {
        Id = id,
        Name = name,
        LocationNodeId = nodeId,
    };

    private static SceneAsset Node(
        string id,
        string name,
        string? parent = null,
        string? dramaId = null,
        int sort = 0,
        string? narrative = "A place.",
        string? voyeur = null,
        string? scenarioLocationId = null,
        int? privacy = null,
        LocationPathHint? hints = null,
        // OPERATOR RULING B (2026-11-30): the six affordances + the owner role are part of the asset row. The defaults
        // are a generic public place; a test that cares about a specific value passes it explicitly, and the
        // missing-affordance failures are pinned by their own tests below.
        string? surfacesJson = "[\"wall\", \"floor\"]",
        string? undressLimit = "none",
        string? facilitiesJson = "[]",
        string? sound = "carries",
        bool? walkIn = true,
        string? opportunity = "brief",
        string? ownerRole = "shared",
        string? garmentHints = null,
        // D-239 (2026-12-08): the authored room graph (cover zones, vantages, sightlines). All three or none.
        string? coverJson = null,
        string? vantagesJson = null,
        string? sightlinesJson = null,
        // D-263 (2026-12-08): the encounter risk (the cost of the pair being found here). Required for a private place.
        int? encounterRisk = null,
        string? riskNote = null) => new()
    {
        Id = id,
        Name = name,
        Type = SceneAssetType.Location,
        ParentAssetId = parent,
        ScenarioId = "party",
        ScenarioLocationId = scenarioLocationId,
        DramaInclude = true,
        DramaLocationId = dramaId,
        DramaPrivacy = privacy,
        DramaAdjacentJson = null,
        DramaSurfacesJson = surfacesJson,
        DramaUndressLimit = undressLimit,
        DramaFacilitiesJson = facilitiesJson,
        DramaSound = sound,
        DramaWalkIn = walkIn,
        DramaOpportunity = opportunity,
        DramaOwnerRole = ownerRole,
        DramaGarmentHints = garmentHints,
        DramaCoverJson = coverJson,
        DramaVantagesJson = vantagesJson,
        DramaSightlinesJson = sightlinesJson,
        DramaEncounterRisk = encounterRisk,
        DramaRiskNote = riskNote,
        LocationNodeKind = parent is null ? LocationNodeKind.Location : LocationNodeKind.SubSpace,
        NarrativeDescription = narrative,
        VoyeurNarrativeDescription = voyeur,
        PathHints = hints,
        SortOrder = sort,
    };

    private sealed class StubAssets(IReadOnlyList<SceneAsset> assets) : ISceneAssetService
    {
        public Task<SceneAsset?> GetAssetAsync(string assetId, CancellationToken cancellationToken = default)
            => Task.FromResult(assets.FirstOrDefault(asset => asset.Id == assetId));

        public Task<IReadOnlyList<SceneAsset>> ListAssetsAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(assets);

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
