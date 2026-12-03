using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// C5 (2026-12-01, from B4's audit): THE OTHER MAN'S CHARACTER AND HIS ORIGIN REACH THE STORY.
/// <para>
/// B4 measured that origin is a genesis label no storylet read, and that his own <c>om.*</c> interests were flat
/// constants (B3's red: a nice-guy and a dominant man initiated the identical night). This file pins the wiring that
/// fixed both: every dimension the 15 <c>OriginType</c> entries seed on a dyad is now read by content, the other man's
/// own beats read his own dimensions, and the brag reads his discretion (the leak B4 found unread).
/// </para>
/// </summary>
public sealed class C5OriginWiringTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";

    /// <summary>
    /// F-003's origin route: the two dyad channels an origin feeds. The wife dyad carries access/familiarity/stakes/power
    /// (the origin's own ranges); the husband dyad carries trust/closeness (its TrustWithHusband/ClosenessWithHusband).
    /// Each must have at least one content reader, or the origin type is inert on that axis.
    /// </summary>
    [Theory]
    [InlineData("familiarity")]
    [InlineData("access")]
    [InlineData("stakes")]
    [InlineData("trust")]
    public void EveryOriginSeededDyadDimension_HasAStoryletReader(string dimension)
    {
        var readers = AgendaStorylets()
            .Where(pair => Regex.IsMatch(pair.Cel, $@"dyad\([^)]*\)\.{dimension}\b"))
            .Select(pair => pair.EntryId)
            .ToList();

        Assert.True(readers.Count > 0, $"no storylet reads the origin-seeded dyad dimension '{dimension}'.");
    }

    /// <summary>The other man's own agenda reads his own dimensions (B3's fix: his character changes what he does).</summary>
    [Theory]
    [InlineData("om.opportunity")]
    [InlineData("om.flirt")]
    [InlineData("om.pursue")]
    [InlineData("om.claim")]
    [InlineData("om.proposition")]
    [InlineData("om.befriend")]
    [InlineData("om.back-off")]
    // EROTIC-ARC PHASE 3 (2026-12-02): the two opposed registers read his own dims too — the patient pursuit reads his
    // persistence and conscience, the tender claim reads his warmth (and the pair's attraction).
    [InlineData("om.pursue.patient")]
    [InlineData("om.claim.tender")]
    public void TheOtherMansBeats_ReadHisOwnDimensions(string entryId)
    {
        var interest = LoadStorylet(entryId).Interest;

        Assert.Contains("agent(other).", interest, StringComparison.Ordinal);
    }

    /// <summary>The brag is the discretion leak (B4: his discretion was read by nothing he initiates).</summary>
    [Fact]
    public void TheBrag_ReadsHisDiscretion()
    {
        var check = Assert.Single(LoadStorylet("om.brag").Checks);

        Assert.Contains("agent(other).disposition.discretion", check.Propensity, StringComparison.Ordinal);
    }

    /// <summary>
    /// The dose–response the origin buys: the same night, two origins at opposite ends of their ranges, and the other
    /// man's salience for his own beats moves — a familiar, high-access, low-stakes pair is a different approach than a
    /// guarded one. This is salience, not selection: it is the channel through which an origin flip can change the night.
    /// </summary>
    [Fact]
    public void AnOriginAtOppositeEnds_MovesHisSalience()
    {
        var reserved = Salience(new Dictionary<string, decimal>
        {
            ["disposition.assertiveness"] = 30m,
            ["drive.pursuit"] = 30m,
            ["disposition.selfRegard"] = 60m,
            ["disposition.warmth"] = 40m,
            ["disposition.impulseControl"] = 80m,
            ["disposition.discretion"] = 80m,
        }, familiarity: 40m, access: 40m, stakes: 20m, power: 20m, trust: 20m, closeness: 20m);
        var familiar = Salience(new Dictionary<string, decimal>
        {
            ["disposition.assertiveness"] = 85m,
            ["drive.pursuit"] = 85m,
            ["disposition.selfRegard"] = 90m,
            ["disposition.warmth"] = 80m,
            ["disposition.impulseControl"] = 25m,
            ["disposition.discretion"] = 15m,
        }, familiarity: 90m, access: 90m, stakes: 85m, power: 90m, trust: 85m, closeness: 85m);

        Assert.True(
            familiar["om.opportunity"] > reserved["om.opportunity"],
            $"the familiar origin must raise the approach: {reserved["om.opportunity"]:0.##} vs "
            + $"{familiar["om.opportunity"]:0.##}");
        Assert.True(
            familiar["om.flirt"] > reserved["om.flirt"],
            $"the familiar origin must raise the flirt: {reserved["om.flirt"]:0.##} vs {familiar["om.flirt"]:0.##}");
        Assert.True(
            familiar["om.befriend"] > reserved["om.befriend"],
            $"trust with the husband must raise the befriend: {reserved["om.befriend"]:0.##} vs "
            + $"{familiar["om.befriend"]:0.##}");
        Assert.True(
            familiar["om.back-off"] < reserved["om.back-off"],
            $"an assertive, pursuing man backs off less: {reserved["om.back-off"]:0.##} vs "
            + $"{familiar["om.back-off"]:0.##}");
    }

    private static SortedDictionary<string, decimal> Salience(
        IReadOnlyDictionary<string, decimal> otherDims,
        decimal familiarity,
        decimal access,
        decimal stakes,
        decimal power,
        decimal trust,
        decimal closeness)
    {
        var other = DramaFixtures.Agent(DeanAgent, "other");
        var dims = new SortedDictionary<string, decimal>(other.Dims, StringComparer.Ordinal);
        foreach (var pair in otherDims)
        {
            dims[pair.Key] = pair.Value;
        }

        other = other with { Dims = dims };

        var wifeDyad = DramaFixtures.Dyad(BeckyAgent, DeanAgent) with
        {
            Dims = new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                ["familiarity"] = familiarity,
                ["access"] = access,
                ["stakes"] = stakes,
                ["power"] = power,
                ["attraction"] = 40m,
                ["concealment"] = 50m,
                ["opportunity"] = 50m,
                ["refusalWear"] = 0m,
            },
        };
        var husbandDyad = DramaFixtures.Dyad(KenAgent, DeanAgent) with
        {
            Dims = new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                ["trust"] = trust,
                ["closeness"] = closeness,
                ["attraction"] = 40m,
                ["concealment"] = 50m,
                ["opportunity"] = 50m,
                ["refusalWear"] = 0m,
            },
        };

        var state = DramaFixtures.State(
            agents: [DramaFixtures.Agent(BeckyAgent, "wife"), other, DramaFixtures.Agent(KenAgent, "husband")],
            dyads: [wifeDyad, husbandDyad]);

        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = BeckyAgent,
            ["husband"] = KenAgent,
            ["other"] = DeanAgent,
        };

        var values = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var entryId in new[] { "om.opportunity", "om.flirt", "om.befriend", "om.back-off" })
        {
            var storylet = LoadStorylet(entryId);
            var value = CelEvaluator.Evaluate(CelParser.Parse(storylet.Interest), DramaFixtures.View(state), bindings);
            values[entryId] = Assert.IsType<decimal>(value);
        }

        return values;
    }

    private static IEnumerable<(string EntryId, string Cel)> AgendaStorylets()
    {
        foreach (var file in Directory.GetFiles(
                     Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet"), "*.md"))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            if (!string.Equals(entry.Kind, CatalogKinds.Storylet, StringComparison.Ordinal))
            {
                continue;
            }

            var storylet = Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
            if (!storylet.Tags.Any(tag => tag.StartsWith("agenda:", StringComparison.Ordinal)))
            {
                continue;
            }

            yield return (entry.EntryId, storylet.Preconditions + " " + storylet.Interest);
        }
    }

    private static Storylet LoadStorylet(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
