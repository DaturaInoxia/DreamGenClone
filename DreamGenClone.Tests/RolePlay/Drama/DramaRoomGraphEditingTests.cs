using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Web.Application.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama;

/// <summary>
/// B-200: the editor helper — parse/serialize round-trips, the canonical stored-JSON shape pinned against the raw
/// <c>party.json</c> arrays the DbQuery applier wrote, and the shared room-graph rule set refusing every invalid input
/// by name (partial graph, unknown vocabulary, dangling references, duplicates, empty Covers, missing capacity).
/// </summary>
public sealed class DramaRoomGraphEditingTests
{
    private static readonly JsonSerializerOptions ReadOptions = new() { PropertyNameCaseInsensitive = true };

    private static readonly CoverZone ValidZone = new(
        "room.table", "the table", "table", "waist", "opaque", "fixed", ["lap"], "by the window", null, 3, 25m);

    private static readonly Vantage ValidVantage = new(
        "room.chair", "the chair", "chair", "seated", ["husband"], "the table", "east", null);

    private static readonly Sightline ValidSightline = new(
        "room.line", "room.chair", "room.table", ["room.table"], "partial", "faces above the table", null);

    [Fact]
    public void Parse_NullOrBlank_StaysNull_NotAnEmptyList()
    {
        Assert.True(DramaRoomGraphEditing.Parse<CoverZone>(null, "cover zones", out var values, out var error));
        Assert.Null(values);
        Assert.Null(error);

        Assert.True(DramaRoomGraphEditing.Parse<CoverZone>("", "cover zones", out values, out error));
        Assert.Null(values);
        Assert.Null(error);
    }

    [Fact]
    public void Parse_AStoredEmptyArray_IsARealAuthoredValue()
    {
        Assert.True(DramaRoomGraphEditing.Parse<CoverZone>("[]", "cover zones", out var values, out var error));
        Assert.NotNull(values);
        Assert.Empty(values!);
        Assert.Null(error);
    }

    [Fact]
    public void Serialize_Null_StaysNull_AndAnEmptyList_IsTheStoredEmptyArray()
    {
        Assert.Null(DramaRoomGraphEditing.Serialize<CoverZone>(null));
        Assert.Equal("[]", DramaRoomGraphEditing.Serialize<CoverZone>([]));
    }

    [Fact]
    public void AList_RoundTrips_ToTheSameStoredJson()
    {
        var zones = new List<CoverZone> { ValidZone, ValidZone with { Id = "room.sofa", Label = "the sofa" } };
        var json = DramaRoomGraphEditing.Serialize(zones);
        Assert.NotNull(json);

        Assert.True(DramaRoomGraphEditing.Parse<CoverZone>(json!, "cover zones", out var parsed, out var error));
        Assert.Null(error);
        Assert.NotNull(parsed);
        Assert.Equal(json, DramaRoomGraphEditing.Serialize(parsed));
        Assert.Equal(zones.Count, parsed!.Count);
        for (var i = 0; i < zones.Count; i++)
        {
            Assert.Equal(zones[i].Id, parsed[i].Id);
            Assert.Equal(zones[i].Label, parsed[i].Label);
            Assert.Equal(zones[i].Covers, parsed[i].Covers);
            Assert.Equal(zones[i].MaxCoveredParticipants, parsed[i].MaxCoveredParticipants);
        }
    }

    /// <summary>
    /// The canonical shape: serializing the party.json cover/vantages/sightlines arrays through the helper reproduces
    /// the exact text the DbQuery applier wrote for the same data (compact camelCase, the same escaping), so a
    /// UI-authored row and a file-applied row are byte-comparable. The applier's own options are the reference; the
    /// file's raw text may carry authoring-tool escapes (e.g. <c>\u003e</c>) that the applier's serializer never wrote.
    /// </summary>
    [Fact]
    public void TheHelper_MatchesTheApplierSerialization_ForEveryPartyArray()
    {
        var applierOptions = new JsonSerializerOptions
        {
            WriteIndented = false,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        };

        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "room-graph", "party.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var rooms = document.RootElement.GetProperty("rooms");
        Assert.Equal(13, rooms.GetArrayLength());

        foreach (var room in rooms.EnumerateArray())
        {
            var cover = JsonSerializer.Deserialize<List<CoverZone>>(room.GetProperty("cover").GetRawText(), ReadOptions)!;
            Assert.Equal(
                JsonSerializer.Serialize(cover, applierOptions),
                DramaRoomGraphEditing.Serialize(cover));

            var vantages = JsonSerializer.Deserialize<List<Vantage>>(room.GetProperty("vantages").GetRawText(), ReadOptions)!;
            Assert.Equal(
                JsonSerializer.Serialize(vantages, applierOptions),
                DramaRoomGraphEditing.Serialize(vantages));

            var sightlines = JsonSerializer.Deserialize<List<Sightline>>(room.GetProperty("sightlines").GetRawText(), ReadOptions)!;
            Assert.Equal(
                JsonSerializer.Serialize(sightlines, applierOptions),
                DramaRoomGraphEditing.Serialize(sightlines));
        }
    }

