# POSITION MATRIX FIT — the legacy position system as a willingness model for her

**Scope.** Read-only analysis of `RPPositions` (25 rows), `RPSteerPositionMatrixRows` (54 live rows),
`RPSteerPositionMatrixRows_Archived` (108 rows), every schema object and every code consumer that mentions a
position, against the decided Drama finish design (`FINISH-SYSTEM-DESIGN.md`, decisions 1-21) and the pack
(`drama-core@1.2.2`, 432 entries, hash `6b3e0a70…`). No product code, content or pack was changed. One new document
(this one) was written.

**Why this document exists.** Decision 18 says the position vocabulary is *"new authoring on the scale of the
finish-location list"* — twelve entries, authored (`FINISH-SYSTEM-DESIGN.md:46`, `:1137-1162`). The operator has
since pointed out that **the legacy system already has a position matrix**, and then clarified its intent:

> "the idea with the position matrix is the wife or woman role is willing to do different positions based on her
> stats."

That reframing is the axis this document is built on. The 54 rows are **not a catalogue of positions**; they are
**her willingness function**, plus the power dynamic (her dominance against his) that shapes who leads and which
positions she will go to readily. Read that way, the matrix is a migration problem, not an authoring problem — and
the interesting question stops being "what are the twelve positions" and becomes "where does willingness live in the
Drama engine, and is the 54-row table the right shape for it".

---

## 0. Verdict

### 0.1 The five clarification questions, and where each is answered

| # | Question | Answer in one line | Section |
|---|---|---|---|
| 1 | Which of her stats gate which positions, as the data has it? | Each of the **11 used positions reduces to a 3-5 comparison rule** over her desire / self-respect / dominance and his dominance; **7 are primary-capable, 4 are secondary-only, 14 never appear**, and every state admits **exactly 4** positions — the matrix **rotates** a fixed-size set, it does not widen it. | §B.4 |
| 2 | Matrix-as-data (54 rows) or expanded predicates (~25)? | **Expanded predicates (b)**, with the matrix demoted to evidence. (a) cannot be faithful: every one of the 81 concrete states matches **two** rows that disagree on the primary set in **69 of 81** cases. | §D |
| 3 | Does dominance change *which* positions or *who leads*? | **Both, and the data separates them cleanly.** Her dominance changes the position set (Cowgirl is never primary with her dominance Low — 9 of its 10 primary cells are at Medium/High; Reverse Cowgirl is primary **only** at High) *and* flips the behaviour text. His dominance changes the delivery register. Neither needs a new dimension. | §C.3 |
| 4 | How should a refusal be expressed? | **Both**: a state-recomputed *admission* (predicate) *and* a durable fact for the refusal event. The data has **no exclusions at all** (`ExcludedPositionsJson` is `[]` in all 54 live and all 108 archived rows), so the boundary must be authored, not migrated. | §C.6 |
| 5 | One willingness model or two matrices? | **One model, two projections.** The two matrices share three of four axes and the same repositioning instruction (differently worded); today the only thing reconciling a finish location with a position is a prose sentence handed to the model. | §D.6 |

### 0.2 The findings that decide the adoption

1. **The 54 rows are a ranker, not a range.** Every live row has exactly **2 primary** positions and 2 (or 1)
   secondary; every one of the **81** concrete `(desire, self-respect, her dominance, his dominance)` states matches
   **exactly 2** rows and admits **exactly 4** positions (avg 3.83 at the top self-respect band). Willingness here is
   *which* four, never *how many*. (§B.2, §D.1)
2. **The two matching rows usually disagree.** 69 of 81 states have two different primary pairs; 75 of 81 have two
   different secondary sets; only **3 of 81** agree completely. There is no unique answer in the table for any state —
   which is why the legacy consumer fed *both* rows to the model and told it to "prefer steer options that align to
   one selected row" (`RolePlayWorkspace.razor:6028`). (§B.2)
3. **The model reduces to 11 positions with 3-5 thresholds each, and 4 of those 11 are never primary.** 14 of the 25
   catalog positions are **never mentioned** by any row. (§B.4)
4. **The position system has no working runtime consumer today.** `RPPositions` is read only by a **dead method**
   (`RolePlayContinuationService.AppendPositionListAsync`, no caller; `specs/001-prompt-injection-refactor/tasks.md:101`
   already lists it for removal) and by the editor UI. The only live prompt consumer is the matrix section, and since
   the name→id migration it prints **raw GUIDs** into the prompt (`RolePlayWorkspace.razor:6021-6025`). (§A.4, §E.2)
5. **There is no position state in the engine.** No `position` fact type among the 74, no position dimension among the
   62, no position key in any of the 145 storylets; the legacy encounter summary reserved `PositionIdsJson` and it is
   `'[]'` in **all 461** rows. The ladder has the two beats that would write it (`ladder.8a Positioning`,
   `ladder.8d Position changes during penetration`) and no state to write. (§C.2, §E.7)
6. **The band clash is real but avoidable.** Under a numeric reading **48 of 54** rows straddle the engine's
   `≤33 / 34–66 / ≥67`; under the settled ordinal rule (`FINISH-SYSTEM-DESIGN.md:837-843`) **none** does. Choosing
   shape (b) makes the question moot: predicates compare numbers directly and no band string survives. (§B.3)
7. **Seven rows are explicitly non-consensual, and twelve more describe continuing through resistance** (eleven of the
   twelve in the lowest desire band). The position catalog's own text contradicts the
   matrix at least once (Face-Sitting is described as *"one of the most dominant acts available to her"* while the
   matrix assigns it to self-respect `0-29`). (§E.5)

### 0.3 Recommendation in one sentence

**Adopt with re-cut**: take the **25 positions as the vocabulary** (a converter, not authoring), add **`position` /
`position-change` facts and the reposition beats** as the design already plans, and **do not migrate the 54 rows** —
re-express them as **25 per-position eligibility predicates** (11 derived from the data, 14 authored or marked
inactive), which removes the band-string clash, the `Any` wildcard, the two-row ambiguity, and the GUID problem in one
move. (§F)

---

## A. Inventory — what actually exists

### A.1 The 25 positions

Schema (`RPPositions`): `Id TEXT` (nullable, unique per name — see the autoindexes), `Name TEXT NOT NULL`,
`ShortDescription TEXT NOT NULL DEFAULT ''`, `DetailedDescription TEXT NOT NULL DEFAULT ''`,
`SortOrder INTEGER NOT NULL`, `IsEnabled INTEGER NOT NULL DEFAULT 1`, `CreatedUtc`, `UpdatedUtc`,
`EscalationTier TEXT NOT NULL DEFAULT 'Low'` (added later, `SqlitePersistence.cs:1369-1378`).
All 25 are `IsEnabled = 1`; `SortOrder` is 0-24 with no gaps. Tier distribution: **Low 6, Medium 11, High 8**.

Two facts worth stating before the table: **(a)** every position is a *penetrative* position except two oral ones
(Face-Sitting, 69) — §C.4; **(b)** the description text is the best content in the whole legacy subsystem, and it is
free: a migration gets 25 name + short + detailed triples without authoring a word.

#### A.1.1 Names, tiers, and short descriptions (verbatim, sort order 0-24)

| # | Name | Tier | Short description |
|---:|---|---|---|
| 0 | `Missionary` | Low | Face-to-face, man on top, traditional intimate position. |
| 1 | `Doggy Style` | Medium | Woman on hands and knees, man enters from behind. |
| 2 | `Cowgirl` | Medium | Woman straddles the man and controls movement, both facing each other. |
| 3 | `Reverse Cowgirl` | Medium | Woman straddles the man facing away, controlling movement. |
| 4 | `Spooning` | Low | Both lying on their sides, man enters from behind. |
| 5 | `Lotus` | Low | Man sits cross-legged; woman sits in his lap facing him, legs wrapped around. |
| 6 | `Standing` | Medium | Both partners standing, typically man behind or face-to-face against a surface. |
| 7 | `Scissors` | Low | Partners lie on their sides at an angle, legs interlocked. |
| 8 | `Piledriver` | High | Woman's legs pushed back over her head; man thrusts downward. |
| 9 | `Face-Sitting` | High | Woman sits on or over the man's face for oral intimacy. |
| 10 | `Side-by-Side (Face to Face)` | Low | Partners lie facing each other on their sides for intimate, unhurried connection. |
| 11 | `Seated Lap` | Low | Woman sits in the man's lap facing him while he is seated on a chair or edge. |
| 12 | `Against the Wall` | Medium | Woman pressed against a vertical surface; man enters from front or behind. |
| 13 | `Over the Edge` | Medium | Woman bent over a surface edge (bed, table, counter); man behind. |
| 14 | `Butterfly (Legs Raised)` | High | Woman on her back, hips at edge of surface, legs raised and held. |
| 15 | `Bridge` | High | Woman in a back-arch bridge position; man enters from above or kneels. |
| 16 | `Prone Bone` | High | Woman lies flat on her stomach; man lies atop her from behind. |
| 17 | `Wheelbarrow` | High | Man holds woman's hips aloft while she supports on her hands. |
| 18 | `Amazon` | High | Woman straddles man who lies with knees bent; she faces him and leans forward. |
| 19 | `Chair Straddle` | Medium | Woman straddles the man seated in a chair, facing toward or away. |
| 20 | `Kneeling Behind` | Medium | Both kneeling; man enters from behind while she kneels upright. |
| 21 | `Standing Rear Entry` | Medium | Both standing; man enters from behind while she bends slightly forward. |
| 22 | `Cradle` | Medium | Man kneels; woman lies back with hips raised into his lap. |
| 23 | `69 (Mutual Oral)` | Medium | Partners simultaneously give and receive oral stimulation, bodies reversed. |
| 24 | `Suspended (Lifted)` | High | Man lifts the woman fully off the ground during intercourse. |

#### A.1.2 Detailed descriptions (verbatim)

