using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Migration;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.SessionHarness.Convert;

/// <summary>Result of a <c>convert</c> run: the written pack plus the working database copy the converters read.</summary>
internal sealed record ConvertResult(
    string OutDir,
    string WorkingDb,
    int EntryCount,
    IReadOnlyList<ContentPackEntry> Entries);

/// <summary>
/// B-170 T-S2-17: runs the deterministic CP-1 converters over a database copy and writes the Drama content pack.
/// The source database is never written; the copy follows <see cref="WorkingDatabase.CreateAsync"/> (SQLite online backup).
/// </summary>
internal static class ConvertRunner
{
    private const string PackId = "drama-core";
    // FINISH-SYSTEM-DESIGN decision 3: a pack version bump per stage. S1 (the finish vocabulary, the finish event, the
    // fourteen dimensions with their one mapping and projection, and the twelve finish storylets) is 1.3.0; S1b (the
    // scene boundary's content half — the concealment beats — and the scene-scoped finish gate) is 1.3.1; the S1b
    // follow-up (the finish family's act evidence read in the CURRENT scene instead of the session) is 1.3.2, because it
    // changes which beats the family is eligible on. S2 (the scene frame's free half: the place affordances, the
    // environment declarations, the pacing table and the three frame vocabularies — no new state) is 1.4.0. S3 (the
    // frame's dynamic half: the three dyad state dimensions, the noise drift, the cover-change / opportunity-change
    // facts and the eight frame.* beats) is 1.4.1. S4 (the watcher's arc, evidence-scored suspicion, the recorded fact
    // and the path (vi)/(vii) boundary rule) is 1.5.0. S4b (the watcher's follow beat, conditional ladder relocation and
    // the room-visible cover-change) is 1.5.1. Iteration 11 (the scene loop and the state-driven crossing propensity, and
    // the bg.notice state gate) is 1.5.2: the ladder's crossings move with her state and the ladder can chain inside an
    // open scene, so a night's semantics changed even though no entry was added. The location ownership and the
    // escalation's suitability ranking, the refractory expressed in beats, the ladder's no-climax clause and the
    // confession carrier/grounding (2026-11-21) are 1.5.3: the same states now choose different places, count a
    // climax that the page shows, and refuse a reversed disclosure.
    // 1.5.4 (2026-11-21 night) raises the refractory floor to 2 beats and rotates each family's landing place across a
    // scene's finishes (the finish-variation rule). 1.6.0 (the same night) adds THEMES-IGNITE: the theme class/stage/
    // condition fields on every theme storylet and the theme-ignited fact type. 1.6.1 (the four approved changes) removes
    // NTR Open World (five storylets, one tendency bundle, every reference), adds the theme-window fact and the display
    // acts (nine exhibition focus beats plus the displayed fact), and splits the marital-room clause into a requirement
    // and a prohibition. The two stages are folded into ONE 1.6.0 conversion because the 1.5.4 payload would be superseded
    // by the same night's stage-2 payload before any operator run; the renames and numbers of both stages are reported
    // against 1.5.3 in the decisions record.
    // 1.6.2 (HUSBAND-DISPOSITION, 2026-11-21): the husband may be oblivious, a curious observer, a proud partner or a man
    // who wants it for her and takes the sting of it — emergent per session from two new dispositions
    // (`disposition.humiliation`, `disposition.encouragement`), seven facilitator acts he initiates (`facilitated`), five
    // humiliation acts she initiates (`humiliation`) and the one disclosure that makes her know (`encouragement-known`).
    // 1.6.3 (COHESION STAGE 1, 2026-11-22): the five humiliate.* storylets now require all three co-present at the beat's
    // start (together(husband, wife) and together(wife, other)) and their contracts carry the speaker/receiver/other
    // binding by tag; wife.confess / wife.conceal / husband.confront require a CROSSING rung (1c or deeper) instead of any
    // intimacy-step; the Party's eight tendencies become a three-family lean (threesome-exclusion 3, stag-vixen 3,
    // public-discovery 2, the rest 1). The thread facts (thread-start/continue/resolve) are engine-written and have no
    // pack entry, so they do not change the entry count; the ladder's rung set is unchanged.
    // 1.6.4 (COHESION STAGE 2, 2026-11-22): the four theme families that had NO focus act gain their acts —
    // brief-disappearance (slip away, return composed, the lie, the hidden mark), wife-reawakening (attention that lands,
    // the remembered detail, the first admission), public-discovery (someone notices, evidence appears, the near-catch,
    // the question) and public-facade-exhibition (the display under cover, the game of almost-seen, hiding it after) —
    // with the seven fact types they write (slipped-away, returned-composed, mark-hidden, attention-taken,
    // admired-detail, nearly-seen, facade-hidden). Engine-side the same stage coarsens the thread kinds (escalation
    // covers the ladder, the finish and the affair's approach), gives a thread a two-beat minimum life, and bounds the
    // escalation reservation by the intensity band; none of that changes a payload, so this conversion is the content
    // half only.
    // 1.6.5 (COMPLETION-TERMINAL, 2026-11-22): arc basins carry `ambient`. `hidden-ongoing` is the ONE ambient basin
    // (a three-step affair still going is where the arc rests, not an ending); every other basin stays terminal. The
    // conversion changes ArcRecognizer payloads only — no entry is added or removed.
    // 1.6.6 (TERMINAL BASINS NEED SUBSTANCE, 2026-11-22): the terminal basins require the evidence their label claims.
    // `fling-ended`/`feelings`/`recommits` require a 1c-or-deeper crossing; `open`/`joins` require the crossing plus
    // their consent facts; `confronted`/`pretends` require the discovery fact plus evidence (discovery crosses at 2b or
    // deeper, because the measured "early kiss" is 1c/1d). `recommits` also moves before the ambient `hidden-ongoing`
    // so a terminal recommitment is not masked by the ongoing state. Three ArcRecognizer payloads only; no entry is
    // added or removed.
    // 1.6.7 (BOUNDARY-PROSE, 2026-11-22): the two BoundaryRule payloads (`boundary.no-same-sex`,
    // `boundary.deal-breaker.gay`) gain their PROSE half — `clause` (the concrete must-not the contract states),
    // `lexicon` (the contact terms the deterministic verifier and the extraction gate match) and `sex: "same"` (the
    // pair constraint). Two payloads only; no entry is added or removed. The rule was already a Tag filter, but a tag
    // filter only blocks storylets carrying the tag: it never reached the writer's prose.
    // 1.6.8 (REFUSAL-WEAR & NEGLECT-CRACK, 2026-11-22): the devoted wife is no longer authored a-sexual
    // (`wife.devoted`'s receptivity override from the legacy [0, 20] band to [20, 28] — four theme propensities read that
    // number as their probability), and the two crossing families read two new state readings — the wife-other dyad's
    // `refusalWear` and her `need.attentionDeficit` — through the resistance gate (see ResistanceGate). Three
    // DimensionDefinition entries are added (`dyad.refusalWear`, `agent.need.attentionDeficit`, `agent.refusalBump`), all
    // three effect-only, and the keep-distance refusal branch drops its local +4 tension (the engine's beat bookkeeping
    // now owns the refusal's whole cost). The ladder's and the temptation's check CEL both change, so this is a payload
    // conversion, not an engine-only release; no Storylet is added or removed.
    // 1.6.9 (ENTRY-ACTS & PARTY LEAN, 2026-11-22 night): the display family's two ENTRY acts (`display.kneel`,
    // `display.reach-up`) gain her state band — `disposition.exhibitionism >= 40 or affect.thrill >= 45` — so the first
    // display is reachable from a standing start AND the character preset finally changes whether it fires; the later
    // display acts keep their plain/deniable chain. The Party's eight-tendency list becomes a three-family default lean
    // (exhibitionism 2, public-facade 2, public-discovery 1); a session's explicit selection still overrides it.
    // `ReasonDefinition.crossingSupport` is deleted from the model, both validators, the editor and the four reason
    // payloads (no runtime ever read it). Entries added/removed: 0 (558 before and after).
    // 1.6.10 (PUBLIC-FACADE ACTS, 2026-11-23): the public-facade family gets its OWN acts — it used to ignite and do
    // nothing (its only theme-tagged storylets were the retired chain and four display.* acts that need a plain display
    // the exhibitionism family writes first). Five acts (concealed in plain sight, the adjacent space, the composed
    // return, the display under his nose, the composure) and the four facts they write (facade-cover-touch,
    // facade-stepped-aside, facade-display, facade-held). The concealed mode is anchored at a TABLE: CEL cannot read a
    // place's declared surfaces, so `world.at-the-table` seats the three of them at one table and writes the `at-table`
    // fact the act gates on (the same fact-not-furniture precedent as cover(kind: 'table')). The bundle's
    // scenarioDistinction is rewritten to the legacy V4 definition verbatim (present-but-unaware husband, adjacent space
    // or concealed in plain sight, exhibitionist behaviour, composure afterwards). The Party's lean gains
    // public-facade-exhibition at 1 (four tendencies). The discovery family's `evidence-appears` can read `facade-held`,
    // so the composure is state the discovery side consumes. Entries: +11 (5 FactType + 6 Storylet: 5 facade acts and
    // world.at-the-table) → 569.
    // ENGINE-only with the same release: ThemeArc's public-facade milestone list is emptied (a facade act is unperceived,
    // so it must not record arc.discovery's `evidence` milestone — that was the theme blur the acts exist to end).
    // 1.6.11 (EMERGENT-SELECTION + EXHIBITIONISM COMPLETE, 2026-11-23): the nine-theme model's foundation and theme 1.
    // The pack gains the husband's knowledge facts (`watched`, `knows-she-does-not`, `accepted`), the acceptance ladder's
    // effect-only dimension (`agent.disposition.acceptance`), and the three exhibitionism knowledge variants
    // (`display.unaware`, `display.pretends`, `display.knows-she-does-not`). The engine half of the same release replaces
    // the additive spark probability with the wife x husband product (SparkFormulas) and runs the acceptance ladder at
    // commit. `facilitate.arrange-to-watch` gains `accepted` as an alternative to its voyeurism floor, so the new fact has
    // a content consumer. Entries: +7 (3 FactType + 1 DimensionDefinition + 3 Storylet) -> 576.
    // 1.6.12 (STEP 1 — THE PARTY AS CONCURRENT ARENAS, 2026-11-23): the evening becomes a TIMETABLE of concurrent
    // activities instead of an ordered evening. The Party's setup gains `activities[]` (six: drinks, terrace, buffet,
    // cards, hot tub, turning in), its start presence moves the couple to the hall (the doorstep prologue) with the other
    // man among the guests, its prologue aspects and opening are rewritten to the arrival, and its setting anchor no
    // longer says "upstairs in the guest room". The pack gains four fact types (`gathered`, `both-absent`,
    // `joined-activity`, `left-activity`) and nine world beats whose scene is an ARENA (arrival, gather-back, four
    // movements, the private-room commitment, the room noticing the couple are gone). Entries: +13
    // (4 FactType + 9 Storylet) -> 589. The two ScenarioSetup payloads change; the campground's activities stay absent.
    // 1.6.13 (UNDER-HIS-NOSE COMPLETE, 2026-11-23): theme 2 is finished the way theme 1 was in 1.6.11. The public-facade
    // family gains its two knowledge variants — `publicfacade.pretends` (he sees, gives no sign) and
    // `publicfacade.knows-she-does-not` (he knows and she does not know he knows; the contract forbids any line that tells
    // her) — plus the `facade-seen` fact they write; both declare the husband's Covert watch, so `watched` is his alone.
    // The unaware gate now also excludes `knows-she-does-not`, and the composure accepts the knowing-but-concealing
    // states. `world.at-the-table` hangs off the ARENA `gathered` fact instead of the ordered evening's `world.gather`
    // scene-beat, so the concealed tableau is reachable in a default party night. Engine-only in the same release: the
    // public-facade spark formula is finalised (the exact CEL is pinned by ThemeIgnitionTests), and the transcript writer
    // pins UTF-8 without a BOM. Entries: +3 (1 FactType + 2 Storylet) -> 592.
    // 1.6.14 (TABLEAU-REACH, 2026-11-23): `world.at-the-table` loses its 60-minute clock clause and declares
    // `requiresSurface: "table"`; the engine checks the scenario's own location affordance (living-room, game-room) and
    // journals `surface:table` when the room has no table. Measured: the facade ignited as the dominant at step 3 (clock
    // 00:30) and had no playable act for thirty beats because the tableau was clock-gated. No entry is added or removed:
    // one Storylet payload (and the schema's new optional `requiresSurface` field) -> 592, hash changes.
    // 1.6.15 (STAG COMPLETE, 2026-11-23): theme 6 is finished the way themes 1 and 2 were. The stag-vixen family gains its
    // four own acts — `stag.ask-her` (he proposes the arrangement), `stag.watches` (he stays in the open and watches),
    // `stag.joins` (he joins: compersion high, tension low) and `stag.after` (the after, glad or not) — plus the one new
    // fact type they need, `watched-openly` (he watched in the open, by agreement; `watched` is the concealed sighting and
    // could not be reused). All four are gated on the knowledge pair — `encouragement-known` (she has been told) and
    // `accepted` (he has accepted it) — which is the defining opposite of under-his-nose, and all four refuse a
    // humiliation-dominant husband. Engine-only in the same release: the stag spark formula is finalised with the
    // marriage dyad's own number (the exact CEL is pinned by ThemeIgnitionTests). Entries: +5 (1 FactType + 4 Storylet)
    // -> 597.
    // 1.6.16 (CUCKOLD COMPLETE, 2026-11-23): theme 7 is finished the way themes 1, 2 and 6 were. The cuckold family's acts
    // move to their own converter and are completed: his confession (`humiliate.admit-it`, the family's own disclosure —
    // it writes `encouragement-known`, so the deliberate register starts without the stag family), the structural
    // exclusion forms (`humiliate.wait-in-the-hall`, `humiliate.listen-at-the-door`: the husband present and NOT in the
    // room), the in-room denial (`humiliate.watch-not-touch`), the service form (`humiliate.serve-them`), the deliberate
    // told-after (`humiliate.tell-him`, now gated on a committed `excluded`), and the ACCIDENTAL told-after
    // (`humiliate.told-blind`: `knows-she-does-not` and no disclosure, whose contract forbids telling her). The one new
    // fact type is `excluded` (the structural exclusion — `exclusion-felt` is the extracted feeling and `no-exclusion` is
    // its opposite). The register is no longer humiliation alone: the extreme forms require `humiliation >= 56` AND
    // `humiliation - compersion >= 30` (still earned by a committed mild act), so a compersive husband at the same
    // humiliation stays in the mild register. `humiliate.make-him-wait` is removed: its prose staged the husband in the
    // hall while its gate required him in the room, and the structural `wait-in-the-hall` replaces it. Engine-only in the
    // same release: the cuckold spark's husband half drops the `attentiveness` term (theme 7's component is humiliation
    // desire, not inattention), and `ThemeArc` gains the dominance clause for theme 7's ignition
    // (`humiliation >= compersion`), so a compersive husband is refused by name before any roll. Entries: +5 (1 FactType
    // + 6 Storylet - 1 removed) -> 602.
    // 1.6.17 (AWAKENING COMPLETE, 2026-11-23): theme 5 is finished the way the other completed themes were. The
    // wife-reawakening family gains its five own acts — `awaken.initiates` (she starts it rather than allowing it),
    // `awaken.asks-for-it` (her own pleasure in words), `awaken.offers-to-give` (giving is her appetite),
    // `awaken.seeks-a-stranger` (the dyad has NO prior intimacy) and `awaken.directs-him` (she decides when it ends; the
    // act writes `shared-pleasure`) — plus the two fact types they need (`initiative-taken`, the one record of her
    // initiative with its form in `what`; `awakening-drift`, the engine's permanent-move record). The three missing
    // dimensions (`disposition.standards`, `need.climax`, `need.toGive`) join the registry and the DimensionDefinition
    // pack, and every wife preset ranges them, so the transformation has somewhere to go. Engine-only in the same
    // release: the commit-stage AwakeningDrift pass (a good encounter permanently moves nine numbers, capped at three a
    // day), the awakening spark formula finalised with the lover's skill, her standards and her need to come, and
    // `wife-reawakening|public-discovery` added to the compatibility allowlist (she can be caught). Entries: +10 (3
    // DimensionDefinition + 2 FactType + 5 Storylet) -> 613.
    // 1.6.18 (THE AFFAIR AND THE FLING COMPLETE, 2026-11-23): themes 3 and 4 are finished, and they are the same situation
    // seen from different dyad histories. The reading that separates them is a per-dyad fact, not the session-scoped
    // `intimacy-step` approximation: `lovers-before{a: wife, b: other}` is written at genesis when the other man is the
    // pack's one history preset (`om.old-flame`, new — an archetype of the charmer, so a pinned cast starts with the
    // history) or the pair's dyad origin is `origin.her-ex`, and at commit once a dyad's intimacy belongs to an earlier day
    // and is at least a night old (the campground's night one -> its next morning). The Fling's four acts require the fact's
    // ABSENCE and the Affair's five require its PRESENCE, and the two new sparks' preconditions are exact negations. New
    // facts: `lovers-before` (Texture/Backstory, the dyad's history) and `alibi` (LoadBearing/Observable/Disclosure, the
    // cover story with `what`), plus the two spark entries and the nine acts. Engine-only in the same release: the affair
    // spark formula is finalised (her appetite/willingness to lie/the habit of lying x his inattention/his suspicion/the
    // suspicion the night has accumulated), the fling spark formula is finalised (her freedom/novelty/disinhibition x his
    // not-watching, with NO presence guard — the one husband half that absence feeds), the commit-stage AffairSuspicion pass
    // (evidence that contradicts the alibi writes `suspected`; the third contradiction writes the pattern's `evidence-found`
    // and opens the discovery branch), the commit-stage DyadHistory pass, and `affair|public-discovery` /
    // `fling|public-discovery` added to the compatibility allowlist with `affair|fling` named as incompatible. Entries: +13
    // (2 FactType + 2 Storylet sparks + 9 Storylet acts) + 1 CharacterPreset = +14 -> 627.
    // 1.6.19 (MULTIPLE OTHER MEN + COMPETITION COMPLETE, 2026-11-23): the structural change and theme 8. The Party casts
    // a SECOND other man (`other2`, the pack-authored character `char.party-other2` — new source `Authored`), the
    // other-man roles become a POOL (`other`/`other2` slots bind whichever eligible suitor fits, and a beat declaring
    // both needs two distinct men), the second suitor gets his own dyads (to her, to the husband, and the rivalry vector
    // to the first man), and `--other2-personality` / a repeated `--other-personality` pins his preset. Eight new fact
    // types: the four competition records (`courted`, `compared`, `kept-guessing`, `chose`) and the four rivalry acts
    // (`rival-interrupt`, `rival-opportunity`, `rival-one-up`, `rival-withdraw`). Theme 8's spark
    // (`theme.competition.spark`, two suitors bound) plus ten acts: six competition beats (one suitor courts, the second
    // takes his turn, she compares them, she keeps them guessing, she chooses one, the unchosen one reacts) and four
    // rivalry beats (one interrupts, one moves while the other is away, one ups the other, one withdraws). NO group act:
    // every act's must-not carries the group prohibitions, and no act requires or writes contact between the two men.
    // Engine-only in the same release: the pool-aware role binder with its presence/dyad preference and precondition
    // filter, the competition spark formula (appetite/attention/indecision x unawareness-or-amusement), the pool-aware
    // arena/dyad/history/bookkeeping reads, and the contract's two-suitor binding clause (emitted only when the scenario
    // has two other men). Entries: +20 (8 FactType + 11 Storylet) + 1 CharacterDefinition = +20 -> 647, with the Party
    // ScenarioSetup changed (cast/pairs/presence) and 47 CharacterPresets / 125 FactTypes total.
    // 1.6.20 (GROUP SCENES + THE COLLECTION COMPLETE, 2026-11-23): the last theme and the scene shape. GROUP SCENES are
    // a bounded extension of the pair model, not a rewrite: a storylet declares `groupScene: true` and its
    // `groupParticipants` (the roles in the room, wife first), and four things follow — the contract names every
    // participant and every participant PAIR the beat's own intimacy-steps stage, and states each participant's
    // boundaries projected by sex; the engine writes `group-scene` (who was actually in the room) at commit; the scene
    // boundary opens ONE encounter for the group (a scene-open/close carrying the third participant) instead of one per
    // pair, while every per-pair check (the finish gate's scene read, unobservable, the brief's pair state) keeps working;
    // and the existing per-pair facts still stamp as before. The group family is seven acts — she brings the second man
    // in, she takes two, she directs them, she is between them, she watches the two men (the one same-sex act: it carries
    // the boundary rules' own tags, so it is INELIGIBLE while a no-same-sex rule applies), and the after — plus the
    // husband as an OPTIONAL participant by STATE: joining when his compersion/encouragement beat his humiliation, an
    // excluded observer on the other side of the door when his humiliation is at or above his compersion, absent from the
    // five core acts (their gate only requires he is not in the room). Theme 9, The Collection, is complete: its spark is
    // her appetite/nerve/organisational coldness x his unawareness or helpless knowledge (two suitors bound), and its six
    // acts are the juggling — she sees one then arranges the other, she keeps them apart, one finds out, she has a
    // favourite, the night one nearly meets the other, she plays them against each other. The collection is NOT a group
    // scene: at most one other man is ever in her room. Eight new fact types: `group-scene` and `group-act` (the group's
    // presence record and its acts) and the six collection records (`collection-step`, `kept-apart`, `found-out`,
    // `played`, `favourite`, `near-meet`). Engine-only in the same release: the group contract, the group commit pass, the
    // group-aware scene boundary, the collection spark formula, and `collection|public-discovery` allowlisted with
    // `competition|collection` named incompatible. Entries: +23 (8 FactType + 15 Storylet) -> 670.
    // 1.6.21 (THE CHEATING GRADIENT, 2026-11-23): the per-act betrayal weight (clothed touch 10, undressing 15, hand on
    // him / his hand on her 25, fingering 35, handjob 40, oral 45-50, intercourse 80, group 85-95), authored on every
    // act-bearing Storylet (`betrayalGravity` + `betrayalWhat`); the two engine-written fact types it commits
    // (`betrayal-act` — the journaled record with its band — and `self-justified`, her "it is not like we had sex", only
    // below 80); the `agent.betrayalGravity` bookkeeping dimension and the commit-stage BetrayalPass that writes all of
    // it, lands the act's guilt (a quarter of it when justified, full at 80+) and stamps every disclosure fact
    // (confessed / discovered / evidence-found) with the weight and the act in words. The ladder, finish, group and
    // collection gates become PER-ACT resistance ceilings (threshold = 0.80 - 0.225·g/100) instead of one gate for the
    // whole ladder; a hand/oral finish now ends the scene (sceneSatiety) and counts as the escalation ceiling, and the
    // finish contract says a hand/mouth finish is a complete scene. The affair arc gains the `consummation` milestone
    // (betrayal band 'sex') and the discovery's substance reads the betrayal bands. Entries: +2 FactType (the two new
    // records) + 1 DimensionDefinition (`agent.betrayalGravity`) -> 673; every ladder rung, finish family and
    // group/collection act payload changes, so the hash moves.
    // 1.6.22 (STEP 10 — CHAPTERS / MULTI-DAY SPANS, 2026-11-23): the two TimeframeProfile payloads declare their chapter
    // unit (`chapterUnit`) and their declared day count (`days`) — the Party is `night`/1, the Campground is `day`/14 — so
    // a scenario's span is a DECLARATION (one night versus fourteen days) instead of the engine inferring it, and the
    // Campground's day end is the elapsed-day boundary (09:00) or its own `world.bedtime` beat. No fact type, no storylet
    // and no dimension changes; the only payloads that move are the two timeframes, so the entry count stays 673 and only
    // the hash moves.
    // 1.6.25 (STAG START / COMPETITION START FIX, 2026-11-24): (a) the stag family gains `stag.propose`, a
    // husband-initiated START that is eligible before any intimacy and writes `encouragement-known` + `accepted` — the
    // old family could only propose after the encounter or from a humiliation-dominant admission, so it could never
    // start; (b) `compete.courted` becomes a one-on-one entry (the second suitor may be off stage), keeping the
    // withdrawal/choice gates. One Storylet added, one act's roles/precondition changed, two FactType descriptions
    // updated; the count goes 675 -> 676 and the hash moves.
    // 1.6.26 (OPERATOR CORRECTION, 2026-11-24): the Party no longer casts a pack-authored second other man. `char.party-other2`
    // (Theo) and his ScenarioSetup cast member are removed; the Party has ONE other man (Dean) and two open-origin pairs
    // again. The other men are a pool of SCENARIO characters bound by slot index (`other` = OtherMan 1, `other2` = OtherMan 2)
    // in cast order; a scenario with one other man leaves `other2` unbound and every second-man beat ineligible. The
    // `CastMember.authored` exemption is gone: every principal must be a scenario character (GEN-011). One CharacterDefinition
    // entry removed, the Party's ScenarioSetup payload changes (cast/pairs/presence/description); the count goes 676 -> 675.
    // 1.6.27 (THEME-MODEL MIGRATION + GENESIS-PROPOSABLE, 2026-11-24): the pack moves from the eight legacy families to the
    // model's NINE themes. TendencyBundle: 8 -> 9. DELETED: `tendency.public-facade-exhibition` (the combo),
    // `tendency.public-discovery` (discovery is the branch) and `tendency.brief-disappearance` (a mode of theme 2); ADDED:
    // `tendency.affair`, `tendency.fling`, `tendency.competition`, `tendency.collection`. The four renamed themes keep their
    // ids and gain the model's label/description/scenarioDistinction (Under his nose, Awakening, Stag, Cuckold); Under his
    // nose keeps the verbatim legacy V4 definition as its distinction. Storylets: the three deleted families' fifteen
    // `theme.<family>.{spark,pattern,risk,peak,after}` chain entries are removed (278 -> 263), while their ACTS stay: the
    // four `brief.*` and three `facade.*` acts are retagged `theme:public-facade` (gated on theme 2), and the four
    // `discovery.*` acts become BRANCH acts with no `theme:` tag and no theme gate (their own knowledge gate replaces it).
    // ScenarioSetup: the Party's four-tendency lean becomes an EMPTY list (the engine chooses from the cast); the Campground's
    // eight legacy tendencies become the nine themes at equal weight. FactType: a `genesisProposable` flag (default false,
    // omitted when false) marks the 14 history types genesis may propose and filters every engine/in-scene type out of the
    // proposal surface. Entries: 675 - 15 chain - 3 deleted bundles + 4 new bundles = 661.
    // 1.9.1 (2026-11-30, D-147, operator ruling "do 1"): `brief.slip-away` is an engine-authored move - the payload
    // declares the `private-if-needed` relocation, so the plan resolves the destination and carries the arrival and the
    // contract no longer orders the writer to invent a door on the room she leaves (measured: session 5e926fee step 4
    // wrote a living-room door and lock the place record does not have). The must-include names the destination only by
    // what the engine resolves.
    // 1.9.11 (2026-12-01, D-156, operator "DO IT"): the 32 `ladder.*` rungs are RETIRED (D-089, 2026-11-27) and the
    // converter no longer emits them - the acts carry every code. The call was left in through the 2026-11-30 pack
    // regeneration, which re-created all 32 over the deletion; a new session then drew `ladder.1a` and `ladder.2a`
    // (session b08d5e8d steps 4/14) and played first-time content 39 minutes after the intercourse it denied. The
    // converter stays in the tree for the record, exactly as FinishStoryletConverter does (D-146); it is simply not run.
    // Entries: 707 - 32 = 675.
    // 1.9.12 (2026-12-02, EROTIC-ARC PHASE 2): the aftermath family (`after.glad`, `after.regret`, `after.justifies`,
    // `after.terms`) and its two facts (`aftermath`, `marriage-terms`). A night that crosses the line can now leave the
    // marriage changed instead of ending at the act, and the family binds the husband as a RENDERING role so his side of
    // the night is on the page (EROTIC-ARC-PLAN §11: the scene prompt forbids interiority and the crossing acts do not
    // render him). Entries: 675 + 4 Storylet + 2 FactType = 681.
    // 1.9.13 (2026-12-02, EROTIC-ARC PHASE 3): character chooses the response. Three things move: (a) the humiliate family
    // gains six opposed register rows (compare.proud/ashamed, thank-him.grateful/resentful,
    // wait-in-the-hall.eager/dreading) emitted from CuckoldActConverter's spec table, each pricing the same mild act on a
    // different top-weighted dim; (b) the om family gains two new-id register rows (om.pursue.patient, om.claim.tender),
    // which re-declare the base rows' id-keyed behaviour (the approach movement and, for the tender claim, the D-154
    // accepted-gate); (c) the new ActRegisterConverter emits 3 registers x 6 pivotal acts = 18 same-rung act variants plus
    // the `act-register` fact. Entries: 684 + 6 + 2 + 18 Storylet + 1 FactType = 711.
    // 1.9.14 (2026-12-02, EROTIC-ARC PHASE 3, second batch — the sibling-interest pivots the first batch did not reach):
    // four families gain their opposed registers, all from their owning converter's spec table, no new fact type and no
    // new dimension. (a) HUSBAND-DISPOSITION: the facilitator family's two pivots (the handover, the look-away) get
    // `eager`/`reluctant` — four rows, each the same `what`/gate/band as its base, priced on the marriage's love and his
    // compersion vs his tension and humiliation. (b) DISPLAY-ACTS: three pivots (the plain kneel, the incidental bend and
    // upskirt) get `unaware`/`daring` — six rows, same act and chain stage, priced on her inattention vs her thrill and
    // self-regard; the pivot's repeat guards are generated across the base and its registers, so a night plays one.
    // (c) PUBLIC-FACADE-ACTS: its three shared-top-dim pairs (the concealed touch, the display under his nose, the front)
    // get `composed`/`shaken` (and `practised` for the return, whose base IS the composed act) — six rows, same committed
    // fact as the base. (d) THEME-FOCUS-ACTS: `facade.almost-seen` gets `composed`/`shaken` — two rows, same
    // `nearly-seen` record. Entries: 711 + 4 + 6 + 6 + 2 Storylet = 729.
    // 1.9.15 (2026-12-02, EROTIC-ARC PHASE 3, third batch — the group / collection / competition / rivalry pivots): the
    // four families the second batch did not reach gain their opposed registers from their owning converter's spec table,
    // no new fact type and no new dimension. (a) GROUP: `group.directs-them` gets `dominant`/`yielding` (self-regard +
    // assertiveness vs warmth + conscience), `group.takes-two` gets `bold`/`swept` (thrill + self-regard vs arousal +
    // need), `group.gathers-them` gets `hungry`/`hesitant` (novelty + arousal vs conscience + guilt) — six rows, each the
    // base's whole spec (D-044 acceptance and three-in-the-room gate, `group-act` what, band, tags) with its own interest
    // and one state delta. (b) THE COLLECTION: `collect.keeps-them-apart` gets `practised`/`guilty` (discretion +
    // manipulativeness vs conscience + guilt), `collect.plays-them` gets `cruel`/`playful` (tension + manipulativeness vs
    // warmth + thrill) — four rows. (c) COMPETITION/RIVALRY: `compete.compare` gets `confident`/`ashamed` (self-regard +
    // arousal vs guilt + conscience), `compete.keep-guessing` gets `enjoying`/`anxious` (thrill + manipulativeness vs
    // tension + conscience), `rival.one-ups` gets `scornful`/`desperate` (self-regard + assertiveness vs tension +
    // jealousy), `rival.opportunity` gets `calculating`/`impulsive` (manipulativeness + pursuit vs arousal + thrill) —
    // eight rows. Every row writes its base's committed fact, so the base's existence guard makes the pivot's rows
    // alternatives for one moment, never a ladder. Entries: 729 + 6 + 4 + 8 Storylet = 747.
    // 1.9.16 (2026-12-02, EROTIC-ARC PHASE 3, FINAL batch — every remaining pivot in the measurement and the whole act
    // ladder). Two halves, no new fact type and no new dimension. (a) THE SMALL-FAMILY PIVOTS: the remaining small
    // families the first three batches did not reach gain their opposed registers from their owning converter's spec
    // table — THEME-FOCUS-ACTS: `brief.slip-away` (`hungry`/`escaping`), `brief.hide-mark` (`brazen`/`ashamed`),
    // `discovery.someone-notices` (`wounded`/`suspicious`), `discovery.evidence-appears` (`certain`/`unbelieving`) —
    // eight rows; SCENE-FRAMING S3: `frame.cover.fail` (`mortified`/`giddy`) — two; S4: `frame.camera.plant`
    // (`watching`/`proving`), `frame.camera.found` (`humiliated`/`glad`), `frame.near.miss` (`breathless`/`shaken`) —
    // six; S1b: `conceal.watcher.take` (`predatory`/`reluctant`), `conceal.watcher.follow` (`hunting`/`ashamed`) — four;
    // AWAKENING: `awaken.asks-for-it` (`ashamed`/`certain`), `awaken.directs-him` (`tender`/`commanding`) — four; AFFAIR:
    // `affair.cover-story` (`practised`/`guilty`), `affair.double-life` (`cold`/`tender`) — four. Each row is its base's
    // whole spec (same act, same gate, same committed fact so the pivot is one-shot, same band/tags) with its own
    // interest over dims disjoint from the base and its sibling, one state delta and a must-include naming the register.
    // (b) THE WHOLE ACT LADDER (§8 D2): `ActRegisterConverter` now varies all thirty `act.*` rungs, not the six pivotal
    // ones — the remaining twenty-four bases are the restated payloads in `ActRegisterConverter.ExtendedBases.cs`, so
    // the three registers (hesitant/hungry/performative) are emitted for touch.clothed, bare-skin, undress, gaze,
    // hand-brush, hold, neck, breast, show.him, manual.her/him/mutual, oral.her/him/mutual, grind.her, bent-over, lap,
    // legs-up, prone, pounding, spoon, standing and wall as well. Entries: 747 + 28 + 72 Storylet = 847.
    private const string PackVersion = "1.9.19";