    [Fact]
    public void Parse_MalformedJson_NamesTheField_AndNeverReturnsAnEmptyList()
    {
        Assert.False(DramaRoomGraphEditing.Parse<CoverZone>("{not json", "cover zones", out var values, out var error));
        Assert.Null(values);
        Assert.NotNull(error);
        Assert.Contains("cover zones", error!, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_ACompleteGraph_Passes()
    {
        DramaRoomGraphEditing.Validate(
            "room", [ValidZone], [ValidVantage], [ValidSightline], Invalid);
    }

    [Fact]
    public void Validate_APartialGraph_IsRefusedByName()
    {
        var error = Assert.Throws<DramaConfigurationException>(() =>
            DramaRoomGraphEditing.Validate("room", [ValidZone], null, null, Invalid));
        Assert.Contains("three parts", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_AnUnknownVocabularyValue_IsRefusedByName()
    {
        var error = Assert.Throws<DramaConfigurationException>(() =>
            DramaRoomGraphEditing.Validate(
                "room",
                [ValidZone with { Height = "knee" }],
                [ValidVantage],
                [ValidSightline],
                Invalid));
        Assert.Contains("coverZones[0].height", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("nowhere", "room.table")]   // dangling From
    [InlineData("room.chair", "nowhere")]   // dangling To
    public void Validate_ADanglingSightlineEndpoint_IsRefusedByName(string from, string to)
    {
        var error = Assert.Throws<DramaConfigurationException>(() =>
            DramaRoomGraphEditing.Validate(
                "room", [ValidZone], [ValidVantage], [ValidSightline with { From = from, To = to }], Invalid));
        Assert.Contains("room.sightlines[0]", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_BlockedByNamingAVantage_IsRefusedByName()
    {
        var error = Assert.Throws<DramaConfigurationException>(() =>
            DramaRoomGraphEditing.Validate(
                "room",
                [ValidZone],
                [ValidVantage],
                [ValidSightline with { BlockedBy = ["room.chair"] }],
                Invalid));
        Assert.Contains("blockedBy[0]", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_DuplicateIdAcrossCoverAndVantage_IsRefusedByName()
    {
        var error = Assert.Throws<DramaConfigurationException>(() =>
            DramaRoomGraphEditing.Validate(
                "room",
                [ValidZone],
                [ValidVantage with { Id = "room.table" }],
                [ValidSightline],
                Invalid));
        Assert.Contains("already used by another cover zone or vantage", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_DuplicateSightlinePair_IsRefusedByName()
    {
        var error = Assert.Throws<DramaConfigurationException>(() =>
            DramaRoomGraphEditing.Validate(
                "room",
                [ValidZone],
                [ValidVantage],
                [ValidSightline, ValidSightline with { Id = "room.line-2" }],
                Invalid));
        Assert.Contains("one row per pair", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_EmptyCovers_IsRefusedByName()
    {
        var error = Assert.Throws<DramaConfigurationException>(() =>
            DramaRoomGraphEditing.Validate(
                "room", [ValidZone with { Covers = [] }], [ValidVantage], [ValidSightline], Invalid));
        Assert.Contains("covers", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(null)]
    public void Validate_AMissingOrNonPositiveCapacity_IsRefusedByName(int? capacity)
    {
        var error = Assert.Throws<DramaConfigurationException>(() =>
            DramaRoomGraphEditing.Validate(
                "room", [ValidZone with { MaxCoveredParticipants = capacity }], [ValidVantage], [ValidSightline], Invalid));
        Assert.Contains("maxCoveredParticipants", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_ANullOccupiedByOrBlockedBy_IsRefusedByName()
    {
        // The records are non-nullable lists, so a null part arrives through the validator's own contract: an authored
        // graph whose vantage omits the list. The helper passes lists through; the validator names the missing part.
        var error = Assert.Throws<DramaConfigurationException>(() =>
            DramaRoomGraphEditing.Validate(
                "room",
                [ValidZone],
                [ValidVantage],
                [ValidSightline with { BlockedBy = null! }],
                Invalid));
        Assert.Contains("blockedBy", error.Message, StringComparison.Ordinal);
    }

    private static DramaConfigurationException Invalid(string field, string reason)
        => new("DRAMA-CFG-002", $"room graph: {field} {reason}");
}