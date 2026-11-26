using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-032 (2026-11-28): the "he saw it and gave no sign" variant could not fire the FIRST time he saw.
/// <para>
/// `display.pretends` hinged only on `hides-knows{husband, wife}` — a fact the knowledge ladder writes once a sighting has
/// already been recorded — so at the one moment the variant means anything (the first display he watches) the act was
/// unreachable. It now also opens on an ATTENTIVE husband, which is the complementary reading of the SAME axis
/// `display.unaware` already uses (`attentiveness &lt;= 39` means he did not notice), so the two variants split one axis and
/// cannot both be true.
/// </para>
/// </summary>
public sealed class DisplayPretendsTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    [Fact]
    public void TheFirstSighting_WithAnAttentiveHusband_CanPlayThePretence()
        => Assert.True(
            Evaluate(Pretends().Preconditions, SightState(attentiveness: 65m)),
            "an attentive husband who has not yet been recorded as knowing must be able to pretend");

    [Fact]
    public void AnInattentiveHusband_CannotPretend_HeDidNotSee()
        => Assert.False(Evaluate(Pretends().Preconditions, SightState(attentiveness: 20m)));

    [Fact]
    public void TheRecordedKnowledgePath_StillOpens()
    {
        var state = SightState(attentiveness: 20m);
        state.AddFact("hides-knows", Args(("a", Husband), ("b", Wife)), clockMinute: 10);

        Assert.True(Evaluate(Pretends().Preconditions, state));
    }

    private static Storylet Pretends() => Storylets()["display.pretends"];

    /// <summary>He is in the room with them, a plain display has happened, and nothing has recorded what he knows.</summary>
    private static FakeCelState SightState(decimal attentiveness)
    {
        var state = new FakeCelState();
        state.SetPresence(Wife, DramaFixtures.LivingRoom);
        state.SetPresence(Other, DramaFixtures.LivingRoom);
        state.SetPresence(Husband, DramaFixtures.LivingRoom);
        state.SetLocationPrivacy(Wife, 40m);
        state.SetDyadDimension(Wife, Other, "concealment", 30m);
        state.SetAgentDimension(Husband, "disposition.attentiveness", attentiveness);
        state.AddFact(
            "displayed",
            Args(("a", Wife), ("b", Other), ("deniability", "plain"), ("what", "bend")),
            clockMinute: 5);
        return state;
    }

    private static SortedDictionary<string, object> Args(params (string Key, object Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            values[key] = value;
        }

        return values;
    }

    private static bool Evaluate(string precondition, FakeCelState state)
    {
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = Wife, ["other"] = Other, ["husband"] = Husband,
        };

        return (bool)CelEvaluator.Evaluate(CelParser.Parse(precondition), state, bindings);
    }

    private static SortedDictionary<string, Storylet> Storylets()
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var storylets = new SortedDictionary<string, Storylet>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(packDirectory, "*.md", SearchOption.AllDirectories)
                     .Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            if (!string.Equals(entry.Kind, CatalogKinds.Storylet, StringComparison.Ordinal))
            {
                continue;
            }

            if (PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson) is Storylet storylet)
            {
                storylets[entry.EntryId] = storylet;
            }
        }

        return storylets;
    }
}