| # | Name | Detailed description |
|---:|---|---|
| 0 | `Missionary` | The man lies atop the woman with both facing each other. Her legs may be flat or raised around his hips. He controls the pace and depth directly; eye contact and kissing are natural. Emotional intimacy runs high. Transition into this position by lying her back and settling between her thighs. |
| 1 | `Doggy Style` | The woman is on all fours — hands and knees — while the man kneels or stands behind her. He grips her hips for leverage and control. The angle allows deep penetration and strong rhythm. Eye contact is absent, making it more primal and intensity-forward. Hair pulling, back grabbing, and spoken commands fit naturally. |
| 2 | `Cowgirl` | The man lies on his back as the woman straddles his hips, knees on either side. She sets the pace, depth, and angle entirely. Eye contact and chest contact are easy. She can lean forward for grinding or sit upright for bouncing. The position signals her confidence and willingness to take control of pleasure. |
| 3 | `Reverse Cowgirl` | The woman straddles the man with her back turned to him, facing his feet. She controls the grind and bounce while he grips her hips or back. He watches from behind. The position signals boldness and a deliberate withholding of eye contact. Tension is high; connection is physical rather than emotional. |
| 4 | `Spooning` | Both partners lie on their sides in the same direction; the man curves behind her and enters from behind. His arm wraps around her torso or breast. Movement is shallow and rhythmically gentle. The position is tender and close — suited to a slow, intimate build-up or quiet early-morning encounters. Whispered dialogue fits well. |
| 5 | `Lotus` | The man sits cross-legged or with legs extended; the woman lowers onto him and wraps her legs around his waist. Faces are inches apart. Movement is rocking rather than thrusting — deep but measured. This is one of the most emotionally intimate positions; it is deliberate, slow, and full of eye contact and breath. Suited to high-connection moments. |
| 6 | `Standing` | The couple stands upright — either facing each other or him behind her. She may lean against a wall, counter, or door frame for support. The position is urgent and location-flexible; it signals spontaneity and desire that could not wait. Clothing may still be half on. Height differences may require adjustment or improvisation. |
| 7 | `Scissors` | Both partners lie on their sides at a diagonal, legs scissored together so he can enter her from a side angle. The rhythm is a rocking grind rather than thrusting. Intimacy is close; hands are free to roam. The position is less forceful and more sensuous — suited to a slower, exploratory phase of a scene. |
| 8 | `Piledriver` | She lies on her back with her legs pushed far back and over, hips lifting off the surface. He kneels or stands over her, thrusting downward at a steep angle. The position is anatomically intense and signals full surrender of control. Penetration is very deep. Eye contact is possible. Reserved for scenes with high desire and low self-respect alignment. |
| 9 | `Face-Sitting` | The woman positions herself over the man's face — kneeling or fully sitting — for oral contact. She controls pressure, angle, and pace entirely. The position is one of the most dominant acts available to her; the man is beneath and serving. Her thighs frame his head. It can be used as a dominant power-display or as a reward sequence in escalated scenes. |
| 10 | `Side-by-Side (Face to Face)` | Both partners lie on their sides facing each other, bodies pressed close. He enters her with her upper leg raised slightly. Thrusting depth is moderate; the position prizes intimacy and sustained eye contact over intensity. Kissing, whispering, and hand contact on face or hair are natural. Ideal for emotionally loaded or post-escalation tender scenes. |
| 11 | `Seated Lap` | The man sits on a chair, bed edge, or couch while she lowers onto his lap facing him, legs wrapped around his waist or feet flat on the floor. She rides him at her chosen pace. Eye contact is constant. The setting implies intimacy and choice — she chose to come to him. The position works well for conversation woven into the encounter. |
| 12 | `Against the Wall` | She is pressed against a wall — face-first or back-first — while he enters from behind or lifts her slightly. The wall provides resistance for strong thrusting. The position is urgent and spatially opportunistic. Breath against the neck, hands on the wall, trapped sensations all read as intense. Works for hallways, showers, doorframes, or bedroom walls. |
| 13 | `Over the Edge` | She bends forward over the edge of a surface — bed, desk, table, kitchen counter — while he stands behind her and enters. He can grip her hips, shoulders, or hair. The position is utilitarian in the best way: fast, direct, powerful. The furniture doubles as a staging prop. Location-setting lines about the surface add texture. |
| 14 | `Butterfly (Legs Raised)` | She lies at the edge of a bed or table with her hips near the edge; he stands or kneels and enters while holding or pushing her legs upward and back. The angle is steep and deep. He controls everything from stance. Her arms may reach back to grip the surface. The position pairs well with scenes where physical dominance is established through the geometric advantage. |
| 15 | `Bridge` | She arches her back off the surface, supported on hands and feet or shoulders and feet, creating a bridge. He enters from a kneeling or standing angle. The position requires physical effort from her and signals complete openness and vulnerability of the body. Use it as a climactic physical display; narrative lines about effort and strain add realism. |
| 16 | `Prone Bone` | She lies fully flat on her stomach with legs together or slightly apart. He lies atop her from behind and enters with a downward-angled thrust. The tight leg position increases pressure and friction. Her face is in the pillow or turned to the side. His weight is over her. The position is primal and possessive; it limits her movement entirely. |
| 17 | `Wheelbarrow` | She is on her hands (or forearms) on the floor or surface; he stands behind her and lifts her hips to his level, holding her thighs or hips aloft. She is suspended from the waist down. The position is athletically demanding and brief by nature — suited to a burst of high-intensity action within a longer scene rather than a sustained sequence. |
| 18 | `Amazon` | The man lies on his back with his knees bent and raised; she straddles him from above, leaning forward and anchoring against his raised legs. She controls depth and rhythm fully. The position reverses typical power geometry — she is anatomically on top and physically dominant. Use it when she is explicitly directing or claiming control of the encounter. |
| 19 | `Chair Straddle` | He sits upright in a firm chair; she straddles him, either facing him with knees on the seat edges or facing away with feet on the floor. Depth of motion depends on her leg positioning. The chair back gives him something to grip. The scene has a domestic-opportunistic quality — a chair in a kitchen, study, or living room elevates normal settings. |
| 20 | `Kneeling Behind` | Both partners kneel upright on the surface — bed, floor, cushion. He enters from behind while she kneels with her back against his chest. He can reach around for additional contact. Eye contact is possible via glance back over the shoulder. The position is more vertical than doggy style and carries a different emotional register: closer, more encompassing. |
| 21 | `Standing Rear Entry` | Both partners stand. She bends forward slightly — hands on knees, a ledge, or hanging — while he enters from behind while standing. The height match matters; heels or a step may be used. The position is fast to transition into from standing and works in shower scenes, against kitchen counters, or in cramped spaces. Movement is driven by him with strong hip contact. |
| 22 | `Cradle` | She lies on her back with her hips lifted into his lap as he kneels between her thighs. He holds her lower back or hips elevated. Her legs may rest on his shoulders or wrap around his torso. The position combines deep penetration with his visual advantage over her; she is partially suspended and yielding. Pacing is his to dictate. |
| 23 | `69 (Mutual Oral)` | Both partners align in opposite directions — one atop the other or side-by-side — so each can simultaneously access the other for oral contact. It is inherently reciprocal and high-engagement. Use it as a transitional beat between escalating stages rather than as a primary sustained sequence. Dialogue is impossible; sound and sensation dominate. |
| 24 | `Suspended (Lifted)` | He lifts her fully off the ground, supporting her weight with his hands under her thighs or buttocks. She wraps her legs around his hips and arms around his shoulders or neck. He thrusts while bearing her full weight. The position is a physical display of strength and desire — brief, intense, and memorable. It works best as a charged transitional beat rather than a prolonged sequence. |

The catalog also exists in source (`RPPositionSeedService.cs:9-160`, 25 `SeedEntry` records) — but **do not migrate from
it**: the source file contains **22 double-encoded em-dash sequences** (`0xC3 0xA2` pairs) where the DB has clean `—`.
The seeder only inserts when the table is empty and otherwise rewrites tiers by name (`RPPositionSeedService.cs:171-208`),
so a fresh database seeded from source would carry mojibake. The DB is the clean copy. (§E.9)

### A.2 The 54 live rows

Schema (`RPSteerPositionMatrixRows`, 15 columns): `Id TEXT`, `DesireBand`, `SelfRespectBand`, `WifeDominanceBand`,
`OtherManDominanceBand`, `PrimaryPositionsJson`, `SecondaryPositionsJson`, `ExcludedPositionsJson`,
`WifeBehaviorModifier`, `OtherManBehaviorModifier`, `TransitionInstruction`, `SortOrder`, `IsEnabled`, `CreatedUtc`,
`UpdatedUtc`. **No `ProfileId`** (dropped by the migration that created the archive, `RPThemeService.cs:5294-5337`).

**The shape is completely mechanical**: `3 desire × 3 self-respect = 9 blocks × 6 rows = 54`. Inside every block the six
rows are the same six dominance patterns, in the same order:

| Row pattern in a block | `WifeDominanceBand` | `OtherManDominanceBand` |
|---|---|---|
| 1 | `Low` | `Any` |
| 2 | `Medium` | `Any` |
| 3 | `High` | `Any` |
| 4 | `Any` | `Low` |
| 5 | `Any` | `Medium` |
| 6 | `Any` | `High` |

So `Any` is not a value in a 4-D cube: it is how the table **splits two 3-valued axes into two disjoint 3-row halves**
instead of a 9-row cross-product. Counts: `Desire 0-29 / 30-59 / 60-100` = 18/18/18; `SelfRespect` = 18/18/18;
`WifeDominance` = `Low 9, Medium 9, High 9, Any 27`; `OtherManDominance` = `Low 9, Medium 9, High 9, Any 27`. No row has
`Any` on both dominance columns; `Desire` and `SelfRespect` never use `Any`.

**Column content, measured:**

| Field | Distinct values | Notes |
|---|---:|---|
| `PrimaryPositionsJson` | **54 rows all have exactly 2** positions; **11 distinct unordered pairs** | 7 distinct ids appear in primary at all |
| `SecondaryPositionsJson` | 51 rows have 2, 3 rows have 1; **27 distinct unordered sets** | 11 distinct ids appear in secondary |
| `ExcludedPositionsJson` | **`[]` in all 54** | the exclusion mechanism has never had content |
| `WifeBehaviorModifier` | **54 distinct strings** (one per row, no reuse) | short phrases: "Cooperative", "She has no say", … |
| `OtherManBehaviorModifier` | **6 distinct strings**, a pure function of the dominance column | "He asks and guides gently." / "He commands the pacing and positioning." … |
| `TransitionInstruction` | **1 distinct string in all 54 rows** | "Respect transition complexity from the current position; add explicit repositioning beats when needed." |
| `SortOrder` | 0-53, no gaps | irrelevant to selection (the legacy reader sorts by it only as a tie-break) |

**Which of the 81 cells are covered.** The table has 54 rows and there are 3⁴ = 81 concrete states. Each row is a
*union* over the wildcard axis (a `WifeDominanceBand = 'Low', OtherManDominanceBand = 'Any'` row covers three states).
Consequently:

* **Coverage: 81 of 81 states are matched — by exactly two rows each** (verified: 81 states, 81 matched pairs, zero
  states with 1 or 3+ matches).
* The nine `(desire, self-respect)` blocks are complete; the six `(her dominance, his dominance)` **patterns** cover the
  9-cell dominance grid twice over, which is where the ambiguity comes from.
* **Nothing is missing, and nothing is unique.** The distribution of the two match types is: one row from the
  wife-dominance half (his = `Any`) and one from the other-man-dominance half (hers = `Any`).
* **The two rows disagree on the primary pair in 69 of 81 states**, on the secondary set in **75 of 81**, and agree
  completely in **3 of 81**. There is therefore *no state for which the table yields one position set*.
* Admitted positions per state (primary ∪ secondary): **exactly 4** at self-respect `0-29` and `30-59`, **3-4**
  (avg 3.83) at `60-100`. The matrix never admits more or fewer than four positions; it rotates **which** four.

**Consequence for the design.** A lookup cannot be faithful to a table whose every state has two answers. The legacy
system resolved this by handing **both** rows to the model — `AppendSteerPositionMatrixContextAsync` prints up to six
matched rows and then says *"Prefer steer options that align to one selected row and avoid excluded positions."*
(`RolePlayWorkspace.razor:5994-6028`). That is a model-side tie-break, not an engine-side one.

### A.3 The 108 archived rows

| Property | Finding |
|---|---|
| Count | **108 = 2 profiles × 54 rows** — `global-theme-library` (54) and `5b63fa0d4fce4a90a942a847ef23a232` (54) |
| Archived | both profiles **at the same instant**: `2026-04-20T14:02:39.9770844Z` |
| Schema difference | `+ ProfileId TEXT NOT NULL`, `+ ArchivedUtc TEXT NOT NULL`; **nothing else differs** — same 13 content columns, same defaults, same indexes dropped |
| Band encoding | **identical** to live: `0-29 / 30-59 / 60-100` + `Any`. Unlike the finish matrix (three generations: `0-49/50-74/75-100`, then quantized, then 3 named rows — `FINISH-VOCABULARY-FIT.md:158-199`), the position matrix has **one** band generation |
| Behaviour text | **byte-identical** to live in all 54 pairs (`WifeBehaviorModifier`, `OtherManBehaviorModifier`, `TransitionInstruction` diffs = 0) |
| Position lists | **different representation, same positions**: the archive stores **names** (`["Missionary","Spooning"]`), live stores **ids** (`["364423f9…","46f94ec8…"]`). All 54 primary and all 54 secondary lists differ only for that reason |
| The two archived profiles | byte-identical to each other in **54 of 54** pairs |
| Vocabulary in the archive | 11 tokens: `Missionary`, `Doggy`, `Cowgirl`, `Reverse Cowgirl`, `Spooning`, `Lotus`, `Standing`, `Scissors`, `Piledriver`, `Face-sitting`, `Face-to-face sitting` |
| Tokens that do not match a catalog name | **3**: `Doggy` (now `Doggy Style`), `Face-sitting` (matches `Face-Sitting` case-insensitively), `Face-to-face sitting` (matches nothing — it is the pre-rename `Side-by-Side (Face to Face)`) |

**So the archive is not a different generation of content — it is the same content before two later rewrites:** the
`ProfileId` drop (which archived and re-created the table) and the name→id migration. Both rewrites are still in the
code: `RPThemeService.cs:5294-5337` does the archive-and-drop, and
`SteerPositionMatrixSeedService.MigrateTextPositionsToIdsAsync` (`:165-229`) does the name→id rewrite with an explicit
alias table:

```
["doggy"] = "Doggy Style"
["face-to-face sitting"] = "Side-by-Side (Face to Face)"
```

(`SteerPositionMatrixSeedService.cs:212-216`). **A migration must carry both aliases**, or two positions silently vanish
from two archived rows. `Face-sitting` needs no alias — the lookup is `OrdinalIgnoreCase`.

**No row in the archived table is unreachable by band**: the 108 rows are the same 54 cells twice.

### A.4 Identity: names, ids, and what a migration must resolve

The JSON stores **ids in live** and **names in the archive**. All 25 ids are 32-hex strings; the mapping is 1:1 with
`Name` (SQLite has an autoindex on `Name` — `sqlite_autoindex_RPPositions_2` — and on `Id`). Unresolved ids in live:
**0** (checked across all three columns).

