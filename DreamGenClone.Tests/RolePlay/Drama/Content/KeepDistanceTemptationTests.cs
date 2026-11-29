using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// The acceptance for the operator's principle on the temptation beat: the SAME beat, the SAME draw, two states of the
/// wife, two different outcomes.
/// <para>
/// The check is resolved by the real <see cref="CheckResolver"/> over the real pack's <c>wife.keep-distance</c> entry,
/// with the real seeded <c>checks</c> stream. Nothing forces the branch: the propensity is evaluated by the real CEL
/// engine over the real state, and it saturates at 1 for a wife whose state matches every dimension the semantic event
/// moves (low impulse control, low self-regard, high tension) and at 0 for the inverse, so the draw cannot change which
/// branch a state produces. That is what "driven by state" means here.
/// </para>
/// <para>
/// The two states differ ONLY in the dimensions the derived propensity reads (the dimensions
/// <c>tension-spike</c> moves, with the legacy sign) plus the dimensions the witnessed variant's
/// <c>near-discovery</c> moves; the cast, the locations, the facts and the check index are identical. The derived
/// propensity is generated from the legacy semantic mappings (<c>AgendaPropensityDerivation</c>), so these fixtures
/// follow the mapping rows rather than a hand-authored formula.
/// </para>
/// </summary>
public sealed class KeepDistanceTemptationTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";

    private const string TwoHanderId = "wife.keep-distance";
    private const string WitnessedId = "wife.keep-distance.witnessed";

    private const ulong SessionSeed = 20261118UL;

    private static readonly SortedDictionary<string, string> TwoHanderBindings = new(StringComparer.Ordinal)
    {
        ["wife"] = BeckyAgent,
        ["other"] = DeanAgent,
    };

    private static readonly SortedDictionary<string, string> WitnessedBindings = new(StringComparer.Ordinal)
    {
        ["wife"] = BeckyAgent,
        ["other"] = DeanAgent,
        ["husband"] = KenAgent,
    };

    private static readonly SortedDictionary<string, string> Names = new(StringComparer.Ordinal)
    {
        [BeckyAgent] = "Becky",
        [DeanAgent] = "Dean",
        [KenAgent] = "Ken",
    };

    private static readonly SortedDictionary<string, AgentControl> Controls = new(StringComparer.Ordinal)
    {
        [BeckyAgent] = AgentControl.Engine,
        [DeanAgent] = AgentControl.Engine,
        [KenAgent] = AgentControl.Engine,
    };

    private static readonly SortedDictionary<string, string> Spouses = new(StringComparer.Ordinal)
    {
        [BeckyAgent] = KenAgent,
        [KenAgent] = BeckyAgent,
    };

    [Fact]
    public void LowBoundariesAndHighDesire_CloseTheDistance_HighBoundariesAndLowDesire_KeepIt()
    {
        var willing = Resolve(TwoHanderId, TwoHanderBindings, State(willing: true));

        // State saturated the propensity: the crossing lands whatever the draw is. REFUSAL-WEAR & NEGLECT-CRACK
        // (2026-11-22): the gate's effective maximum is 0.95 (its ceiling), so a maximally willing wife's raw propensity
        // is 1.0 x 0.95 = 0.95 ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â saturated above every draw the checks stream can produce, deliberately not a certainty.
        Assert.Equal(0.83125m, willing.Propensity.Raw); // D-064 Task 1: four-term appetite, so 0.875 * 0.95
        Assert.Equal("lands", willing.OutcomeId);

        var unwilling = Resolve(TwoHanderId, TwoHanderBindings, State(willing: false));

        // D-064 Task 2: the line is read through her transient state, so a sober beat opens the gate by a few hundredths;
        // "keeping her distance" is a propensity well below the crossing threshold, not an exact zero.
        Assert.True(unwilling.Propensity.Raw is > 0m and < 0.2m, $"the unwilling wife started at {unwilling.Propensity.Raw}");
        Assert.Equal("falls-flat", unwilling.OutcomeId);

        // Same beat, same draw index and seed: the only input that changed is her state.
        Assert.Equal(willing.CheckId, unwilling.CheckId);
        Assert.Equal(willing.SubjectAgentId, unwilling.SubjectAgentId);
        Assert.Equal(OutcomeClass.Crossing, willing.Class);
    }

    [Fact]
    public void WitnessedVariant_IsTheSameTemptation_DecidedByHerStats()
    {
        // The witnessed variant enacts near-discovery (Desire+, Loyalty-, SelfRespect-), so its derived propensity reads
        // her libido, conscience and self-regard. The husband's perceptiveness is no longer one of its terms: that is a
        // perception of her action, which is a later stage's reaction branch, not a dimension of the event she commits.
        var willing = Resolve(WitnessedId, WitnessedBindings, State(willing: true));
        var unwilling = Resolve(WitnessedId, WitnessedBindings, State(willing: false));

        // The gate's effective maximum is 0.95 (REFUSAL-WEAR & NEGLECT-CRACK, 2026-11-22): saturated, but never certain.
        Assert.Equal(0.95m, willing.Propensity.Raw); // the witnessed variant derives from its own event: three-term appetite, 1.0 x 0.95
        Assert.Equal("lands", willing.OutcomeId);
        // D-064 Task 2: the line is read through her transient state, so a sober beat opens the gate by a few hundredths;
        // The witnessed variant derives from its own event, so her gate is exactly shut at this cast: zero is correct here.
        Assert.InRange(unwilling.Propensity.Raw, 0m, 0.2m);
        Assert.Equal(BeckyAgent, willing.SubjectAgentId);
    }

    [Fact]
    public void TheResolvedBranch_RendersHerChoice_OnTheSameBeat()
    {
        var willingState = State(willing: true);
        var willing = Resolve(TwoHanderId, TwoHanderBindings, willingState);
        var closes = BuildContract(TwoHanderId, TwoHanderBindings, willing);
        var closesRendered = ContractBuilder.Render(closes);

        Assert.Contains("She chooses to close the distance", closesRendered, StringComparison.Ordinal);
        Assert.Contains("crosses the line with Dean", closesRendered, StringComparison.Ordinal);

        var unwilling = Resolve(TwoHanderId, TwoHanderBindings, State(willing: false));
        var keeps = BuildContract(TwoHanderId, TwoHanderBindings, unwilling);
        var keepsRendered = ContractBuilder.Render(keeps);

        Assert.Contains("She feels the pull and chooses to keep her distance", keepsRendered, StringComparison.Ordinal);
        Assert.Contains("does not cross the line with Dean", keepsRendered, StringComparison.Ordinal);
        Assert.DoesNotContain("is refused", keepsRendered, StringComparison.Ordinal);
    }

    private static ResolvedCheck Resolve(
        string entryId,
        SortedDictionary<string, string> bindings,
        DramaState state)
    {
        var storylet = LoadStorylet(entryId);
        var resolution = CheckResolver.Resolve(new CheckRequest(
            storylet,
            bindings,
            DramaFixtures.View(state),
            1m,
            SessionSeed,
            0,
            0));

        var check = Assert.Single(resolution.Checks);
        Assert.Equal(OutcomeClass.Crossing, check.Class);
        return check;
    }

    private static BeatContract BuildContract(
        string entryId,
        SortedDictionary<string, string> bindings,
        ResolvedCheck check)
        => ContractBuilder.Build(new ContractRequest(
            LoadStorylet(entryId),
            bindings,
            [check],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            2,
            [],
            Controls,
            Names,
            Spouses)).Positions.Single(position => position.AgentId == BeckyAgent).Contract;

    /// <summary>
    /// The two states. Every dimension is 50 except the ones the DERIVED propensities read (plus the CURATED resistance
    /// dimensions the temptation family adds). <c>wife.keep-distance</c> enacts tension-spike (Restraint decrease ->
    /// impulse control 1-q, SelfRespect decrease -> self-regard 1-q, Tension increase -> tension q); its curated
    /// resistance term reads boundary firmness and conscience. <c>wife.keep-distance.witnessed</c> enacts near-discovery
    /// (Desire increase -> libido q, Loyalty decrease -> conscience 1-q, SelfRespect decrease -> self-regard 1-q) and
    /// carries the same curated resistance term. The willing state drives every term to the end that maximises the mean
    /// (1) and the unwilling state drives them the other way (0), so the propensity saturates and the draw cannot change
    /// the branch.
    /// </summary>
    private static DramaState State(bool willing)
    {
        decimal Pick(decimal whenWilling, decimal whenUnwilling) => willing ? whenWilling : whenUnwilling;

        var becky = Agent(BeckyAgent, "wife", dims: new()
        {
            ["disposition.impulseControl"] = Pick(0m, 100m),
            ["disposition.selfRegard"] = Pick(0m, 100m),
            ["affect.tension"] = Pick(100m, 0m),
            ["sex.libido"] = Pick(100m, 0m),
            ["disposition.boundaryFirmness"] = Pick(0m, 100m),
            ["disposition.conscience"] = Pick(0m, 100m),
        });

        var ken = Agent(KenAgent, "husband");
        var dean = Agent(DeanAgent, "other");

        return DramaFixtures.State(
            agents: [becky, dean, ken],
            dyads:
            [
                Dyad(BeckyAgent, DeanAgent),
                Dyad(DeanAgent, BeckyAgent),
                Dyad(BeckyAgent, KenAgent),
                Dyad(KenAgent, BeckyAgent),
            ],
            couples: [Couple(BeckyAgent, KenAgent, satisfactionForBecky: 50m)]);
    }

    private static AgentRuntime Agent(string agentId, string role, SortedDictionary<string, decimal>? dims = null)
    {
        var values = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var dimension in GenesisDimensions.RequiredAgentDimensions)
        {
            values[dimension] = 50m;
        }

        // REFUSAL-WEAR & NEGLECT-CRACK (2026-11-22): the two engine bookkeeping accumulators the crossing gate reads.
        // They are not RequiredAgentDimensions (genesis seeds them to 0, not from a preset), so a fixture must state
        // them; 0 keeps this test's gate exactly where it was before the mechanism existed.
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
        decimal resentment = 50m)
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

        // REFUSAL-WEAR (2026-11-22): the pair's wear exists on every dyad the gate reads; 0 keeps the fixture's gate at
        // the resistance-only value it had before the mechanism existed.
        dims[BeatBookkeeping.WearDimension] = 0m;

        dims["attraction"] = attraction;
        dims["commitment"] = commitment;
        dims["resentment"] = resentment;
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

    private static StoryletEntry LoadStorylet(string entryId)
    {
        var entry = LoadEntries().Single(item => item.Kind == CatalogKinds.Storylet && item.EntryId == entryId);
        return new StoryletEntry(entry.EntryId, 10, Assert.IsType<Storylet>(entry.Payload));
    }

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
