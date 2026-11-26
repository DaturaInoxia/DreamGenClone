using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

namespace DreamGenClone.Tests.RolePlay.Drama.Migration;

/// <summary>
/// The <c>ScenarioSetup</c> converter carries the scenario row's authored OPENING into the catalog (the prologue must
/// establish the authored situation, not invent one). These tests pin the carry-through and the fail-fast cases: a row
/// with two openings and no selection rule, an opening without text, and a row with no opening are named
/// <c>DRAMA-CFG-002</c> failures, never a silent pick.
/// </summary>
public sealed class ScenarioSetupConverterTests
{
    private const string ScenarioId = ScenarioSetupConverter.ScenarioId;
    private const string OpeningId = "991d04ca-94f1-4c96-8c70-d82f8da04e80";
    private const string SecondOpeningId = "b00735c2-1c7d-4f7d-b86b-1be64d1f47bc";

    // The two Party places whose prose the scenario row authors (the other seven carry their prose on the spec).
    private const string DenLocationId = "92ae907b-2411-436f-ae99-7637dfefe4ec";
    private const string BunkiesLocationId = "f3d6db69-2ee8-4cf3-938d-f0684e146029";
    private const string DenDescription = "A ground-floor den off the back hall, made up as the other man's overnight room.";
    private const string BunkiesDescription = "Three small sleeping cabins in a row along the tree line behind the house.";

    private const string OpeningText =
        "The husband and wife have just arrived at the party house. They are in the upstairs guest room putting their "
        + "things away. It is still early; the party has not started yet.";
    private const string Guidance =
        "Introduce the characters and the situation; state the marriage as it currently is.";

