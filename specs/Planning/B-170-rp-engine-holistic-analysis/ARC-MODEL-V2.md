# ARC MODEL v2 — situations, content libraries, frames, segments

**Status: PROPOSED, not implemented (2026-12-03).** This is the operator's redesign direction, captured so it is not
lost between sessions. Nothing in the engine reads this yet; the pack still does what §6 describes. Rulings are needed on
§9 before any of it is built.

**Why it exists.** The operator's judgement: *"the arc needs to be redefined and re organised, all the concepts are
there they just don't feel correct."* The diagnosis it came from is in §6: the pack cuts content by **theme**, so the
same concepts are duplicated under different themes, and the sexual content is a closed library that no arc uses.

**SESSION POLICY (operator, 2026-12-03): no migration.** The redesign may break the pack and the engine's session shape
freely. **Existing Drama sessions are not supported after the change and their data does not need to be kept.** Only new
sessions are supported; there is no migration path, no compatibility layer for pinned packs, and no obligation to replay
or repair an old session. Consequences: the pack version may break, old catalog rows and old session rows may be
discarded, and the only acceptance is a **newly created session**. (The old sessions remain evidence for findings — they
are not products to preserve.)

---

## 1. The principle

**An arc is a situation, not a family of beats.** It supplies the frame — who knows what, who is present or excluded,
what the beat means, how the segment opens and closes — and it **never invents a sex act**. The sex is always drawn from
the defined act library. Where the pack has an arc that stages no sex, or invents its own codes, it is violating this.

---

## 2. The four layers

| layer | what it answers | what lives there |
|---|---|---|
| **content library** | what physically happens | sex acts (`act.*`, 120 rows) and exposure acts (`display.*`, 18) |
| **frame** | what it means, who sees | stance (watch/listen/wait/serve/tell/compare/deny/reclaim…), visibility, the clause, the state written (`humiliation`, `excluded`, `displayed`) |
| **segment** | why tonight, how long | approach → act(s) → resolve (aftercare / reclamation / composure), with a budget |
| **connective** | the rest of the night | agenda, world, frame, discovery, transitions — no act, no segment |

Modifiers attach to any of them: **staging** (position + exposure, already data), **register** (how she does it), and the
arc's **stance**.

---

## 3. An arc is a preset over six fields

| field | values |
|---|---|
| **cast** | wife + other / wife + husband + other / wife + two men (never one room) |
| **knowledge** | the four-state coupling in §4 |
| **stance** | participates / watches / waits-listens / is told / serves / concealed / unaware |
| **tension** | being seen / nearly caught / getting away with it / being replaced / permitted / denied |
| **segment** | brief (one encounter) / sustained (the night) / recurring (across nights) |
| **content permissions** | which sex acts, which exposure acts, which finishes are visible to whom |

---

## 4. THE KNOWLEDGE COUPLING — the layer the operator added

This is the centre of the redesign and must not be lost. For the proposition *"she is having sex with another man"*, the
pair's knowledge is a **state**, not a boolean:

| state | he | she | what the scene is about |
|---|---|---|---|
| **unaware** | doesn't know | knows | discovery risk (cheating) |
| **secret** | knows | doesn't know he knows | dramatic irony — her freedom, his private torment |
| **mutual** | knows | knows he knows; both pretend | **the performance** — every ordinary line is a move |
| **open** | knows | knows he knows; acknowledged | what it means (stag: compersion; cuckold: humiliation) |

**The display layer.** Each principal carries what they *show*, separately from what they know. He shows ignorance; she
shows not-noticing that he is showing ignorance. The double performance is the point of `mutual`: the marriage is
maintained by a lie both are telling, and the tension is in **maintenance**, not discovery. The beats that carry it are
the ordinary domestic ones bound to the secret, not humiliation beats.

**What the engine has today** (this is the good news — most primitives exist):