    internal static async Task<ConvertResult> RunAsync(string sourceDb, string outDir, CancellationToken ct)
    {
        Directory.CreateDirectory(outDir);

        var workingDb = Path.Combine(outDir, "working", "session.db");
        var connectionString = await WorkingDatabase.CreateAsync(sourceDb, workingDb, ct).ConfigureAwait(false);

        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(ct).ConfigureAwait(false);

        var entries = new List<ContentPackEntry>();
        entries.AddRange(await ToneProfileConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await StyleProfileConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await RoleConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await BoundaryConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await EventTypeConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(EngineContentConverter.Convert());
        // S2 (SCENE-FRAMING DESIGN E.1(c), E.3): the pacing table and the three frame vocabularies. Both are deterministic
        // authored data with no database row to read (the precedent is TempoBounds).
        entries.AddRange(PacingBudgetConverter.Convert());
        entries.AddRange(FrameVocabularyConverter.Convert());
        entries.AddRange(OriginTypeConverter.Convert());
        entries.AddRange(DriftRuleConverter.Convert());
        entries.AddRange(VocabularyConverter.Convert());
        entries.AddRange(await CharacterPresetConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await CharacterDefinitionConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await KnowledgeFactTypeConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await ArcRecognizerConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        // D-156 (2026-12-01, operator "DO IT"): the 32 `ladder.*` rungs are RETIRED (D-089, 2026-11-27 - the acts cover
        // every code and the two families competed for the same escalation share). The call below is what resurrected them:
        // the 2026-11-30 pack regeneration re-created all 32 over the deletion, `drama-seed` inserted them Active at 1.9.0,
        // and session b08d5e8d drew two of them (steps 4 and 14). Like FinishStoryletConverter (D-146), the converter stays
        // in the tree for the record and is never run. Do NOT re-enable without reversing D-089.
        // entries.AddRange(await LadderConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await ClosingStoryletConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await WorldStoryletConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        // STEP 1 — THE PARTY AS CONCURRENT ARENAS (2026-11-23): the four room/activity fact types and the nine world
        // beats whose scene is an ACTIVITY (the arrival, the gather-back, five movements, the commitment room and the
        // room noticing the couple are gone). See ArenaStoryletConverter for why the beats declare an arena instead of a
        // place: a Global storylet that named `living-room` would be wrong in a scenario that has none.
        entries.AddRange(ArenaStoryletConverter.Convert());
        entries.AddRange(AmbientStoryletConverter.Convert());
        entries.AddRange(CampgroundStoryletConverter.Convert());
        entries.AddRange(await TendencyBundleConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await ThemeStoryletConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        // THEMES-IGNITE: the ignition model's one engine-written fact type (the live-slot record the per-night theme
        // count is derived from).
        entries.AddRange(ThemeFactTypeConverter.Convert());
        entries.AddRange(await ScenarioSetupConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await AgendaStoryletConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await ReasonDefinitionConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await DimensionDefinitionConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        // S1 (FINISH-SYSTEM-DESIGN): the finish sub-system. The vocabulary converter reads the six legacy tables (the 40
        // finish rows and the 25 positions) and folds the authored option metadata into each entry; the fact types and
        // the twelve storylets are generated from the same metadata table.
        entries.AddRange(await FinishVocabularyConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(FinishFactTypeConverter.Convert());
        // D-146 (2026-11-30): the per-act finish storylets are RETIRED. The finish is the two renderers + the move catalog
        // (`finish-locations`), and regenerating the twelve would resurrect the model D-146 removed. The converter stays in
        // the tree for the record; it is simply not run.
        // entries.AddRange(FinishStoryletConverter.Convert());
        // S1b: the first content writers of `cover` / `concealed` (the concealment path the `unobservable` gate reads).
        entries.AddRange(ConcealmentStoryletConverter.Convert());
        // DISPLAY-ACTS (2026-11-21): exhibitionism's focus acts and the `displayed` fact they write (Private: the wife and
        // the other man perceive it, the husband present in the room does not).
        entries.AddRange(DisplayStoryletConverter.Convert());
        // S3 (SCENE-FRAMING DESIGN E.2/E.3): the two frame-event fact types and the eight beats that move the frame
        // during a scene. The three dyad dimensions themselves are part of DimensionDefinitionConverter.
        entries.AddRange(FrameFactTypeConverter.Convert());
        entries.AddRange(FrameStoryletConverter.Convert());
        // S4 (SCENE-FRAMING DESIGN D.5/D.6/D.10/F.4): the watcher's recorded response and the standing recording fact,
        // and the seven beats that carry them (the four watch responses, the near miss that does not close, and the
        // camera's plant/found pair).
        entries.AddRange(S4FactTypeConverter.Convert());
        entries.AddRange(S4StoryletConverter.Convert());
        // HUSBAND-DISPOSITION (2026-11-21): the two husband-side readings, the twelve acts that make them visible and the
        // one disclosure that lets the wife learn he wants it. The two dimensions themselves are part of
        // DimensionDefinitionConverter and the preset ranges are part of CharacterPresetConverter.
        entries.AddRange(HusbandDispositionFactTypeConverter.Convert());
        entries.AddRange(HusbandDispositionStoryletConverter.Convert());
        // AWARENESS-PROFILES-FIT: the presence fact types. `seen` is written by the committer at commit; `concealed` and
        // `cover` are the two content-writable concealments (a lone watcher vs a pair under cover).
        entries.AddRange(PresenceFactTypeConverter.Convert());
        // HUSBAND-KNOWLEDGE (2026-11-23): the three facts of the husband's side of a theme — `watched`, the coupling
        // `knows-she-does-not`, and the tolerance step `accepted` — with the acceptance ladder's dimension
        // `agent.disposition.acceptance` (part of DimensionDefinitionConverter).
        entries.AddRange(HusbandKnowledgeFactTypeConverter.Convert());
        // THEME-FOCUS-ACTS (2026-11-22): the four theme families that had no act content — brief-disappearance,
        // wife-reawakening, public-discovery and public-facade-exhibition — and the seven facts their acts write.
        entries.AddRange(ThemeFocusActConverter.Convert());
        // PUBLIC-FACADE-ACTS (2026-11-23): the public-facade family's own focus acts (concealed in plain sight, the
        // adjacent space, the composed return, the display under his nose, the composure) and the four facts they write.
        entries.AddRange(PublicFacadeActConverter.Convert());
        // STAG-COMPLETE (2026-11-23): theme 6's own acts — the proposal, the open watch, the join and the after — and the
        // `watched-openly` fact the watch writes. They are gated on the knowledge pair (`encouragement-known` + `accepted`)
        // and on his disposition band, so the mode the night takes is a state reading, not a phase.
        entries.AddRange(StagActConverter.Convert());
        // CUCKOLD-COMPLETE (2026-11-23): theme 7's own acts — the admission that discloses it, the register split and the
        // structural exclusion with the two knowledge variants — and the `excluded` fact the exclusion acts write.
        entries.AddRange(CuckoldActConverter.Convert());
        // EROTIC-ARC PHASE 3 (2026-12-02): the opposed REGISTERS of the pivotal acts. The thirty authored `act.*` bases stay;
        // this converter emits only their same-rung variants — 3 registers x 6 acts (`act.kiss`, `act.grind.through-cloth`,
        // `act.grind.bare`, `act.penetrative.ride|missionary|behind`) — plus the `act-register` fact the variants write.
        // §13 measured that the act family had no converter; this is the bounded alternative that keeps D1 ("generated spec
        // rows") without re-authoring the ladder.
        entries.AddRange(ActRegisterConverter.Convert());
        // AWAKENING-COMPLETE (2026-11-23): theme 5's own acts — she initiates, asks for what she wants, offers to make him
        // come, seeks a stranger and directs him to come — and the two facts they need (`initiative-taken`, the one record
        // of her initiative with its form in `what`; and `awakening-drift`, the engine's permanent-move record the commit
        // stage writes). The three dimensions the acts gate on (`disposition.standards`, `need.climax`, `need.toGive`)
        // are part of DimensionDefinitionConverter, their wife-preset ranges are part of CharacterPresetConverter.
        entries.AddRange(AwakeningActConverter.Convert());
        // THE AFFAIR AND THE FLING (2026-11-23): themes 3 and 4 — the same situation seen from different dyad histories.
        // Two facts (`alibi`, the cover story the suspicion loop reads; `lovers-before`, the per-dyad history every act of
        // both families reads), two spark entries (the families had none) and nine acts: the Fling's four (the approach,
        // the first time, the aftermath that means nothing or everything, the decision not to tell) and the Affair's five
        // (meeting again, the cover story, the near-miss where the excuse is tested, the familiarity that gives them away,
        // the double life at home). `om.old-flame` is the pack's one history preset, so a pinned cast starts the night as
        // a dyad with a past.
        entries.AddRange(AffairFlingActConverter.Convert());
        // MULTIPLE OTHER MEN / COMPETITION (2026-11-23): the structural change (a second other man, pool-slot binding,
        // the other men's rivalry vector) and theme 8, complete. Eight fact types (the four competition records and the
        // four rivalry acts), the spark and ten acts — six competition beats where she is courted by two men, compares
        // them, keeps them guessing, chooses one and takes the other's reaction, and four rivalry beats where one man
        // acts because the other did. No act is a group act: the suitors are one-on-one and the must-not channel carries
        // the group prohibitions. The Party's setup casts `other2`, so the pool is reachable from scenario creation.
        entries.AddRange(CompetitionActConverter.Convert());
        // GROUP SCENES / THE COLLECTION (2026-11-23): THEME-MODEL §2 "Group is not a theme — it is a scene shape" and
        // theme 9. Each group act declares `groupScene` + its participants in the room (wife first), so the contract, the
        // commit-stage `group-scene` fact and the boundary's group encounter all name the same people; the husband's place
        // is a state gate (joining / excluded / absent), never a theme. The collection is the opposite shape: two lovers,
        // separate beats, at most one man in her room.
        entries.AddRange(GroupCollectionConverter.Convert());
        // THE CHEATING GRADIENT (2026-11-23): the two engine-written fact types of the per-act betrayal scale
        // (`betrayal-act`, the record with its weight and band, and `self-justified`, her "it is not like we had sex",
        // available only below the sex threshold). The pass that writes them lives at the commit boundary (BetrayalPass),
        // so this is the schema half; the weight itself is authored on every act-bearing storylet.
        entries.AddRange(BetrayalFactTypeConverter.Convert());
        // EROTIC-ARC PHASE 2 (2026-12-02): the aftermath family — the four post-crossing beats that change the marriage
        // (`after.glad`, `after.regret`, `after.justifies`, `after.terms`) and the two facts they write (`aftermath`,
        // `marriage-terms`). Generated spec rows, the same mechanism every family in this runner uses. The three marriage
        // rows bind the husband as a RENDERING role: the scene prompt forbids interiority and the crossing acts do not
        // render him, so his side of the night is only renderable after the act (EROTIC-ARC-PLAN §11).
        entries.AddRange(AftermathConverter.Convert());
        
        entries.AddRange(await GenesisRuleConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await CompatibilityRuleConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await GenesisContradictionConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await GenesisRequirementConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(PrologueContentConverter.Convert());

        // Slice 2: author the encounter exposure metadata at conversion time (never at runtime). Display rows are
        // excluded by ActExposure.IsEncounterAct; the authored content rows already carry the same fields.
        for (var index = 0; index < entries.Count; index++)
        {
            entries[index] = EncounterExposureMigration.Author(entries[index]);
        }

        // Validate every payload before a single file is written.
        foreach (var entry in entries)
        {
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        }

        var ordered = entries
            .OrderBy(e => e.Kind, StringComparer.Ordinal)
            .ThenBy(e => e.EntryId, StringComparer.Ordinal)
            .ToList();

        foreach (var entry in ordered)
        {
            var kindDir = Path.Combine(outDir, entry.Kind);
            Directory.CreateDirectory(kindDir);
            var file = Path.Combine(kindDir, $"{entry.EntryId}.md");
            await File.WriteAllTextAsync(file, ContentPackFormat.WriteEntry(entry), ct).ConfigureAwait(false);
        }

        var payloadHashes = ordered.Select(e => ContentPackFormat.Sha256Hex(e.PayloadJson)).ToList();
        var packHash = ContentPackFormat.ComputePackHash(payloadHashes);
        var manifest = new ContentPackManifest(PackId, PackVersion, DateTime.UtcNow.ToString("O"), ordered.Count, packHash);
        await File.WriteAllTextAsync(Path.Combine(outDir, "pack.json"), ContentPackFormat.WriteManifest(manifest), ct).ConfigureAwait(false);

        Console.WriteLine($"convert: {ordered.Count} entry(s) written to {outDir}");
        foreach (var group in ordered.GroupBy(e => e.Kind, StringComparer.Ordinal))
        {
            Console.WriteLine($"  {group.Key}: {group.Count()}");
        }

        Console.WriteLine($"  pack.json: {ordered.Count} entries, pack hash {packHash}");

        return new ConvertResult(outDir, workingDb, ordered.Count, ordered);
    }
}
