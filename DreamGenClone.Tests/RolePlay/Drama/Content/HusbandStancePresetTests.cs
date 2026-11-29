using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-117 (2026-11-28): AN ACT'S STANCE MUST BE COMPATIBLE WITH THE PRESET, OR THE ACT MUST BE GATED OUT. The knowing act
/// (`husband.confront`) now requires <c>perceptiveness &gt;= 40</c>, so it can never be selected for an oblivious husband; the
/// oblivious husband gets his own act instead - <c>husband.interrupt-unaware</c>, which walks in and registers nothing - and that
/// act records `husband-stance{stance: 'unaware'}` where the stance actually turns (D-110).
/// </summary>
public sealed class HusbandStancePresetTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    [Fact]
    public void TheConfrontation_RequiresThePerceptiveBand()
    {
        Assert.Contains(
            "agent(husband).disposition.perceptiveness >= 40",
            Preconditions("husband.confront"),
            StringComparison.Ordinal);
    }

    [Fact]
    public void AnObliviousHusband_CannotConfront_ButWalksInUnaware()
    {
        Assert.False(Holds("husband.confront", perceptiveness: 10m));
        Assert.True(Holds("husband.interrupt-unaware", perceptiveness: 10m));
    }

    [Fact]
    public void APerceptiveHusband_CanConfront_AndDoesNotWalkInUnaware()
    {
        Assert.True(Holds("husband.confront", perceptiveness: 70m));
        Assert.False(Holds("husband.interrupt-unaware", perceptiveness: 70m));
    }

    [Fact]
    public void TheUnawareInterruption_RecordsTheStanceAndTheInterruption()
    {
        var effects = string.Join(" | ", Payload("husband.interrupt-unaware").Effects);

        Assert.Contains("fact('husband-stance'", effects, StringComparison.Ordinal);
        Assert.Contains("stance: 'unaware'", effects, StringComparison.Ordinal);
        Assert.Contains("fact('interrupted'", effects, StringComparison.Ordinal);
    }

    [Fact]
    public void TheUnawareInterruption_ForbidsSuspicionAndNoticing()
    {
        var mustNot = Payload("husband.interrupt-unaware").Contract.MustNot;
        var joined = string.Join(" | ", mustNot);

        foreach (var forbidden in new[]
                 {
                     "suspicion", "accusation", "what they were doing", "button", "are you all right",
                     "different tonight",
                 })
        {
            Assert.Contains(forbidden, joined, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void TheUnawareInterruption_IsAnHusbandObliviousAct()
    {
        Assert.Contains("agenda:oblivious", Payload("husband.interrupt-unaware").Tags, StringComparer.Ordinal);
        Assert.Equal("husband", Payload("husband.interrupt-unaware").Initiator.Role);
    }

    private static bool Holds(string id, decimal perceptiveness)
    {
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Wife, "wife", arousal: 60m, location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent(Other, "other", arousal: 55m, location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent(Husband, "husband", location: DramaFixtures.LivingRoom),
            ],
            dyads: [DramaFixtures.Dyad(Wife, Other)],
            facts:
            [
                DramaFixtures.MakeFact("f1", "intimacy-step", 40, ("a", Wife), ("code", "1c")),
                DramaFixtures.MakeFact("f2", "noticed", 45, ("a", Husband), ("b", Wife)),
                DramaFixtures.MakeFact("f3", "betrayal-act", 40, ("a", Wife)),
            ],
            clockMinute: 120);
        state.Agents[Husband].Dims["disposition.perceptiveness"] = perceptiveness;

        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
            ["husband"] = Husband,
        };

        var value = CelEvaluator.Evaluate(CelParser.Parse(Preconditions(id)), DramaFixtures.View(state), bindings);
        return value is true;
    }

    private static Storylet Payload(string id)
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(directory, id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return Assert.IsType<Storylet>(payload);
    }

    private static string Preconditions(string id) => Payload(id).Preconditions;
}
