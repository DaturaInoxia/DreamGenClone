using System.Text.Json;
using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Migration;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// Task A's mechanical proof: an agenda propensity is GENERATED from the legacy semantic mappings, not authored per
/// beat. The derivation is the documented mean of sign-corrected 0-100 dimensions, clamped to [0,1].
/// <para>
/// The pack-level test does not hardcode the expected CELs. It reads each agenda storylet's semantic event from its
/// provenance, reads that <c>FactType</c>'s own generated effects (which are the same stat rows reduced by
/// <c>EventTypeConverter</c>), rebuilds the derivation from those dimensions and signs, and asserts the storylet's
/// propensity is exactly that expression. An edit that hand-tuning one beat would have to change the mapping-derived
/// effects too - i.e. the data - to pass.
/// </para>
/// </summary>
public sealed class AgendaPropensityDerivationTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";

    /// <summary>The six dimensions the legacy stat map names; a propensity may not read any other dimension.</summary>
    private static readonly string[] LegacyMappedDimensions =
    [
        // D-064 Task 1 (2026-11-26): the temptation family now derives its appetite from arousal too, so the mapped set
        // carries it. The derivation owns the formula; this list only asserts that every term comes from a mapped dimension.
        "affect.arousal",
        "sex.libido",
        "disposition.impulseControl",
        "disposition.assertiveness",
        "disposition.conscience",
        "disposition.selfRegard",
        "affect.tension",
    ];

    /// <summary>
    /// Effects a generated FactType carries beyond its legacy stat mapping (curated content). <c>tension-spike</c> now
    /// leaves a small mark on the line she has drawn and on her conscience, because a charged moment must move the two
    /// dimensions that gate willingness, not only impulse control / self-regard / tension. Those two effects are
    /// deliberately OUTSIDE the derivation (the derived propensity is a separate decision and is unchanged), so the
    /// pack-level rebuild below excludes exactly these paths for this event. Excluding only the curated paths - never a
    /// path the legacy mapping can contribute - keeps the anti-hand-tuning guarantee: a mapping-derived term that did
    /// not reach the propensity still fails the test.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, string[]> CuratedEffectDimensions =
        new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["tension-spike"] = ["disposition.boundaryFirmness", "disposition.conscience"],
        };

    [Fact]
    public void Derive_TensionSpike_EmitsTheDocumentedMeanClamp()
    {
        // The real tension-spike stat rows: Restraint decrease, SelfRespect decrease, Tension increase.
        var derived = AgendaPropensityDerivation.Derive(
            "tension-spike",
            [("Restraint", "decrease"), ("SelfRespect", "decrease"), ("Tension", "increase")]);

        Assert.True(derived.IsMapped);
        Assert.Equal(["disposition.impulseControl", "disposition.selfRegard", "affect.tension"], derived.Terms.Select(term => term.Dimension));
        Assert.Equal([-1, -1, 1], derived.Terms.Select(term => term.Sign));
        Assert.Equal(
            "clamp(((1 - agent(wife).disposition.impulseControl / 100) "
            + "+ (1 - agent(wife).disposition.selfRegard / 100) "
            + "+ agent(wife).affect.tension / 100) / 3, 0, 1)",
            derived.CelFor("wife"));
    }

    [Fact]
    public void Derive_AnEventWithNoStatMapping_HasNoExpressionAndRefusesAConstantFallback()
    {
        // orgasm / no-exclusion / turn-taking are the three legacy event ids with no stat mapping row.
        var derived = AgendaPropensityDerivation.Derive("orgasm", []);

        Assert.False(derived.IsMapped);
        Assert.Empty(derived.Terms);

        var error = Assert.Throws<DramaConfigurationException>(() => derived.CelFor("wife"));
        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("orgasm", error.Message, StringComparison.Ordinal);
        Assert.Contains("no RPThemeSemanticStatMappings row", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Derive_OneDimensionMappedBothWays_IsADataError()
    {
        var error = Assert.Throws<DramaConfigurationException>(() => AgendaPropensityDerivation.Derive(
            "conflicted-event",
            [("Desire", "increase"), ("Desire", "decrease")]));

        Assert.Contains("both directions", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Bogus", "increase", "unknown legacy stat")]
    [InlineData("Desire", "sideways", "unknown direction")]
    public void Derive_UnknownRow_IsADataError(string stat, string direction, string expected)
    {
        var error = Assert.Throws<DramaConfigurationException>(() => AgendaPropensityDerivation.Derive(
            "bad-event",
            [(stat, direction)]));

        Assert.Contains(expected, error.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// The pack-level proof. Every agenda check's propensity must be exactly the expression rebuilt from its semantic
    /// event's generated <c>FactType</c> effects, over the same actor role. It also pins the dimension universe: only the
    /// six dimensions the legacy stat map names may appear.
    /// </summary>
    [Fact]
    public void EveryAgendaPropensity_IsTheExpressionRebuiltFromItsEventsFactTypeEffects()
    {
        var entries = LoadEntries();
        var factTypes = entries
            .Where(entry => entry.Kind == CatalogKinds.FactType)
            .ToDictionary(entry => entry.EntryId, entry => Assert.IsType<FactType>(entry.Payload), StringComparer.Ordinal);

        var storylets = entries
            .Where(entry => entry.Kind == CatalogKinds.Storylet
                && entry.EntryId is not "om.opportunity"
                && (entry.EntryId.StartsWith("wife.", StringComparison.Ordinal)
                    || entry.EntryId.StartsWith("husband.", StringComparison.Ordinal)
                    || entry.EntryId.StartsWith("om.", StringComparison.Ordinal)
                    || entry.EntryId.StartsWith("bg.", StringComparison.Ordinal)))
            .ToList();

        // B5 (2026-11-28): +3 - om.flirt, om.leading-question, om.proposition.
        // EROTIC-ARC PHASE 3 (2026-12-02): +2 - om.pursue.patient and om.claim.tender are new generated rows, so 33 -> 35.
        Assert.Equal(35, storylets.Count);
        var checkedBeats = 0;
        foreach (var entry in storylets)
        {
            var storylet = Assert.IsType<Storylet>(entry.Payload);

            // D-117 (2026-11-28): husband.interrupt-unaware is UNCONDITIONAL by design - he walks in and registers nothing, so any
            // check would have to allow the noticing its contract forbids. It carries no check and no derived propensity.
            if (string.Equals(entry.EntryId, "husband.interrupt-unaware", StringComparison.Ordinal))
            {
                continue;
            }

            // D-079 (2026-11-26): the four acts whose question is "does she accept" now carry a TWO-SIDED acceptance formula
            // (desire against resistance) instead of the single-event appetite. That formula cannot be expressed as a mean of a
            // effect terms - it has weights, a subtracted side and a bounded ramp - so it is curated by design and covered by
            // DesireAcceptanceTests instead of by this derivation.
            if (DreamGenClone.Domain.RolePlay.Drama.Director.DesireAcceptance.IsAcceptanceFormula(
                Assert.Single(storylet.Checks).Propensity))
            {
                continue;
            }

            var eventId = SemanticEvent(entry);
            Assert.NotNull(eventId);
            Assert.True(factTypes.TryGetValue(eventId, out var factType), $"{entry.EntryId}: no FactType '{eventId}'.");

            var terms = TermsFromEffects(eventId, factType!.Effects)
                .Where(term => !IsCurated(eventId, term.Dimension))
                .ToList();
            var expected = new AgendaPropensityDerivation.EventPropensity(eventId, terms);
            var check = Assert.Single(storylet.Checks);

            // F-003 route 1 (operator ruling 2026-11-29): a HUSBAND Perception beat whose derived propensity reads the
            // legacy DESIRE predictor (sex.libido) replaces that ONE term with the awareness pair - perceptiveness AND
            // attentiveness ("both gate the draw"). This is the second curated extension, and it is scoped by the beat's
            // own class and subject so no other beat can hide behind it; everything else must match the pure derivation.
            if (check.Class == OutcomeClass.Perception
                && string.Equals(check.SubjectRole, "husband", StringComparison.Ordinal)
                && terms.Any(term => string.Equals(term.Dimension, "sex.libido", StringComparison.Ordinal)))
            {
                expected = expected.Replacing(
                    "sex.libido",
                    new AgendaPropensityDerivation.Term("disposition.perceptiveness", 1),
                    new AgendaPropensityDerivation.Term("disposition.attentiveness", 1));
            }

            // C5 (2026-12-01): om.brag carries ONE curated term on top of its derivation - HIS DISCRETION, the leak B4
            // measured as read by nothing he initiates. Scoped by the beat's own id, appended under the same mean rule.
            if (string.Equals(entry.EntryId, "om.brag", StringComparison.Ordinal))
            {
                expected = expected.WithTerm(new AgendaPropensityDerivation.Term("disposition.discretion", -1));
            }

            // The temptation family is the one check whose propensity is "does she cross", so it carries the curated
            // willingness term on top of the generated appetite term. Every other check must match the derivation
            // exactly. The appetite term is still the generated expression (the assertion below rebuilds it), so the
            // anti-hand-tuning guarantee is intact; only the curated resistance wrapper is allowed on top of it.
            var derived = expected.CelFor(check.SubjectRole);
            var expectedPropensity = IsWillingnessCrossing(entry.EntryId)
                ? CrossingPropensity(derived, check.SubjectRole)
                : derived;
            Assert.Equal(expectedPropensity, check.Propensity);

            if (IsWillingnessCrossing(entry.EntryId))
            {
                Assert.Contains("disposition.boundaryFirmness", check.Propensity, StringComparison.Ordinal);
                Assert.Contains("disposition.conscience", check.Propensity, StringComparison.Ordinal);
            }

            // The curated consequences must actually be in the payload; a filter that hid a missing effect would turn
            // this test into a no-op.
            if (CuratedEffectDimensions.TryGetValue(eventId, out var curated))
            {
                foreach (var dimension in curated)
                {
                    Assert.Contains(
                        factType.Effects,
                        effect => effect.StartsWith($"add(agent(a).{dimension},", StringComparison.Ordinal));
                }
            }

            foreach (var term in terms)
            {
                Assert.Contains(term.Dimension, LegacyMappedDimensions);
            }

            checkedBeats++;
        }

        // D-079: the acceptance-formula acts are skipped in the loop. Two carry the two-sided formula today
        // (om.leading-question, om.proposition), so 30 of the 33 family beats are derived checks (33 - 2 - the
        // unconditional husband.interrupt-unaware). EROTIC-ARC PHASE 3 (2026-12-02) adds two more derived rows
        // (om.pursue.patient, om.claim.tender), so the family is 35 and the derived checks are 32.
        Assert.Equal(32, checkedBeats);
    }

    /// <summary>The five beats the design brief names, with the event each enacts and the terms that implies.</summary>
    [Theory]
    [InlineData("wife.keep-distance", "tension-spike", "disposition.impulseControl", "disposition.selfRegard", "affect.tension", "disposition.boundaryFirmness", "affect.arousal", "affect.intoxication", "disposition.conscience", "affect.arousal", "affect.intoxication", "need.attentionDeficit")]
    [InlineData("wife.conceal", "lying-to-husband", "disposition.conscience")]
    [InlineData("wife.confess", "wife-desire-others", "sex.libido", "disposition.conscience", "disposition.selfRegard")]
    
    [InlineData("husband.watchful", "secret-voyeur-watch", "disposition.perceptiveness", "disposition.attentiveness")]
    [InlineData("husband.games", "shared-pleasure", "disposition.perceptiveness", "disposition.attentiveness", "disposition.impulseControl")]
    public void NamedBeat_EnactsTheExpectedSemanticEvent(string entryId, string eventId, params string[] dimensions)
    {
        var entry = LoadEntries().Single(candidate => candidate.Kind == CatalogKinds.Storylet && candidate.EntryId == entryId);
        var storylet = Assert.IsType<Storylet>(entry.Payload);
        Assert.Equal(eventId, SemanticEvent(entry));
        Assert.Contains("semantic-event " + eventId, entry.SourceJson, StringComparison.Ordinal);

        var propensity = Assert.Single(storylet.Checks).Propensity;
        var read = Regex.Matches(propensity, @"agent\([a-z]+\)\.([A-Za-z.]+)")
            .Select(match => match.Groups[1].Value)
            .ToList();
        Assert.Equal(dimensions, read);
    }

    /// <summary>
    /// The numeric comparison the brief asks for, on one sample state (the "nymphomaniac-ish" end of the party wife):
    /// wife impulse control 20, self-regard 30, tension 40, libido 80, conscience 25; the other man libido 60,
    /// assertiveness 40, tension 50; the husband libido 50.
    /// </summary>
    [Fact]
    public void SampleState_ProducesTheDerivedNumbers()
    {
        var state = SampleState();
        var entries = LoadEntries();

        // The temptation check now means the CURATED appetite gate over its derived appetite: appetite 0.63333
        // (impulse 20, self-regard 30, tension 40) and resistance 0.375 (boundary 50, conscience 25). The resistance is
        // far below the gate's 0.55 low band, so the BASE gate is fully open — and REFUSAL-WEAR & NEGLECT-CRACK
        // (2026-11-22) caps the effective gate at 0.95, so the appetite passes through at 0.95 rather than 1.0:
        // 0.63333 x 0.95 = 0.60167. (Before the mechanism this pin was 0.6333; it was left at the older 0.5700 after the
        // cap landed and is corrected here — the comment and the value now agree.)
        Assert.Equal(0.6017m, Rounded(Propensity(entries, "wife.keep-distance", state)));
        Assert.Equal(0.75m, Rounded(Propensity(entries, "wife.conceal", state)));
        Assert.Equal(0.75m, Rounded(Propensity(entries, "wife.confess", state)));
        // om.pursue no longer carries the two-sided acceptance formula (only om.leading-question and om.proposition do
        // today), so this is its derived check on the sample state; the pin follows the formula's current output.
        Assert.Equal(0.5667m, Rounded(Propensity(entries, "om.pursue", state)));
        Assert.Equal(0.5m, Rounded(Propensity(entries, "husband.watchful", state)));
        Assert.Equal(0.8m, Rounded(Propensity(entries, "wife.seek-attention", state)));

        // Every value is in the contract's range, which is why the clamp is present even though the mean cannot leave it.
        foreach (var entryId in new[] { "wife.keep-distance", "wife.conceal", "wife.confess", "om.pursue", "husband.watchful", "wife.seek-attention" })
        {
            var value = Propensity(entries, entryId, state);
            Assert.InRange(value, 0m, 1m);
        }
    }

    private static decimal Propensity(IReadOnlyList<CatalogEntryPayload> entries, string entryId, DramaState state)
    {
        var storylet = Assert.IsType<Storylet>(entries.Single(entry => entry.Kind == CatalogKinds.Storylet && entry.EntryId == entryId).Payload);
        var check = Assert.Single(storylet.Checks);
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal);
        var ids = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = BeckyAgent,
            ["other"] = DeanAgent,
            ["husband"] = KenAgent,
        };
        foreach (var role in storylet.Roles)
        {
            bindings[role.Name] = ids[role.Name];
        }

        var value = CelEvaluator.Evaluate(CelParser.Parse(check.Propensity), DramaFixtures.View(state), bindings);
        return Assert.IsType<decimal>(value);
    }

    private static decimal Rounded(decimal value) => Math.Round(value, 4, MidpointRounding.AwayFromZero);

    /// <summary>The sample state for the report: only the derived dimensions differ from the neutral middle.</summary>
    private static DramaState SampleState()
    {
        var becky = Agent(BeckyAgent, "wife", new()
        {
            ["disposition.impulseControl"] = 20m,
            ["disposition.selfRegard"] = 30m,
            ["affect.tension"] = 40m,
            ["sex.libido"] = 80m,
            ["disposition.conscience"] = 25m,
        });
        var dean = Agent(DeanAgent, "other", new()
        {
            ["sex.libido"] = 60m,
            ["disposition.assertiveness"] = 40m,
            ["affect.tension"] = 50m,
        });
        var ken = Agent(KenAgent, "husband", new()
        {
            ["sex.libido"] = 50m,
        });

        return DramaFixtures.State(
            agents: [becky, dean, ken],
            // REFUSAL-WEAR (2026-11-22): the temptation check's gate now reads the pair's wear, so the sample state needs
            // the wife-other dyad the other fixtures already declare (DramaFixtures.Dyad carries wear 0).
            // D-079: the acceptance formula reads the pair's concealment, so the dyad carries it (DramaFixtures.Dyad seeds the
            // frame dimensions; concealment 50 is the neutral reading and keeps this fixture about the appetite).
            dyads: [DramaFixtures.Dyad(BeckyAgent, DeanAgent)]);
    }

    private static AgentRuntime Agent(string agentId, string role, SortedDictionary<string, decimal> dims)
    {
        var values = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var dimension in GenesisDimensions.RequiredAgentDimensions)
        {
            values[dimension] = 50m;
        }

        // REFUSAL-WEAR & NEGLECT-CRACK (2026-11-22): the two bookkeeping accumulators the crossing gate reads, at 0.
        values[BeatBookkeeping.DeficitDimension] = 0m;
        values[BeatBookkeeping.BumpDimension] = 0m;

        foreach (var pair in dims)
        {
            values[pair.Key] = pair.Value;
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

    private static string? SemanticEvent(CatalogEntryPayload entry)
    {
        using var document = JsonDocument.Parse(entry.SourceJson);
        foreach (var source in document.RootElement.EnumerateArray())
        {
            var detail = source.TryGetProperty("detail", out var value) ? value.GetString() : null;
            if (detail is null)
            {
                continue;
            }

            const string prefix = "semantic-event ";
            var index = detail.IndexOf(prefix, StringComparison.Ordinal);
            if (index < 0)
            {
                continue;
            }

            var eventId = detail[(index + prefix.Length)..].Split(';', 2)[0].Trim();
            return eventId.Length == 0 || eventId.StartsWith('(') ? null : eventId;
        }

        return null;
    }

    /// <summary>True when <paramref name="dimension"/> is a curated (non-mapping) consequence for this event.</summary>
    private static bool IsCurated(string eventId, string dimension)
        => CuratedEffectDimensions.TryGetValue(eventId, out var curated)
            && curated.Contains(dimension, StringComparer.Ordinal);

    /// <summary>
    /// The temptation family: the checks whose question is "does she cross / does she allow it", not "does this event
    /// happen". They carry the curated resistance term on top of the derived appetite term
    /// (<c>AgendaStoryletConverter.WillingnessAwareCrossingPropensity</c>). Kept as a list so a new member is a
    /// reviewable change, not a silent widening.
    /// </summary>
    private static bool IsWillingnessCrossing(string entryId)
        => entryId is "wife.keep-distance" or "wife.keep-distance.witnessed";

    /// <summary>
    /// The exact curated wrapper the converter writes, restated here so the pack is checked against it. REFUSAL-WEAR &amp;
    /// NEGLECT-CRACK (2026-11-22): the wrapper now routes through the ONE shared <see cref="ResistanceGate"/>, so the test
    /// and the converter cannot disagree about the wear / deficit terms or the 0.95 ceiling.
    /// </summary>
    private static string CrossingPropensity(string appetite, string role)
    {
        // D-064 Task 2: the gate reads the line through her transient state (see AgendaStoryletConverter).
        var degrade = $"(0.35 * agent({role}).affect.arousal + 0.25 * agent({role}).affect.intoxication)";
        var boundary = $"max(0, agent({role}).disposition.boundaryFirmness - {degrade}) / 100";
        var conscience = $"max(0, agent({role}).disposition.conscience - {degrade}) / 100";
        var resistance = $"(({boundary} + {conscience}) / 2)";
        var gate = $"clamp(1 - ({resistance} - {AgendaStoryletConverter.CrossingGateLowResistance}) "
            + $"/ ({AgendaStoryletConverter.CrossingGateHighResistance} - {AgendaStoryletConverter.CrossingGateLowResistance}), 0, 1)";
        return $"clamp(({appetite}) * {ResistanceGate.Apply(gate, role, "other")}, 0, 1)";
    }

    /// <summary>Rebuilds the derived terms from the FactType's generated effects: <c>add(agent(a).dim, ±delta)</c>.</summary>
    private static IReadOnlyList<AgendaPropensityDerivation.Term> TermsFromEffects(string eventId, IReadOnlyList<string> effects)
    {
        var terms = new List<AgendaPropensityDerivation.Term>();
        foreach (var effect in effects)
        {
            var match = Regex.Match(effect, @"^add\(agent\(a\)\.([A-Za-z.]+), (-?[0-9.]+)\)$");
            if (!match.Success)
            {
                continue;
            }

            var dimension = match.Groups[1].Value;
            var delta = decimal.Parse(match.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
            terms.Add(new AgendaPropensityDerivation.Term(dimension, delta >= 0m ? 1 : -1));
        }

        Assert.NotEmpty(terms);
        return terms;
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
