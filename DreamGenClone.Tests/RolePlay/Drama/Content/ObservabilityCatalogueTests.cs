using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// ARCHITECTURE-V2 section 14 (amended 2026-11-10): the committed catalogue classifies every fact type. The engine's gate
/// depends on this classification being explicit in the pack, so the pack itself is the assertion target: all load-bearing
/// types declare <c>observability</c>, and the interpretive set is exactly the design's list - the ones a model reading
/// prose can only guess at, and which therefore may never reject a step as a prose-originated fact.
/// </summary>
public sealed class ObservabilityCatalogueTests
{
    private const string PackRelativePath = "content/drama/FactType";

    [Fact]
    public void EveryFactTypeInThePack_DeclaresItsObservability()
    {
        var payloads = ReadPayloads();
        // 74 before S1 (FINISH-SYSTEM-DESIGN): +4 for the finish family — `finish`, `scene-open`, `scene-close` and
        // `climax-event` (pack 1.3.0, 471 entries). +3 for the presence family (AWARENESS-PROFILES-FIT): `seen` (the
        // engine's sighting), `concealed` (a lone watcher) and `cover` (a dyad under one cover), all Texture, so the
        // load-bearing count is unchanged and the texture count moves by three. +2 for the frame's recorded events
        // (S3, SCENE-FRAMING DESIGN E.3): `cover-change` and `opportunity-change`, both Texture, so again the
        // load-bearing count is unchanged and the texture count moves by two (81 -> 83, 27 -> 29). +2 for S4
        // (SCENE-FRAMING DESIGN D.5/D.6): `watch-response` (the watcher's recorded choice) and `recorded` (the standing
        // recording), both Texture, so the load-bearing count stays 54 and the texture count moves by two (83 -> 85,
        // 29 -> 31). +1 for THEMES-IGNITE (2026-11-21): `theme-ignited` (the live-slot record), Texture, so 85 -> 86 and
        // 31 -> 32. +2 for the four approved changes (2026-11-21 night): `theme-window` (the pause record) and
        // `displayed` (the exhibition focus fact), both Texture, so 86 -> 88 and 32 -> 34. +3 for HUSBAND-DISPOSITION
        // (2026-11-21): `facilitated` (his record of making it happen), `humiliation` (his degradation) and
        // `encouragement-known` (the one disclosure that makes her know), all Texture, so 88 -> 91 and 34 -> 37. None is
        // load-bearing: the classification is unchanged at 54. +7 for THEME-FOCUS-ACTS (COHESION STAGE 2, 2026-11-22):
        // `slipped-away`, `returned-composed`, `admired-detail` and `facade-hidden` (Texture, 37 -> 41) and
        // `mark-hidden`, `attention-taken` and `nearly-seen` (LoadBearing, 54 -> 57, of which the first two are
        // Interpretive readings of the scene and `nearly-seen` is an observable near-catch), so 91 -> 98.
        // +4 for PUBLIC-FACADE-ACTS (2026-11-23): `facade-stepped-aside` and `facade-display` (Texture, 41 -> 43) and
        // `facade-cover-touch` and `facade-held` (LoadBearing, 57 -> 59; the second is an Interpretive reading — "the
        // front is intact" is a judgement about the scene, not an event), so 98 -> 102. +1 for the same work's tableau:
        // `at-table` (Texture, 43 -> 44) — the table affordance a CEL precondition can read instead of the location's
        // surfaces, written by `world.at-the-table` — so 102 -> 103. +3 for HUSBAND-KNOWLEDGE (2026-11-23):
        // `watched` (LoadBearing/Observable: he watched, and the concealment is the channel), 59 -> 60; and
        // `knows-she-does-not` + `accepted` (Texture/Interpretive engine bookkeeping), 44 -> 46 — so 103 -> 106.
        // +4 for STEP 1 — THE PARTY AS CONCURRENT ARENAS (2026-11-23): `gathered` (LoadBearing/Observable: the three are
        // in one room, and the movement beats gate on it) and `both-absent` (LoadBearing/Observable: the couple are both
        // out of the party while it is still going on — the fact a room notices and discovery reads), so the load-bearing
        // count moves 60 -> 62; and `joined-activity` + `left-activity` (Texture/Observable: who took up what, in words),
        // so the texture count moves 46 -> 48 — 106 -> 110.
        // +1 for UNDER-HIS-NOSE COMPLETE (2026-11-23): `facade-seen` (Texture/Observable: the concealed act the knowing
        // husband sees and does not acknowledge), so the texture count moves 48 -> 49 — 110 -> 111.
        // +1 for STAG COMPLETE (2026-11-23): `watched-openly` (LoadBearing/Observable: he stayed and watched, in the open
        // and by agreement — the record of the mode the night took when he did not join), so the load-bearing count moves
        // 62 -> 63 and the texture count stays 49 — 111 -> 112.
        // +1 for CUCKOLD COMPLETE (2026-11-23): `excluded` (LoadBearing/Observable: the structural exclusion, with `how` =
        // hall/door/no-touch/dismissed — the fact four acts write and `humiliate.tell-him` reads), so the load-bearing
        // count moves 63 -> 64 and the texture count stays 49 — 112 -> 113.
        // +2 for AWAKENING COMPLETE (2026-11-23): `initiative-taken` (LoadBearing/Observable: she took the initiative and
        // the form it took — the fact the five awakening acts write and the family's later acts read) and
        // `awakening-drift` (Texture/Observable: the engine's permanent-move record, never perceived by a character), so
        // the load-bearing count moves 64 -> 65, the texture count moves 49 -> 50 — 113 -> 115.
        // +2 for THE AFFAIR AND THE FLING (2026-11-23): `alibi` (LoadBearing/Observable/Disclosure: the cover story she
        // tells him, with `what` — the fact the suspicion pass reads and the near-miss act tests) and `lovers-before`
        // (Texture/Observable: the dyad's history, never perceived in prose — the fact the two themes are separated by), so
        // the load-bearing count moves 65 -> 66, the texture count moves 50 -> 51 — 115 -> 117.
        // +8 for MULTIPLE OTHER MEN / COMPETITION (2026-11-23): the four competition records (`courted` Observable,
        // `compared` and `kept-guessing` Interpretive, `chose` Observable/Commitment) and the four rivalry acts
        // (`rival-interrupt`, `rival-opportunity`, `rival-one-up`, `rival-withdraw`, all Observable), so the load-bearing
        // count moves 66 -> 74, the texture count stays 51 — 117 -> 125.
        // +8 for GROUPED SCENES / THE COLLECTION (2026-11-23): the group family's two records — `group-scene` (the
        // engine's "who was in the room", LoadBearing/Observable/Presence) and `group-act` (LoadBearing/Observable/
        // Crossing) — and six collection records, of which four are load-bearing moments (`collection-step`, `kept-apart`,
        // `found-out`, `played`) and two are the reading/second-order records (`favourite`, `near-meet`, both Texture), so
        // the load-bearing count moves 74 -> 80 and the texture count 51 -> 53 — 125 -> 133. No new type is
        // LoadBearing/Interpretive, so the design's interpretive list is unchanged.
        // +2 for THE CHEATING GRADIENT (2026-11-23): `betrayal-act` (LoadBearing/Interpretive: one landed act and how
        // much of a betrayal it was — a reading of the act the page showed) and `self-justified` (LoadBearing/
        // Interpretive: her private reasoning that it was not really cheating). Both engine-written by the commit-stage
        // BetrayalPass, both LoadBearing, so the load-bearing count moves 80 -> 82 and the texture count stays 53 —
        // 133 -> 135. Both join the interpretive list: each names a reading of the scene, never an event on its own.
        // +2 for STEP 11 — THE CHOOSER (2026-11-24): `activity-passed` (Texture/Observable: an activity happened at low
        // resolution — which, where and for how long — the record a pass writes so a later beat can say the meal happened)
        // and `activity-skipped` (Texture/Observable: it did not happen, with the chooser's reason). Both are Texture, so
        // the load-bearing count stays 82 and the texture count moves 53 -> 55 — 135 -> 137. Neither is interpretive (a
        // montage is an event the evening contains, not a reading of a scene).
        // B10 + B4 + B5 + D-063: intention, missed, the om family vocabulary, husband-stance and secret-meeting.
        // D-123: +1 for the `interrupted` fact type the oblivious-husband beat records.
        // D-142 (2026-11-29): +2 for the act record — `act-in-progress` and `act-closed`, both Texture/Observable
        // (engine-written physical state, never extracted, so neither is load-bearing and neither is interpretive).
        // 149 -> 151 fact types, texture 56 -> 58, load-bearing unchanged at 93.
        // +2 for EROTIC-ARC PHASE 2 (2026-12-02): `aftermath` (the marriage's record of what a crossing left it holding,
        // with `kind` = glad/regret/justified/terms) and `marriage-terms` (the permission the terms beat writes), both
        // LoadBearing/Observable — a beat's own record, not a reading of the scene, so neither joins the interpretive
        // list. The pack also carried D-156's `offer-answered` and E2's `rival-status` (both LoadBearing/Observable) that
        // this count had not caught up with, so 151 -> 155 fact types and load-bearing 93 -> 97; texture stays 58.
        // +1 for EROTIC-ARC PHASE 3 (2026-12-02): `act-register` (LoadBearing/Observable: the record of HOW a pivotal act
        // was done — hesitant / hungry / performative — written by the eighteen act register variants), so 155 -> 156 and
        // load-bearing 97 -> 98; texture stays 58. It is a beat's own record, not a reading of the scene, so it does not
        // join the interpretive list.
        // +1 for D-161 (2026-12-02): `commitment-settled` (LoadBearing/Observable: the outcome of a promise — kept,
        // kept-early, broken, superseded or lapsed — written by the engine on a lapse and by the extraction when the page
        // shows the outcome), so 156 -> 157 and load-bearing 98 -> 99; texture stays 58.
        // +4 for D-135 (2026-11-30): the wardrobe family — `garment-worn`, `garment-adjusted`, `garment-removed` and
        // `garment-changed`, all LoadBearing/Observable (a change of dress the prose shows), so 157 -> 161 and
        // load-bearing 99 -> 103; texture stays 58. None is interpretive: each names an event on the page.
        // POST-CROSSING (2026-12-09): +5 fact types. `sexual-contact`, `crossed` and `unfinished` are
        // LoadBearing/Observable (the engine's records of the first contact, the model shift and the interrupted
        // encounter); `mutual-pretense` is LoadBearing/Interpretive (both know and both pretend — a reading of the
        // couple's scene, so it joins the design's interpretive list); `cheating-line` is Texture/Interpretive (the
        // scenario's authored line, never an event). The pack held 168 before this change - 7 more than the 161 this count
        // recorded, a pre-existing drift this audit had not caught up with - so 168 -> 173, load-bearing 108 -> 112,
        // texture 60 -> 61.
        // +1 for D-309 (2026-12-10): `time-jump` is Texture/Observable - the engine's record that a beat passed its scene
        // band (a declared skip/montage/clamp or an over-band draw).
        // +1 for D-565 (2026-12-25): `camera-planted` is Texture/Observable - the hidden device, written by the
        // camera_plant effect, never extracted. +1 for D-569 (2026-12-25): `camera-viewed` is Texture/Observable - the
        // camera-specific viewed marker, never extracted. The tree also carried nine fact types this ratchet had not
        // caught up with (the test was already red); the counts below now state the pack as it is.
        // D-621 (2026-12-31): the pack carries 187 fact types. D-628 adds `private-room-committed`, so the pack carries
        // 188 fact types. The pre-existing `observed-interaction` and the new
        // `witness-response` are both LoadBearing/Interpretive perception records: load-bearing moves 118 -> 120,
        // texture moves 67 -> 68 for D-628's private commitment, and both join the interpretive design list (25 -> 27).
        Assert.Equal(188, payloads.Count);
        Assert.All(payloads.Values, payload => Assert.NotNull(payload.Observability));
        // B10 + B4 + B5 + D-063 + D-161 + D-135: all load-bearing, including husband-stance, secret-meeting, commitment-settled and the garment family.
        Assert.Equal(120, payloads.Values.Count(payload => payload.Category == FactCategory.LoadBearing));
        Assert.Equal(68, payloads.Values.Count(payload => payload.Category == FactCategory.Texture));
    }