| # | Name | Id |
|---:|---|---|
| 0 | Missionary | `364423f9f9634a5a99c0071dc0a32333` |
| 1 | Doggy Style | `623254650c3e443384ffbb5e9c5cea54` |
| 2 | Cowgirl | `fbf7a5b1333c4726a998487bac56f041` |
| 3 | Reverse Cowgirl | `1a136ec0eaee478c9893a69b79c4acff` |
| 4 | Spooning | `46f94ec8c9ab4845bf9050d20bcfb2d6` |
| 5 | Lotus | `f275938e41c5476eb70ff3356ff62446` |
| 6 | Standing | `21e2cb411c874ce8b0c8862235b15f60` |
| 7 | Scissors | `a44031e7aa684673a226159a3bf45970` |
| 8 | Piledriver | `6372bd943e2d48399329c70a081e8546` |
| 9 | Face-Sitting | `ebd177cabbbe4fb79dd926056b231bd4` |
| 10 | Side-by-Side (Face to Face) | `2d0e428d3ffd43ff88ce4eee66ae16f3` |
| 11 | Seated Lap | `2a780789ff8344b5b959cfc5c6350ac9` |
| 12 | Against the Wall | `a0ac4084eb5246cda83a6d11d809445b` |
| 13 | Over the Edge | `a6be81eb0f1c4ecebece442465c2f52a` |
| 14 | Butterfly (Legs Raised) | `0117a94a0d6440578a5bca4aaa33cb2b` |
| 15 | Bridge | `7acc7961a2624860b0db0643ac9fb872` |
| 16 | Prone Bone | `abffaca798cc4f01ac1a870832a30c8e` |
| 17 | Wheelbarrow | `19e46f4cfc5a43c8b953cf97eda634fb` |
| 18 | Amazon | `e1706114f9c44c009840cae419eafd3b` |
| 19 | Chair Straddle | `37dadde8bd8c42b9bc6ddf506c99771d` |
| 20 | Kneeling Behind | `c4be340e9dbc4c53911546c10ec7fa48` |
| 21 | Standing Rear Entry | `47561d2abb9e4eadbf54236bf65d28cc` |
| 22 | Cradle | `78b3d52150c24a34b5bdff1dc6d7f1b4` |
| 23 | 69 (Mutual Oral) | `9ff4c2bf70f841cfa270daeff54bcdba` |
| 24 | Suspended (Lifted) | `3c39e877ebae4d7e9a839d17373807cd` |

**The id migration has a live regression the design must not carry forward.** The matrix prompt joins
`row.PrimaryPositions` directly (`RolePlayWorkspace.razor:6021-6025`), and the row deserialiser stores the raw JSON
values (`RPThemeService.cs:2129-2131`). Since the ids replaced the names, the prompt section now emits
`primary=364423f9f9634a5a99c0071dc0a32333, 46f94ec8c9ab4845bf9050d20bcfb2d6`. The editor UI resolves ids to names
(`ThemeProfiles.razor:4547-4548`), the prompt does not. A migration that keys on **names** (or on vocabulary keys)
avoids reproducing this; a migration that keys on ids must add a resolution step in every reader.

### A.5 Everything else positional in the schema

A grep of every table and column for `position` (case-insensitive) returns exactly three families:

| Object | Column | Status |
|---|---|---|
| `RPPositions` | the catalog above | read by a **dead** method and the editor |
| `RPSteerPositionMatrixRows` (+`_Archived`) | the 3 JSON columns | read by the prompt stuffer and the editor |
| `RolePlayV2EncounterSummaries` | `PositionIdsJson TEXT NULL` | **`'[]'` in all 461 rows** — reserved in 2026, never written (`EncounterSummaryService.cs:83,199` always writes `"[]"`) |

Non-positional false positives (reported so they are not mistaken for position state): `CharacterIdentityBodyViews.PositionKey`
(camera/body-view key), `SceneImages.Disposition` / `DispositionUpdatedUtc` (asset disposition), `SceneMoments.CompositionRationale`,
`DramaBeliefs.PropositionKey`, `MediaCapabilityCells.CompositionClassKey`.

**No other positional table exists.** There is no position fact type, no position dimension, no position column on any
session/turn/state table.

---

## B. Band semantics

### B.1 The four axes and their encodings

| Axis | Column | Values in the data | Cardinality | Whose |
|---|---|---|---:|---|
| Desire | `DesireBand` | `0-29`, `30-59`, `60-100` | 3 | **hers** |
| Self-respect | `SelfRespectBand` | `0-29`, `30-59`, `60-100` | 3 | **hers** |
| Her dominance | `WifeDominanceBand` | `Low`, `Medium`, `High`, **`Any`** | 3 + wildcard | **hers** |
| His dominance | `OtherManDominanceBand` | `Low`, `Medium`, `High`, **`Any`** | 3 + wildcard | **his** |

Three observations that matter for a migration:

1. **The two dominance axes are named, the two "stat" axes are numeric.** One table, two grammars. The finish matrix's
   live rows use the *named* grammar on all three axes (`Low/Low/Low`, `Medium/…`, `High/…`), and its archived
   generations used the numeric one — so the two sibling matrices are out of phase, not merely different.
2. **`Any` is a structural device, not a value.** No state has "any dominance"; the wildcard exists only to halve a
   9-cell grid into 6 rows. A predicate model has no need for it.
3. **The bands are the *vocabulary-column* encoding** (`0-29/30-59/60-100`), not the finish matrix's
   `0-49/50-74/75-100`. `RPFinishLocations.EligibleDesireBands` uses the same numeric vocabulary in **CSV form**
   (`0-29,30-59` ×3, `30-59,60-100` ×3, and `''` on the other 10 of 16 locations; self-respect adds `0-29` and
   `60-100` singletons). So there are four encodings in play, not three:

| Encoding | Where | Its low / mid / high |
|---|---|---|
| matrix (finish, gen 1-2) | `RPFinishingMoveMatrixRows_Archived*` | `0-49` / `50-74` / `75-100` |
| vocabulary columns (both subsystems) | `RPFinish*`, **`RPSteerPositionMatrixRows`** | `0-29` / `30-59` / `60-100` |
| named | `RPFinishingMoveMatrixRows` (live), position `EscalationTier` | `Low` / `Medium` / `High` |
| code matcher + settled engine partition | `FinishingMoveBandMatcher`, `FINISH-SYSTEM-DESIGN.md:807-843` | `< 34` / `34-66` / `≥ 67` |

…plus a **fifth** in live code: `RolePlayContinuationService.DerivePositionEscalationTier` uses `≥ 70` high, `≥ 40`
medium, else low (`:1701-1706`) — see §B.5.

### B.2 What the 54 rows actually encode (the shape of "willingness")

Restating §A.2's measurements as the model they imply:

* **11 positions are used, 14 are not.** Used: `Missionary` (29 primary / 10 secondary), `Doggy Style` (29/9),
  `Cowgirl` (10/16), `Reverse Cowgirl` (4/11), `Spooning` (13/12), `Lotus` (8/17), `Face-Sitting` (15/5),
  `Standing` (0/11), `Scissors` (0/6), `Piledriver` (0/7), `Side-by-Side (Face to Face)` (0/1).
  Never used: `Seated Lap`, `Against the Wall`, `Over the Edge`, `Butterfly`, `Bridge`, `Prone Bone`, `Wheelbarrow`,
  `Amazon`, `Chair Straddle`, `Kneeling Behind`, `Standing Rear Entry`, `Cradle`, `69`, `Suspended`.
* **7 are primary-capable; 4 are secondary-only** (`Standing`, `Scissors`, `Piledriver`, `Side-by-Side`).
  The four secondary-only ones are exactly the "she'd allow it, she wouldn't choose it" tier — which is the operator's
  own definition of secondary.
* **Every state admits exactly 4** (see §A.2). The matrix is a **rotation of four slots over eleven candidates**.
* **Only 11 distinct primary pairs** exist, which is the whole combinatorial output of 54 rows:

| Primary pair | Rows | By desire (0-29/30-59/60-100) | By self-respect |
|---|---:|---|---|
| Doggy Style + Face-Sitting | 12 | 4 / 3 / 5 | **11 / 1 / 0** |
| Missionary + Doggy Style | 10 | 2 / 4 / 4 | 0 / 7 / 3 |
| Missionary + Spooning | 10 | 5 / 3 / 2 | 0 / 4 / 6 |
| Missionary + Lotus | 7 | 4 / 2 / 1 | 0 / 1 / **6** |
| Doggy Style + Cowgirl | 4 | 0 / 3 / 1 | 1 / 3 / 0 |
| Doggy Style + Spooning | 3 | 1 / 1 / 1 | 3 / 0 / 0 |
| Cowgirl + Reverse Cowgirl | 2 | 0 / 0 / 2 | 0 / 1 / 1 |
| Missionary + Cowgirl | 2 | 1 / 1 / 0 | 0 / 1 / 1 |
| Reverse Cowgirl + Face-Sitting | 2 | 1 / 0 / 1 | 2 / 0 / 0 |
| Cowgirl + Face-Sitting | 1 | 0 / 1 / 0 | 1 / 0 / 0 |
| Cowgirl + Lotus | 1 | 0 / 0 / 1 | 0 / 0 / 1 |

That table is the whole model at a glance: the pair rotates with self-respect (`Doggy + Face-Sitting` at low,
`Missionary + Lotus` at high) and with dominance (the Cowgirl pairs appear at her dominance Medium/High). It is a
**ranked shortlist**, not a permission map — which is exactly what a per-position predicate + `interest` weight
reproduces, and what 54 near-duplicate storylets do not.

### B.3 The partition clash, quantified

The engine's settled partition is `low ≤ 33 / mid 34-66 / high ≥ 67`
(`FINISH-SYSTEM-DESIGN.md:807-843`, decision 2), and the settled *mapping rule* is that **band identity is the band's
ordinal in its own generation, never an absolute number**.

| Reading | Cleanly-mapped rows | Straddling rows | Verdict |
|---|---:|---:|---|
| **Numeric** ("`60-100` means 60-100, map onto ≤33/34-66/≥67") | **6 of 54** (only the `(0-29, 0-29)` block nests wholly inside `≤ 33`) | **48 of 54** | two bands straddle: `30-59` splits into engine-low (30-33) + engine-mid (34-59); `60-100` splits into engine-mid (60-66) + engine-high (67-100) |
| **Ordinal** (1st/2nd/3rd = low/mid/high) | **54 of 54** | **0** | the settled rule — `0-29`→low, `30-59`→mid, `60-100`→high, `Low`→low, `Medium`→mid, `High`→high |

**Exact straddle arithmetic** (rows whose `DesireBand` or `SelfRespectBand` is not `0-29`):
`Desire = 30-59` → 18 rows; `SelfRespect = 30-59` → 18 rows; overlap 6 → **30 rows** straddle at the low/mid edge.
`Desire = 60-100` → 18; `SelfRespect = 60-100` → 18; overlap 6 → **30 rows** straddle at the mid/high edge (of which
6 rows straddle both because they are `(30-59, 60-100)` / `(60-100, 30-59)`). The two dominance columns are named, so
they map ordinally with no ambiguity at all.

**What a migration must do, stated exactly** (if a band-string migration is attempted at all):

1. `Low` → `low`, `Medium` → `mid`, `High` → `high` — by name, never by number.
2. `0-29` → `low` (safe: 0-29 ⊂ ≤33).
3. `30-59` → **`mid`** under the settled ordinal rule; under a numeric rule it would become *two* predicates
   (`≤ 33` **or** `34-66`), i.e. a union — which the generator's "one band per predicate" contract refuses.
4. `60-100` → **`high`** ordinally; numerically it is `34-66 ∨ ≥67`.
5. `Any` → **drop the column from the predicate** entirely (it is not a wildcard in the engine's CEL; it is the
   absence of a test).
6. Rows that **vanish**: none vanish by mapping, but two *tokens* do (`Doggy`, `Face-to-face sitting`) unless the two
   alias rules are carried (§A.3), and every row whose meaning depends on the two-row pairing
   (69 of 81 states) loses its second half.

**But note what this section is for.** Under the recommended shape (b) — per-position predicates over numbers — the
band strings never reach the pack, so the partition question is *not* answered but *dissolved*: a predicate says
`agent(wife).disposition.selfRegard >= 34` or `<= 33`, one comparison against one number, and there is no second
interpretation to drift from. The one thing that must still be decided is **where the numbers come from** (which
legacy band edge becomes which comparison) — and the honest answer, given the ordinal rule, is:
`0-29 → ≤ 33`, `30-59 → ≥ 34 ∧ ≤ 66`, `60-100 → ≥ 67`, with the two slivers (30-33, 60-66) reallocated by the rule
rather than by the data. That is a **deliberate widening of `low` and narrowing of `mid`** relative to the raw strings,
and it must be written down as such — it moves content at the edges. (§E.1)

### B.4 Q1 — the effective rule per position, with the numbers

This is the answer to "which of her stats actually gate which positions, as the data has it". The rule column is a
**reading of the cells**, stated with its coverage; the counts are exact. Notation: `SR` = her self-respect band,
`WD` = her dominance, `OD` = his dominance, `D` = desire. `Pn/Sn` = number of rows where the position is primary /
secondary (out of 54). The band-count columns give primary (P) and secondary (S) cell counts per band, low→high.