| piece | covers | file |
|---|---|---|
| `hides-knows {a, b}` — *a* knows and conceals it from *b*, with a belief carrying `pretence: "he knows and shows nothing"` | the **pretence** | `content/drama/FactType/hides-knows.md` |
| `knows-she-does-not {a: husband, b: wife}` — he knows, she cannot know he knows | the **secret** state | `content/drama/FactType/knows-she-does-not.md` |
| `encouragement-known` — she knows he knows **and wants it** (written by `humiliate.admit-it`) | the **open** (consented) state | `content/drama/FactType/encouragement-known.md` |
| `accepted` — the acceptance ladder's spoken agreement | the **open** state | `HusbandAcceptance` |
| `HusbandAcceptance` ladder: `knows-shocked → hides-knows / knows-she-does-not / accepted` | the transitions | `Domain/.../Journal/HusbandAcceptance.cs` |

**The gap — the `mutual` state does not exist.** `hides-knows` means *she is kept unaware*; `knows-she-does-not` says
explicitly that she does not know; `accepted` is the *spoken* arrangement. "He knows, she knows he knows, both pretend"
falls between the facts. The engine can only represent it as an ambiguity.

**Two engine caveats that follow:**

1. **Belief is first-order only.** `Belief.Level` is a *strength* band (0–2: suspicion → belief → knowledge), not an order
   of knowledge. "She knows he knows" vs "she suspects he knows" vs "she wonders" would need a second-order belief (his
   knowledge as the proposition). That is a modelling decision, not a content one.
2. **The acceptance ladder ends in one rung where it needs two:** `accepted` (spoken) and `mutual` (unspoken) are
   different states with different drama.

**Proposed representation:** one coupling fact per pair with a `state` argument
(`knowledge-coupling {a: husband, b: wife, state: unaware|secret|mutual|open}`), replacing or wrapping the two
asymmetric facts, plus a per-principal **display** (pretence) value. Whether "she knows" vs "she suspects" is a fact or a
second-order belief is open (§9, DQ-6).

---

## 5. The nine arcs, re-expressed

| arc | knowledge | stance | tension | segment | content |
|---|---|---|---|---|---|
| **Exhibitionism** | — | show, audience | being seen | sustained | exposure + sex acts performed for an audience |
| **Under his nose / cheating** | unaware | concealed | getting away with it | brief or sustained | sex acts + concealment frames |
| **The Affair** | unaware | concealed | not being caught | recurring | sex acts |
| **The Fling** | — | none | the one night | brief | sex acts |
| **Awakening** | — | she initiates | her change | sustained | sex acts she starts |
| **Competition** | unaware / knows | rival watches | not chosen | sustained | sex with one, seen by the other |
| **The Collection** | unaware | juggling | accumulation | recurring | sex with several, never in one room |
| **Stag** | open | participates / watches | permitted | sustained | sex acts + him in the room |
| **Cuckold** | open or secret | excluded / serves | humiliation | sustained | sex acts + visible finish + frames |

**The cheating kink is its own presence.** Its pleasure is the deception: she gets away with it, acts normal right
after, lies. The reader is with **her**, not the husband — which is why it is not cuckold (the reader is with him) and
not exhibition (the reader is with the room). The research on it is thinner than on cuckold (§10), so this arc's
structure is content-led, not research-led.

**Cuckold, defined.** She has sex with another man; he knows; he is made to experience it from the edge — watching,
listening, waiting, serving, being told. The **sex is the object**; the humiliation is his relation to it. The current
pack's cuckold acts are social (compare her nerve, thank her, serve her) and stage no sex — that is the defect.

---

## 6. What the pack does today (the evidence the redesign is aimed at)

| finding | evidence |
|---|---|
| only `act.*` stages a defined sex act | 120/120 act rows; `humiliate` 0/16, `display` 0/18, `theme` 0/29, `stag` 0/7, `facilitate` 0/11, `publicfacade` 0/13 |
| arcs that need sex invent their own codes | `group.*` writes `intimacy-step{code: group-2a}`, `collect` writes `collect-one`, which `ActRungs.CodeOf` cannot read (digit+letter only), so group sex is off-ladder and has no ceiling/register/finish |
| plot beats borrow act codes | `affair.meets-again`, `fling.first-time` write `2b` |
| cuckold is conversation | `3983af0b` steps 24–28: told-blind, admit-it, thank-him, compare, compare.proud; the sex was step 17 and nothing connected them |
| brief is an empty segment | `brief.slip-away` (relocates private) → no act required → `brief.return-composed` requires `present(husband)`, unreachable from the private place (night `0a8b2607` stayed in `brief` for 22 beats) |
| the `mutual` knowledge state is unrepresentable | §4 |
| the act library is dyadic | every act binds wife + other; group/`serve-them` cannot be expressed, hence the invented codes |