    /// <summary>
    /// The load-bearing interpretive types. Each names a reading of a scene rather than an event: attentiveness,
    /// neglect, arousal, a desire, a suspicion, hidden knowledge, a pretence, a listener's belief about an alibi, consent,
    /// degradation, surrender, transference, a broken resistance, reclaimed agency, or the absence of exclusion.
    /// </summary>
    [Fact]
    public void TheInterpretiveLoadBearingTypes_AreExactlyTheDesignList()
    {
        var payloads = ReadPayloads();
        var interpretive = payloads
            .Where(pair => pair.Value.Category == FactCategory.LoadBearing
                && pair.Value.Observability == FactObservability.Interpretive)
            .Select(pair => pair.Key)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(
            new[]
            {
                "alibi-believed",
                "alibi-doubted",
                "attention-taken",
                "betrayal-act",
                "compared",
                "consensual-corruption",
                "degraded",
                "emotional-surrender",
                "emotional-transference",
                "facade-held",
                "feigns-innocence",
                "hides-knows",
                "husband-arousal",
                "husband-attentive",
                "husband-neglect-felt",
                "kept-guessing",
                "mark-hidden",
                "mutual-pretense",
                "no-exclusion",
                "observed-interaction",
                "resistance-breaks",
                "self-justified",
                "self-reclamation",
                "suspected",
                "wife-desire-other",
                "wife-desire-others",
                "witness-response",
            },
            interpretive);
    }

    /// <summary>
    /// The live failure (session <c>adfcc9a2</c> step 3) and its mirror, at the catalogue level: the interpretation that
    /// stopped three sessions in a row is Interpretive, and the visible touch the gate must still reject is Observable.
    /// </summary>
    [Fact]
    public void TheLiveCaseAndItsMirror_AreClassifiedOppositeWays()
    {
        var payloads = ReadPayloads();

        Assert.Equal(FactObservability.Interpretive, payloads["husband-attentive"].Observability);
        Assert.Equal(FactObservability.Interpretive, payloads["husband-neglect-felt"].Observability);
        Assert.Equal(FactObservability.Observable, payloads["forbidden-touch"].Observability);
        Assert.Equal(FactObservability.Observable, payloads["noticed"].Observability);
    }

    private static SortedDictionary<string, FactType> ReadPayloads()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), PackRelativePath);
        Assert.True(Directory.Exists(packDir), $"The content pack is missing: {packDir}");

        var payloads = new SortedDictionary<string, FactType>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(packDir, "*.md", SearchOption.TopDirectoryOnly))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            Assert.Equal(CatalogKinds.FactType, entry.Kind);
            payloads[entry.EntryId] =
                Assert.IsType<FactType>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        }

        return payloads;
    }
}