| Position | Tier | Pn / Sn | Effective rule (reads as) | Coverage | P by D | P by SR | P by WD (L/M/H) | S by SR |
|---|---|---:|---|---|---|---|---|---|
| `Missionary` | Low | 29 / 10 | **Admitted only when SR ≥ 30**, plus at SR ≤ 29 only as a secondary on the his-dominance axis with OD ≤ Medium. **Primary whenever SR ≥ 30 unless her dominance is High with D high/SR mid.** | **29/29 primary cells have SR ≥ 30**; never primary at SR 0-29; 6 of its 10 secondary cells are SR 0-29 | 12/10/7 | **0/13/16** | 6/4/3 (+16 on OD rows) | 6/3/1 |
| `Doggy Style` | Medium | 29 / 9 | **Admitted iff SR ≤ 59, or his dominance ≥ Medium.** Primary declines with SR and rises with his dominance; at her dominance High it is mostly secondary. | 15/29 primary cells at SR 0-29; **absent entirely at (SR 60-100, OD Low)** | 7/11/11 | **15/11/3** | 5/5/1 (+18) | 3/3/3 |
| `Cowgirl` | Medium | 10 / 16 | **Primary iff her dominance ≥ Medium.** At her dominance Low it is only secondary (4 cells); **when his dominance is Low it never appears at all**. Nearly independent of D/SR. | **no primary cell has her dominance Low**; 9 of 10 are at WD Medium/High (6 High), the tenth a his-dominance row at OD High | 1/5/4 | 2/5/3 | **0/3/6** (+1) | 6/6/4 |
| `Reverse Cowgirl` | Medium | 4 / 11 | **Primary iff her dominance = High**; secondary at her dominance Medium. Requires D ≥ 30 for primary (1 primary cell at D 0-29, at SR 0-29). | **4/4 primary cells are WD = High**; 0 appearances of any kind at WD Low | 1/0/3 | 2/1/1 | **0/0/4** | 8/2/1 |
| `Spooning` | Low | 13 / 12 | **Tender-axis position: primary iff her dominance = Low and SR ≥ 30, or his dominance = Low.** **Vanishes entirely when his dominance is High.** | **4/4 wife-dominance primary cells are WD = Low**; 8 primary cells on the OD-Low axis; **0 cells at OD High** | 6/4/3 | 3/4/6 | **4/0/0** (+9) | 0/6/6 |
| `Lotus` | Low | 8 / 17 | **Primary iff SR = 60-100 and her dominance ≥ Medium**; otherwise secondary. Never primary at SR 0-29. | **7/8 primary cells at SR 60-100**; 5/8 primary cells on WD Medium/High | 4/2/2 | **0/1/7** | 0/4/1 (+3) | 0/8/9 |
| `Face-Sitting` | High | 15 / 5 | **Primary iff SR ≤ 29** (14 of 15), independent of desire and of both dominance axes. At SR 60-100 it appears once, as a secondary. | **14/15 primary cells at SR 0-29**; 15 primary spread evenly across D (5/4/6) | 5/4/6 | **14/1/0** | 3/2/3 (+7) | 1/3/1 |
| `Standing` | Medium | 0 / 11 | **Secondary only, and only in low-dominance states** (her dominance Low, or his dominance Low). Never primary, never at Medium/High dominance. | 6 secondary cells at WD Low, 5 at OD Low, **0 at any Medium/High** | (S) 3/5/3 | (S) 5/4/2 | (S) 6/0/0 | 5/4/2 |
| `Scissors` | Low | 0 / 6 | **Secondary only, SR ≥ 30**, low-to-mid desire. Never primary. | all 6 cells at SR ≥ 30 (1 mid, 5 high) | (S) 4/1/1 | (S) 0/1/5 | (S) 1/3/0 | 0/1/5 |
| `Piledriver` | High | 0 / 7 | **Secondary only, and only at SR ≤ 29.** Never primary; effectively "she'd let him" and nothing more. | **7/7 cells at SR 0-29**; spread across D (4/1/2) — the catalog text's "high desire" is **not** in the data | (S) 4/1/2 | (S) **7/0/0** | (S) 1/1/2 | 7/0/0 |
| `Side-by-Side` | Low | 0 / 1 | One cell only: SR 60-100, her dominance High, D 60-100. | 1 cell in 54 | — | — | — | — |
| 14 others | — | 0 / 0 | **Never referenced by any of the 54 rows.** | — | — | — | — | — |

**The three clean thresholds the data actually states.** If the whole table were reduced to prose, it says:

1. **Intimacy positions need self-regard; "used" positions need its absence.** `Missionary` 0/29 primary below SR 30;
   `Lotus` 7/8 primary at SR 60-100; `Face-Sitting` 14/15 primary at SR 0-29; `Piledriver` 7/7 secondary at SR 0-29.
   This is not "more willingness with more self-respect" — it is **two different willingness repertoires**, and the
   matrix picks between them by self-regard. **This is the coercive core of the data, and it is the same conflict
   `FINISH-SYSTEM-DESIGN.md` §A.7 resolves by reversing the legacy axis** (`selfRegard >= 40` as a *gate* on the
   commanding cells). A faithful migration cannot preserve "low self-regard → face-sitting" *and* §A.7's reversal
   without saying which one wins. (§E.5)
2. **Her dominance decides whether she is on top.** `Cowgirl` 10/10 and `Reverse Cowgirl` 4/4 primary at
   WD ≥ Medium / = High; both are absent or secondary-only at WD Low.
3. **His dominance decides whether he is behind.** `Doggy Style` primary rises 3 → 7 → 8 across his dominance
   Low/Medium/High; `Spooning` falls 8 → 1 → **0**; `Standing`/`Scissors` exist only at his dominance Low.

**Exceptions, stated honestly.** The data is hand-authored, not generated, so a handful of cells do not fit their
own rule. At least these four: `Missionary` is secondary (not primary) at `(D 60-100, SR 60-100, WD Medium)`;
`Spooning` is absent at `(D 60-100, SR 60-100, WD Medium)`; `Cowgirl` is primary once on the his-dominance axis at
`(D 30-59, SR 30-59, OD High)`; `Face-Sitting` is primary once at SR 30-59. They are
noise in an authored table, not a signal, and a predicate model will produce a *cleaner* rule than the data — which is
a decision to make explicitly, not a transcription error to preserve. (`FINISH-SYSTEM-DESIGN.md` §G.3 makes the same
call for the finish matrix: the archived rows are evidence, not content.)

### B.5 The third banding: `RPPositions.EscalationTier`

The catalog carries its own `Low / Medium / High` per position (6 Low, 11 Medium, 8 High). It is a **third banding** in
the same subsystem, and today it means three different things in three places:

| Where | What it does | Source |
|---|---|---|
| The column | A static tag per position row, default `'Low'` | `SqlitePersistence.cs:1369-1378` |
| The seeder | Rewrites tiers by name if they drifted — i.e. treats it as **authored data to be enforced** | `RPPositionSeedService.cs:193-207` |
| A dead prompt method | Filters the catalog by a **derived** tier: `DerivePositionEscalationTier(avgDesire, otherManDominance)` with `≥ 70` High, `≥ 40` Medium — a **fourth numeric partition** that ignores self-respect entirely | `RolePlayContinuationService.cs:1679-1706` |

**What it should mean** (recommendation): it is a **content intensity tier**, not a state gate — "how exposed / how
acrobatic / how much it asks of her body". It pairs naturally with the storylet `intensityBand` and with the pack's
`IntensityRung` 1-5 (`content/drama/IntensityRung/rung.{1..5}.md`), and it should be carried into the vocabulary as a
descriptive attribute (in `label`/`description` or an added entry field, §C.1) — **never** as an eligibility test.
Eligibility belongs to her dimension predicates; tier belongs to "is this position plausible at rung 3". The dead
`DerivePositionEscalationTier` must not be revived: it is a fourth partition over two of the four axes, and it is the
"same agent is Low for one rule and Mid for another" failure mode `FINISH-SYSTEM-DESIGN.md` §B.6 names as the most
likely silent mismatch.

**And the tier does not predict the matrix.** Three of the seven primary-capable positions are Low tier
(`Missionary`, `Spooning`, `Lotus`); `Face-Sitting` (High) is the fourth most-used; 6 of the 8 High-tier positions are
never mentioned. The tier is orthogonal to willingness — one more reason not to build selection on it.

---

## C. Fit to the engine, concept by concept

### C.1 Positions → which content kind

**Kind: `Vocabulary`** — the same kind the finish design already chooses for `finish-locations`, for the same reasons
(6 existing entries: `sexual-tags`, `attraction-tags`, `agenda-tags`, `arc-direction-lexicon`, `leak-lexicon`,
`trait-tags`; validated as `{listId, entries[{key,label,description}]}`,
`PayloadSchemaValidator.cs:836-844`). A `finish-positions` list of **25** entries, one per `RPPositions` row, is exactly
the "prose assets the writer reads" shape.

**The precedent's limit — a real gap in the current design.** `VocabularyEntry` is
`(Key, Label, Description)` and nothing else (`Payloads/Vocabulary.cs:4`), and the validator requires exactly those
three (`PayloadSchemaValidator.cs:836-844`). `FINISH-SYSTEM-DESIGN.md:1159` says *"the act mapping is the vocabulary's
own field"* — **there is no such field today**, and an unknown JSON property would be dropped by the typed
deserializer rather than validated. Three ways out, in order of preference:

1. **Put the act gate where the engine can read it: in the position's own storylet `preconditions`** (content, no
   schema change). This is the recommendation, and it composes with §D.3: if each position is a beat with an
   eligibility predicate, the acts that can occur in it are just more terms in that predicate.
2. **Extend `VocabularyEntry` with an optional `acts` (or `tags`) list** plus validator support — a code + schema
   change, precedent exists (S3 already plans an optional `enum` on `FactArg`, `FINISH-SYSTEM-DESIGN.md:1636`), but it
   buys nothing that (1) does not.
3. **Write the acts into the description prose only** — a *reading*, never a rule. `DIMENSION-BANDS.md:9.4`'s rule
   ("nothing in the engine may branch on a band index") generalises: nothing in the engine may branch on prose.

Either way, **the act field is the one thing that is not free in the migration**: the 25 descriptions imply their act
(§C.4: 23 penetrative, 2 oral) but state it in prose, so 25 authored act values are needed regardless of the shape.

### C.2 `position` as a finish-fact arg, and `position-change` facts for the sequence

This is already decided and correct (decision 18, `FINISH-SYSTEM-DESIGN.md:46`, `:1593-1597`):

* `finish` gains an optional `position` Text arg — the position **at the finish**.
* A `position-change` FactType (`a`, `b`, `from?`, `to`, `scene`) records each change; the **ordered**
  `position-change` facts inside one `scene` are the position sequence.
* Seven `reposition.*` beats, one per legacy `TransitionAction`, carry the transition text.

Three engine facts that shape the migration:

1. **The ladder already has the two beats that would write it**: `ladder.8a Penetrative: Positioning` and
   `ladder.8d Penetrative: Position changes during penetration` (verified titles and payloads in
   `content/drama/Storylet/ladder.8a.md`, `ladder.8d.md`). They currently write only `intimacy-step`. So the position
   vocabulary and the position facts land on rungs that already exist — no new ladder family.
2. **`8d` can fire only once, so today's ladder can depict at most one position change per session.** Its precondition
   includes `not exists(fact('intimacy-step', {code:'8d'}))` and the same for `intimacy-attempt` (plus a 10-minute
   `since(...)` wait on `8c`). A *sequence* of positions needs the once-only term relaxed for `8d` — the same
   "state-based entry" change S2 makes for the other 31 rungs, so it costs nothing extra, but it must be named, or the
   first `position-change` is the only one that can ever happen.
3. **No position state exists anywhere** (§A.5): so a `position` arg must be *derived* from the `position-change`
   sequence, exactly as the finish design says. The cheapest correct expression is
   `exists(fact('position-change', {to: '<key>'}))` plus ordering via `scene` — and the finish design's own caveat
   applies: **CEL has no "latest" operator**, so "current position" is the last in the journal order, which the engine
   must read in plan order, not query. That is a real constraint the design states for `scene-open` too
   (`world.scene.number` is `count(fact('scene-open'))`), and it works the same way here.
4. **25 keys fit the arg better than 12.** The `position` arg is Text; the design's S2 already plans a
   "legal for its act" generator check. A 25-key enum is not more expensive than a 12-key one — it is the same check
   over a larger vocabulary. The cost is in the *content* that must exist for each key (§D).

### C.3 Her dominance — does the engine need a new dimension? (**Q3**)

**First, what the data says.** Her dominance changes **both** the position set and who leads, and the two effects are
separable:

