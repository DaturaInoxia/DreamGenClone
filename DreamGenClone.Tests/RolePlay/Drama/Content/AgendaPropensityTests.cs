using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// Every agenda check decides with a CEL propensity GENERATED from the legacy semantic mappings
/// (<c>AgendaPropensityDerivation</c>), clamped to [0,1]. The beat names the semantic event it enacts; the event's
/// <c>RPThemeSemanticStatMappings</c> rows name the dimensions and their legacy signs; the converter emits the mean.
/// <para>
/// This asserts the facts that make that real: (1) every agenda check's propensity type-checks in the storylet
/// context, starts with <c>clamp(</c>, and none is the old <c>agent(&lt;role&gt;).need.attention / 100</c> default;
/// (2) a state built for each beat's own derived dimensions moves that beat's propensity, and at least three beats have
/// three different propensities. The CEL is evaluated by the engine's own evaluator over the engine's own state view -
/// no reimplementation of the formulas.
/// </para>
/// <para>
/// A neutral state (every referenced dimension at 50) puts every derived propensity at exactly 0.5, because the
/// derivation is an unweighted mean of sign-corrected 0-1 terms. That is a property of the normalisation, not a shared
/// default: the beats separate as soon as their own dimensions leave the middle.
/// </para>
/// </summary>
public sealed class AgendaPropensityTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";

    /// <summary>The beats whose own question the test proves responsive, with the state change that must move each.</summary>
    private static readonly string[] ResponsiveBeats =
    [
        "wife.keep-distance",
        "wife.keep-distance.witnessed",
        "wife.seek-attention",
        "wife.conceal",
        "wife.confess",
        "om.pursue",
        "husband.watchful",
        "husband.confront",
    ];

    private const string OldSharedDefault = "need.attention / 100";

    [Fact]
    public void EveryAgendaPropensity_TypeChecks_IsClamped_AndNoBeatUsesTheSharedNeedDefault()
    {
        var storylets = AgendaStorylets();
        Assert.NotEmpty(storylets);

        var sharedDefault = new List<string>();
        foreach (var (entryId, storylet) in storylets)
        {
            var roleNames = storylet.Roles.Select(role => role.Name).ToHashSet(StringComparer.Ordinal);
            var context = new CelContext(CelContextKind.Storylet, roleNames);
            foreach (var check in storylet.Checks)
            {
                Assert.False(string.IsNullOrWhiteSpace(check.Propensity), $"{entryId}/{check.Id} has no propensity.");
                Assert.StartsWith("clamp(", check.Propensity, StringComparison.Ordinal);

                // Type-checks in the storylet context: every path exists and every function has the right shape.
                CelTypeChecker.Check(CelParser.Parse(check.Propensity), context);

                if (check.Propensity.Contains(OldSharedDefault, StringComparison.Ordinal))
                {
                    sharedDefault.Add(entryId + "/" + check.Id);
                }
            }
        }

        Assert.True(
            sharedDefault.Count == 0,
            "agenda beats still using the shared need.attention default: " + string.Join(", ", sharedDefault));
    }

    [Fact]
    public void AgendaBeats_HaveDifferentPropensities()
    {
        var state = State(willing: false);
        var propensities = ResponsiveBeats
            .Select(entryId => (EntryId: entryId, Value: Propensity(entryId, state)))
            .ToList();

        Assert.Equal(ResponsiveBeats.Length, propensities.Count);
        var distinct = propensities.Select(pair => pair.Value).Distinct().Count();
        Assert.True(
            distinct >= 3,
            "agenda propensities are not differentiated: "
            + string.Join(", ", propensities.Select(pair => $"{pair.EntryId}={pair.Value}")));
    }

    [Fact]
    public void EachAgendaPropensity_IsResponsiveToItsOwnDimensions()
    {
        var reserved = State(willing: false);
        var pressed = State(willing: true);

        var moved = new List<string>();
        foreach (var entryId in ResponsiveBeats)
        {
            var low = Propensity(entryId, reserved);
            var high = Propensity(entryId, pressed);
            Assert.True(
                high != low,
                $"{entryId} did not react to its own dimensions: {low} -> {high}");
            moved.Add($"{entryId}: {low} -> {high}");
        }

        Assert.Equal(ResponsiveBeats.Length, moved.Count);
    }

    /// <summary>
    /// The keep-distance temptation's two states are the acceptance's two wives: low boundary firmness, high attraction
    /// and high unmet desire on one side; high boundary firmness, low desire on the other.
    /// </summary>
    [Fact]
    public void KeepDistance_MovesFromReservedToWilling()
    {
        var reserved = Propensity("wife.keep-distance", State(willing: false));
        var willing = Propensity("wife.keep-distance", State(willing: true));

        Assert.True(reserved < 0.5m, $"the reserved wife should keep her distance, got {reserved}");
        // D-064 Task 1 (2026-11-26): the appetite is now the mean of FOUR terms - arousal joined impulse, self-regard and
        // tension - so an otherwise identical cast's ceiling drops by construction (0.95 * 0.875 = 0.83 here). The intent of
        // this assertion is that a willing wife closes the distance, and 0.83 still means she does; the old 0.9 was a property
        // of the three-term mean, not of willingness.
        Assert.True(willing > 0.8m, $"the willing wife should close it, got {willing}");
    }

    private static decimal Propensity(string entryId, DramaState state)
    {
        var storylet = AgendaStorylets().Single(pair => pair.EntryId == entryId).Storylet;
        var check = Assert.Single(storylet.Checks);
        var bindings = Bindings(storylet);
        var value = CelEvaluator.Evaluate(CelParser.Parse(check.Propensity), DramaFixtures.View(state), bindings);
        var number = Assert.IsType<decimal>(value);
        Assert.InRange(number, 0m, 1m);
        return number;
    }

    private static SortedDictionary<string, object> Bindings(Storylet storylet)
    {
        var ids = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = BeckyAgent,
            ["other"] = DeanAgent,
            ["husband"] = KenAgent,
            ["background"] = "guest-1",
        // D-079: the acceptance formula reads the husband (present(husband) is the exposure term).
        ["husband"] = KenAgent,
        };

        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var role in storylet.Roles)
        {
            bindings[role.Name] = ids[role.Name];
        }

        return bindings;
    }

    private static IReadOnlyList<(string EntryId, Storylet Storylet)> AgendaStorylets()
        => LoadEntries()
            .Where(entry => entry.Kind == CatalogKinds.Storylet)
            .Select(entry => (entry.EntryId, Storylet: Assert.IsType<Storylet>(entry.Payload)))
            // The agenda family is the per-role ordinary-life/transgression set (wife.*, husband.*, om.*, bg.*). The
            // ladder and theme storylets also carry an agenda:* tag (agenda:intimacy, agenda:pursue) and are governed by
            // their own converters, so they are excluded by their entry-id family.
            .Where(pair => pair.EntryId.StartsWith("wife.", StringComparison.Ordinal)
                || pair.EntryId.StartsWith("husband.", StringComparison.Ordinal)
                || pair.EntryId.StartsWith("om.", StringComparison.Ordinal)
                || pair.EntryId.StartsWith("bg.", StringComparison.Ordinal))
            .Where(pair => pair.Storylet.Tags.Any(tag => tag.StartsWith("agenda:", StringComparison.Ordinal)
                && !string.Equals(tag, "agenda:intimacy", StringComparison.Ordinal)))
            .ToList();

    /// <summary>
    /// The two states, built from the dimensions the DERIVED propensities read (the dimensions of each beat's semantic
    /// event, with the legacy sign) plus the CURATED resistance dimensions the temptation family reads (boundary
    /// firmness and conscience): the wife's impulse control, self-regard, tension, libido, boundary and conscience; the
    /// husband's libido and self-regard; the other man's libido, assertiveness and tension. "Reserved" is the asexual /
    /// inhibited end, "pressed" the nymphomaniac / uninhibited end, so every term sits at its extreme. The pressed state
    /// also carries the noticed fact the husband's old watchful beat read, so the fixture stays a full cross-role state.
    /// </summary>
    private static DramaState State(bool willing)
    {
        decimal Pick(decimal pressed, decimal reserved) => willing ? pressed : reserved;

        var becky = Agent(BeckyAgent, "wife", dims: new()
        {
            ["disposition.impulseControl"] = Pick(0m, 90m),
            ["disposition.selfRegard"] = Pick(0m, 70m),
            ["affect.tension"] = Pick(100m, 10m),
            ["sex.libido"] = Pick(100m, 10m),
            ["disposition.boundaryFirmness"] = Pick(0m, 100m),
            ["disposition.conscience"] = Pick(0m, 90m),
        });

        var ken = Agent(KenAgent, "husband", dims: new()
        {
            ["sex.libido"] = Pick(100m, 10m),
            ["disposition.selfRegard"] = Pick(100m, 30m),
            // F-003 route 1 (C2, 2026-12-01): husband.watchful now reads the awareness pair (perceptiveness AND
            // attentiveness) instead of libido, so the state must move those dimensions for the beat to be responsive to
            // its own character.
            ["disposition.perceptiveness"] = Pick(90m, 10m),
            ["disposition.attentiveness"] = Pick(90m, 10m),
        });

        var dean = Agent(DeanAgent, "other", dims: new()
        {
            ["sex.libido"] = Pick(100m, 10m),
            ["disposition.assertiveness"] = Pick(0m, 90m),
            ["affect.tension"] = Pick(100m, 10m),
        });

        var guest = Agent("guest-1", "background");

        IReadOnlyList<Fact> facts = willing
            ? [DramaFixtures.MakeFact("f1", "noticed", 1200, ("a", KenAgent), ("b", BeckyAgent))]
            : [];

        return DramaFixtures.State(
            agents: [becky, dean, ken, guest],
            dyads:
            [
                Dyad(BeckyAgent, DeanAgent),
                Dyad(DeanAgent, BeckyAgent),
                Dyad(BeckyAgent, KenAgent),
                Dyad(KenAgent, BeckyAgent),
            ],
            couples: [Couple(BeckyAgent, KenAgent, satisfactionForBecky: 50m)],
            facts: facts);
    }

    private static AgentRuntime Agent(string agentId, string role, SortedDictionary<string, decimal>? dims = null)
    {
        var values = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var dimension in GenesisDimensions.RequiredAgentDimensions)
        {
            values[dimension] = 50m;
        }

        // REFUSAL-WEAR & NEGLECT-CRACK (2026-11-22): the two bookkeeping accumulators exist on every agent the crossing
        // gate reads, at 0 so this test's propensity is still the resistance-only expression it pins.
        values[BeatBookkeeping.DeficitDimension] = 0m;
        values[BeatBookkeeping.BumpDimension] = 0m;

        if (dims is not null)
        {
            foreach (var pair in dims)
            {
                values[pair.Key] = pair.Value;
            }
        }

        return new AgentRuntime(
            agentId,
            role,
            AgentControl.Engine,
            true,
            agentId,
            null,
            DramaFixtures.LivingRoom,
            values,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            [],
            [],
            [],
            [],
            []);
    }

    private static DyadRuntime Dyad(
        string a,
        string b,
        decimal attraction = 50m,
        decimal commitment = 50m,
        decimal trust = 50m)
    {
        var dims = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var dimension in GenesisDimensions.DirectedDyadDimensions)
        {
            dims[dimension] = 50m;
        }

        foreach (var dimension in GenesisDimensions.SymmetricDyadDimensions)
        {
            dims[dimension] = 50m;
        }

        dims[BeatBookkeeping.WearDimension] = 0m;

        dims["attraction"] = attraction;
        dims["commitment"] = commitment;
        dims["trust"] = trust;
        return new DyadRuntime(a, b, null, dims);
    }

    private static CoupleRuntime Couple(string a, string b, decimal satisfactionForBecky)
        => new(
            a,
            b,
            "married",
            30m,
            20m,
            50m,
            new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                [a] = satisfactionForBecky,
                [b] = 50m,
            });

    private static IReadOnlyList<CatalogEntryPayload> LoadEntries()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var entries = new List<CatalogEntryPayload>();
        foreach (var file in Directory.EnumerateFiles(packDir, "*.md", SearchOption.AllDirectories)
                     .Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            entries.Add(new CatalogEntryPayload(entry.Kind, entry.EntryId, entry.SourceJson, payload));
        }

        return entries;
    }
}