    [Fact]
    public async Task Convert_SingleOpening_CarriesItsTitleTextLocationAndGuidance()
    {
        await using var db = await MigrationTestDb.CreateAsync();
        await InsertScenarioAsync(db, Payload(
            openings: [new OpeningSpec(OpeningId, "Arrival", OpeningText, "legacy-guest-room")]));

        var setup = await ConvertAsync(db);

        Assert.Equal("Arrival", setup.OpeningTitle);
        // STEP 1 - THE PARTY AS CONCURRENT ARENAS (2026-11-23): the Party's opening TEXT is the spec's authored override
        // (the doorstep), not the legacy row's (upstairs in the guest room) — that sentence is the situation the measured
        // default night could not leave. The title and the row's own location are still carried verbatim.
        Assert.NotEqual(OpeningText, setup.OpeningText);
        Assert.Contains("in the hall", setup.OpeningText!, StringComparison.Ordinal);
        Assert.Equal("legacy-guest-room", setup.OpeningLocationId);
        Assert.Equal(Guidance, setup.OpeningGuidanceText);

        // OPERATOR CORRECTION (2026-11-24): the Party casts ONE other man (Theo/char.party-other2 is gone): 7 cast
        // members, all principals scenario characters.
        Assert.Equal(7, setup.Cast.Count);
        Assert.NotNull(setup.Premise);

        // A5-02: the standing setting anchor is authored, not derived from the opening. It keeps the prologue's
        // "party has just begun" situation in every later render prompt. STEP 1: it no longer says "upstairs in the guest
        // room" — that one sentence was the stranded setting, and the anchor now names the party's rooms instead.
        Assert.Equal(ScenarioSetupConverter.PartySettingAnchor, setup.SettingAnchor);
        Assert.Equal(
            "The party has just begun; guests are arriving; Ken and Becky have just got there with their bags and are "
            + "staying the night. The party is going on in the living room, and the garden, the kitchen, the game room and "
            + "the hot tub are all part of it.",
            setup.SettingAnchor);

        // STEP 1: the schedule travels with the setup, in declaration order. D-053 (2026-11-25) added the dead hours
        // (02:00-06:00) and breakfast (07:00-09:00), so the programme is eight concurrent activities, not six.
        var activities = Assert.IsAssignableFrom<IReadOnlyList<ActivityArena>>(setup.Activities);
        Assert.Equal(
            new[] { "drinks", "terrace", "buffet", "cards", "hot-tub", "turn-in", "late-night", "breakfast" },
            activities.Select(activity => activity.Id).ToArray());
        Assert.Equal(1290, activities.Single(activity => activity.Id == "cards").OpenMinute);
        Assert.Equal(120, activities.Single(activity => activity.Id == "late-night").OpenMinute);
        Assert.Equal(360, activities.Single(activity => activity.Id == "late-night").CloseMinute);
        Assert.Equal(420, activities.Single(activity => activity.Id == "breakfast").OpenMinute);
        Assert.Equal(540, activities.Single(activity => activity.Id == "breakfast").CloseMinute);

        // S2 (SCENE-FRAMING DESIGN E.1(a)): every place carries its six authored affordances. A spec-authored place.
        Assert.Equal(9, setup.Locations.Count);
        var guestRoom = setup.Locations.Single(location => location.Id == "guest-room");
        Assert.Equal(["bed", "wall", "floor", "seat"], guestRoom.Surfaces);
        Assert.Equal("full", guestRoom.UndressLimit);
        Assert.Equal(["mirror", "lock"], guestRoom.Facilities);
        Assert.Equal("muffled", guestRoom.Sound);
        Assert.True(guestRoom.WalkIn);
        Assert.Equal("long", guestRoom.Opportunity);

        // The row-authored places keep the row's own label and prose AND carry the spec's six affordances: updating the
        // row shape for S2 must not turn the Den and the Bunkies into description-less places.
        var den = setup.Locations.Single(location => location.Id == "den");
        Assert.Equal(DenLocationId, den.LegacyLocationId);
        Assert.Equal("The Den — Other Man's Overnight Room", den.Label);
        Assert.Equal(DenDescription, den.Description);
        Assert.Equal(["bed", "seat", "floor", "wall"], den.Surfaces);
        Assert.Equal("full", den.UndressLimit);
        Assert.Equal(["lock"], den.Facilities);
        Assert.Equal("muffled", den.Sound);
        Assert.True(den.WalkIn);
        Assert.Equal("long", den.Opportunity);

        var bunkies = setup.Locations.Single(location => location.Id == "bunkies");
        Assert.Equal(BunkiesLocationId, bunkies.LegacyLocationId);
        Assert.Equal("Bunkie's — Tiny Cabins on the Property", bunkies.Label);
        Assert.Equal(BunkiesDescription, bunkies.Description);
        Assert.Equal(["bed", "floor", "wall", "bench"], bunkies.Surfaces);
        Assert.Equal("full", bunkies.UndressLimit);
        Assert.Equal(["lock"], bunkies.Facilities);
        Assert.Equal("muffled", bunkies.Sound);
        Assert.True(bunkies.WalkIn);
        Assert.Equal("long", bunkies.Opportunity);

        // S2 (SCENE-FRAMING DESIGN E.1(b)): the environment declarations travel with the setup, in declaration order
        // (first match wins), and the always-matching default is the LAST one.
        Assert.Collection(
            setup.Environments ?? [],
            // D-053 (2026-11-26): the morning environment, declared FIRST so "everyone is up" wins over "everyone is asleep"
            // once the clock passes 720 (07:00). Measured defect: a real night's closing beat at 07:16 was framed as
            // "the house is asleep" while its page had the whole house up in the kitchen.
            environment =>
            {
                Assert.Equal("morning", environment.Id);
                Assert.Equal("The morning after", environment.Label);
                Assert.Equal("low", environment.Traffic);
                Assert.Equal("relaxed", environment.Discretion);
                Assert.Equal("brief", environment.Opportunity);
                Assert.Equal("world.clock.minute >= 720", environment.When);
                Assert.Equal(
                    "Everyone is up, the party is over, and the house is being put back together in daylight.",
                    environment.Description);
            },
            environment =>
            {
                Assert.Equal("house-asleep", environment.Id);
                Assert.Equal("The house is asleep", environment.Label);
                Assert.Equal("none", environment.Traffic);
                Assert.Equal("critical", environment.Discretion);
                Assert.Equal("open", environment.Opportunity);
                Assert.Equal("world.clock.minute >= 480", environment.When);
                Assert.Equal(
                    "The last guest has gone and the house has settled; the dead hours, when nobody is coming down the hall.",
                    environment.Description);
            },
            environment =>
            {
                Assert.Equal("party-winding-down", environment.Id);
                Assert.Equal("The party is thinning out", environment.Label);
                Assert.Equal("low", environment.Traffic);
                Assert.Equal("critical", environment.Discretion);
                Assert.Equal("long", environment.Opportunity);
                Assert.Equal("world.clock.minute >= 300", environment.When);
                Assert.Equal(
                    "Half the guests have gone, the music is lower, and the rooms the party is not using are dark and empty.",
                    environment.Description);
            },
            environment =>
            {
                Assert.Equal("party", environment.Id);
                Assert.Equal("The party", environment.Label);
                Assert.Equal("high", environment.Traffic);
                Assert.Equal("critical", environment.Discretion);
                Assert.Equal("long", environment.Opportunity);
                Assert.Equal("true", environment.When);
                Assert.Equal(
                    "The party at its height: guests in every room, every door on the ground floor a way through.",
                    environment.Description);
            });

        Assert.Equal("party", setup.DefaultEnvironmentId);
        Assert.Equal(setup.Environments![^1].Id, setup.DefaultEnvironmentId);
    }