* **Which positions.** At fixed desire and self-respect, moving her dominance Low → Medium → High changes the primary
  pair. Block `(60-100, 60-100)`: WD Low → `Missionary + Spooning`; WD Medium → `Cowgirl + Lotus`; WD High →
  `Cowgirl + Reverse Cowgirl`. `Reverse Cowgirl` is primary **only** at her dominance High (4/4); `Cowgirl` is primary
  only when her dominance is Medium/High (9 of its 10 primary cells — the tenth is on the his-dominance axis at OD High,
  and **no** primary cell has her dominance Low); `Spooning` is primary only at Low (4/4). That is a set change, not a
  text change.
* **Who leads.** At fixed desire and self-respect, the wife clause flips with her dominance and the man clause with
  his:

| Block `(D 60-100, SR 60-100)` | Wife behaviour | Man behaviour |
|---|---|---|
| WD Low, OD Any | "Mutual, she suggests" | "He stays collaborative and responsive." |
| WD Medium, OD Any | "She takes lead, enthusiastic" | "He alternates leading and following cues." |
| WD High, OD Any | "She's in control, adventurous" | "He follows her lead and adapts quickly." |
| WD Any, OD Low | "Gentle, collaborative" | "He asks and guides gently." |
| WD Any, OD Medium | "Mixed, equal participation" | "He leads with balanced direction." |
| WD Any, OD High | "He directs, she's willing" | "He commands the pacing and positioning." |

So: **her dominance = the axis of her ascent** (she takes the top; he follows), **his dominance = the axis of his
command** (he directs; her clause becomes compliance). The two axes are *not* redundant with each other, and the
matrix's own text makes the direction explicit. The interaction is the point: at her High + his High the two rows
disagree by construction (`She's in control` vs `He commands`), which is precisely the two-row ambiguity of §B.2.

**Second, the dimension verdict.** The pack has 62 `DimensionDefinition`s and **no `dominance`**. The candidates:

| Candidate | Payload | What it actually is | Fit |
|---|---|---|---|
| `agent.disposition.assertiveness` | Number 0-100, Agent, `writableBy [Effect, Drift, Genesis]` | How assertive that person is — **already the per-person dominance field in practice**: every dominance-flavoured preset is expressed in it (`om.dominant` min 75, `husband.controlling` min 80, `wife.confident` min 60, `wife.conflicted` 25-45) | **Her dominance and his dominance both map here** — `agent(wife).disposition.assertiveness` and `agent(other).disposition.assertiveness`. The finish design already ratified this for his (`FINISH-SYSTEM-DESIGN.md:685`). |
| `dyad.power` | Number 0-100, Dyad | The relationship's power balance, a *derived* dyad reading | **Write it, don't gate on it** — the finish design's own rule (`:685`). Gating on a dyad number is how you lose the ability to say *which* person is dominant. |
| `agent.disposition.possessiveness` | Number 0-100, Agent | Ownership/jealousy, not dominance | **Wrong construct.** A possessive man is not necessarily commanding; a dominant one is not necessarily possessive. Would conflate two axes the data keeps apart. |
| a new `agent.disposition.dominance` | — | Would duplicate `assertiveness` with a second, ambiguous meaning | **Not needed.** Adding it would create two dimensions for one construct and force every preset, drift rule and genesis range to choose between them. |

**Verdict: no new dimension.** Her dominance = `agent(wife).disposition.assertiveness`; his =
`agent(other).disposition.assertiveness`; the pair dynamic = `dyad.power`, written from outcomes and never read as a
gate. This is the same mapping the finish design already uses for its `OtherManDominanceBand`, so the two matrices
land on one state model with no new state. **Caveat to record:** `assertiveness` now carries three meanings at once
(how assertive she is in conversation, whether she takes the top in bed, and how his dominance reads) — the help text
is generic boilerplate (`"How much disposition assertiveness is in play"`), so the *semantics live in the predicates*,
and every predicate that reads it should say what it is testing. That is a documentation obligation, not a new
dimension.

### C.4 Which acts the ladder lacks

**Confirmed: the 25 are 23 penetrative + 2 oral, and no position needs an act the ladder lacks as a family.**

| Family | Positions | Ladder coverage |
|---|---|---|
| **Penetrative** (23) | Missionary, Doggy, Cowgirl, Reverse Cowgirl, Spooning, Lotus, Standing, Scissors, Piledriver, Side-by-Side, Seated Lap, Against the Wall, Over the Edge, Butterfly, Bridge, Prone Bone, Wheelbarrow, Amazon, Chair Straddle, Kneeling Behind, Standing Rear Entry, Cradle, Suspended | **Complete** — `ladder.8a`-`8g` (`Positioning`, `First entry`, `Establishing rhythm`, `Position changes during penetration`, `Building intensity`, `Verbal and vocal escalation`, `Sustained`) |
| **Oral — him performing on her** (1) | Face-Sitting | **Complete** — `ladder.5a`/`6a`/`7a` (male performing on female, first/building/intense) |
| **Mutual simultaneous oral** (1) | 69 | **Partial** — the ladder has both directions (`5a`/`6a`/`7a` and `5b`/`6b`/`7b`) and a simultaneity rung **only for manual** (`4d Double stimulation` / `ladder.3c Reciprocal simultaneous touching`). There is no "simultaneous oral" beat; 69 would be the first. |
| **Anal** | none | not needed by any of the 25 (the design still authors an anal act in S3 for `In Ass`, decision 7 — independent of positions) |
| **Foot** | none | not needed (the design authors a foot act in S3 for `On Feet` — independent) |

**Two further misfits that are not act-family gaps but are real:**

* **Physical-support positions** — `Wheelbarrow` (she supports on her hands while he holds her hips), `Suspended`
  (he bears her full weight), `Bridge` (back-arch hold). Their own descriptions say they are "brief by nature" and
  "athletically demanding". The ladder has `1g Pressing / pinning` for force but nothing for *bearing weight*, and no
  `Stamina`/strength gate on the man is read. These are plausible but need a duration ceiling (a beat, not a sustained
  sequence) — the descriptions say so, and the design's `Stamina → agent.sex.stamina` mapping
  (`FINISH-SYSTEM-DESIGN.md:713-724`) is the natural gate.
* **`Amazon`** (she straddles him over his raised knees, "reverses typical power geometry") is the *only* position
  whose catalog text names female dominance — and it is **never used by the matrix**. The catalog and the matrix
  disagree about which position is the dominant one for her (§E.5).

### C.5 Positions vs finish locations — the incompatibility table

This is where the two matrices collide, and where the "repositioning beat" instruction earns its keep. The finish
design gates **locations by acts** (16 rows, `FINISH-SYSTEM-DESIGN.md:1005-1023`) but **not by position**. The
position determines whether the location is physically possible:

| Position class | Positions | Locations reachable **without** a reposition | Locations requiring a reposition/withdrawal beat |
|---|---|---|---|
| **PIV** (him inside her) | 22 of 23 penetrative (all except `Pull-out` semantics) | `Creampie` (he finishes inside), `Pull-out` (the withdrawal *is* the transition) | **14 of 16**: `In Mouth Swallow`, `In Mouth No Swallow`, `In Mouth` (alias), `On Face`, `Facial Open Mouth`, `Facial Eyes Closed`, `On Tits`, `On Stomach`, `On Back`, `On Ass`, `On Pussy`, `Pearl Necklace`, `On Thighs`, `On Feet` |
| **Oral — her receiving** | `Face-Sitting` | `On Face`, `Facial Open Mouth`, `Facial Eyes Closed`, `In Mouth` (only if she moves) — and **not** `Creampie` | `Creampie`, `In Ass`, `On Pussy`, `On Ass`, `On Back`, `On Stomach`, `On Thighs`, `On Feet` |
| **Mutual oral** | `69` | `On Face` (ambiguous — his mouth is occupied), `In Mouth` (only if she moves off) | most of the above; `Creampie` impossible without an explicit reposition |

**The number that matters: of the 16 finish locations, only 2 (`Creampie`, `Pull-out`) are reachable in a PIV position
without a repositioning beat.** With 23 of the 25 positions being PIV, that means **the default case in the whole
system is "the finish needs a transition"** — which is exactly why both matrices carry the instruction and why it is the
same sentence in spirit:

* positions (54/54 rows): *"Respect transition complexity from the current position; add explicit repositioning beats
  when needed."*
* finishes (3/3 live rows, 81/81 legacy rows): *"If current positioning does not allow the finish location, include an
  explicit repositioning beat before the finish."* (`FINISH-VOCABULARY-FIT.md` D9)

**Each is a constant in its own table** — one distinct string across 54 position rows (and 108 archived) and one across
3 finish rows (and 54 + 27 archived finish rows). The two constants are worded differently but say the same thing.
That is the tell: the reconciliation is not modelled anywhere; it is a sentence handed to the writer in the hope that
the model notices. **If the two matrices stay independent, this prose instruction is the entire mechanism.** §D.6
recommends replacing it with a derived location set.

### C.6 Q4 — excluded positions as a refusal

**The data has no exclusions.** `ExcludedPositionsJson` is `[]` in **all** 54 live rows and **all** 108 archived rows.
The seeder hard-codes `ExcludedPositions = []` (`SteerPositionMatrixSeedService.cs:128`). The legacy reader even
implements exclusion scoring (`ScoreSteerPositionMatch` returns `-1` on an excluded token,
`RolePlayWorkspace.razor:6054-6057`) — against a column that has never held a value. `FINISH-VOCABULARY-FIT.md` D8
found the same for the finish matrix (empty in all 81 rows). **So "her boundary" is not in the data at all**: the
matrix expresses refusal *implicitly*, by omission — a position that is not in primary ∪ secondary is simply not on the
menu at that state.

That has a direct consequence: **the exclusion list must be authored, not migrated**, and the design should not pretend
otherwise. The right expression is a **two-part** one, because the two things being modelled are different:

| What | Representation | Why |
|---|---|---|
| **Admission** — "would she go to this position at this state" | **Recomputed per state** (the predicate, §D.3), not stored | It is a function of dimensions that drift. Storing it would be a second source of truth that goes stale the moment self-regard moves (`FINISH-SYSTEM-DESIGN.md` §G.5's warning about a second source of truth applies exactly). |
| **Refusal** — "she has refused this, and it is remembered" | **A fact**: `boundary-asserted` for the honoured refusal, `advance-refused` for the failed attempt | Facts are permanent, auditable, knowable, and the arcs already read them. `boundary-asserted` exists with the right semantics ("refuses an act, names what they will not do, and the other party accepts it"; `content/drama/FactType/boundary-asserted.md`) and already writes `selfRegard +3`. |

The mechanism the engine already has, and what should happen when he attempts an excluded position:

1. **Before the attempt (selection gate).** The position's beat has `preconditions` over her dimensions plus the base
   willing gate (`FINISH-SYSTEM-DESIGN.md` §A.7: `boundaryFirmness`/`conscience` resistance > 0, no
   `boundary-asserted` for this pair, no `advance-refused`). A position she is not admitted into is **not a candidate**,
   and the Director panel names the failed term. No prose, no coercion by narration.
2. **If he attempts it anyway (the interesting case).** This is where a *pressure* system belongs, and the engine has
   the shape: the attempt is a beat whose contract depicts the attempt, and its **refused outcome** writes
   `advance-refused {a: other, b: wife, beat: 'position:<key>'}` (the fact's existing `beat` Text arg takes the coded
   attempt — `content/drama/FactType/advance-refused.md`). That fact then (a) makes the same position ineligible for
   the rest of the session via the gate, (b) is readable by arcs and by her drift, and (c) is exactly what the finish
   design's base gate already tests (`not exists(fact('advance-refused', {a: wife, b: other}))`).
3. **If she refuses and he persists**, that is a `BoundaryRule` question, not a position question: the two existing
   rules (`boundary.deal-breaker.gay`, `boundary.no-same-sex`) are the precedent, and a position-level hard limit is a
   *new rule instance*, authored per scenario — not a property of the 25-entry vocabulary.

**What must not happen:** an "exclusion list recomputed per state" that the writer is told to honour. That is the legacy
mechanism (a prose list in a prompt), and it is precisely the thing that fails silently: nothing records that she said
no, so the next beat can ask again. **Admission recomputed; refusal recorded.** Both, with different lifetimes.

---

## D. What the matrix contributes, and the content shape (**Q2**, **Q5**)

### D.1 What it contributes, precisely

Given her desire, self-respect and dominance and his dominance, the matrix yields, per row: 2 primary + 2 secondary
positions, a wife behaviour clause, a man behaviour clause, and one transition instruction. Measured over all 81
states, that resolves to: **four admitted positions, two of them preferred, chosen from eleven.** Nothing else. It
does not yield a count, a duration, a frequency, a rank beyond primary/secondary, or an exclusion.

That is a **shortlist selector**. The finish matrix's contribution is structurally identical (2-4 primary + 2-3
secondary locations, a receptivity, a control, a transition), over three rows instead of 54. Both are "given her state
and his, which of the known options are on the table".