---

## 7. The reorganization: cut by layer, not by theme

| current family | moves to |
|---|---|
| `act.*` | content library (sex) |
| `display.*` | content library (exposure); the theme beats around it become frames |
| `group.*` | content library (multi-partner) — **blocked until the library is cast-aware or composes two acts** |
| `humiliate.*` | frames (watch/listen/wait/serve/tell/compare/thank) + the arc's bracket (`admit-it`) |
| `brief.*` | brackets: `slip-away` (approach), `return`/`lie`/`hide-mark` (resolve) |
| `stag.*` | bracket (ask/answer) + frames (watch/join) |
| `affair.*`, `fling.*` | brackets |
| `awaken.*`, `reawaken.*` | brackets + the initiative frame |
| `compete.*`, `collect.*` | frames (rivalry/juggling) + brackets |
| `facade.*`, `publicfacade.*` | frames (cover/display) — **split**: cheating/concealment vs exhibition-under-cover |
| `conceal.*`, `cover.*` | frames (conceal) + connective |
| `frame.*`, `discovery.*` | connective / witness events |
| `theme.*` | retired (ignition only) |

---

## 8. The rules that fall out

1. A content library never references an arc.
2. A frame never stages sex; it sets stance, POV, visibility, the clause and the state.
3. A bracket never stands alone: it opens or closes a segment and binds to the act record (an act happened, a finish
   landed, or the beat says explicitly that nothing did).
4. An arc never mints a sex act; it names which defined act is happening.
5. A connective beat must not imply sex it does not stage.

---

## 9. Open decisions (operator)

| id | question |
|---|---|
| DQ-1 | Is the knowledge coupling one fact with a `state` (unaware/secret/mutual/open), or the existing two facts plus a new `mutual` one? |
| DQ-2 | Does "she knows he knows" need second-order belief (knows / suspects / wonders), or is one coupling state enough for the prose? |
| DQ-3 | Is the stance scene-level (his position for the encounter) or beat-level (it changes on a beat like watch-and-dismiss)? |
| DQ-4 | Who guarantees the segment's middle — the arc's budget (brief = 1–2 acts) or the ladder? |
| DQ-5 | Does `group` become cast-aware acts, or compose two acts and write `group-act` only? |
| DQ-6 | Is `display` a content library (exposure acts) with `show`/`conceal` frames, or a frame over sex acts? |
| DQ-7 | Do the nine arcs stay content presets, or become data an operator can extend? |

---

## 10. External grounding (checked 2026-12-03)