    [Fact]
    public async Task Convert_TwoOpeningsWithNoSelectionRule_FailsWithTheNamedCodeListingBothIds()
    {
        await using var db = await MigrationTestDb.CreateAsync();
        await InsertScenarioAsync(db, Payload(
            openings:
            [
                new OpeningSpec(OpeningId, "Arrival", OpeningText, null),
                new OpeningSpec(SecondOpeningId, "Later", "Another opening.", null),
            ]));

        var exception = await Assert.ThrowsAsync<DramaConfigurationException>(() => ConvertAsync(db));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains(ScenarioId, exception.Message, StringComparison.Ordinal);
        Assert.Contains(OpeningId, exception.Message, StringComparison.Ordinal);
        Assert.Contains(SecondOpeningId, exception.Message, StringComparison.Ordinal);
        Assert.Contains("will not pick one silently", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Convert_OpeningWithoutText_FailsWithTheNamedCode()
    {
        await using var db = await MigrationTestDb.CreateAsync();
        await InsertScenarioAsync(db, Payload(
            openings: [new OpeningSpec(OpeningId, "Arrival", OpeningText: "", LocationId: null)]));

        var exception = await Assert.ThrowsAsync<DramaConfigurationException>(() => ConvertAsync(db));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains(ScenarioId, exception.Message, StringComparison.Ordinal);
        Assert.Contains(OpeningId, exception.Message, StringComparison.Ordinal);
        Assert.Contains("no text", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Convert_RowWithNoOpening_FailsWithTheNamedCode()
    {
        await using var db = await MigrationTestDb.CreateAsync();
        await InsertScenarioAsync(db, Payload(openings: []));

        var exception = await Assert.ThrowsAsync<DramaConfigurationException>(() => ConvertAsync(db));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains(ScenarioId, exception.Message, StringComparison.Ordinal);
        Assert.Contains("no opening", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Convert_Campground_DerivesCastLocationsAndPremiseFromItsOwnRow()
    {
        const string campgroundId = ScenarioSetupConverter.CampgroundScenarioId;
        const string beckyId = "f58f959a-8050-4388-a219-99d2df3446a1";
        const string kenId = "55ed2a0a-e77e-4d5c-aed1-e5aea5d75345";
        const string deanId = "faee1ec0-1cf3-459e-97d2-ad59717c41ba";
        const string trailerId = "c93ac681-3530-4216-a5de-f04546cb5a28";

        await using var db = await MigrationTestDb.CreateAsync();
        await InsertScenarioAsync(db, campgroundId, "Campground Intimacy", JsonSerializer.Serialize(new
        {
            Id = campgroundId,
            Name = "Campground Intimacy",
            OpeningGuidanceText = "Introduce the characters and the camping season.",
            Characters = new object[]
            {
                new { Id = beckyId, Name = "Becky", Role = "Wife", TemplateId = "de351eb3-69d3-421a-a762-79ae8ee183ed" },
                new { Id = kenId, Name = "Ken", Role = "Husband", TemplateId = "51923303-fe6a-4e65-a657-bfa1b5995f71" },
                new { Id = deanId, Name = "Dean", Role = "OtherMan", TemplateId = "a4894571-2513-4063-9e16-ef8c4f8134ed" },
            },
            Locations = new object[]
            {
                new { Id = trailerId, Name = "Husband and Wife Trailer", Description = "A single-wide trailer with thin walls and a rattling window unit." },
                new { Id = "474f618a-b2b5-4d03-9adc-086fb87b9221", Name = "Hiking Trails", Description = "A rest shelter in the trees." },
                new { Id = "5d7e2ecb-c6d3-4e07-84e7-ef9871973e53", Name = "The Other Man's Trailer", Description = "A trailer across the grass." },
                new { Id = "0009064f-4678-47e3-be9c-57354398685f", Name = "Bathroom", Description = "An old bathhouse." },
                new { Id = "47a84ff1-1dc9-460e-a536-114afb0eac74", Name = "Shower Building", Description = "A concrete-block shower block." },
                new { Id = "f62ef93dba6b7d550f80cb50af99691a", Name = "The Beach", Description = "A crescent of pale sand." },
                new { Id = "f2895a25a3d890d6cb03381a3908385b", Name = "Maintenance Shed", Description = "A weathered gray shed." },
                new { Id = "d17ebfb57bffa2233b91b0403331a367", Name = "Communal Fire Pit", Description = "A stone fire ring among log benches." },
                new { Id = "839dfcb797c0f798776df658dd77f088", Name = "Activity Area", Description = "An open mown lawn with a volleyball net." },
            },
            Openings = new[]
            {
                new { Id = "b2c8d1e5-9a3f-4e7c-b1d4-8f6a2c0e9d3b", Title = (string?)null, Text = "Mid-summer heat blankets the campground.", LocationId = (string?)null },
            },
            Plot = new
            {
                Title = "Campground Intimacy",
                Description = "Residents of a semi-permanent trailer park community.",
                Goals = new[] { "Exploring new sexual experiences" },
                Conflicts = new[] { "Being loyal and unsatisfied or unfaithful and fully satisfied." },
            },
            Setting = new
            {
                WorldDescription = "A quiet, semi-permanent trailer park community in the peak of mid-summer.",
                TimeFrame = "Mid-summer, a stay of at least two weeks.",
                WorldRules = new[] { "Actions must remain plausible for line-of-sight." },
            },
        }));

        await using var connection = db.OpenConnection();
        await connection.OpenAsync();
        var entries = await ScenarioSetupConverter.ConvertAsync(
            connection,
            [campgroundId],
            CancellationToken.None);
        var entry = Assert.Single(entries);
        Assert.Equal("Scenario:" + campgroundId, entry.Scope);
        var setup = Assert.IsType<ScenarioSetup>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));

        Assert.Equal("timeframe.campground", setup.TimeframeId);
        Assert.Equal(5, setup.Cast.Count);
        Assert.Equal("Ken", setup.Cast.Single(member => member.AgentId == kenId).DisplayName);
        Assert.Equal("husband", setup.Cast.Single(member => member.AgentId == kenId).Role);
        Assert.Contains(setup.Cast, member => member.DisplayName == "Marnie" && member.Role == "background");
        Assert.Contains(setup.Cast, member => member.DisplayName == "Ron" && member.Role == "background");

        Assert.Equal(9, setup.Locations.Count);
        var trailer = setup.Locations.Single(location => location.Id == "trailer-home");
        Assert.Equal("Husband and Wife Trailer", trailer.Label);
        Assert.Equal("A single-wide trailer with thin walls and a rattling window unit.", trailer.Description);
        Assert.Equal(trailerId, trailer.LegacyLocationId);

        Assert.Equal("trailer-home", setup.StartPresence.Single(presence => presence.AgentId == beckyId).LocationId);
        Assert.Equal("trailer-other", setup.StartPresence.Single(presence => presence.AgentId == deanId).LocationId);

        Assert.Equal("Mid-summer heat blankets the campground.", setup.OpeningText);
        Assert.Null(setup.OpeningLocationId);

        // A5-02: the Campground's anchor is its own authored setting, not the Party's copied across.
        Assert.Equal(ScenarioSetupConverter.CampgroundSettingAnchor, setup.SettingAnchor);
        Assert.NotEqual(ScenarioSetupConverter.PartySettingAnchor, setup.SettingAnchor);
        Assert.Contains("trailer", setup.SettingAnchor, StringComparison.OrdinalIgnoreCase);

        Assert.NotNull(setup.Premise);
        Assert.Equal("Residents of a semi-permanent trailer park community.", setup.Premise!.Plot);
        Assert.Contains("Rules of the place", setup.Premise.World, StringComparison.Ordinal);
        Assert.Equal("Mid-summer, a stay of at least two weeks.", setup.Premise.TimeFrame);

        var couple = Assert.Single(setup.Couples);
        Assert.Equal("deadBedroom", couple.Stated!.Type);
        Assert.Equal(12m, couple.Stated.Frequency);
    }

    private sealed record OpeningSpec(string Id, string Title, string? OpeningText, string? LocationId);

    private static string Payload(IReadOnlyList<OpeningSpec> openings)
        => JsonSerializer.Serialize(new
        {
            Id = ScenarioId,
            Name = "The Party",
            OpeningGuidanceText = Guidance,
            DefaultStartingLocationId = "f396764c-4584-4612-b6e5-918a4196054a",
            Characters = new object[]
            {
                new { Id = "4a3e7417-119a-4a86-a1b0-2284f9032d0b", Name = "Becky", Role = "Wife", TemplateId = "de351eb3-69d3-421a-a762-79ae8ee183ed" },
                new { Id = "a9e0782a-137e-4016-8e9c-d99fdc16a94e", Name = "Dean", Role = "OtherMan", TemplateId = "a4894571-2513-4063-9e16-ef8c4f8134ed" },
                new { Id = "e5043e83-e414-4ced-9f79-239623df0ab3", Name = "Ken", Role = "Husband", TemplateId = "51923303-fe6a-4e65-a657-bfa1b5995f71" },
            },
            // S2 (SCENE-FRAMING DESIGN E.1(a)): the setup now names the two Party places whose prose comes from the row,
            // so the row must author them exactly as the dev database does. The other seven places carry spec prose.
            Locations = new object[]
            {
                new { Id = DenLocationId, Name = "The Den — Other Man's Overnight Room", Description = DenDescription },
                new { Id = BunkiesLocationId, Name = "Bunkie's — Tiny Cabins on the Property", Description = BunkiesDescription },
            },
            Openings = openings.Select(opening => new
            {
                opening.Id,
                opening.Title,
                Text = opening.OpeningText,
                opening.LocationId,
            }).ToArray(),
        });

    private static async Task InsertScenarioAsync(MigrationTestDb db, string payloadJson)
        => await InsertScenarioAsync(db, ScenarioId, "The Party", payloadJson);

    private static async Task InsertScenarioAsync(MigrationTestDb db, string scenarioId, string name, string payloadJson)
    {
        await using var connection = db.OpenConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "INSERT INTO Scenarios (Id, Name, PayloadJson, UpdatedUtc) VALUES ($id, $name, $payload, $now);";
        command.Parameters.AddWithValue("$id", scenarioId);
        command.Parameters.AddWithValue("$name", name);
        command.Parameters.AddWithValue("$payload", payloadJson);
        command.Parameters.AddWithValue("$now", "2026-11-07T00:00:00Z");
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<ScenarioSetup> ConvertAsync(MigrationTestDb db)
    {
        await using var connection = db.OpenConnection();
        await connection.OpenAsync();
        var entries = await ScenarioSetupConverter.ConvertAsync(
            connection,
            [ScenarioSetupConverter.ScenarioId],
            CancellationToken.None);
        var entry = Assert.Single(entries);
        return Assert.IsType<ScenarioSetup>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