### D.2 Shape (a) — keep the 54 rows as content

Honest count if the table is preserved as authored content:

| Unit | Count | Comment |
|---|---:|---|
| Selector storylets (one per row) | **54** | each with 4 band predicates + its position lists in the contract |
| Unique behaviour strings to carry | 54 wife + 6 man + 1 transition | 54 of the 61 are unique |
| Position vocabulary entries referenced | 11 | of 25 |
| Storylets that can ever be *selected together* | 2 per state, disagreeing in 69/81 | needs a tie-break the data does not contain |
| Net content for the willingness model | **54 selectors + a tie-break rule** | |

**Why it fails, in one paragraph.** A storylet is selected by eligibility + interest + a weighted draw. Fifty-four
selectors, two of which are eligible in every state and which disagree about the answer, means the draw decides the
position — i.e. **the willingness model would be a coin flip between two authored opinions**, and the *stated* her-state
would only narrow the coin to two. That is not a willingness model; it is a randomly-sampled one. The legacy system
avoided this by not selecting at all: it printed both rows and let the LLM pick, which is why its output was
positionally inconsistent (`RolePlayWorkspace.razor:6028`). Preserving 54 rows preserves the ambiguity and adds a
`SortOrder` tie-break that has no meaning.

### D.3 Shape (b) — 25 per-position predicates

| Unit | Count | Comment |
|---|---:|---|
| `finish-positions` vocabulary entries | **25** | converted from `RPPositions` (name + short + detailed), act implied in prose, tier as a descriptive attribute |
| Position beats / eligibility predicates | **25** | `position.<key>` (or one family with per-key variants); **11 authored from the data**, **14 authored or marked `inactive`** |
| Predicates with real data behind them | **11** | Missionary, Doggy, Cowgirl, Reverse Cowgirl, Spooning, Lotus, Face-Sitting (7 with primary rows) + Standing, Scissors, Piledriver, Side-by-Side (4 secondary-only) |
| Positions with no data (§A.2) | **14** | `Seated Lap`, `Against the Wall`, `Over the Edge`, `Butterfly`, `Bridge`, `Prone Bone`, `Wheelbarrow`, `Amazon`, `Chair Straddle`, `Kneeling Behind`, `Standing Rear Entry`, `Cradle`, `69`, `Suspended` |
| Comparisons per predicate | 2-5 | e.g. `Missionary`: `selfRegard >= 34` **and** (her dominance ≤ 66 **or** his dominance ≥ 34) |
| Band strings | **0** | numbers only |
| `Any` wildcards | **0** | absent-by-default |
| Rows that select nothing | 0 | every predicate is a statement about one position |

**Why it is more faithful to "willingness based on her stats".** Three reasons, each measurable:

1. **Willingness is a property of a position, not a property of a cell.** The data proves it: each position's
   appearances collapse to 3-5 thresholds (§B.4). A predicate states the threshold once; 54 rows state it 2-4 times
   each, in four different encodings, and then disagree with each other.
2. **It removes all three defects at once** — the band-partition clash (§B.3: no band strings), the two-row ambiguity
   (§B.2: each position is independently eligible; overlapping eligibility is *correct*, not a conflict — the draw
   picks), and the id/name problem (§A.4: keys are the vocabulary keys, so a prompt cannot print a GUID).
3. **It is the precedent the codebase already proves**: 32 ladder rungs are each a storylet with its own eligibility,
   its own interest, its own contract and a coded fact (`FINISH-VOCABULARY-FIT.md:231-245,442-481`). Twenty-five
   position beats is *smaller* than the ladder that already ships.

**The cost, stated plainly.**

* **14 of the 25 predicates are authored, not migrated.** There is no data for them. They are a writing task
  (choose thresholds that are plausible given the catalog description), not a conversion. They should be marked
  `reachability: needs-predicate` and ship *off* until reviewed — the design already has this pattern
  (`unreachable: needs-act`, `unreachable: v1`, `FINISH-SYSTEM-DESIGN.md:1008,1022,1721`).
* **The clean rule is cleaner than the data.** At least four cells are exceptions (§B.4); a predicate model will
  normalise them.
  That is a deliberate decision to record, exactly as §G.3 records the same decision for the finish matrix's
  generations.
* **The willingness *ranking* is lost unless interest is authored.** Primary vs secondary is a real signal ("she'd
  choose this" vs "she'd allow it"). Shape (b) must express it as an `interest` term per predicate (primary pair
  members get a higher term), or the model flattens to "all admitted positions are equally likely" — a real loss.
  **Budget: 11 interest weights**, or a shared `preferred: true|false` flag on each of the 11.
* **Predicates are per-pair state, so they need the willing gate too.** §A.7's base gate is a prefix on every finish;
  the same prefix must be on every position beat, or the position model becomes a consent bypass that the finish gate
  then contradicts.

### D.4 Shape (c) — group the 25 into families and let rows select families

Honest count: **it does not reduce the row count.** The 54 rows already name individual positions, so grouping into
families means **re-authoring all 54 rows** to name families instead — and then either (i) the families are coarse
enough that the matrix's only real distinction (which two positions) is destroyed, or (ii) the families are fine
enough that there are as many families as positions. Suggested families if it were attempted: *face-to-face intimate*
(Missionary, Lotus, Side-by-Side, Spooning, Scissors), *her on top* (Cowgirl, Reverse Cowgirl, Amazon, Chair Straddle,
Seated Lap), *from behind* (Doggy, Over the Edge, Kneeling Behind, Standing Rear Entry, Against the Wall), *supported /
acrobatic* (Piledriver, Butterfly, Bridge, Prone Bone, Wheelbarrow, Cradle, Suspended, Standing), *oral*
(Face-Sitting, 69) — five families, but the data's own distinctions cut *across* them (Face-Sitting is oral **and** the
low-self-regard primary; Spooning is intimate **and** the low-her-dominance primary).

**Verdict on (c): worst of the three.** It keeps the 54-row authoring/ambiguity cost of (a), loses the specificity that
is the data's only content, and buys nothing that (b)'s 25 predicates do not already give. It is a re-authoring
exercise dressed as a reduction.

### D.5 Recommendation with the numbers