- **The layering is standard theory.** Sexual script theory (Gagnon & Simon) scripts sexuality at three levels — cultural
  scenarios, interpersonal scripts, intrapsychic scripts ([Wikipedia](https://en.wikipedia.org/wiki/Sexual_script_theory)).
  Mapping: arc preset ≈ cultural scenario, segment ≈ interpersonal script, stance/register ≈ intrapsychic script.
- **The segment has real phases, and we omitted two.** BDSM scenes have formal negotiation, play, and aftercare
  ([scene structure](http://ufdcimages.uflib.ufl.edu/NC/F0/00/22/33/00001/Dietrich_G.pdf),
  [aftercare](https://journals.openedition.org/jda/pdf/7971)). Our resolve is narrative; it needs reclamation/aftercare —
  especially for cuckold and stag.
- **Cuckold vs stag is about stance, not acts.** Cuckold = humiliation, denial, wife-led power; stag/vixen = shared power
  and compersion ([Men's Health](https://www.menshealth.com/sex-women/a66017631/hotwife-vs-cuckold/),
  [Mirror](https://www.themirror.com/lifestyle/dating-relationships/im-professional-bull-curious-husbands-389338)). The
  frame vocabulary from the research is richer than ours: humiliation, size comparison, denial, chastity, cleanup,
  reclamation, the bull's dominance ([cuckold therapy](https://www.audible.com.au/podcast/Cuckold-Therapy/episodes/B0G2BFDLXP)).
- **Compersion is measured, and it is an emotion, not a disposition** — there is a scale (COMPERSe) and evidence that CNM
  individuals score higher ([study](https://europepmc.org/article/PPR/PPR648373)). The engine models it as a trait only.
- **The cheating fantasy is documented but thinner.** Infidelity and sexual fantasy are linked
  ([Springer](https://link.springer.com/rwe/10.1007/978-3-031-08956-5_1192-1)); a 23,000-fantasy study has a chapter
  "Cheating: when the intra-marital meets the extramarital" ([catalogue](https://www.ncbi.nlm.nih.gov/nlmcatalog/101656915)).
  The *getting-away-with-it / composure / lie* structure is genre and clinical observation, not a measured construct.
- **Caveat:** "under his nose" is this theme's name, not a standard kink term; the community distinction is cuckold
  (he knows, humiliation) / hotwife/stag (he knows, permission) / cheating (he does not).

---

## 11. What must not be lost

- The **four-state knowledge table** (§4) — the operator's explicit addition, and the reason the current model "doesn't
  feel correct".
- **`mutual` is a state, and its drama is maintenance.** The beats that carry it are ordinary domestic ones bound to the
  secret, not humiliation beats.
- **Arcs never mint sex acts.** `group-2a`, `collect-one` and `affair`'s borrowed `2b` are violations, not content.
- **The sex acts are the content of every arc that ignites.** That is the sentence the whole redesign exists to make true.

---

## 12. FINAL FORM (2026-12-03) — supersedes §3 and §5

The operator chose the cut: **role configuration × knowledge** defines the situation; the scenario owns context; the
presets and sexual presets own the material and permissions; the act library owns the content.

### 12.1 The layers

| layer | owns | examples |
|---|---|---|
| **scenario (world)** | places, cast slots, social frame, timeline, plausibility | Party · Camping · Vacation · Wedding weekend · Work trip · Home alone |
| **situation** | role configuration × knowledge (+ descriptors) | stag · cuckold · cheating · mutual · exhibition · voyeur · fling … |
| **characters** | role presets (personality, body, dispositions) | the wife's assertiveness, the bull's body, the husband's voyeurism |
| **sexual presets** | kinks, limits, preferences = **content permissions** | what each will and will not do |
| **acts** | the physical content | 120 sex acts + exposure acts |

### 12.2 Stances (role configuration — Cut 3)

| role | stances |
|---|---|
| **husband** | participates · watches (consented) · watches (hidden) · excluded (waits / listens / is told) · serves · unaware · pretends |
| **wife** | initiates · conceals · performs · compares · serves/obeys · collects · chooses |
| **other man** | bull (dominant) · lover · fling · rival · friend |
| **second man** | co-participant · competitor · second in the room |

### 12.3 Knowledge (Cut 4)

`unaware` (he doesn't know) · `secret` (he knows, she doesn't know he knows) · `mutual` (both know, both pretend) ·
`open` (both know, acknowledged). Each principal also has a **display** — what they show — separate from what they know.

### 12.4 The situation list (named points in stance × knowledge)

| situation | husband stance | knowledge | the frames it uses | one line |
|---|---|---|---|---|
| **Stag** | participates | open | participate, reclaim | he joins, and wants it |
| **Stag watching** | watches (consented) | open | watch, reclaim | he watches with her blessing |
| **Cuckold** | excluded | open | watch, listen, wait, tell, compare, serve | he is kept at the edge of it |
| **Secret cuckold** | excluded | secret | watch hidden, listen | he knows, she does not know he knows |
| **Mutual pretence** | excluded + pretends | mutual | pretends, ordinary after | both know, both pretend |
| **Voyeur** | watches (hidden) | secret | watch hidden | he watches unseen |
| **Denial / femdom** | serves | open | deny, serve | she controls it and refuses him |
| **Cheating** | unaware | unaware | conceal, compose, lie, near-miss | she gets away with it |
| **Under his nose** | unaware, present | unaware | conceal in proximity | it happens in the same room |
| **Exhibition** | participates | — | show | the room watches |
| **Threesome / group** | participates | open | participate | the second man joins |
| **Swapping** | participates | open | permission, compare | another couple, negotiated |
| **Competition** | unaware or watches | unaware | compare, rival watches | two suitors, she chooses |
| **Collection** | unaware | unaware | collect | several lovers, never together |
| **Awakening** | absent / unaware | — | initiate | her change |
| **Reclamation** | participates | open | reclaim | the couple's own sex after — a resolve phase |

**The list is derived, not authored:** every row is a point in (husband stance × knowledge). A new situation is a new
coherent point, not a new beat family.

**Fling and Affair are not situations (operator, 2026-12-03).** *Fling* is a property of the **third** (a stranger, one
night) and *affair* needs a **lover + a recurring segment**, which the product cannot play without cross-session
continuity. Neither is engine state. A future scenario that casts an old flame, or cross-session continuity, would add
the tuple `third = lover` + `segment = recurring`; the labels would be display only.

### 12.5 How a night is assembled

1. scenario → world, cast slots, plausibility;
2. characters + presets + sexual presets → who fills the slots and what they will do;
3. situation → stance × knowledge (or a named preset);
4. segment → approach → act(s) → resolve, with a budget and the phase;
5. beats → act(library) × staging × register × frame + POV;
6. resolve → aftercare / reclamation / composure / the lie holds.

**The mechanical first step is done:** `ARC-CONTENT-SORT.md` sorts all 425 storylets into the layers — act 120,
exposure 18, bracket 65, frame 60, connective 148, act violations 14 — with the duplicate clusters and the gaps
(multi-partner acts, aftercare, shared frames, the missing cuckold brackets).

### 12.6 What this supersedes

- The nine-theme list in §5 is now a set of **situation presets**, not the taxonomy.
- §3's six fields collapse into: **scenario** (cast, context, plausibility) + **situation** (stance, knowledge) +
  **descriptors** (agreement, power, phase, tension) + **permissions** (sexual presets).
- Everything else in this document (the layers, the rules, the evidence, the external grounding) stands.

### 12.7 The fling / cheating / affair distinction — counts REJECTED (operator, 2026-12-03)

A count rule was proposed (1 = fling, 2–3 = cheating, 4+ = affair) and **the operator rejected it: "no counts."** It must
not be built.

The distinction therefore has to rest on something other than frequency, or not be inferred at all. The candidates that
are not counts:

| ground | fling | cheating | affair |
|---|---|---|---|
| **the third** | a stranger / an opportunity | a stranger, again | a **lover** — the same man she returns to |
| **the wife's stance** | takes the moment | hides the moment | runs a **double life** |
| **who decides** | the operator/player picks the situation preset | ← | ← |

**Resolution (operator: "why do we need to define it anyway?").** We do not — **unless something reads it.** A label is
load-bearing only if a consumer keys on it: selection, a contract, a state effect, or a UI gate. In the current pack the
theme ids are load-bearing (`theme-ignited` gates every focus-act family), and that coupling is exactly what the redesign
removes. Under this model the **tuple is load-bearing** — stance, knowledge, third's role, segment, permissions — and
`fling` / `cheating` / `affair` are **display labels**: the operator picks one for the UI, or the UI shows the tuple.
No engine rule should ever branch on the label.

**Open (DQ-8, low priority):** whether the product sells the three as named packages; if so the names are editorial, not
rules. Nothing in this section is implemented.

---

## 13. RULINGS (operator, 2026-12-03) and SLICE 1 — documentation only

**The three rulings, accepted as recommended:**

| ruling | decision | what it means |
|---|---|---|
| 1 | **1C — derive knowledge, add one `mutual` fact** | the four knowledge states are derived from facts already written (`knows-she-does-not`, `hides-knows`, `encouragement-known`, `accepted`) plus a new `mutual-pretense`; no new state system |
| 2 | **2A — compose the frame onto the act** | one frame row works over every act; the situation adds a clause, a POV rule and a state effect to the drawn act's contract |
| 3 | **3C — scene stance + authored transitions** | the husband's stance is scene state; only a beat whose purpose is the change (sent out, told, discovered) may move it |

**Status: DOCUMENT ONLY.** No code, no pack content, no tests are to be written until the concurrent session's work
(the D-161 commitment pass) is finished and the tree is quiet. This section is the implementation spec for that moment.

### 13.1 Scope of Slice 1

Build the smallest end-to-end proof of the model: **an act beat carries a situation frame.** Not the brackets, not the
segment budget, not the exposure library, not the multi-partner acts.

```
knowledge (derived) + stance (scene state)
        └── selects one frame row ──► composed into the drawn act's contract
                                        ├─ clause
                                        ├─ POV rule
                                        └─ state effect (humiliation / excluded / concealed)
```

### 13.2 Data to add

**a. `SituationKnowledge.Of(facts, husband, wife)` — a pure derivation, one function, one test.** Precedence, highest
first:

| state | derived from (in precedence order) |
|---|---|
| **open** | `accepted` or `encouragement-known` |
| **mutual** | `mutual-pretense {a: husband, b: wife}` |
| **secret** | `knows-she-does-not` or `hides-knows` |
| **unaware** | none of the above |

A contradictory set (e.g. `accepted` + `knows-she-does-not`) resolves by the table order; the test pins each case. No
defaults: the derivation always returns one of the four.

**b. New fact: `mutual-pretense`** (`a` = husband, `b` = wife; no effects; engine-written when both know and both
pretend; the only knowledge fact the derivation needs that does not exist).

**c. New fact: `scene-stance`** (`a` = husband, `b` = wife, `stance` = `participates|watches|excluded|serves|told`,
`scene`). Written when a scene opens with a situation, and only by transition beats afterwards. (If a lighter first cut
is preferred, stance can live in the plan for Slice 1 and become a fact in Slice 2 — but 3C is chosen, so the spec
assumes the fact.)

**d. `act-frames` — one Vocabulary entry** (like `finish-positions`), each row:

```json
{"id": "watch", "clause": "He is in the room and excluded: he watches, his hands are not on her, and he is not spoken to.",
 "pov": "him", "knowledge": ["open"], "stance": ["watches"], "writes": [{"fact": "watched", "args": ["a", "b"]}],
 "appliesTo": ["grinding", "manual", "oral", "penetrative"]}
```

Four rows to author for Slice 1: **watch** (open + watches), **excluded** (open + excluded: waits/listens), **conceal**
(unaware or secret), **tell** (any knowledge, phase after a finish). `appliesTo` is by act family so a frame cannot land
on a warm-up act it does not fit.

### 13.3 Engine changes (files)

| change | where |
|---|---|
| derive the knowledge state | new `Domain/Director/SituationKnowledge.cs` (pure) |
| read the scene stance | new `Domain/Director/SceneStance.cs` (reads `scene-stance` for the open scene) |
| select the frame for the drawn act | new `Domain/Director/FrameSelector.cs` (data from the `act-frames` vocabulary) |
| compose the frame into the contract | `ContractBuilder.Build` — after `PhysicalClause`, add the frame clause; frame POV becomes a contract sentence for now (no rendering change) |
| commit the frame's state | the orchestrator's effect list — the frame's `writes` becomes an effect string like the act's |
| transitions | two authored beats (see 13.4) |

### 13.4 Content to author (Slice 1 only)

- **`act-frames` vocabulary** — the four rows above.
- **Two transition beats** (the smallest proof of 3C):
  - `transition.sent-out` — stance `watches` → `excluded`; the beat is the sending out.
  - `transition.told` — knowledge `secret` or `mutual` → `open`; the beat is the telling (it may reuse
    `humiliate.tell-him` by adding the effect, rather than a new id).
- No change to `humiliate.*`, `brief.*`, `display.*` in Slice 1. The old beats stay as connective/after content.

### 13.5 Acceptance (one night, not a unit test only)

A party session where the same act (`act.grind.bare`, 2e) appears twice:

1. **first**: knowledge `unaware` → frame `conceal` → the contract says she is concealed, the POV is hers, the prose
   does not render Ken in the room;
2. **second**: after `transition.told` → knowledge `open`, stance `watches` → frame `watch` → the same act, the contract
   names Ken watching and excluded, the POV is his, and the prose differs.

Evidence: the plan's contract carries the frame clause; the committed facts carry `scene-stance` and the frame's state;
the two prose passages differ in the way the frame says. One night, two frames, same act.

### 13.6 Out of scope (deliberately)

- brackets/segments (approach → acts → resolve, budgets, the brief middle);
- the exposure library split and the `show`/`conceal` frames for display;
- multi-partner acts (group);
- selection weighting (frames do not change which act is drawn in Slice 1);
- the content re-cut of `humiliate`/`brief`/`display` into frames and brackets (Slice 2+);
- the `mutual` transition beats (the state can be set by a beat in the test; the authored path comes later).

### 13.7 Risks and dependencies

- `ContractBuilder.cs` is already carrying the D-161 session's edits; Slice 1 must land after that work is committed.
- A new fact type and a new vocabulary entry are pack changes: `pack-manifest` + `drama-seed`.
- **No migration (session policy, §0):** existing sessions are unsupported and their data may be discarded; the
  acceptance is a newly created session, and there is no pinned-pack compatibility to keep.
- The derivation and the frame selector are pure and unit-testable; the acceptance is still a night, per the repo rule.

### 13.8 Progress (2026-12-03) — arc core + wardrobe wiring landed

| piece | file | test |
|---|---|---|
| knowledge derivation (1C) | `Domain/Director/SituationKnowledge.cs` | `ArcSliceOneCoreTests` |
| frame catalogue + selection (2A) | `Domain/Director/ActFrames.cs` | `ArcSliceOneCoreTests` |
| recall clause for a telling (§14) | `Domain/Director/EncounterRecall.cs` | `ArcSliceOneCoreTests` |
| frame composition in the contract | `ContractBuilder.Build` (`Knowledge`/`SceneStance` on `ContractRequest`, appended last) | `SceneFrameContentTests` |
| **Decision 1A: the watcher position** | `ContractBuilder.WatcherPosition` — a third, short contract for the husband when the watch frame is active (own words, no touch, no speech, 80–150) | `SceneFrameContentTests.Contract_WhenHeWatches_AddsTheWatcherPosition…` |
| **Decision 2: every rung** | `ActFrames.Select` gates on the act code, not the family — a kiss and a blowjob answer the same visibility question | `ArcSliceOneCoreTests.Frames_AreSelectedByKnowledgeStanceAndRung` |
| **3C first pass: derived stance** | `SituationStance.Of` (knowledge + co-location + whether the beat binds him) | `ArcSliceOneCoreTests.Stance_IsDerivedFromKnowledgeAndPlace` |
| knowledge + stance + watcher wired into the plan | `DramaStepOrchestrator` (`HusbandAgentId`, `SituationKnowledge.Of`, `SituationStance`, `WatcherAgentId`/`WatcherControl`) | — |
| frame state committed | `watched` written with the beat when the watch frame composes | — |
| wardrobe Q5/A3 (the implementor's ruling) | `StagingGarments` + `WardrobeExposure` + the `ActStaging`/`ContractBuilder`/orchestrator plumbing | `ActStagingTests`, `ArcSliceOneCoreTests` |

Evidence: `ArcSliceOneCoreTests` **13/13**, `ActStagingTests` **14/14**, `SceneFrameContentTests` **18/18**,
Director+Prompts **392/392**.

**The model as built:** a frame composes on any rung; the stance is derived (unaware / watches / excluded /
participates); the watch frame renders from the husband's own position and writes `watched`; concealment needs no
stance; the excluded frame is presence/sound only, because he is not in the room.

**Pending (mechanical):** the `mutual-pretense`/`act-staging` fact entries; the `act-frames` vocabulary format; the
`told`/`recalled`/`lie` names; the recall wiring on tell beats; `mutual-pretense`'s authoring beat; the acceptance night.
The warm-up staging table (Option 4) is a separate, optional item — frames do not need it.

### 13.10 Implementation readiness — decisions resolved

| # | item | status |
|---|---|---|
| 1 | **POV/position for the watcher** | **RESOLVED — Decision 1A**: the watch frame appends a watcher position (his own contract, 80–150 words, no touch, no speech); the excluded frame is presence/sound only. |
| 2 | **Frame scope** | **RESOLVED — every rung**: `ActFrames.Select` gates on the act code, not the family; a kiss is as frameable as a blowjob. |
| 3 | **Stance source** | **RESOLVED (first pass) — derived**: `SituationStance.Of(knowledge, inScene, inTheAct)`. A stored `scene-stance` fact + transitions is a later item. |
| 4 | Effect plumbing | **frame effect landed** (`watched` with the beat); the `act-staging` fact still needs the same path. |
| 5 | `act-frames` vocabulary | still Domain data, pinned by tests; the catalog JSON shape is not written. |
| 6 | Recall / lie facts | still unnamed: `told` / `recalled` / `lie` need fact types before the tell path writes them. |

Smaller, same pass: `mutual-pretense` has no authoring beat yet; the recall clause should prefer the engine's finish and
omit the place when absent; the recall beat needs the wardrobe-continuity exemption.

## 14. ENCOUNTERS ARE ALWAYS PLAYED; TELLING IS RECALL (operator requirement, 2026-12-03)

### 14.1 The principle

**No off-page encounters.** Every act between the wife and the other man is played as act beats and rendered on the
page — even when the husband is unaware and it is entirely behind his back. Concealment changes **who witnesses** the
act and whose POV renders it, never whether the act is written.

**The telling recalls the record.** A later tell/confess/compare beat is a *recollection of the encounter that actually
happened in the session* — not a new event invented at confession time. The engine hands the writer the record; her
account is rendered from it. Where the account departs from the record, that is a deliberate **lie**, journalled as a
deviation — the engine always knows the truth, the husband knows only what he was told.

### 14.2 What the record must carry (and the gap)

An encounter is only recallable if the journal holds enough. Today, from the sessions:

| fact | holds | recallable? |
|---|---|---|
| `intimacy-step` | the code (7a) + scene | yes |
| `act-in-progress` | the code + `what` ("grinding herself on his cock") + `started` | yes |
| `act-register` | hungry / hesitant / performative | yes |
| `finish` | act + place — **but the observed rows are prose-sourced and vague** (`{act: 'sex', place: 'her'}`) | partially |
| step clock | `clockMinute` on every fact + the plan's clockStart/End | yes |
| **staging** | **nothing** — the position and exposure live only in the plan's contract text | **no** |
| **finish place (engine move)** | only when the engine's move wrote it (`On Ass`, `On Tits`) | partially |

**Gap: staging is not state.** The position and exposure (now data in the contract) must be written as a fact at act
time, e.g. `act-staging {a, b, position, exposure, scene}`. Without it the telling cannot recall where they were or how
dressed the act was — the two things the recollection needs most.

### 14.3 The recall clause

For a tell/confess/compare frame, the engine builds a clause from the newest encounter's facts:

> *She is telling him what actually happened. Recall from the record: at 22:40 in the back bedroom, he took her from
> behind (7a, hungry), bare, and finished on her arse. Her account must match that record. If she leaves something out
> or changes it, that is a lie — say so in her behaviour, and the engine records the lie; the truth stays in the record.*

The writer does not invent a different encounter; she renders her character's account of *this* one.

### 14.4 Enforcement: a retelling writes no new act

A tell beat is **not an escalation beat**. The orchestrator already discards prose-originated `intimacy-step`/`finish`
facts on non-escalation beats (`DRAMA-EXT-014`/`015`); the requirement is to prove it on a retelling:

- **test:** a tell beat whose prose recounts an act must commit **no** new `intimacy-step` or `finish`; it writes a
  `told`/`recalled` fact instead (and, if she lies, a `lie` deviation).
- The retold act's facts are *referenced*, never re-committed — otherwise an affair would double-count its encounters and
  the ladder would advance on a memory.

### 14.5 Truth vs account

| | holds | written by |
|---|---|---|
| **the record** | what actually happened (act, staging, finish, register, clock) | the act beat |
| **the account** | what she says / what he is told | the tell beat |
| **his belief** | what he now believes, which may be false | the tell beat (a belief, not a fact) |

That separation is what makes `mutual` and the lie mechanic possible: he can *know* a version that is not true, and the
engine can still replay the truth.

### 14.6 Acceptance

One session where a concealed encounter is played (the acts on the page, her POV), then told later:

1. the encounter's beats are rendered — no off-page sex, even while Ken is unaware;
2. the tell beat's contract carries the recall clause built from the record (act, staging, finish, time);
3. the tell's prose matches the record, or deviates as a declared lie;
4. the retelling commits no new act fact;
5. a replay of the session shows the same record and the same account.

**Out of scope:** cross-session memory (the record is the session's journal; a future night cannot recall tonight).
