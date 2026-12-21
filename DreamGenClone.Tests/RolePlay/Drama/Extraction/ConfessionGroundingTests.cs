using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Extraction;

/// <summary>
/// 2026-11-21, defect 3(b): a confession is grounded in the committed encounter. The measured night's confession said
/// "On this table" while the encounter was in the guest room. The boundary now stamps <c>scene-open</c> with the place
/// (<c>loc</c>), and a confession whose evidence names a different place is refused.
/// </summary>
public sealed class ConfessionGroundingTests
{
    private static readonly IReadOnlyList<LocationDefinition> Locations =
    [
        new("guest-room", "Guest room", null, 75m, ["hallway"], "Their room.", OwnerRole: "husband-wife"),
        new("hallway", "Hallway", null, 10m, ["guest-room"], "The hall.", OwnerRole: "shared"),
        new("den", "The Den", null, 80m, ["hallway"], "His room.", OwnerRole: "other"),
    ];

    /// <summary>The boundary writes the recorded place into the opening fact.</summary>
    [Fact]
    public void SceneOpen_CarriesTheRecordedPlace()
    {
        var stepFacts = new List<Fact>
        {
            new(
                "f1",
                "intimacy-step",
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = "becky",
                    ["b"] = "dean",
                    ["code"] = "1c",
                },
                FactProvenance.Engine,
                "Private",
                true,
                ClockMinute: 20,
                StepIndex: 1,
                IsMilestone: false,
                PlannedCheckId: null,
                EvidenceSpan: null),
        };

        var result = SceneBoundary.Apply(new SceneBoundaryRequest(
            [],
            stepFacts,
            new SortedDictionary<string, string?>(StringComparer.Ordinal)
            {
                ["becky"] = "guest-room",
                ["dean"] = "guest-room",
            },
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            SatietyExpression: null,
            SatietyView: null,
            EndsEncounter: false,
            StepIndex: 1,
            ClockMinute: 20,
            NextFactId: () => "boundary-1",
            SceneLocationId: "guest-room"));

        var opened = Assert.Single(result.NewFacts, fact => fact.FactTypeId == "scene-open");
        Assert.Equal("guest-room", opened.Args["loc"]);
    }

    /// <summary>The newest scene-open is the encounter a confession is about.</summary>
    [Fact]
    public void LatestEncounter_IsTheNewestSceneOpen()
    {
        var facts = new List<Fact>
        {
            Open("s1", "1", "guest-room"),
            Open("s2", "2", "den"),
        };

        var encounter = ConfessionGrounding.LatestEncounter(facts, Locations);

        Assert.Equal("den", encounter.LocationId);
        Assert.Equal("The Den", encounter.Label);
    }

    /// <summary>
    /// The defect's own sentence: "On this table" does not name the guest room and is ungrounded; "in the guest room",
    /// the id form, and the label's own words are grounded; a session with no recorded place is not judged.
    /// </summary>
    [Theory]
    [InlineData("On this table. With someone who isn't you.", false)]
    [InlineData("In the guest room. With him.", true)]
    [InlineData("in guest-room", true)]
    [InlineData("upstairs in the guest", false)]
    [InlineData("the guest room, on the bed", true)]
    public void IsGrounded_NamesTheRecordedPlace(string evidence, bool grounded)
    {
        Assert.Equal(grounded, ConfessionGrounding.IsGrounded(evidence, "guest-room", "Guest room"));
    }

    [Fact]
    public void IsGrounded_WithoutARecord_IsNotJudged()
    {
        Assert.True(ConfessionGrounding.IsGrounded("On this table", null, null));
        Assert.True(ConfessionGrounding.IsGrounded(null, "guest-room", "Guest room"));
    }

    /// <summary>The contract clause the writer receives names the record, and forbids moving it.</summary>
    [Fact]
    public void ContractClause_NamesTheRecordAndForbidsAnotherRoom()
    {
        var clause = ConfessionGrounding.ContractClause("Guest room");

        Assert.Contains("the Guest room", clause, StringComparison.Ordinal);
        Assert.Contains("does not move it to another room", clause, StringComparison.Ordinal);
        Assert.Contains("on this table", clause, StringComparison.Ordinal);
    }

    private static Fact Open(string id, string scene, string location)
        => new(
            id,
            "scene-open",
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = "becky",
                ["b"] = "dean",
                ["scene"] = decimal.Parse(scene, System.Globalization.CultureInfo.InvariantCulture),
                ["loc"] = location,
            },
            FactProvenance.Engine,
            "Private",
            true,
            ClockMinute: 10,
            StepIndex: 1,
            IsMilestone: false,
            PlannedCheckId: null,
            EvidenceSpan: null);
}