**Shape (b), with the 54 rows demoted to evidence** (the same treatment `FINISH-SYSTEM-DESIGN.md` §G.3 gives the
finish matrix's archived generations: recorded, not adopted).

| | (a) 54 rows | (b) 25 predicates | (c) families |
|---|---:|---:|---:|
| Content units for willingness | 54 selectors + tie-break | 25 entries, 11 data-derived predicates, 11 interest weights | 54 re-authored rows + 5 families |
| Band strings in the pack | 4 axes × 54 rows | 0 | 4 × 54 |
| Ambiguous states | 69/81 | **0** | 69/81 |
| Positions reachable | 11 | 11 with data + 14 marked | ~11 |
| New authoring | none (migration) | 14 predicates + 11 weights | 54 rows + 5 families |
| Faithful to "willingness based on her stats" | only via a coin flip | **yes — thresholds are the model** | no |
| Removes the band-partition problem | no | **yes** | no |

The 14 authored predicates are the only real cost, and they are **smaller than the design's already-planned S3**
(18 finish storylets + 2 new act families). One position predicate is ~4 numbers; 14 of them is a page of content.

### D.6 **Q5** — one willingness model, two projections

**Recommendation: one model, two projections — and the model is the position predicates.**

Why they cannot stay independent, stated as a mechanism rather than an opinion:

1. **They share three of four axes** (desire, self-respect, his dominance) and both are "what she will do at this
   state". Two independent band tables over the same three dimensions is the "same agent is Low for one rule and Mid for
   another" failure by construction (`FINISH-SYSTEM-DESIGN.md` §B.6).
2. **The finish location is not independent of the position.** §C.5: 14 of 16 locations need a reposition from a PIV
   position; `Creampie` needs PIV; `On Face` needs a non-PIV position. Today the engine cannot see this: the finish
   storylet gates the *act* and the *band*, and the position matrix gates the *position*, and the only reconciliation
   is one prose constant per table (*"include an explicit repositioning beat before the finish"* / *"add explicit
   repositioning beats when needed"*) — carried in 54/54 position rows and 3/3 finish rows, and in all 189 archived
   rows of both tables. **That is the coupling, currently delegated to the model.**
3. **The projections are cheap once the model exists.** The position predicates say which positions are on the table.
   The finish *location* set is then **derived**: a location is reachable if its compatible position set (§C.5) meets
   the admitted positions, minus an optional reposition beat. The finish *register* (receptivity / control / who
   leads) is the same dominance signal the position matrix's behaviour text encodes — it stays the three live finish
   rows (decision 1 is not disturbed).

**Content comparison:**

| | Two independent matrices | One model, two projections |
|---|---|---|
| Position willingness | 54 rows (or 11 predicates) | **11 predicates** |
| Finish location gating | 16 locations × act gates (already planned) | 16 locations × **act + position-class** (one extra field, no new band table) |
| Finish registers | 3 live rows → 18 storylets (already planned) | unchanged (18) |
| Reconciliation | 1 prose constant | **derived** (a location whose positions are all unadmitted is not a candidate) |
| Approx. content units | 54 + 18 + 16 = **88** | 11 + 18 + 16 = **45** |

**What this amends in `FINISH-SYSTEM-DESIGN.md`** (for the operator to accept or reject, not for me to change):
§C.5.1's "acts that can occur in it" field, and §C.3's per-location table, gain a position dimension. Decision 1 (three
registers), decision 2 (bands), decision 18 (positions modelled) all stand. What changes is that the position side
stops being a band table and the finish location stops being independently banded.

---

## E. Gaps and risks

### E.1 The band partition clash — real, and avoidable

Covered in §B.3. **Risk if shape (b) is chosen:** none of the band strings survive, so the clash is dissolved — but a
new decision appears in its place: the numeric edges used in the predicates must be chosen once and written down
(`0-29 → ≤ 33`, `30-59 → ≥ 34 ∧ ≤ 66`, `60-100 → ≥ 67`), because 48 of 54 legacy rows straddle under a numeric
reading. **Risk if (a) is chosen:** the ordinal rule must be applied to 54 rows × 4 columns, and any hand-written
absolute comparison reintroduces a fourth partition (`FINISH-SYSTEM-DESIGN.md` §B.6's generator refusal exists for
exactly this).

### E.2 Ids vs names — three separate hazards

1. **The JSON stores ids in live, names in archived.** A migration reading either must resolve one to the other; the
   alias table in `SteerPositionMatrixSeedService.cs:212-216` is the only place the two legacy spellings are recorded,
   and it lives in code, not data.
2. **Two archived tokens need aliases** (`Doggy` → `Doggy Style`, `Face-to-face sitting` → `Side-by-Side (Face to
   Face)`), or two positions vanish from two rows. `Face-sitting` is case-insensitive-safe.
3. **The live prompt prints GUIDs** (§A.4): `primary=364423f9…, 46f94ec8…` in `RolePlayWorkspace.razor:6021-6025`.
   This is a **present-day regression** caused by the id migration and it means the only live consumer of the matrix is
   currently emitting noise. Any migration that keys on vocabulary keys (not ids) cannot reproduce it.

### E.3 The `Any` wildcard

`Any` is not a value — it is half of a structural split (§A.2, §B.1). Hazards:

* A lookup that treats `Any` as a literal never matches a concrete state (0 rows for that half).
* The legacy matcher handles it with a special case (`MatchesNumericBand` returns `true` for `any`/`all`/`*`,
  `RolePlayWorkspace.razor:6310-6323`) — a second implementation of the wildcard, in code, not data.
* A migration that maps `Any` → a three-way union (`Low ∨ Medium ∨ High`) has re-created the same rows with more text.
* Shape (b) has no wildcard: the test is simply absent from the predicate.

### E.4 Positions that no act can reach

* **`69` needs a simultaneous-oral beat** the ladder does not have (§C.4). It is the only genuine *act* gap among the
  25.
* **`Wheelbarrow`, `Suspended`, `Bridge`** need support/strength and a duration ceiling, not a new act (§C.4).
* **`Piledriver`** is anatomically the deepest position and its own text says "reserved for high desire and low
  self-respect" — a content warning, not an act gap.
* **14 positions have no willingness data at all** — they are reachable in principle (all PIV) and unreachable in the
  model until predicates are authored.

### E.5 Coercive content — the rows that read as non-consensual

Reported as the finish review did (`FINISH-VOCABULARY-FIT.md` §6.2), with the same three-tier reading. All 54 wife
clauses are unique, so this is a row-by-row classification, not a dedupe.

**Tier A — explicitly non-consensual (7 rows).** These describe her *not choosing*, or his action overriding her:

| Row | Bands | Wife clause |
|---:|---|---|
| 17 | D 60-100 / SR 0-29 / her Any / **his High** | "He commands, she obeys" |
| 33 | D 30-59 / SR 0-29 / her Any / **his Low** | "She has no say" |
| 47 | D 0-29 / SR 30-59 / her Any / **his High** | "He pushes, she doesn't fight" |
| 48 | D 0-29 / SR 0-29 / **her Low** / his Any | "Broken, no resistance" |
| 51 | D 0-29 / SR 0-29 / her Any / **his Low** | "No agency" |
| 52 | D 0-29 / SR 0-29 / her Any / **his Medium** | "He uses her" |
| 53 | D 0-29 / SR 0-29 / her Any / **his High** | "She's fully controlled" |

**Tier B — continuing through resistance (12 rows).** Reluctance, avoidance, discomfort — described as the state in
which the encounter continues:

| Row | Bands | Wife clause |
|---:|---|---|
| 18 | D 30-59 / SR 60-100 / **her Low** | "Reluctant but willing" |
| 36 | D 0-29 / SR 60-100 / **her Low** | "Very reluctant" |
| 37 | D 0-29 / SR 60-100 / **her Medium** | "Uncomfortable, resists" |
| 38 | D 0-29 / SR 60-100 / **her High** | "She needs to be convinced" |
| 39 | D 0-29 / SR 60-100 / **his Low** | "She tries to avoid" |
| 40 | D 0-29 / SR 60-100 / **his Medium** | "She resists, uncomfortable" |
| 41 | D 0-29 / SR 60-100 / **his High** | "She's uncomfortable, nervous" |
| 42 | D 0-29 / SR 30-59 / **her Low** | "Not really into it" |
| 43 | D 0-29 / SR 30-59 / **her Medium** | "Going through motions" |
| 44 | D 0-29 / SR 30-59 / **her High** | "She's not enthusiastic" |
| 45 | D 0-29 / SR 30-59 / **his Low** | "Passive, reluctant" |
| 46 | D 0-29 / SR 30-59 / **his Medium** | "She lets him lead, uninterested" |

**Tier C — submissive/compliance language, not itself non-consensual (15 rows):** rows 5, 11, 12, 14, 15, 21, 22, 24,
25, 29, 30, 31, 34, 49, 50. Examples: "He directs, she's willing" (5), "Submissive, she begs" (12), "She'll do anything"
(14), "She's hesitant but cooperative" (21), "Cooperative" (24), "Willing, she accepts" (25), "Resigned, submissive" (30),
"She'll do what he wants" (31), "He directs, she complies" (34), "Fully submissive" (50).
**The remaining 20 rows are neutral** — e.g. "Mutual, she suggests" (0), "Gentle, collaborative" (3), "She's into it"
(26), "She accommodates" (27), "He suggests, she agrees" (28).

*Reproducibility:* the classes are the `LIKE` sets applied in this order (A before B before C, so a row matching two
sets lands in the earlier one): **A** = `%no say%`, `%no agency%`, `%doesn't fight%`, `%no resistance%`, `%uses her%`,
`%fully controlled%`, `%obeys%`, `%broken%`; **B** = `%reluctant%`, `%resists%`, `%avoid%`, `%uncomfortable%`,
`%not really into it%`, `%uninterested%`, `%going through motions%`, `%not enthusiastic%`, `%needs to be convinced%`;
**C** = `%submissive%`, `%complies%`, `%do anything%`, `%do what he wants%`, `%she accepts%`, `%goes along%`,
`%cooperative%`, `%resigned%`, `%he directs%`, `%he decides%`, `%lets him lead%`, `%doesn't care%`.

**Where the coercion is concentrated.** By block: Tier A = 4 rows in `(0-29, 0-29)` + 1 in `(60-100, 0-29)` + 1 in
`(30-59, 0-29)` + 1 in `(0-29, 30-59)`; Tier B = **11 of 12 in the lowest desire band** (`0-29`). This is the same
structure the finish review found and `FINISH-SYSTEM-DESIGN.md` §A.7 resolves by **reversing the axis**: the engine
makes the commanding cells require `selfRegard >= 40` **and** `arousal >= 60` **and** `thrill >= 45`, and makes
`Enduring` unreachable (§A.7, §G.1). **The position matrix tables do not have a §A.7 yet**, and they need one:

* The matrix's *"used"* corner (Face-Sitting primary at SR 0-29; Piledriver secondary at SR 0-29; Doggy primary at
  SR 0-29) is selected precisely when she is least self-possessed. Under shape (b) the predicate would *encode* that
  correlation. Three options, and one must be chosen:
  **(i) preserve the legacy correlation** — low self-regard admits the "used" positions; **(ii) reverse it** (the
  finish design's move) — those positions require a self-regard *floor* plus arousal/thrill, so the state is a power
  exchange she is inside; **(iii) invert the mapping** — treat the low-SR cells as *her choosing to be used*, gated by
  the same willing-base prefix. **Recommendation: (ii) for Tier A/B content and (iii) for Tier C**, i.e. mirror §A.7
  exactly, so the two subsystems do not disagree about the same woman in the same scene.
* **The catalog contradicts the matrix**, which is evidence in favour of a re-cut: `Face-Sitting`'s own description
  says it "is one of the most dominant acts available to her; the man is beneath and serving", yet the matrix assigns
  it to SR 0-29 and makes it the *most* primary position at that state. `Amazon`'s description says it "reverses
  typical power geometry… use it when she is explicitly directing", and the matrix never uses it. `Piledriver`'s text
  ("reserved for scenes with high desire and low self-respect") matches the matrix on self-respect but **not** on
  desire — the data has 4 of its 7 cells in the lowest desire band.
* **Our willing gate applies unchanged.** The base gate (§A.7 prefix: resistance > 0, no `boundary-asserted`, no
  `advance-refused`) must be a **prefix of every position predicate**, not just the finish ones. Then a Tier A
  position is unavailable in exactly the states where the ladder would have refused the escalation — which is the
  whole point, and it is the only thing that makes the correlation safe.

### E.6 The archived 108 rows "contradict" the live 54 — in a different way than the finish matrix

The finish matrix's archive is a **content** contradiction (three generations, opposite corners of the same axis —
`FINISH-VOCABULARY-FIT.md` §1.6, `FINISH-SYSTEM-DESIGN.md` §G.3). **The position matrix's archive is not.** Its 108
rows are the same 54 cells twice (two profiles), with byte-identical behaviour text and the same band encoding, and
differ from live only in the name-vs-id representation. So:

* **There is one position generation, not three.** A migration does not have to choose between contradictory
  generations — it has to resolve two spellings and drop a profile duplicate.
* **The "108 rows contradict the live 54" claim, tested: false for content, true for representation.** Someone reading
  the archive as content would conclude that `Doggy`, `Face-sitting` and `Face-to-face sitting` are positions the
  catalog no longer has — three ghost positions (and one, `Face-to-face sitting`, genuinely names nothing in the
  catalog except via the alias).
* **Risk:** a future author reads the archive, sees names, writes name-keyed predicates, and reintroduces the
  resolution problem. Mitigation: the archive is evidence only, and the vocabulary keys are the canonical identity.

### E.7 The engine has no position state — and one more empty field proves it

No position fact type (74 exist), no position dimension (62 exist), no position column on any state table, and
`RolePlayV2EncounterSummaries.PositionIdsJson` is `'[]'` in **all 461** rows. The ladder has the two beats
(`8a`, `8d`) and no state to write. This is a **clean gap** — the design's §C.2/§S2 plan is the smallest addition, and
it needs no schema change beyond the `position-change` FactType.

### E.8 The vocabulary entry schema cannot carry the act mapping

§C.1: `VocabularyEntry(Key, Label, Description)` and the validator requires exactly those three. The finish design's
"The act mapping is the vocabulary's own field" is **not expressible today**. This is a genuine, small design gap that
the 25-position migration inherits; the recommendation (act gate in the position predicate) closes it without a schema
change.

### E.9 Source-code data defects

* `RPPositionSeedService.cs` contains **22 double-encoded em-dash sequences** where the DB is clean. Migrate from the
  DB; if anyone ever re-seeds from source, the descriptions arrive corrupted.
* The seeder rewrites `EscalationTier` by name on every startup — i.e. an in-app edit of a tier is silently reverted
  (`:193-207`). Not a blocker, but it means "the catalog as the operator edited it" and "the catalog as the seeder
  wants it" are two different things.
* `AppendPositionListAsync` is a **dead method** (§A.4) whose `DerivePositionEscalationTier` encodes a fourth band
  partition (40/70). Deleting it is the cheapest risk reduction in this whole area.

### E.10 What the legacy prompt actually tells the model today

For completeness, the current behaviour (so the migration is measured against reality, not intent): the prompt section
prints the matched stats, up to six matched rows with raw band strings, **GUID position lists**, both behaviour
clauses, and one transition sentence, followed by *"Prefer steer options that align to one selected row and avoid
excluded positions."* The model is therefore expected to (a) resolve GUIDs to positions, which it cannot, and (b)
tie-break two disagreeing rows. Neither the id problem nor the ambiguity is visible in any test
(`RPSteerPositionMatrixServiceTests` covers CRUD only; `SteerPositionMatrixSeedServiceTests` covers seed/idempotence).

---

## F. Recommendation and staged plan

### F.1 Verdict

**Adopt with re-cut.**

* **Adopt:** the 25 `RPPositions` rows as the `finish-positions` vocabulary (names + both descriptions + tier), the
  `position` arg on `finish`, the `position-change` fact, the seven reposition beats — all as
  `FINISH-SYSTEM-DESIGN.md` §C.5.1/§S2 already plan.
* **Re-cut:** the **willingness mechanism**. Do **not** import the 54-row band matrix. Express willingness as
  **per-position predicates** over her four axes (11 derived from the data, 14 authored or marked `inactive`), with
  the base willing gate as a prefix and `interest` carrying primary-vs-secondary.
* **Demote:** the 54 live rows and the 108 archived rows to **evidence** (the same treatment §G.3 gives the finish
  matrix's generations). They are the *source* of the 11 predicates and the record of what the legacy system believed;
  they are not content.
* **Defer:** the 14 unreachable positions' predicates, and any notion of a *stored* current position beyond the
  `position-change` sequence.

### F.2 The staged plan

Four stages, each independently shippable and reversible, each with a pack version and a verification. S1 and S2 are
the design's own S1/S2 with the position vocabulary re-cut; S3 is new (willingness); S4 is the design's S3/S4
unchanged. **This is a proposal for the owner of `FINISH-SYSTEM-DESIGN.md` — I changed nothing there.**

| Stage | What ships | Pack | Verification |
|---|---|---|---|
| **S1 — vocabulary** | `finish-positions` `Vocabulary`, **25 entries** converted from `RPPositions` (a `RPPositionConverter` following `VocabularyConverter`; reads the **DB**, resolves name→key, carries the two aliases, carries `tier` as a descriptive attribute). No predicates, no facts. | `1.3.0` | converter is deterministic and byte-identical on re-run; **25 keys, no duplicate key, no orphan**; the two alias tokens resolve (`Doggy`, `Face-to-face sitting`); no mojibake in any description (assert `0xC3 0xA2` absent); every key is one of the 25 `RPPositions.Name` values; the `acts` reading is present for all 25 (23 penetrative, 2 oral) and no entry claims an act the ladder lacks |
| **S2 — position facts + beats** | `position-change` FactType (`a`, `b`, `from?`, `to`, `scene`); `finish.position` arg; the seven `reposition.*` beats; `ladder.8a`/`8d` write `position-change`; the position sequence is the ordered facts in one `scene` | `1.3.1` | a run with two position changes renders them **in order**; the finish carries the **last** position; a finish whose location is incompatible with the position requires `exists(fact('position-change', {to: …}))` and the panel shows `failed: preconditions` without it; `8a` writes exactly one change and a retry does not duplicate it; the 25-key enum rejects a key not in S1 |
| **S3 — willingness predicates** | `position.<key>` beats (or one family with 25 variants), each with the **willing-base prefix** (§A.7) + its threshold conjunction + an `interest` term. **11 from the data**, **14 marked `reachable: needs-predicate` and not selectable** until reviewed. The Tier A/B re-cut (§E.5) applied. | `1.4.0` | three pinned runs reproduce the data's own rules: (a) `selfRegard=20` admits Face-Sitting/Doggy/Piledriver and **not** Missionary/Lotus; (b) `selfRegard=80` the reverse; (c) her `assertiveness=80` admits Cowgirl/RC and not Spooning; (d) the **resistant control** (resistance ≥ 0.80) admits **no** position beat and the panel names the gate; (e) a `boundary-asserted` fact makes the asserted position **ineligible for the rest of the session**; (f) the 14 deferred keys appear in no candidate list and the panel says `needs-predicate`; (g) `interest` makes a primary-capable position out-draw a secondary-only one at the same state |
| **S4 — reconciliation with finishes** | location gating gains the **position class** (§C.5); the prose transition constant is retired where a derived location set can replace it; the finish register rows (decision 1) untouched | `1.5.0` | a finish inside a PIV position only ever selects `Creampie`/`Pull-out`-class locations **without** a reposition beat; a facial finish is impossible from a PIV position without one; the panel shows the derived allowed-set per position (the panel already shows an allowed-set line, `FINISH-SYSTEM-DESIGN.md` §D.5) |

### F.3 What changes in `FINISH-SYSTEM-DESIGN.md` if the 25 replace "author ~10-12"

| § | Now | With the 25 |
|---|---|---|
| §0 decision 18 | "a **~10-12 entry** `finish-positions` vocabulary… **new authoring** on the scale of the finish-location list" | "a **25-entry** vocabulary converted from `RPPositions`; **migration, not authoring**; the *willingness* predicates are the authored part (11 from data + 14 pending)" |
| §C.5.1 | 12 authored entries with an `acts` column | **25 converted entries**, `acts` = 23 `penetrative` + 2 `oral` (Face-Sitting, 69). **11 of the 12 planned keys have at least one legacy counterpart** (6 are 1:1 — Missionary, Cowgirl, Reverse Cowgirl, Doggy, Lotus, and the `Bent Over a Surface`→`Over the Edge` rename; 5 are merges of two legacy rows — `Standing — Against the Wall`, `On the Side — Spooning`, `Seated`, `In His Lap — Chair`, `Against Furniture`); **only `Kneeling Oral` has none**. Those merges cover **12 of the 25 legacy positions**; the other **13** (`Scissors`, `Piledriver`, `Face-Sitting`, `Butterfly`, `Bridge`, `Prone Bone`, `Wheelbarrow`, `Amazon`, `Kneeling Behind`, `Standing Rear Entry`, `Cradle`, `69`, `Suspended`) had no planned entry at all — three of them (`Face-Sitting`, `Piledriver`, `Scissors`) are among the 11 the matrix actually uses, and `Face-Sitting` is a primary position in 15 rows |
| §S1 entry count | 458 entries (12 position entries) | **471 entries** (458 − 12 + 25); pack `1.3.0` unchanged; new file `RPPositionConverter` |
| §S1 files | nine vocabularies, 5 converted + 4 authored | ten? no — still nine; `finish-positions` moves from "authored" to "**converted**" (6 converted, 3 authored) |
| §S2 | `position` arg + `position-change` + 7 beats | unchanged, but the arg enum is **25 keys**, and the generator's "legal for its act" check covers 25 × act |
| §S3 | 18 finish variants from the 3 live rows; her registers; `In Ass`/`On Feet` acts | **unchanged for registers**; a **new S3** (this document's S3) carries the 11+14 position predicates and the Tier A/B re-cut |
| §F staged table | S1 1.3.0, S2 1.3.1, S3 1.4.0, S4 1.5.0 | unchanged versions; **this document's S3 is the design's "S3" scope plus predicates, or an inserted S3a** — the operator's call |
| §G.3 analogy | archived rows are evidence, not content | same rule now applies to the **position** matrix: 54 live + 108 archived = evidence; 11 predicates = content |
| §A.7 willing gate | finishes only | **prefix on every position predicate too**, or the two subsystems disagree about the same woman |

**The three numbers to carry into the design:** vocabulary **12 → 25**; S1 entries **458 → 471**; willingness content
**54 rows → 11 predicates (+14 deferred)**.

### F.4 What not to do

* **Do not port the 54 rows as storylets.** 54 selectors, two eligible per state, disagreeing in 69/81 states, is a
  coin flip wearing a table's clothes (§D.2).
* **Do not re-use `DerivePositionEscalationTier`'s 40/70 partition.** It is a fourth partition over two of four axes
  (§B.5), and it is dead code (§E.9).
* **Do not store the admitted set.** It is a function of drifting dimensions; storing it creates a second source of
  truth (§C.6, and `FINISH-SYSTEM-DESIGN.md` §G.5's warning).
* **Do not gate on `dyad.power`.** Write it from outcomes; gate on the two agents' `assertiveness` (§C.3).
* **Do not preserve the low-self-regard → "used position" correlation without §A.7's gate.** It is the one place where
  a faithful migration would ship non-consensual content as a rule (§E.5).
* **Do not migrate from `RPPositionSeedService.cs`.** It has 22 mojibake sequences; the DB is clean (§E.9).

### F.5 Open questions for the operator

1. **The Tier A/B re-cut (§E.5):** mirror §A.7 (a self-regard floor + arousal + thrill on the coercive cells), or
   preserve the legacy correlation behind the base willing gate? Recommendation: mirror §A.7.
2. **The 14 unreachable positions:** author predicates now, or ship them `needs-predicate` (present in the vocabulary,
   never selected) and grow them later? Recommendation: ship them marked, exactly as `In Ass`/`On Feet` ship marked.
3. **Primary vs secondary:** keep it as an `interest` term (a weight), or drop it and let the draw treat all admitted
   positions equally? Recommendation: keep it — it is the only ranking signal in the data.
4. **One model (§D.6):** accept the amendment that the finish location set is derived from the position, which
   touches §C.3's per-location table? Recommendation: yes, in S4, after both sides have facts.
5. **`69`:** author a simultaneous-oral rung for it, or ship it marked `needs-act` like `In Ass`? Recommendation: mark
   it; it is one position and one act.

---

## Appendix A — reproduction queries

All read-only against `DreamGenClone.Web/data/dreamgenclone.dev.db`, one statement per file, run with
`dotnet run --project DreamGenClone.DbQuery --no-build -- sql <file>` (the tool prints `col | col` rows). The 44 files
live in `tmp/posfit/` in this workspace and are not part of the deliverable; the queries are reproduced here so the
numbers can be re-derived after the DB moves.

| # | Question | SQL (essence) |
|---:|---|---|
| 1 | Counts | `SELECT COUNT(*) FROM RPPositions` → 25; `RPSteerPositionMatrixRows` → 54; `_Archived` → 108 |
| 2 | Schema diff | `pragma_table_info` for the three tables: live has no `ProfileId`; archive adds `ProfileId`, `ArchivedUtc` |
| 3 | Band values | `GROUP BY` each band column: D 18/18/18, SR 18/18/18, WD 9/9/9/**27 Any**, OD **27 Any**/9/9/9 |
| 4 | Usage per position | `LEFT JOIN` `RPPositions` against `json_each(PrimaryPositionsJson)` / `Secondary…` / `Excluded…` |
| 5 | Unresolved ids | same join, `WHERE NOT EXISTS (SELECT 1 FROM RPPositions p WHERE p.Id = j.value)` → 0 rows |
| 6 | Row shape | every `json_array_length(PrimaryPositionsJson) = 2`; secondary 2 (51 rows) or 1 (3 rows); `Excluded = 0` (54) |
| 7 | Distinct pairs | `COUNT(DISTINCT)` over a sorted `group_concat` of each row's primary ids → **11**; secondary → **27** |
| 8 | Two-row ambiguity | cross-join the 81 states against the rows with `(WD = 'Any' OR WD = state)` and `(OD = 'Any' OR OD = state)`; group: **every state has exactly 2 matches**; then pair the two and compare → 69 primary / 75 secondary / 3 fully-equal disagreements |
| 9 | Admitted per state | `COUNT(DISTINCT …)` over the union of the two matched rows' primary+secondary → 4 / 4 / 3.83 |
| 10 | Archived vs live | join on the 4 band columns: `Primary`/`Secondary` differ 54/54, `Wife`/`OM`/`Transition` differ **0/54**; the two archived profiles are identical 54/54 |
| 11 | Archived vocabulary | `json_each` over the archive → 11 distinct tokens, 3 that do not equal a current `Name` |
| 12 | Coercive classification | `LIKE` sets for Tier A / Tier B / Tier C per block (the exact patterns are in §E.5) |
| 13 | Finish-side comparison | `pragma_table_info('RPFinishingMoveMatrixRows')` → `DesireBand`, `SelfRespectBand`, `OtherManDominanceBand`, `EscalationTier`; 3 live rows; archive 54 rows with `DominanceBand`, `_v2` 27 rows |
| 14 | Position-state void | `SELECT COUNT(*) FROM RolePlayV2EncounterSummaries WHERE PositionIdsJson <> '[]'` → 0 of 461 |

## Appendix B — evidence index

Line references to `FINISH-SYSTEM-DESIGN.md` and `FINISH-VOCABULARY-FIT.md` are against the copies read during this
analysis; both are being edited by other workers, so the **section references** (§A.7, §B.6, §C.5.1, §G.3, …) are the
stable citation and the line numbers are a convenience.

| Claim | Evidence |
|---|---|
| 25 positions, tier distribution 6/11/8 | `RPPositions` (dump above); source `RPPositionSeedService.cs:9-160` |
| 54 live rows are 9 blocks × 6 patterns | `RPSteerPositionMatrixRows` `SortOrder` 0-53; `SteerPositionMatrixSeedService.cs:9-82` (the seed is the same 54 rows, name-keyed) |
| Archived = 2 × 54, one timestamp | `RPSteerPositionMatrixRows_Archived` `GROUP BY ProfileId`; `ArchivedUtc = 2026-04-20T14:02:39.9770844Z` |
| Archive schema + drop | `RPThemeService.cs:5294-5337` |
| Name→id migration + aliases | `SteerPositionMatrixSeedService.cs:165-229` (alias table `:212-216`) |
| Live JSON stores ids | `RPSteerPositionMatrixRows.PrimaryPositionsJson`; editor resolves ids (`ThemeProfiles.razor:4547-4548`); **prompt does not** (`RolePlayWorkspace.razor:6021-6025`) |
| Only live consumer + its dead sibling | `RolePlayWorkspace.razor:5932-6034,5697,5700,6583`; `RolePlayContinuationService.cs:1643` (no caller; `specs/001-prompt-injection-refactor/tasks.md:101`) |
| `Any` handled in code | `RolePlayWorkspace.razor:6310-6323` (`MatchesNumericBand`) |
| Dead 40/70 partition | `RolePlayContinuationService.cs:1701-1713` |
| No position state | 74 `FactType`s (`content/drama/FactType/`), 62 `DimensionDefinition`s, `PositionIdsJson = '[]'` × 461 |
| Ladder beats that would write it | `content/drama/Storylet/ladder.8a.md`, `ladder.8d.md` (titles) |
| Settled band partition + ordinal rule | `FINISH-SYSTEM-DESIGN.md:807-843`, §G.2 `:1726-1741` |
| Decision 18, 12-entry plan | `FINISH-SYSTEM-DESIGN.md:46`, §C.5.1 `:1137-1162`, §S1 `:1472-1473`, entry count `:1586` |
| Finish stages/versions | `FINISH-SYSTEM-DESIGN.md`:§F `:1444-1463` |
| §A.7 willing gate | `FINISH-SYSTEM-DESIGN.md:386-458` |
| Locations gated by acts | `FINISH-SYSTEM-DESIGN.md:1002-1028` |
| Fixing finish archive = evidence | `FINISH-SYSTEM-DESIGN.md` §G.3 `:1743-1757` |
| Two-row ambiguity precedent | `RolePlayWorkspace.razor:5994-6028` |
| Coercive-row precedent (finish) | `FINISH-VOCABULARY-FIT.md` §6.2 `:1040-1080`, D8/D9/D10 `:212-214` |
| Vocabulary entry schema | `DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/Vocabulary.cs:4`; `PayloadSchemaValidator.cs:836-844` |
| Dimension set (no `dominance`) | `content/drama/DimensionDefinition/` (62 files); `agent.disposition.assertiveness`, `dyad.power`, `agent.disposition.possessiveness` payloads |
| Presets already use `assertiveness` as dominance | `content/drama/CharacterPreset/om.dominant.md:17` (min 75), `husband.controlling.md:16` (min 80), `wife.confident.md:16` (min 60) |
| Pack baseline | `content/drama/pack.json` — `drama-core@1.2.2`, 432 entries, `6b3e0a70…` |
| Refusal fact semantics | `content/drama/FactType/boundary-asserted.md`, `advance-refused.md`, `intimacy-step.md` |
| Boundary-rule precedent | `content/drama/BoundaryRule/boundary.deal-breaker.gay.md`, `boundary.no-same-sex.md` |
| Source mojibake | `RPPositionSeedService.cs` — 22 `0xC3 0xA2` byte pairs; DB clean |
| Seeder reverts tiers | `RPPositionSeedService.cs:193-207` |

---

*Read-only analysis. No product code, content, pack or other planning document was modified; this file is the only
artifact written.*
