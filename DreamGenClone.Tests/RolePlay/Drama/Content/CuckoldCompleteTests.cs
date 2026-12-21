using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Migration;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// CUCKOLD COMPLETE (2026-11-23, THEME-MODEL §2 #7 and §2b): theme 7's ten acts, the exclusion that is structural, the
/// register split by humiliation AND compersion, the two knowledge variants (deliberate and accidental), the boundary with
/// theme 6, the Party's arenas, and the fact that the discovery branch does not apply.
/// <para>
/// The level proofs the brief asks for are the tests named after them; the harness-flag proof, (f), is
/// <c>HarnessPresetPinTests.LevelProofF_…</c> because it needs no drama state. Every proof is deterministic: the acts are
/// evaluated through the real CEL engine against the real generated pack, and selection is driven through the real
/// <see cref="StoryletSelector"/>.
/// </para>
/// </summary>
public sealed class CuckoldCompleteTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    /// <summary>The party scenario declares the hallway the purest form happens in; the fixture uses its id.</summary>
    private const string LivingRoom = "living-room";
    private const string Hallway = "hallway";

    /// <summary>The three mild register groups whose members share a presence shape and can therefore be eligible together.</summary>
    private static readonly string[] InRoomMildWhats =
    [
        "compare", "compare.proud", "compare.ashamed",
        "thank-him", "thank-him.grateful", "thank-him.resentful",
    ];

    private static readonly string[] OutsideMildWhats =
    [
        "wait-in-the-hall", "wait-in-the-hall.eager", "wait-in-the-hall.dreading",
    ];

    /// <summary>The five extreme acts; their own `what` records (kind extreme) exclude one another.</summary>
    private static readonly string[] ExtremeWhats =
    [
        "listen-at-the-door", "watch-not-touch", "serve-them", "watch-and-dismiss", "tell-him",
    ];

    /// <summary>
    /// The target-specific facts plus the sibling `humiliation{what}` records that make every other family act ineligible in
    /// the isolated state. A mild target only needs its own presence-shape siblings disabled (the other shape is excluded by
    /// the gate); an extreme target satisfies every mild gate by existing, so it records all nine mild whats and the other
    /// four extreme whats.
    /// </summary>
    private static List<(string Type, (string Key, object Value)[] Args)> CaseFacts(string id)
    {
        var extras = new List<(string Type, (string Key, object Value)[] Args)>();
        if (string.Equals(id, "humiliate.tell-him", StringComparison.Ordinal))
        {
            // The deliberate told-after reads an exclusion he was kept in.
            extras.Add(H("excluded", ("a", Wife), ("b", Husband), ("how", "hall")));
        }

        if (string.Equals(id, "humiliate.told-blind", StringComparison.Ordinal))
        {
            // His admission already happened: its own guard retires `admit-it` in the accidental state.
            extras.Add(H("facilitated", ("a", Husband), ("b", "wife"), ("what", "admit-it"), ("mode", "asked")));
        }

        // The pairs above are keyed by the act's `what` value, not by the entry id: an entry id is `humiliate.<what>`.
        var what = id.StartsWith("humiliate.", StringComparison.Ordinal) ? id["humiliate.".Length..] : id;
        var isExtreme = ExtremeWhats.Contains(what, StringComparer.Ordinal);
        if (!isExtreme)
        {
            // A mild target only needs its own presence-shape siblings disabled (the other shape is excluded by the gate).
            var sameShapeMild = InRoomMildWhats.Contains(what, StringComparer.Ordinal)
                ? InRoomMildWhats
                : OutsideMildWhats.Contains(what, StringComparer.Ordinal)
                    ? OutsideMildWhats
                    : [];
            foreach (var sibling in sameShapeMild.Where(candidate => !string.Equals(candidate, what, StringComparison.Ordinal)))
            {
                extras.Add(H("humiliation", ("b", Husband), ("kind", "mild"), ("what", sibling)));
            }
        }
        else
        {
            // An extreme target satisfies every mild gate by existing, so it records all nine mild whats.
            foreach (var sibling in InRoomMildWhats.Concat(OutsideMildWhats))
            {
                extras.Add(H("humiliation", ("b", Husband), ("kind", "mild"), ("what", sibling)));
            }
        }

        // The extreme siblings are always excluded by their own records: a mild target's added mild facts satisfy
        // ExtremeEarned, so the extreme acts must be retired explicitly or a waiting scene would also admit the listening
        // one.
        foreach (var sibling in ExtremeWhats.Where(candidate => !string.Equals(candidate, what, StringComparison.Ordinal)))
        {
            extras.Add(H("humiliation", ("b", Husband), ("kind", "extreme"), ("what", sibling)));
        }

        return extras;
    }

    // ── level proof (d): the accidental variant expresses, and never tells her ────────────────────────────────────

    [Fact]
    public void LevelProofD_TheAccidentalVariant_ExpressesAndNeverTellsHer()
    {
        var toldBlind = Act("humiliate.told-blind");

        // The coupling is the gate: he knows and she does not know he knows.
        var blind = GateState(new Night(blind: true, disclosure: false));
        Assert.True(Evaluate(toldBlind.Preconditions, blind));

        // ...and it is the ONLY way in. Without the coupling fact the act is ineligible, even with everything else.
        Assert.False(
            Evaluate(toldBlind.Preconditions, GateState(new Night(blind: false))),
            "without knows-she-does-not there is no accidental telling");

        // Once she has been told he knows, the accidental scene is over: the disclosure supersedes the coupling, and the
        // deliberate acts take over. One state cannot be both variants.
        var disclosed = GateState(new Night(blind: true, disclosure: true));
        Assert.False(Evaluate(toldBlind.Preconditions, disclosed), "a disclosed wife cannot be the accidental scene");
        Assert.True(Evaluate(Act("humiliate.thank-him").Preconditions, disclosed), "the deliberate register is the disclosed one");

        // In the accidental state NO deliberate register act is playable: each needs the disclosure that does not hold, so
        // the engine cannot stage a deliberate humiliation for a wife who does not know.
        var accidental = GateState(new Night(blind: true, disclosure: false));
        foreach (var entry in Storylets().Where(entry =>
                     !string.Equals(entry.Id, "humiliate.told-blind", StringComparison.Ordinal)
                     && !string.Equals(entry.Id, "humiliate.admit-it", StringComparison.Ordinal)))
        {
            Assert.False(
                Evaluate(entry.Payload.Preconditions, accidental),
                entry.Id + " must not be playable in the accidental state");
        }

        // THE CONTRACT MUST NOT TELL HER: the act's own mustNot forbids every line that would, and its mustInclude says
        // she does not find out in this beat.
        var include = string.Join(" ", toldBlind.Contract.MustInclude);
        Assert.Contains("she does not know she is doing it", include, StringComparison.Ordinal);
        Assert.Contains("she must not find out in this beat", include, StringComparison.Ordinal);
        var forbid = string.Join(" ", toldBlind.Contract.MustNot);
        Assert.Contains("her learning that he knows", forbid, StringComparison.Ordinal);
        Assert.Contains("him saying or implying that he knew", forbid, StringComparison.Ordinal);

        // ...and it writes no knowledge fact at all: the coupling stays his, and no fact can tell her.
        var written = WrittenFactTypes(toldBlind);
        Assert.Contains("humiliation", written);
        Assert.DoesNotContain("encouragement-known", written);
        Assert.DoesNotContain("discovered", written);
        Assert.DoesNotContain("asked", written);
        Assert.DoesNotContain("told", written);
        Assert.DoesNotContain("knows-she-does-not", written);

        // The deliberate told-after is a different act with the opposite knowledge: it needs the disclosure and an
        // exclusion he was kept in.
        var deliberateGate = Act("humiliate.tell-him").Preconditions;
        Assert.Contains("exists(fact('encouragement-known', {a: husband, b: wife}))", deliberateGate, StringComparison.Ordinal);
        Assert.DoesNotContain("knows-she-does-not", deliberateGate, StringComparison.Ordinal);
        Assert.Contains("exists(fact('excluded', {b: husband}))", deliberateGate, StringComparison.Ordinal);
    }

    // ── the registers ────────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void TheRegisters_AreChosenByHumiliationAndCompersion_NotByAPhase()
    {
        // The exact expressions, as the converter states them and as the pack carries them.
        Assert.Equal("agent(husband).disposition.humiliation >= 26", CuckoldActConverter.MildRegister);
        Assert.Equal(
            "agent(husband).disposition.humiliation >= 56"
            + " and (agent(husband).disposition.humiliation - agent(husband).disposition.compersion) >= 30",
            CuckoldActConverter.ExtremeRegister);
        Assert.Equal(
            "agent(husband).disposition.humiliation >= agent(husband).disposition.compersion",
            CuckoldActConverter.Dominance);
        Assert.Equal(
            "exists(fact('humiliation', {b: husband, kind: 'mild'}))",
            CuckoldActConverter.ExtremeEarned);

        // No phase, no step, no clock: the register expressions are pure state readings.
        foreach (var expression in new[]
                 {
                     CuckoldActConverter.MildRegister, CuckoldActConverter.ExtremeRegister,
                     CuckoldActConverter.Dominance, CuckoldActConverter.ExtremeEarned,
                 })
        {
            Assert.DoesNotContain("world.", expression, StringComparison.Ordinal);
            Assert.DoesNotContain("step", expression, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("ignited", expression, StringComparison.Ordinal);
        }

        // The bands, asserted through the pack's own acts.
        var mild = Act("humiliate.thank-him");
        var extreme = Act("humiliate.watch-not-touch");

        // Mild is the floor and has no ceiling; extreme needs the dimension's top band AND net desire, and is earned.
        Assert.True(Evaluate(mild.Preconditions, GateState(new Night(humiliation: 26m, compersion: 26m))));
        Assert.False(Evaluate(mild.Preconditions, GateState(new Night(humiliation: 25m, compersion: 25m))));
        Assert.False(Evaluate(extreme.Preconditions, GateState(new Night(humiliation: 55m, compersion: 10m))));

        // Humiliation 56 with compersion 30 (net 26) does NOT reach the extreme register...
        Assert.False(
            Evaluate(extreme.Preconditions, GateState(new Night(humiliation: 56m, compersion: 30m), [Mild()])),
            "net 26 must stay mild");
        // ...while humiliation 56 with compersion 26 (net 30) does.
        Assert.True(
            Evaluate(extreme.Preconditions, GateState(new Night(humiliation: 56m, compersion: 26m), [Mild()])),
            "net 30 reaches the extreme register");

        // The compersion term is what the humiliation-only band could not say: the SAME humiliation 90 is mild for the
        // grateful husband (compersion 65, net 25) and extreme for the man her pleasure does not hold (compersion 55,
        // net 35).
        Assert.False(
            Evaluate(extreme.Preconditions, GateState(new Night(humiliation: 90m, compersion: 65m), [Mild()])),
            "a grateful husband's net keeps him mild");
        Assert.True(
            Evaluate(extreme.Preconditions, GateState(new Night(humiliation: 90m, compersion: 55m), [Mild()])),
            "the same humiliation with a smaller compersion reaches the extreme register");

        // The extreme register names the forms: denial (watch-not-touch), dismissal (watch-and-dismiss) and service
        // (serve-them); the mild forms are comparison, waiting and thanks.
        foreach (var id in new[] { "humiliate.watch-not-touch", "humiliate.watch-and-dismiss", "humiliate.serve-them" })
        {
            Assert.Contains("kind: 'extreme'", string.Join(" ", Act(id).Effects), StringComparison.Ordinal);
        }

        foreach (var id in new[]
                 {
                     "humiliate.thank-him", "humiliate.thank-him.grateful", "humiliate.thank-him.resentful",
                     "humiliate.compare", "humiliate.compare.proud", "humiliate.compare.ashamed",
                     "humiliate.wait-in-the-hall", "humiliate.wait-in-the-hall.eager",
                     "humiliate.wait-in-the-hall.dreading",
                 })
        {
            Assert.Contains("kind: 'mild'", string.Join(" ", Act(id).Effects), StringComparison.Ordinal);
        }
    }

    // ── discovery does not apply ─────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void TheDiscoveryBranch_CannotFireOnACuckoldNight()
    {
        // (i) THEME-MODEL MIGRATION (2026-11-24, changed expectation): discovery is a BRANCH, not a theme, so there is no
        // discovery spark to refuse slots-full and no pair to allowlist. The branch acts are refused by their own knowledge
        // gate instead: a cuckold night commits `encouragement-known`, so no discovery act can fire.
        Assert.False(ThemeIgnition.Compatible("threesome-exclusion", "public-discovery"));
        Assert.DoesNotContain(
            ThemeIgnition.CompatibleTable(),
            pair => pair.Contains("public-discovery", StringComparison.Ordinal));
        Assert.DoesNotContain(
            ThemeIgnition.IncompatibleTable(),
            pair => pair.Contains("public-discovery", StringComparison.Ordinal));

        // (ii) The cuckold acts write no discovery fact: nothing in the family can make a notice, evidence or a discovery.
        string[] discoveryFacts =
        [
            "noticed", "suspected", "evidence-found", "discovered", "hides-knows", "knows-she-does-not", "near-discovery",
            "asked",
        ];
        foreach (var entry in Storylets())
        {
            var written = WrittenFactTypes(entry.Payload);
            foreach (var discovery in discoveryFacts)
            {
                Assert.DoesNotContain(discovery, written);
            }
        }

        // (iii) The discovery acts are ineligible in the cuckold state itself: every one carries the knowledge gate, and
        // the cuckold night has committed `encouragement-known`.
        var state = GateState(new Night());
        foreach (var id in new[]
                 {
                     "discovery.someone-notices", "discovery.evidence-appears", "discovery.near-catch", "discovery.the-question",
                 })
        {
            Assert.Contains(
                "not exists(fact('encouragement-known', {a: husband, b: wife}))",
                Act(id).Preconditions,
                StringComparison.Ordinal);
            Assert.DoesNotContain("theme-ignited", Act(id).Preconditions, StringComparison.Ordinal);
            Assert.False(Evaluate(Act(id).Preconditions, state), id + " must be ineligible on a cuckold night");
        }

        // (iv) The reason is knowledge, not luck: the cuckold night's husband KNOWS (the deliberate acts require the
        // disclosure; the accidental one requires the coupling). A night where he finds out is the discovery branch, not
        // this theme — THEME-MODEL §2b gives Cuckold the knowledge row `knows`, and its ignition gate is the humiliation
        // state.
        Assert.Contains("encouragement-known", Act("humiliate.thank-him").Preconditions, StringComparison.Ordinal);
        Assert.Contains("knows-she-does-not", Act("humiliate.told-blind").Preconditions, StringComparison.Ordinal);
        Assert.Contains("disposition.humiliation", Act("humiliate.thank-him").Preconditions, StringComparison.Ordinal);
    }

    // ── the two knowledge variants are disjoint ─────────────────────────────────────────────────────────────────

    [Fact]
    public void TheTwoKnowledgeVariants_AreDisjoint_AndTheDeliberateOneStartsFromHisAdmission()
    {
        var deliberate = GateState(new Night());
        var blind = GateState(new Night(blind: true, disclosure: false));

        Assert.True(Evaluate(Act("humiliate.thank-him").Preconditions, deliberate));
        Assert.False(Evaluate(Act("humiliate.thank-him").Preconditions, blind));
        Assert.False(Evaluate(Act("humiliate.told-blind").Preconditions, deliberate));
        Assert.True(Evaluate(Act("humiliate.told-blind").Preconditions, blind));

        // The deliberate knowledge is not inferred: it is the disclosure fact, and the family writes it itself in
        // `humiliate.admit-it` (his confession) — an act the humiliation-dominant husband can reach without the stag
        // family's encouragement band.
        var admission = Act("humiliate.admit-it");
        Assert.Equal("husband", admission.Initiator.Role);
        Assert.Contains("fact('encouragement-known'", string.Join(" ", admission.Effects), StringComparison.Ordinal);
        Assert.DoesNotContain("disposition.encouragement", admission.Preconditions, StringComparison.Ordinal);
        Assert.Contains("agent(husband).disposition.humiliation", admission.Preconditions, StringComparison.Ordinal);

        // Before it she does not know; after it she does, and the deliberate register opens.
        var before = GateState(new Night(disclosure: false, encounter: false));
        var after = GateState(new Night(encounter: false), [H("encouragement-known", ("a", Husband), ("b", Wife))]);
        Assert.True(Evaluate(admission.Preconditions, before));
        Assert.False(Evaluate(Act("humiliate.thank-him").Preconditions, before));
        Assert.True(Evaluate(Act("humiliate.thank-him").Preconditions, after));
        Assert.False(Evaluate(admission.Preconditions, after), "the disclosure happens once");

        // The two told-after forms bind no other man, so the beat cannot invent a witness; the structural forms bind all
        // three, with the husband kept out of the room.
        Assert.Equal(2, admission.Roles.Count);
        Assert.Equal(2, Act("humiliate.tell-him").Roles.Count);
        Assert.Equal(2, Act("humiliate.told-blind").Roles.Count);
        Assert.Equal(3, Act("humiliate.wait-in-the-hall").Roles.Count);
        Assert.Equal(3, Act("humiliate.listen-at-the-door").Roles.Count);
    }

    // ── helpers ────────────────────────────────────────────────────────────────────────────────────────────────

    private static string Report(EligibilityReport report)
        => string.Join("; ", report.Candidates.Select(candidate =>
            candidate.StoryletId + (candidate.Eligible ? "=eligible" : "=[" + string.Join(",", candidate.Failed) + "]")));

    /// <summary>The Party's own declaration: its places and its activity arenas, read from the generated pack.</summary>
    private static ScenarioSetup PartyScenario()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "ScenarioSetup");
        foreach (var file in Directory.EnumerateFiles(directory, "*.md").Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = (ScenarioSetup)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            if (string.Equals(payload.TimeframeId, "timeframe.the-party", StringComparison.Ordinal))
            {
                return payload;
            }
        }

        throw new InvalidOperationException("the pack has no Party scenario");
    }

    private static StoryletEntry Entry(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 1, (Storylet)payload);
    }

    private static Storylet Act(string id) => Entry(id).Payload;

    private static IReadOnlyList<StoryletEntry> Storylets()
        => Directory.EnumerateFiles(
                Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet"),
                "humiliate.*.md")
            .Order(StringComparer.Ordinal)
            .Select(file => Entry(Path.GetFileNameWithoutExtension(file)))
            .ToList();

    private static DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ArcRecognizer ArcRecognizer(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "ArcRecognizer", id + ".md")));
        return (DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ArcRecognizer)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
    }

    private static (string Type, (string Key, object Value)[] Args) H(string type, params (string Key, object Value)[] args)
        => (type, args);

    private static (string Type, (string Key, object Value)[] Args) Mild()
        // `compare`'s record, so the mild act the extreme register is earned by is NOT the record of either mild act a
        // proof may evaluate next (`thank-him` and `compare` each refuse their own).
        => H("humiliation", ("b", Husband), ("kind", "mild"), ("what", "compare"));

    /// <summary>The dimension state a proof starts from, parameterised by exactly the numbers the family reads.</summary>
    private sealed record Night(
        decimal humiliation = 80m,
        decimal compersion = 10m,
        decimal wifeAssertiveness = 60m,
        decimal wifeWarmth = 50m,
        decimal wifeThrill = 60m,
        string husbandPlace = LivingRoom,
        decimal husbandVoyeurism = 20m,
        decimal husbandEncouragement = 60m,
        decimal husbandTension = 40m,
        bool disclosure = true,
        bool blind = false,
        bool encounter = true,
        bool excluded = false);

    /// <summary>The committed facts of one night, from the cast and the case's extras.</summary>
    private static List<(string Type, (string Key, object Value)[] Args)> NightFacts(
        Night night,
        IReadOnlyList<(string Type, (string Key, object Value)[] Args)>? extra = null)
    {
        var facts = new List<(string Type, (string Key, object Value)[] Args)>
        {
            H("theme-ignited", ("theme", "threesome-exclusion"), ("slot", "dominant"), ("class", "scene-transforming"), ("step", 1m)),
        };

        if (night.encounter)
        {
            facts.Add(H("intimacy-step", ("a", Wife), ("b", Other), ("code", "2b"), ("scene", 1m)));
        }

        // The arrangement in play (the family's own gate): a desire of hers is on the record, so a mild beat does not need
        // the encounter itself. `desire-spoken` is the lightest of the four terms and disables none of the acts.
        facts.Add(H("desire-spoken", ("a", Wife), ("b", Other)));

        if (night.disclosure)
        {
            facts.Add(H("encouragement-known", ("a", Husband), ("b", Wife)));
        }

        if (night.blind)
        {
            facts.Add(H("knows-she-does-not", ("a", Husband), ("b", Wife)));
        }

        if (night.excluded)
        {
            facts.Add(H("excluded", ("a", Wife), ("b", Husband), ("how", "hall")));
        }

        if (extra is not null)
        {
            facts.AddRange(extra);
        }

        return facts;
    }

    private static FakeCelState GateState(
        Night night,
        IReadOnlyList<(string Type, (string Key, object Value)[] Args)>? extra = null,
        string? location = null)
    {
        var state = new FakeCelState();
        var place = location ?? LivingRoom;
        state.SetPresence(Wife, place);
        state.SetPresence(Other, place);
        state.SetPresence(Husband, string.Equals(night.husbandPlace, LivingRoom, StringComparison.Ordinal) ? place : night.husbandPlace);
        state.SetDyadDimension(Wife, Husband, "love", 60m);
        state.SetDyadDimension(Wife, Other, "attraction", 50m);
        state.SetLocationPrivacy(Wife, 50m);
        state.SetSession("scene.number", 1m);

        state.SetAgentDimension(Wife, "disposition.assertiveness", night.wifeAssertiveness);
        state.SetAgentDimension(Wife, "disposition.warmth", night.wifeWarmth);
        state.SetAgentDimension(Wife, "affect.thrill", night.wifeThrill);
        state.SetAgentDimension(Wife, "affect.guilt", 20m);
        state.SetAgentDimension(Wife, "affect.arousal", 40m);
        state.SetAgentDimension(Wife, "affect.tension", 10m);
        state.SetAgentDimension(Wife, "disposition.receptivity", 60m);
        state.SetAgentDimension(Wife, "disposition.boundaryFirmness", 40m);
        state.SetAgentDimension(Wife, "disposition.selfRegard", 60m);
        state.SetAgentDimension(Wife, "disposition.riskTolerance", 50m);
        state.SetAgentDimension(Wife, "disposition.manipulativeness", 50m);
        state.SetAgentDimension(Wife, "disposition.exhibitionism", 40m);
        state.SetAgentDimension(Wife, "need.attention", 50m);
        state.SetAgentDimension(Wife, "need.novelty", 50m);
        state.SetAgentDimension(Other, "affect.arousal", 50m);
        state.SetAgentDimension(Other, "affect.thrill", 40m);
        state.SetAgentDimension(Other, "need.intimacy", 50m);
        state.SetAgentDimension(Other, "drive.pursuit", 60m);
        state.SetAgentDimension(Husband, "disposition.humiliation", night.humiliation);
        state.SetAgentDimension(Husband, "disposition.compersion", night.compersion);
        state.SetAgentDimension(Husband, "disposition.voyeurism", night.husbandVoyeurism);
        state.SetAgentDimension(Husband, "disposition.encouragement", night.husbandEncouragement);
        state.SetAgentDimension(Husband, "disposition.jealousy", 0m);
        state.SetAgentDimension(Husband, "disposition.attentiveness", 60m);
        state.SetAgentDimension(Husband, "disposition.perceptiveness", 50m);
        state.SetAgentDimension(Husband, "disposition.selfRegard", 60m);
        state.SetAgentDimension(Husband, "affect.tension", night.husbandTension);
        state.SetAgentDimension(Husband, "affect.arousal", 40m);
        state.SetAgentDimension(Husband, "affect.confidence", 50m);
        state.SetAgentDimension(Husband, "affect.jealousy", 0m);
        state.SetAgentDimension(Husband, "need.novelty", 50m);

        foreach (var (type, args) in NightFacts(night, extra))
        {
            var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
            foreach (var (key, value) in args)
            {
                values[key] = value;
            }

            state.AddFact(type, values, 30);
        }

        return state;
    }

    /// <summary>
    /// The state both act tables are swept in: the three in one room, the knowledge pair the stag acts need, the arrangement
    /// the cuckold acts need, and an exclusion the told-after acts can read. Only the two numbers change.
    /// </summary>
    private static FakeCelState BoundaryState(
        decimal humiliation,
        decimal compersion,
        decimal encouragement = 60m,
        decimal voyeurism = 70m)
    {
        var state = new FakeCelState();
        foreach (var agent in new[] { Wife, Other, Husband })
        {
            state.SetPresence(agent, LivingRoom);
        }

        state.SetDyadDimension(Wife, Husband, "love", 60m);
        state.SetDyadDimension(Wife, Other, "attraction", 50m);
        state.SetLocationPrivacy(Wife, 50m);
        state.SetSession("scene.number", 1m);

        state.SetAgentDimension(Wife, "disposition.assertiveness", 60m);
        state.SetAgentDimension(Wife, "disposition.warmth", 50m);
        state.SetAgentDimension(Wife, "affect.thrill", 60m);
        state.SetAgentDimension(Wife, "affect.guilt", 20m);
        state.SetAgentDimension(Wife, "affect.arousal", 40m);
        state.SetAgentDimension(Wife, "affect.tension", 10m);
        state.SetAgentDimension(Wife, "disposition.receptivity", 60m);
        state.SetAgentDimension(Wife, "disposition.boundaryFirmness", 40m);
        state.SetAgentDimension(Wife, "disposition.selfRegard", 60m);
        state.SetAgentDimension(Wife, "disposition.riskTolerance", 50m);
        state.SetAgentDimension(Wife, "disposition.manipulativeness", 50m);
        state.SetAgentDimension(Wife, "disposition.exhibitionism", 40m);
        state.SetAgentDimension(Wife, "need.attention", 50m);
        state.SetAgentDimension(Other, "affect.arousal", 50m);
        state.SetAgentDimension(Other, "affect.thrill", 40m);
        state.SetAgentDimension(Other, "need.intimacy", 50m);
        state.SetAgentDimension(Other, "drive.pursuit", 60m);
        state.SetAgentDimension(Husband, "disposition.humiliation", humiliation);
        state.SetAgentDimension(Husband, "disposition.compersion", compersion);
        state.SetAgentDimension(Husband, "disposition.encouragement", encouragement);
        state.SetAgentDimension(Husband, "disposition.voyeurism", voyeurism);
        state.SetAgentDimension(Husband, "disposition.jealousy", 0m);
        state.SetAgentDimension(Husband, "disposition.attentiveness", 60m);
        state.SetAgentDimension(Husband, "disposition.perceptiveness", 50m);
        state.SetAgentDimension(Husband, "affect.tension", 10m);
        state.SetAgentDimension(Husband, "affect.arousal", 40m);
        state.SetAgentDimension(Husband, "affect.confidence", 50m);
        state.SetAgentDimension(Husband, "affect.jealousy", 0m);

        // The stag family's knowledge pair and the cuckold family's arrangement and exclusion records: present in the sweep
        // so the ONLY difference between a stag-eligible and a cuckold-eligible state is the two numbers. The committed mild
        // humiliation is `thank-him`'s record, so `compare` (whose own guard is its own record) is the mild act the sweep
        // can observe on both sides.
        state.AddFact("theme-ignited", Args(("theme", "stag-vixen"), ("slot", "dominant"), ("class", "scene-transforming"), ("step", 1m)), 30);
        state.AddFact("theme-ignited", Args(("theme", "threesome-exclusion"), ("slot", "dominant"), ("class", "scene-transforming"), ("step", 1m)), 30);
        state.AddFact("encouragement-known", Args(("a", Husband), ("b", Wife)), 30);
        state.AddFact("accepted", Args(("a", Husband), ("b", Wife)), 30);
        state.AddFact("intimacy-step", Args(("a", Wife), ("b", Other), ("code", "2b"), ("scene", 1m)), 40);
        state.AddFact("facilitated", Args(("a", Husband), ("b", "wife"), ("what", "admit-it"), ("mode", "asked")), 40);
        state.AddFact("no-exclusion", Args(("a", Husband), ("b", Wife)), 60);
        state.AddFact("excluded", Args(("a", Wife), ("b", Husband), ("how", "hall")), 60);
        state.AddFact("humiliation", Args(("a", Wife), ("b", Husband), ("kind", "mild"), ("what", "thank-him")), 60);
        return state;
    }

    private static bool Evaluate(string precondition, FakeCelState state)
        => (bool)CelEvaluator.Evaluate(CelParser.Parse(precondition), state, Bindings());

    private static SortedDictionary<string, object> Bindings()
        => new(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
            ["husband"] = Husband,
        };

    private static SortedDictionary<string, object> Args(params (string Key, object Value)[] args)
    {
        var result = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            result[key] = value;
        }

        return result;
    }

    /// <summary>The spark proofs read a three-cast state: the wife's three terms, his humiliation, and presence.</summary>
    private static FakeCelState SparkCast(decimal humiliation, decimal compersion)
    {
        var state = new FakeCelState();
        foreach (var agent in new[] { Wife, Other, Husband })
        {
            state.SetPresence(agent, LivingRoom);
        }

        state.SetDyadDimension(Wife, Husband, "love", 60m);
        state.SetAgentDimension(Wife, "disposition.assertiveness", 60m);
        state.SetAgentDimension(Wife, "disposition.warmth", 50m);
        state.SetAgentDimension(Wife, "affect.thrill", 60m);
        state.SetAgentDimension(Husband, "disposition.humiliation", humiliation);
        state.SetAgentDimension(Husband, "disposition.compersion", compersion);
        state.SetAgentDimension(Husband, "disposition.attentiveness", 60m);
        state.SetAgentDimension(Husband, "disposition.encouragement", 20m);
        state.SetAgentDimension(Husband, "disposition.jealousy", 0m);
        state.SetAgentDimension(Husband, "disposition.voyeurism", 20m);
        state.SetAgentDimension(Husband, "affect.tension", 10m);
        return state;
    }

    private static SparkCandidate Spark(string id, string theme, string? condition, string themeClass = "scene-transforming", string? husband = Husband)
    {
        var storylet = new Storylet(
            new StoryletInitiator("wife", null),
            new StoryletIntention("agent(wife).need.attention >= 0", "agent(wife).need.attention"),
            [new StoryletRole("wife", "true", true, 0), new StoryletRole("other", "true", true, 1)],
            "true",
            "7",
            ["theme:" + theme, "content:theme", "agenda:attention-seeking"],
            [],
            [],
            new StoryletContract([], [], "stop", []),
            "tempo.steady",
            new MinuteRange(10, 20),
            new MinuteRange(0, 0),
            new IntensityBand(1, 3),
            new StoryletCooldown(null, 3, new StoryletScope()),
            [],
            null,
            ThemeClass: themeClass,
            ThemeStage: "spark",
            ThemeCondition: condition);
        return new SparkCandidate(new StoryletEntry(id, 1, storylet), theme, themeClass, condition, true, null, Wife, Other, husband);
    }

    private static ThemeState LiveCuckold()
        => ThemeState.None with
        {
            Live = [new LiveTheme("threesome-exclusion", ThemeSlot.Dominant, "scene-transforming", 1, "ignited", 1)],
        };

    private static SelectionOutcome Select(
        IReadOnlyList<StoryletEntry> storylets,
        ThemeState themes,
        IReadOnlyList<(string Type, (string Key, object Value)[] Args)> facts,
        int step,
        Night night)
    {
        var agents = new List<AgentRuntime>
        {
            With(
                DramaFixtures.Agent(Wife, "wife", arousal: 40m),
                ("affect.thrill", night.wifeThrill),
                ("affect.guilt", 20m),
                ("disposition.assertiveness", night.wifeAssertiveness),
                ("disposition.warmth", night.wifeWarmth),
                ("disposition.receptivity", 60m),
                ("need.novelty", 50m)),
            With(DramaFixtures.Agent(Other, "other"), ("affect.arousal", 50m), ("affect.thrill", 40m), ("drive.pursuit", 60m)),
            With(
                DramaFixtures.Agent(
                    Husband,
                    "husband",
                    location: string.Equals(night.husbandPlace, LivingRoom, StringComparison.Ordinal) ? LivingRoom : night.husbandPlace),
                ("disposition.humiliation", night.humiliation),
                ("disposition.compersion", night.compersion),
                ("disposition.encouragement", night.husbandEncouragement),
                ("disposition.voyeurism", night.husbandVoyeurism),
                ("disposition.jealousy", 0m),
                ("disposition.attentiveness", 60m),
                ("disposition.perceptiveness", 50m),
                ("disposition.selfRegard", 60m),
                ("affect.tension", night.husbandTension),
                ("affect.arousal", 40m),
                ("affect.confidence", 50m),
                ("need.novelty", 50m),
                ("affect.jealousy", 0m)),
        };

        var wifeOther = new DyadRuntime(
            Wife,
            Other,
            null,
            new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                ["trust"] = 40m, ["attraction"] = 50m, ["concealment"] = 10m, ["opportunity"] = 50m,
            });
        var marriage = DramaFixtures.Dyad(Wife, Husband);

        var committed = new List<Fact>();
        var index = 0;
        foreach (var (type, args) in facts)
        {
            committed.Add(DramaFixtures.MakeFact("f-" + index++, type, clockMinute: 300, args));
        }

        var state = DramaFixtures.State(agents: agents, dyads: [wifeOther, marriage], facts: committed, clockMinute: 300, stepIndex: step);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, storylets, view);

        return StoryletSelector.TrySelect(new SelectionRequest(
            storylets,
            agents,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            step,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            new SceneSelectionContext(IsOpen: false, PairTogether: true, GapActive: false),
            Affair: null,
            Themes: themes));
    }

    private static AgentRuntime With(AgentRuntime agent, params (string Path, decimal Value)[] dimensions)
    {
        var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal);
        foreach (var (path, value) in dimensions)
        {
            dims[path] = value;
        }

        return agent with { Dims = dims };
    }

    private static IReadOnlyList<string> WrittenFactTypes(Storylet payload)
    {
        var types = new List<string>();
        foreach (var effect in payload.Effects)
        {
            types.AddRange(Facts(effect));
        }

        foreach (var check in payload.Checks)
        {
            foreach (var outcome in check.Outcomes)
            {
                foreach (var effect in outcome.Effects)
                {
                    types.AddRange(Facts(effect));
                }
            }
        }

        return types;
    }

    private static IEnumerable<string> Facts(string expression)
    {
        foreach (var type in FactCalls(CelParser.Parse(expression)))
        {
            yield return type;
        }
    }

    private static IEnumerable<string> FactCalls(CelExpression expression)
    {
        switch (expression)
        {
            case CelCall call:
                if (call.Target is CelIdentifier { Name: "fact" }
                    && call.Arguments.Count > 0
                    && call.Arguments[0].Value is CelString factType)
                {
                    yield return factType.Value;
                }

                foreach (var argument in call.Arguments)
                {
                    foreach (var nested in FactCalls(argument.Value))
                    {
                        yield return nested;
                    }
                }

                break;
            case CelMember member:
                foreach (var nested in FactCalls(member.Target))
                {
                    yield return nested;
                }

                break;
            case CelUnary unary:
                foreach (var nested in FactCalls(unary.Operand))
                {
                    yield return nested;
                }

                break;
            case CelBinary binary:
                foreach (var nested in FactCalls(binary.Left).Concat(FactCalls(binary.Right)))
                {
                    yield return nested;
                }

                break;
            case CelConditional conditional:
                foreach (var nested in FactCalls(conditional.Condition)
                    .Concat(FactCalls(conditional.WhenTrue))
                    .Concat(FactCalls(conditional.WhenFalse)))
                {
                    yield return nested;
                }

                break;
            case CelList list:
                foreach (var item in list.Items)
                {
                    foreach (var nested in FactCalls(item))
                    {
                        yield return nested;
                    }
                }

                break;
            case CelObject obj:
                foreach (var field in obj.Fields)
                {
                    foreach (var nested in FactCalls(field.Value))
                    {
                        yield return nested;
                    }
                }

                break;
        }
    }
}
