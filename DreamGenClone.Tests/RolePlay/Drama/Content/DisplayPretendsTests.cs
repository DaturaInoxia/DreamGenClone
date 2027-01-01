using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Migration;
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
    public void AResolvedDisplayWitnessSighting_EnablesThePretence()
    {
        var state = SightState(attentiveness: 65m);
        state.AddFact(
            "display-response",
            Args(("a", Husband), ("what", "display.bend"), ("perception", "sees"), ("knowledge", "knows"),
                ("response", "pretends")),
            clockMinute: 6);

        Assert.True(
            Evaluate(Pretends().Preconditions, state),
            "a resolved display witness sighting is the D-621 replacement for the static attentiveness gate");
    }

    [Fact]
    public void WithoutAResolvedWitnessSighting_ThePretenceCannotBeClaimed()
        => Assert.False(Evaluate(Pretends().Preconditions, SightState(attentiveness: 65m)));

    [Fact]
    public void TheRecordedKnowledgePath_StillOpens()
    {
        var state = SightState(attentiveness: 20m);
        state.AddFact("hides-knows", Args(("a", Husband), ("b", Wife)), clockMinute: 10);

        Assert.True(Evaluate(Pretends().Preconditions, state));
    }

    /// <summary>
    /// C (2026-12-10): the attentive-first-sighting arm must come from the CONVERTER, not only from the generated entry.
    /// The 2026-12-01 regeneration (commit 671450d3) dropped the arm from `content/drama/Storylet/display.pretends.md`
    /// while the converter never carried it, so the live pack lost the act and the first test in this class went red
    /// (measured 2026-12-10 on session `b7ed8b7b`). This fact pins the source: a regeneration that omits the arm fails
    /// here instead of silently reverting the rule.
    /// </summary>
    [Fact]
    public void TheConverter_CarriesTheAttentiveFirstSightingArm()
    {
        var entry = DisplayStoryletConverter.Convert()
            .Single(candidate => string.Equals(candidate.EntryId, "display.pretends", StringComparison.Ordinal));
        var storylet = Assert.IsType<Storylet>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));

        Assert.Contains(
            "or agent(husband).disposition.attentiveness >= 40",
            storylet.Preconditions,
            StringComparison.Ordinal);
        Assert.Contains(
            "exists(fact('hides-knows', {a: husband, b: wife}))",
            storylet.Preconditions,
            StringComparison.Ordinal);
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
