# EROTIC-ARC PLAN — the "make it read like erotica" corrections

| Field | Value |
|---|---|
| Status | **Proposed 2026-12-02; awaiting the operator's go on Phase 1.** Supersedes G1 as the acceptance frame: G1 ran (four live flips + the operator's base night) and its readings exposed the two gaps this plan closes. |
| Owner | Operator (decides); agents execute and log. |
| Authority | Does not amend ARCHITECTURE-V2 or any invariant. Content/code changes only inside the sites named per phase. |
| Logging | Per `AGENTS.md`: each phase lands → tests green → this doc's phase table + `CHARACTER-DRIVEN-OUTCOMES-PLAN.md` §7 + HOLISTIC re-stamped in the same pass. |

## 1. The goal (operator's words)

> "The product first is erotica generation. NTR and cheating-wife kink is the niche. Erotica to me is not just an
> uncensored sex scene — it involves the choices, the build up, the emotions, why did she cheat, regret, guilt, happiness
> and joy, thrill, and pleasure. The payoff is erotic scenes that seem like they could be real."

POV: all three — the husband's NTR lens (what he sees and knows), the wife's fall and her reasons, and third-person erotic
scenes. **No preset arcs**: any shape is fine if the six properties hold.

## 2. The six properties (the acceptance rubric — a reading test)

1. **Causality** — every escalation has a legible reason traceable to a fact, relationship or state.
2. **Character-consistency** — choices fit the dispositions; a deviation is explained by a lever that moved.
3. **Both POVs legible** — his experience and her reasons are both on the page.
4. **Consequence** — the session changes something that would carry forward.
5. **Coherent escalation** — intensity rises plausibly; refusal and stall are real.
6. **Erotic payoff** — at least one scene that lands as erotica, earned by 1–5.

## 3. What the evidence says today (measured 2026-12-01/02)

- **Already engineered:** causality (preconditions + `DesireAcceptance.CauseClause` on refusals), consistency
  (interests/gates read dims; drift rules), escalation (ladder + bands + gates), in-session consequence
  (facts/knowledge/stance/dyads), and it *produces* sex scenes.
- **Gap A — the page does not say why.** `CauseClause` names the cause only for a **refusal**; an acceptance states no
  reason. Nights read as escalation, not erotica.
- **Gap B — the POVs are not guaranteed.** The prompt carries per-agent state lines and the PRESET personality line, but
  nothing requires the prose to voice her reason at the crossing or his experience of what he knows.
- **Gap C — the aftermath is thin.** Nights end at or near the act; no beat family changes the marriage afterwards.
- **Gap D — personality does not choose the response.** The sibling-interest lint (`artifacts/tmp/sibling_interest_lint.py`)
  over the real pack: **149** numeric interests, **19 families**, **28 sibling groups sharing their top-weighted dimension**,
  **107 storylets** in such a group. Worst: `humiliate.compare`+`thank-him` (both `wife.assertiveness`);
  `om.proposition`+`pursue`+`opportunity` (all `other.drive.pursuit`); `facilitate.*` (6 on `husband.encouragement`);
  `display.*` (12 on `wife.exhibitionism`). `act.*` (30 on `wife.arousal`) is a rung ladder, not alternatives.
- **Gap E — no cross-session continuity.** A session is a closed row; "over weeks" is impossible.

## 4. Phases

### Phase 1 — the page says why, and shows both people (items 1 + 2)
**Changes:** a *symmetric* cause clause for acceptance — compute the dominant desire term (libido / arousal / attraction)
and the weakest stop (conscience / boundary / exposure / guilt), and require the crossing beat's contract to render it
("she gives in because X, not Y"). A render directive that, on beats where he is present or knowing, shows what he sees and
what he tells himself; and inside a crossing, hers reason, not only the act.
**Sites:** `Director/DesireAcceptance.cs` (the symmetric clause + the dominant-term computation),
`Director/ContractBuilder.cs` / the crossing converters' `mustInclude`, `Prompts/DramaScenePromptBuilder.cs` (the directive).
**Tests:** unit — the clause names the dominant term and the weakest stop for a pinned state; prompt — the directive appears
when the husband is present/knowing, absent otherwise; contract — a crossing beat's `mustInclude` carries the clause.
**Acceptance (reading):** the oblivious-vs-voyeur pair at the same seed each states its reason and his experience.
**Risk:** clause wording repeated verbatim → vary by cause, one sentence each. **Rollback:** remove the directive.

### Phase 2 — the aftermath has its own beats (item 3)
**Changes:** a post-crossing beat family (`after.*`) that changes the marriage: he is happy for her / he regrets / she
justifies / the new terms (what they may now do). Reads the betrayal gradient and the stance; writes state that later beats
read (a permission fact, a regret fact, a new dyad value).
**Sites:** a converter spec table (generated rows, not hand-written files), storylet effects; stance/betrayal reads.
**Tests:** the family is eligible only after a crossing; each beat writes its fact; the night can end on one.
**Acceptance (reading):** the night ends with a changed marriage, not at the act.

### Phase 3 — character chooses the response (item 4) + the lint as a guard
**Changes:** at each **pivot** (a sibling group sharing a top dim), 2–3 opposed responses whose `interest` reads **disjoint**
dims and whose effects differ; the response's act is genuinely different, not a reworded neighbour. Promote
`sibling_interest_lint` into the test suite so new content cannot reintroduce the defect.
**Scope (measured):** ~25 real pivot groups ≈ 60–75 placements for the pivot slice; "full all" adds the `act.*` rung work
(~+30–60). First batch: `humiliate` (10) + `om` (6) — the two families a party night uses.
**Sites:** converter spec tables; the lint test.
**Tests:** lint fails on a new shared-top-dim sibling; a pinned-state test shows the ranking flips with the preset.
**Acceptance (reading):** with the theme held, her preset changes *which* response plays.

### Phase 4 — cross-session continuity (item 6)
**Changes:** a persistent relationship record carried between sessions (knowledge, stance, betrayal gradient, history
facts), so the affair has history and "takes other lovers" means something.
**Sites:** session creation/state bootstrap; the record's persistence; a "previous nights" read for the prompt.
**Acceptance (reading):** a second session in the same scenario opens with the first night's consequences in play.

### Phase 5 — optional: a third live theme slot (item 5)
Only if Phase 3's measurement shows the family set is the limit. Re-baselines the theme-liveness/reservation/funnel tests.
**Not scheduled.**

## 5. Order and dependencies

1 → 2 → 3 → 4; 5 only on measured need. Phases 1 and 2 are independent of the theme design and of pack balance; Phase 3
changes content formulas (lint-guarded); Phase 4 changes state plumbing.

## 6. Verification protocol (every phase)

1. Same scenario, same seed, **two husbands** (oblivious vs voyeur) and, where relevant, **two wives** (devoted vs
   uninhibited), theme held.
2. Read both nights against the six properties; record verbatim excerpts as evidence (session ids, beat numbers).
3. Structural checks: the cause clause present on crossings; the aftermath beat present; the lint count decreasing.
4. Log: this doc's phase row + the plan §7 + HOLISTIC re-stamp, with the session ids.

## 7. Open decisions (operator)

- **D1** — opposed responses as **files vs register table vs generated spec rows** (cost/scale trade-off). Recommendation:
  generated spec rows (the pack's own mechanism), register only where the act must stay identical.
- **D2** — is the `act.*` rung ladder in scope for opposed variants, or only the ~25 non-ladder pivots? Recommendation: out
  of scope for Phase 3; revisit after reading Phase 3's nights.
- **D3** — continuity scope: per scenario (the couple) vs global (all scenarios). Recommendation: per scenario.

## 8. Rulings (2026-12-02, operator)

| id | ruling | consequence |
|---|---|---|
| **D1** | **Generated spec rows.** | Opposed responses are authored as rows (act, dims it reads, effects, contract) in a converter table; the converter emits the storylets, exactly as the pack is built today. No hand-written files, no register indirection. |
| **D2** | **All pivots, including the `act.*` rung ladder.** | Phase 3 covers the ~25 non-ladder groups **and** the 30 `act.*` acts. The ladder keeps its rungs; each rung gains opposed registers (see below). |
| **D3** | **Per scenario** (the couple in that scenario), not global. | The relationship record is keyed to the scenario's cast; a second session of the same scenario continues that marriage. A different scenario starts its own history. (See the explanation recorded with the ruling.) |

### What `act.*` looks like after Phase 3 (D2)

Today the 30 acts are a single ladder priced on `wife.arousal`; the rung decides *what* act, and her arousal decides only
*how likely* the next rung is. After Phase 3 each rung keeps its intensity band and its mechanical effects, but offers
**opposed registers of the same act**, priced on disjoint dims:

| rung (unchanged) | register | `interest` reads | the page shows |
|---|---|---|---|
| `act.kiss` | `act.kiss.hesitant` | `disposition.conscience` + `affect.guilt` | she lets it happen and hates herself a little |
| | `act.kiss.hungry` | `affect.arousal` + `need.sexual` | she takes it before he finishes the thought |
| | `act.kiss.performative` | `disposition.exhibitionism` + `affect.thrill` | she kisses him where the room can see |
| `act.grind.naked` | `…surrender` | `need.sexual` + `affect.arousal` | she gives in because she is starving |
| | `…dare` | `affect.thrill` + `disposition.manipulativeness` | she does it to see what he will do |
| | `…duty` | `disposition.conscience` + `dyad(husband).love` | she does it because she has decided to |

- **Same rung, same band, same physical act** — so the ladder's pacing and the funnel tests keep their shape.
- **Different registers** — different `interest` dims, different `facts` (`act-register{kind: 'hesitant'|'hungry'|…}`),
  different state deltas (guilt vs thrill vs arousal), and a `mustInclude` that names the register and its reason.
- **The consequence downstream:** the husband's stance, the betrayal gradient and the aftermath beats can read *which*
  register happened, so "she surrendered" and "she dared" lead to different nights afterwards.
- **Scale:** 30 acts × ~2.6 registers ≈ **78 placements** (replacing 30) — **+48** storylets in the `act` family, emitted
  from rows, not written by hand.

### D3 in plain terms

- **Per scenario (ruled):** the Party's Becky and Ken have a marriage with a history that carries from one session of *The
  Party* to the next. If you start *Campground Intimacy*, those are different people in a different fiction and start
  fresh. Continuity follows the couple, not the model of a person.
- **Global (rejected):** one record per character across every scenario — the same Becky would arrive at the campground
  already knowing she cheated at the party, which makes no sense when the scenario is a different setup.
- **What it costs:** a scenario-keyed relationship record (knowledge, stance, betrayal gradient, history facts) that session
  creation loads and the commit pass writes back.

## 9. The register catalogue (D1/D2 input — what a "response" can be)

A **register** is *how* an act is done by whoever does it. Registers are a small shared vocabulary; each role's
plausibility comes from different dims, so the same register reads differently for her, for him, and for the other man.
Authored as spec rows; the converter emits the storylets.

### 9.1 The shared act registers (whoever acts)

| register | reads (actor's dims) | the page shows |
|---|---|---|
| `hesitant` | `disposition.conscience`, `affect.guilt` | she/he does it and hates it a little; the act is interrupted by themselves |
| `hungry` | `affect.arousal`, `need.sexual` (or `drive.pursuit`) | taken before the thought finishes |
| `performative` | `disposition.exhibitionism`, `affect.thrill` | done for the room, for being seen |
| `dutiful` | `dyad(<partner>).love`, `disposition.conscience` | done because it is owed, decided, not wanted |
| `daring` | `affect.thrill`, `disposition.manipulativeness` | done to see what it provokes |
| `dissociated` | `affect.tension`, low `selfRegard` | body present, person elsewhere |

### 9.2 Wife registers (her response to a move)

| register | reads | the page shows |
|---|---|---|
| `deflect` | `disposition.warmth`, `affect.confidence` | a joke, the moment slid past, nobody embarrassed |
| `freeze` | `disposition.conscience`, `disposition.boundaryFirmness`, `affect.guilt` | still, step back, the marriage named in her head |
| `yield` | `affect.arousal`, `need.sexual`, `need.climax` | she lets it happen, and knows she will |
| `bargain` | `disposition.manipulativeness`, `disposition.standards` | she sets terms: not here, not tonight, not him again |
| `seek` | `need.attention`, `need.validation`, `affect.arousal` | she is the one who moves it forward |
| `confess` | `disposition.conscience`, `affect.guilt`, `dyad(husband).love` | she tells him — or nearly does |

### 9.3 Husband registers (his relation to knowing)

The **stance ladder** already carries the legal positions (unaware → suspects → knows → tolerates → accepts → encourages →
arranges). The registers are how each position is *rendered*:

| register | reads | the page shows |
|---|---|---|
| `denial` | low `disposition.attentiveness`, low `affect.jealousy` | the explain-away: he sees it and tells himself another story |
| `humiliation` | `disposition.humiliation` > `disposition.compersion` | he watches and it is a wound he does not stop |
| `compersion` | `disposition.compersion` > `disposition.humiliation`, `encouragement` | he is glad for her, and says so |
| `arranging` | `disposition.encouragement`, `disposition.manipulativeness` | he makes it happen — the room, the hour, the excuse |
| `confrontation` | `affect.jealousy`, `disposition.assertiveness` | he names it and demands an answer |
| `pretending` | `disposition.conscience`, `disposition.attentiveness` | he knows, and performs not knowing to keep the peace |

### 9.4 Other-man registers (his approach)

| register | reads | the page shows |
|---|---|---|
| `charm` | `disposition.warmth`, `affect.confidence` | attention that costs her nothing to accept |
| `dominance` | `disposition.assertiveness`, `drive.pursuit` | he closes the distance and expects it to be allowed |
| `patience` | `drive.persistence`, `disposition.conscience` | he waits, returns, is still there next time |
| `opportunism` | low `disposition.conscience`, timing facts | he appears exactly when she is alone or unhappy |
| `bragging` | `disposition.selfRegard`, `need.validation` | he makes sure she knows what he is |
| `preying` | `disposition.manipulativeness`, low `conscience` | he works on what she lacks, not on what she wants |

### 9.5 How it plugs in

- A spec row names `(role, act, register, dims, effects, contract sentence)`; the converter emits the storylet with the
  `interest` built from those dims and a `mustInclude` naming the register.
- The effect writes `register{kind: '<register>'}` as a fact, so **downstream beats read which register happened** (the
  aftermath, the stance, the betrayal gradient).
- The lint checks that the registers offered at one pivot read **disjoint** dims; the register vocabulary is shared, the
  dims are not.
- Coverage: the wife's six registers are the crossing responses; the husband's six are the stance renderings (they attach
  to stance positions rather than to acts); the other man's six are his moves.

## 10. Correction — Phase 4 (cross-session continuity) is DROPPED (2026-12-02, operator)

> "not sure it is needed at all, a session will use different character presets — that is the point of the presets, so
> have different sessions; would not do 2 sessions of the party one continued from the other."

**The operator is right and my reading was wrong.** I took "over weeks" to mean *carrying state between sessions*. It does
not:

- **A session is a fresh casting.** The point of presets is that each session starts from a different cast and therefore
  tells a different story. Carrying a previous session's history in would contaminate exactly the variation the presets
  exist to produce.
- **"Over weeks" means the session's own horizon.** One session can cover a night, a summer, or a marriage's slide — that
  is a **timeframe** on the session (the engine already has a `TimeframeProfile` in the genesis snapshot plus the clock and
  drifts), not state imported from an earlier session.
- **Resuming a session is persistence, not continuity.** If a session is left and picked up later, that is the existing
  session store — the same session, same row — and it needs no new mechanism.

**Therefore:** Phase 4 is dropped. What replaces it, if anything, is a *verification* item rather than a build item: prove a
single session can span a long horizon (a "summer" timeframe) with its arcs and drifts intact, and read whether the time
passing is felt. That is one night, not a record store.

**Consequence for D3:** the ruling (per scenario) stands but is now vacuous — there is no cross-session record to key.

## 11. Phase 1 correction after the prompt survey (2026-12-02) — where the two POV halves actually live

The scene prompt cannot carry interiority: `DramaScenePromptBuilder`'s own charter says *"no interiority of any single
character"* (`DramaScenePromptBuilder.cs:78-82`), and interior thought is channelled to the `<private>` render, capped at
20-80 words (`ContractBuilder.PrivateWordTarget`, `DeterministicVerifier.cs:345`). So Phase 1's item 2 was mis-sited.
Corrected split:

| half | where it lands | precedent |
|---|---|---|
| **her reason at the crossing** | a **contract clause** in `mustInclude` (a sister of `BetrayalGravity.JustificationClause`, which the ladder/group/finish converters already inject) | `BetrayalGravity.JustificationClause` (`BetrayalGravity.cs:117-120`), injected at `LadderConverter.cs:637`, `GroupCollectionConverter.cs:792`, `FinishStoryletConverter.cs:583` |
| **his experience of what he sees and tells himself** | the **character/private render** (the husband's own interior), directed by his stance/knowledge — never the scene | `<private>` channel (`DramaPromptBuilder.cs:107`), 20-80 word cap |

**Consequences for the implementation:** Phase 1 = (a) `DesireAcceptance` gains a symmetric acceptance-cause computation and
its clause text; (b) the three crossing converters inject it into `mustInclude` beside `JustificationClause`; (c) the
private/character render gains the husband-POV directive, conditioned on his presence and stance. The scene prompt is
untouched — which also means the funnel/scene tests are unaffected.

## 12. Phase 1 — LANDED (2026-12-02)

**What changed (engine, no pack regeneration needed):**

- `DesireAcceptance.AcceptanceClause(wife, other, husband)` — the mirror of the refusal clause: names the three desire
  terms with their weights (libido 0.45, arousal 0.35, the pair's attraction 0.20), says the strongest is the reason, in
  her own words at the moment she decides, and closes the loophole ("she does not give in because he argued well").
- **Wired, both sides, in one place:** `ContractBuilder` now appends the cause clause to the **verifier-checked
  `MustInclude`** for every beat whose propensity IS the acceptance formula (`DesireAcceptance.IsAcceptanceFormula`):
  the acceptance clause on the landed branch, the (previously dead) refusal clause on the falls-flat branch. Before this,
  `CauseClause` had **no production caller** and the acceptance carried no reason at all.
- **Tests:** `ContractBuilderTests.Build_AcceptanceFormulaBeat_NamesTheReasonOnTheTakenBranch` (Theory, both branches) —
  **2/2 green**.

**What this fixes:** the night can no longer cross the line without the page naming why she let it happen, and the clause
is the one the formula actually evaluated (same weights), so the prose reason and the engine reason agree.

**Where item 2 (his POV) went:** the scene prompt forbids interiority, and on crossing `act.*` beats the husband is not
bound as a rendering role at all — so his experience cannot be rendered on the crossing. It belongs to the **aftermath
family** (Phase 2), which must bind him as a rendering role when he is present/knowing. Recorded in §11.

**Regression note:** the targeted set (`ContractBuilderTests`, `DesireAcceptanceTests`, `KeepDistance*`,
`FallsFlatAttemptContractTests`) is **65/69**; the four reds are pre-existing and unrelated — three are the known
`DRAMA-CFG-002: Prologue … declares no such location` fixture-places issue (the pack authors no places) and one is a
stale propensity pin (`0.83125` expected vs `0.95`) from earlier content changes. None touches the new clause.

## 13. Phase 3 — sites measured (2026-12-02) and the `act.*` decision it forces

**Measured facts (three corrections to §8/§9):**

1. **`humiliate.*` is fully generated** — `CuckoldActConverter.Acts` (ten `ActSpec` rows). New register rows go there; the
   family's prose clauses attach by tag (`content:humiliate`), so a new row gets them free. Constraints: a variant needs its
   own `what` value (the `humiliation{what}` fact gates siblings), keeps `kind: 'mild'|'extreme'` (the extreme gate reads
   it), and keeps `ThreadTags`. **Nine existing tests pin the count and the exact act table** (`CuckoldCompleteTests`,
   `HusbandDispositionTests`, `CohesionContentTests`) — they must be updated with the rows.
2. **`om.*` is mixed:** 8 generated (`AgendaStoryletConverter.Specs`), **3 authored files** (`om.flirt`, `om.proposition`,
   `om.leading-question`) — the last two carry the hand-authored D-079 acceptance formula, so a spec row with those ids
   would destroy it. Rule: **never add a spec row for those three ids**; new om variants must be new ids (which then lose
   the id-keyed behaviours: `om.claim`'s accepted-gate, `om.brag`'s discretion term, `OtherApproachEntryIds`' `move_to`,
   the circling cap) — those must be re-declared per variant.
3. **`act.*` has NO converter and no spec table** — the 30 acts are authored pack entries (`B-170 ACT-CATALOGUE`). §8's
   "emitted from rows, not written by hand" has **no machinery behind it**. Same-rung variants are legal in the data model
   (two acts already share code `7a`), and `ActRungs` reads the code off the effects, so a variant that carries the same
   `code: '<rung>'` behaves as the same rung. But `LadderPolicy` treats a repeated code as `ladder:repeat`, and the
   finish-reachability audit silently de-dupes by code.

**Decision this forces (the one thing the plan cannot decide by itself):** to keep D1 ("generated rows, no hand-written
files") for the `act.*` rungs, a **new `ActStoryletConverter`** must exist and own the 30 acts, reproducing `mechanics`
(six strings), `betrayalGravity`/`betrayalWhat`, `relocation`, the band and the gate/interest bases. That is real
engineering, not a row addition. The bounded alternative that still uses rows: a converter that emits **only variants** for
the pivotal acts (`act.kiss`, `act.grind.*`, `act.penetrative.ride|missionary|behind`) at the same rung, leaving the 30
authored bases in place — 3 registers × 6 acts = 18 generated storylets.

**Pre-existing reds in the worktree (must be cleared before any phase can be called green):** 32 `ladder.*` files are
deleted while `SceneThreadTests` and `BetrayalGravityTests` still name them, and `ConsequenceWiringTests` asserts **257**
storylets against the **259** present. These are the ladder-retirement (D-156) leftovers, not this plan's work, but they
make "green" meaningless until fixed.

## 14. Phase 2 — LANDED (2026-12-02)

**What changed (engine content only — one new converter, generated rows, the pack's own mechanism):**

- **`AftermathConverter`** (`DreamGenClone.Infrastructure/RolePlay/Drama/Migration/AftermathConverter.cs`), wired in
  `ConvertRunner` and emitting four storylets: `after.glad` (he is glad for her), `after.regret` (he regrets it),
  `after.justifies` (she justifies it to herself) and `after.terms` (the new terms of the marriage).
- **The family's two facts:** `aftermath{a: wife, b: husband?, kind}` (the marriage's record of the night; `b` is absent on
  the wife-only row) and `marriage-terms{a: wife, b: husband, what}` (the permission the terms beat writes).
- **Gates:** every row requires a LANDED crossing (`exists(fact('intimacy-step', {a: wife, b: other}))`; the wife-only row
  reads `{a: wife}` the way the pack's couple-only acts already do), one-shot per kind
  (`not exists(fact('aftermath', {a: wife, kind: …}))`), and its own state: glad = compersion >= humiliation **and** >= 55;
  regret = humiliation > compersion (the exact complement, so the two can never both be eligible); justifies = her guilt
  >= 40; terms = his acceptance >= 40 **or** compersion >= 55. The terms gate is parenthesised — without it CEL's `and`
  precedence swallowed the whole crossing/presence requirement into the gate's first branch.
- **His POV, per §11:** the three marriage rows bind the husband as a RENDERING role (the wife renders too) and keep the
  other man out of the room — the `not together(other, wife)` clause the engine's apart-role rule reads, the same
  bound-but-not-placed shape `publicfacade.slip-aside` uses and the same couple-alone shape as `stag.after`. The other man
  is bound only so the crossing fact can name the pair it happened with; he is never rendered (no position, no interiority).
  `after.justifies` is hers alone: it binds no husband and writes `aftermath{a: wife, kind: 'justified'}`. Effects: glad
  raises `dyad(husband, wife).trust` and his confidence; regret raises his tension and lowers the trust; justifies lowers
  her guilt slightly; terms writes the permission fact.
- **Tags/tempo:** `aftermath` + `agenda:couple-time` (the need the family serves; the scene thread maps it to the social
  kind), band 1–3, tempo steady, one must-include naming the aftermath per row.

**Pack:** `drama-core@1.9.12`, **684 entries**, hash
`2f1b124e0fff5c9c9d3af18fbb86af3441ed550c9333c591befcc87c39b159b1` (6 new entries: 4 Storylet + 2 FactType; dev DB
seeded `inserted=6`, then `upgraded=4`, `upgraded=1`, `upgraded=3` across the wording/staging fixes — final state
`unchanged=680`, `skippedOperatorEdited=1`).

**Evidence:** the new `AftermathFamilyTests` 8/8 (four rows exist, two fact types declared, each writes its own
`aftermath{kind}` and is one-shot, the husband renders true on the three husband beats and the other man never renders, no
row eligible before a landing, each eligible with its condition, glad vs regret mutually exclusive, a recorded kind is
spent). `PackValidityTests` + `ObservabilityCatalogueTests` + `PackCatalogValidationTests` + `StagOfferTests` +
`ConsequenceWiringTests` are green apart from the pre-existing Prologue-location red; `PackCatalogValidationTests` caught
the one V-016 defect (the first justifies clause used "nobody else", which an absence belongs in `mustNot`) and the clause
was reworded.

**Deviations and open items (report them; they are not this phase's decisions):**

1. **Pack version `1.9.12`, not `1.9.10`.** The handoff asked for `1.9.10`; the pack was already `1.9.11` (D-156), so
   `1.9.10` would have regressed the version. `ConvertRunner.PackVersion` carries `1.9.12` and the manifest was written at
   it.
2. **`convert` refuses on the live dev DB** for the D-153 reason still open in the backlog (`CharacterDefinitionConverter`
   hardcodes Sam as `28d673b0…`, the Party scenario row no longer has that character — it has `20655e1e…`). The pack was
   generated from a byte copy of the dev DB with **only that one scenario character id** re-pointed to the spec's value, so
   the emitted payloads are the converter's own output. **The D-153 canonical-id decision is untouched.**
3. **Four pre-existing converter/pack differences were NOT copied:** `FactType/moved` and `FactType/arrived` carry D-153's
   every-walker hint in the pack only (the converter source no longer emits it — a regeneration would drop it), and
   `Storylet/stag.husband-offers`/`stag.wife-offers` differ only by a mojibake em dash in the pack. Only the six new files
   were copied; the four are reported for the next D-153 pass.
4. **Two pack-count constants had not caught up with earlier content** and were corrected in the same pass:
   `ObservabilityCatalogueTests` (151/93/58 → 155/97/58; `offer-answered` and `rival-status` were uncounted) and
   `ConsequenceWiringTests` (257 → 263 storylets, 61 → 63 falls-flat; D-156's two offer acts were uncounted). §13's last
   paragraph records the 257/259 mismatch — it is fixed here.
5. **The HOLISTIC page and the program §7 session log are not re-stamped here** (the lead is coordinating the phase set);
   the item trail in this section plus the test evidence above is the record.


## 15. Phase 3 — FIRST BATCH LANDED (2026-12-02), full scope still running

**Landed (pack `drama-core@1.9.13`, 711 entries, hash `56be9d8b…`):**
- **humiliate registers**, generated rows (base rows untouched): `humiliate.compare.proud` / `.ashamed`,
  `humiliate.thank-him.grateful` / `.resentful`, `humiliate.wait-in-the-hall.eager` / `.dreading` — each own `what`,
  own guard, same presence/knowledge/band context, top dims disjoint from its base and sibling.
- **om registers**, new ids: `om.pursue.patient` (persistence + conscience) and `om.claim.tender` (warmth + the pair's
  attraction), both re-declaring the id-keyed behaviours (approach `move_to`; the D-154 accepted-gate; the non-rendering
  husband). **No spec row for `om.flirt` / `om.proposition` / `om.leading-question`** (authored; the last two carry the
  D-079 formula).
- **act registers**, new `ActRegisterConverter`: 3 registers (hesitant / hungry / performative) × 6 acts
  (`act.kiss`, `act.grind.clothed`, `act.grind.naked`, `act.penetrative.ride|missionary|behind`) = **18 storylets**, each
  carrying its base act's rung `code`, betrayal weight and six mechanics, plus `fact('act-register', {kind})`. New
  `act-register` FactType, and `after.justifies` now reads the hesitant register (the downstream consumer the plan asked
  for).
- **The lint is in the suite**: `SiblingInterestLintTests` (4/4) — the script's rule, negated terms included, scoped to
  the fixed families, with a synthetic failing case.
- **Verification (lead-run):** build 0 errors; `SiblingInterestLint + Aftermath + ActCycle` = **20/21**, the one red being
  the pre-existing `ActCycleTests.APublicPlace_AllowsTheActsOnlyInsideAWindow` (the unchanged `act.manual.him` window arm).

**Not yet done for Phase 3's full scope (D2 = "do all of them"):** the remaining measured pivot groups
(`facilitate` 6, `display` 12, `group` 3, `compete` 2, `collect` 2, `rival` 2, `frame` 2, `conceal` 1, `discovery` 1,
`brief` 1, `affair` 1, `awaken` 1, `publicfacade` 3, `facade` 1) and the remaining 24 `act.*` rungs. The machinery is now
proven (rows for generated families, a converter for the acts), so the rest is batch work on the same pattern.

## 16. Phase 3 — SECOND BATCH LANDED (2026-12-02): `facilitate` / `display` / `publicfacade` / `facade`
Pack `drama-core@1.9.14`, 729 entries, hash `3fbf8d58…`. Eighteen generated register rows across nine pivots, no new
fact type, no new dimension. Each row is legal at the SAME moment as its base (same act/`what`, same presence gate, same
band, same tags) and differs only in id, `interest` over disjoint dims, its contract clause naming the register, and one
state delta. The base's committed fact closes whichever of the pivot fired, so the rows are alternatives, not a ladder.
- **facilitate**: `give-the-room.eager|.reluctant`, `look-away.eager|.reluctant` — compersion + the marriage's love vs
  tension + humiliation.
- **display**: `kneel|bend|upskirt × unaware|daring` — the same act at the same chain stage, priced on her **inattention**
  (negated attentiveness + intoxication) vs her **thrill + self-regard**.
- **publicfacade**: `under-cover|display-unseen × composed|shaken`, `composed-return.practised|.shaken`.
- **facade**: `almost-seen.composed|.shaken`.
`SiblingInterestLintTests` scope extended to the four families (20 pivot groups); the measurement script's term grammar
gained the negated form it was blind to.
**Verification:** build 0 errors; family filter 83/84 and the brief's set 90/100 — every red pre-existing and verified at
HEAD (display sightline D-115, `display.kneel` B6 clause, `display.pretends` D-032 clause, and the Party setup's empty
`locations` behind FacadeTableau/ConcurrentArenas/Prologue/GEN-011).
**Open:** no `register{kind}` fact (each row writes its base's fact; an unconsumed new type would trip the orphan audit);
the four families' bases are not re-priced (the suite enforces pivot-level grouping, not family-level).

## 17. Phase 3 — THIRD BATCH LANDED (2026-12-02): `group` / `collect` / `compete` / `rival`
Pack `drama-core@1.9.15`, **747 entries**, hash
`e81cad8130ec59823cc71bcfd7f9cc3c747c3f12c2ee919de3f79734f549a3fe`. Eighteen generated register rows across nine pivots,
no new fact type, no new dimension. Each row is its base act's whole `ActSpec` (generated rows, per D1) with its own id,
an `interest` whose **top-weighted** dim is disjoint from the base's and its sibling's, one state delta and a
must-include naming the register. The presence gate — the three-in-the-room preconditions and the D-044 acceptance gate
wherever the base carries them — the committed fact and its one-shot guard, the roles/group participants, the band and
the family tags are the base's verbatim, so a night plays one row of a pivot and every downstream read is unchanged.
- **group** (GroupCollectionConverter): `directs-them.dominant` (self-regard 24 + assertiveness 16) / `.yielding`
  (warmth 24 + conscience 16); `takes-two.bold` (thrill 24 + self-regard 16) / `.swept` (arousal 26 + need.sexual 16);
  `gathers-them.hungry` (need.novelty 24 + arousal 16) / `.hesitant` (conscience 24 + guilt 16) — six rows.
- **collect** (GroupCollectionConverter): `keeps-them-apart.practised` (discretion 24 + manipulativeness 16) /
  `.guilty` (conscience 24 + guilt 16); `plays-them.cruel` (tension 24 + manipulativeness 16) / `.playful` (warmth 24 +
  thrill 16) — four rows.
- **compete** (CompetitionActConverter): `compare.confident` (self-regard 24 + arousal 14) / `.ashamed` (guilt 24 +
  conscience 14); `keep-guessing.enjoying` (thrill 24 + manipulativeness 14) / `.anxious` (tension 24 + conscience 14) —
  four rows.
- **rival** (CompetitionActConverter): `one-ups.scornful` (self-regard 22 + assertiveness 14) / `.desperate` (tension 22
  + jealousy 14); `opportunity.calculating` (manipulativeness 22 + pursuit 14) / `.impulsive` (arousal 22 + thrill 14) —
  four rows.
**Pack:** the dev DB was copied to `artifacts/tmp/phase3c/source.db`, ONLY Sam's scenario character id was re-pointed
(`20655e1e…` → `28d673b0…`) in the copy, and `convert` ran over it (`692` converter entries = 674 + 18). Only the 18 new
`Storylet/*.md` files were copied into `content/drama`; the four known converter/pack differences (`FactType/moved`,
`FactType/arrived`, `stag.husband-offers`, `stag.wife-offers`) were not copied. `pack-manifest --dir content/drama
--version 1.9.15` → 747 entries; `drama-seed` → `inserted=18 upgraded=0 skippedOperatorEdited=1 unchanged=728 pruned=0`;
`drama-seed --check` validates **747** entries.
**Measurement:** the lint now reads **216** numeric interests, **19** families, **41** sibling groups / **151**
storylets (was 39/147). The two added groups are FAMILY-level collisions between a new register and an UNRELATED
pivot's base — `collect.one-finds-out` + `collect.plays-them.cruel` on `wife.affect.tension`, and `rival.withdraws` +
`rival.one-ups.desperate` on `other2.affect.tension`; every PIVOT group is clean, which is what the suite enforces (§16).
**Verification:** build 0 errors. The brief's filter
`MultiOtherMen|GroupCollectionComplete|Competition|Collect|Rival|SiblingInterestLint|PackValidity|PackCatalogValidation|ConsequenceWiring|ObservabilityCatalogue`
= **94 total, 85 passed, 4 failed, 5 skipped**; the family-pinning subset without the known-red harness classes = **40/40**;
`ConsequenceWiringTests` = **6/7** (the 325-storylet constant passes; the driven 30-beat run dies on the pre-existing
Prologue config). Updated pinnings: `GroupCollectionCompleteTests` group 8→14 / collection 6→10 plus
`TheGroupAndCollectionPivots_HaveOpposedRegistersThatAreAlternativesForTheSameMoment`; `MultiOtherMenCompleteTests`
11→19 / rivalry 5→9 / competition 6→10 plus `TheCompetitionAndRivalryPivots…`; `SiblingInterestLintTests` scope 11
families / 29 expected groups; `ConsequenceWiringTests` 307→325.
**Reds (all pre-existing, none in the new content):** `DisabledThemeTests.AThemeWithoutWeight…` (a
`theme.wife-reawakening.spark` exists while the family has no weight); `ConcurrentArenasTests.WithACastThatCanDisplay…`
and `ConsequenceWiringTests.ThirtyBeatDrivenRun…` on `DRAMA-CFG-002: Prologue … declares no such location`;
`HusbandApproachTests.CheckIn_FromTheHallway…` on `DRAMA-BUD-001` (`self` 12189 > 11000), a prompt-budget red this batch
does not touch.
**Deviations and open:**
1. `group.gathers-them` is the one pivot whose BASE carries no one-shot guard (the act is repeatable today). Its
   variants share its exact gate and committed `what`, so they behave as the base does; the guard was not added to the
   base (outside "two rows"), and the base's gate is intact.
2. Top dims are disjoint as the rule requires; several register formulas carry a LOWER-weighted term on a dim their base
   also reads (`.swept` need.sexual, `.dominant` assertiveness, `.practised`/`.enjoying` manipulativeness, `.scornful`
   assertiveness, `.calculating` pursuit) because the brief's dim sets name them. The lint groups by top weight.
3. The harness process was denied directory creation under `artifacts/tmp/phase3c/out` on this host; `convert` wrote to
   `tmp/phase3c-out` instead. The source copy and the planted scenario edit remain under `artifacts/tmp/phase3c/`.
4. No `register{kind}` fact (same as batch 2): each row writes its base's fact; a new unconsumed type would trip the
   orphan audit.

## 18. Phase 3 — FINAL BATCH LANDED (2026-12-02): the six small families and the whole act ladder — PHASE 3 COMPLETE
Pack `drama-core@1.9.16`, **847 entries**, hash
`f90d8c59e3aaaaceab9616f28f72e082a6cc670557835a39ec04222b9447fafc`. **100 new generated storylets**, no new fact type, no
new dimension: the 28 remaining small-family registers and the 72 act registers that complete §8 D2's "all pivots".

### 18.1 The small-family pivots (28 rows, the owning converter's spec table)

Each row is its base's whole beat: identical precondition (asserted in the suite), identical committed fact (so the base's
one-shot guard closes the pivot whichever row fired), identical band, roles and tags, plus ONE state delta and a
must-include that names the register. The interest reads dims disjoint from the base and its sibling.

| family / converter | base | registers (top dims) |
|---|---|---|
| `brief` / `ThemeFocusActConverter` | `brief.slip-away` | `.hungry` (need.sexual 22 + need.attention 12) / `.escaping` (guilt 22 + conscience 14) |
| | `brief.hide-mark` | `.brazen` (confidence 22 + selfRegard 14) / `.ashamed` (guilt 22 + conscience 14) |
| `discovery` / `ThemeFocusActConverter` | `discovery.someone-notices` | `.wounded` (humiliation 22 + attachment 14) / `.suspicious` (perceptiveness 22 + possessiveness 14) |
| | `discovery.evidence-appears` | `.certain` (selfRegard 22 + assertiveness 14) / `.unbelieving` (attachment 22 + conscience 14) |
| `frame` / `FrameStoryletConverter` | `frame.cover.fail` | `.mortified` (guilt 22 + conscience 14) / `.giddy` (arousal 22 + exhibitionism 14) |
| `frame` / `S4StoryletConverter` | `frame.camera.plant` | `.watching` (voyeurism 22 + thrill 14) / `.proving` (assertiveness 22 + tension 14) |
| | `frame.camera.found` | `.humiliated` (humiliation 22 + tension 14) / `.glad` (compersion 22 + arousal 14) |
| | `frame.near.miss` | `.breathless` (thrill 22 + arousal 14) / `.shaken` (guilt 22 + conscience 14) |
| `conceal` / `ConcealmentStoryletConverter` | `conceal.watcher.take` | `.predatory` (voyeurism 22 + arousal 14) / `.reluctant` (conscience 22 + guilt 14) |
| | `conceal.watcher.follow` | `.hunting` (jealousy 22 + persistence 14) / `.ashamed` (humiliation 22 + selfRegard 14) |
| `affair` / `AffairFlingActConverter` | `affair.cover-story` | `.practised` (confidence 22 + selfRegard 14) / `.guilty` (guilt 22 + conscience 14) |
| | `affair.double-life` | `.cold` (confidence 22 + selfRegard 14) / `.tender` (warmth 22 + attachment 14) |
| `awaken` / `AwakeningActConverter` | `awaken.asks-for-it` | `.ashamed` (guilt 22 + conscience 14) / `.certain` (selfRegard 22 + assertiveness 14) |
| | `awaken.directs-him` | `.tender` (warmth 22 + need.intimacy 14) / `.commanding` (selfRegard 22 + manipulativeness 14) |

### 18.2 The whole act ladder (24 rungs × 3 registers = 72 rows)

`ActRegisterConverter` now varies ALL thirty `act.*` rungs, not the six pivotal ones: the remaining twenty-four bases are
restated payloads in the new `ActRegisterConverter.ExtendedBases.cs` (partial class), so `AllBaseActs` = 30 and the three
registers (`hesitant` / `hungry` / `performative`) are emitted for `touch.clothed`, `bare-skin`, `undress`, `gaze`,
`hand-brush`, `hold`, `neck`, `breast`, `show.him`, `manual.her|him|mutual`, `oral.her|him|mutual`, `grind.her`,
`penetrative.bent-over|lap|legs-up|prone|pounding|spoon|standing|wall`. Each variant carries the base's rung `code` in its
`intimacy-step`, its `betrayalGravity`/`betrayalWhat`, its band, relocation, exclusivity, tags, six mechanics (base plus
register response) and the `act-register{kind}` fact. **Added 72 variants; the family now has 90 variants over all 30
rungs.** Two base-specific facts the restatement had to carry, both found by the new pin test: `act.show.him`'s gate
contains `exists(fact('displayed', {a: wife, b: other, what: 'flash.pussy'}))` between the presence clause and the arousal
floor (new optional `BaseAct.ExtraPresenceGate`), and its intention reads HIS arousal (new optional
`BaseAct.IntentionPath`); a variant is therefore legal exactly when its base is.

### 18.3 Pack and seed

The dev DB was copied to `artifacts/tmp/phase3d/source.db`, ONLY Sam's scenario character id was re-pointed
(`20655e1e…` to `28d673b0…`, one occurrence in the Party scenario) in the copy, and `convert` ran over it (`692` to `792`
converter entries; 388 Storylet). Only the 100 new `Storylet/*.md` files were copied into `content/drama` — the four
known converter/pack differences (`FactType/moved`, `FactType/arrived`, `stag.husband-offers`, `stag.wife-offers`) were
not copied, and no existing file was overwritten. `pack-manifest --dir content/drama --version 1.9.16` gives **847
entries**; `drama-seed` gives `inserted=100 upgraded=7 skippedOperatorEdited=1 unchanged=839 pruned=0` (the seven upgrades
are the `conceal.watcher.*` and `act.show.him.*` rows corrected after the pin test caught them); `drama-seed --check`
validates **847** entries.

### 18.4 Measurement (lint after)

`artifacts/tmp/sibling_interest_lint.py`: **316** numeric interests, **19** families, **45** sibling groups / **232**
storylets (was 216 / 19 / 41 / 151). The suite's PIVOT-level rule is clean: 67 in-scope groups, **0 violations**. The
script's family-level count still names pairs of DIFFERENT pivots that share a top dim — exactly the pairs the brief
names as one pivot (`frame.camera.found`+`frame.camera.plant`, `conceal.watcher.follow`+`take`,
`discovery.evidence-appears`+`someone-notices`, `brief.hide-mark`+`slip-away`, `affair.cover-story`+`double-life`,
`awaken.asks-for-it`+`directs-him`) plus the act ladder's four cross-rung collisions (every `*.hesitant` on conscience,
etc.). Those bases are not re-priced (§16/§17 left the same choice open), and the suite enforces pivot-level grouping, not
family-level. The one true pivot-level violation in the pack is outside Phase 3's families (`wife.keep-distance` +
`.witnessed`, both `affect.arousal`).

### 18.5 Tests

Build: `dotnet build DreamGenClone.Tests\DreamGenClone.Tests.csproj -m:1 -nodeReuse:false
-p:UseSharedCompilation=false --no-restore` gives **0 errors**. Then (`--no-build`):

| filter | result | reds |
|---|---|---|
| `ActMechanicsTests|ActCycleTests|ActRungCeilingTests|ActBandTests|ActRelocationTests` | **34 / 37** | 3, all pre-existing: the two `ActMechanics` tests read the missing `finish.penetrative.her`; `ActCycleTests.APublicPlace…` |
| `Phase3FinalBatchTests` (new) | **2 / 2** | — |
| `SiblingInterestLintTests` | **4 / 4** | — |
| `PackValidityTests|PackCatalogValidationTests|ObservabilityCatalogueTests|ConsequenceWiringTests` | **19 / 20** | 1, pre-existing: `ThirtyBeatDrivenRun` dies on `DRAMA-CFG-002: Prologue … declares no such location` |
| family classes (`AffairFling|Awakening|Stag|Cuckold|Concealment|S4WatcherArc|ThemeFocusAct|SceneFrameState|PublicFacade`) | **149 / 162** | 13, all pre-existing and mechanistically accounted for: the Party setup declares no locations (`…TheActsAreReachable…` ×3, `Cuckold.LevelProofC`, `AffairFling.LevelProofD`), the missing finish files (`ConcealmentContent` ×3, `Awakening` ×4), and `AffairFling.LevelProofB` whose fixture adds an `intimacy-step` to `fling.first-time`, whose pack gate is `not exists(fact('intimacy-step'))` — the act files and the fling fixture are untouched by this batch |

Updated pins: `ActMechanicsTests` (variant count 18 to 90, iterates `AllBaseActs`), `ActRungCeilingTests` (18 to 90),
`ActRelocationTests` (`AllBaseActs` × registers keep the base's destination policy — new test),
`ActCycleTests` (the shy wife's exact eligible list now includes the three `act.gaze.*` rows),
`D136HisStateTests` (48 to 120 act files), `AffairFlingCompleteTests` (act table 9 to 13 with the four new rows; affair
count 5 to 9; the fixture's `GateState` knows the register ids), `ConsequenceWiringTests` (325 to 425 storylets; falls-flat
stays 65), `SiblingInterestLintTests` (scope +6 families, `ExpectedGroups` 29 to **67**).

New pins (`Phase3FinalBatchTests`): (a) all 28 small-family registers share their base's gate, roles, band and tags,
write the base's committed fact and add exactly one delta; (b) all 90 act variants share their base's gate/tags/band,
carry the base's `intimacy-step` + register fact + the base's deltas verbatim, and the same betrayal weight.

### 18.6 Deviations and open items

1. **Output directory denied again** (same as §17 note 3): the harness could not create
   `artifacts/tmp/phase3d/out/working`; `convert` wrote to `tmp/phase3d-out3` (the source copy and the repoint script stay
   under `artifacts/tmp/phase3d/`).
2. **The 24 restated bases carry a mojibake em dash** (cp1252 E2 80 94 read as three characters) in their must-include
   clauses; the variants emit the clean em dash, exactly as the 18 first-batch variants already do. The authored bases
   were NOT edited (out of scope); this is a pre-existing content defect worth a cleanup pass.
3. **The brief's act list was partly wrong, and the real one was used:** it named `act.missionary` (real id
   `act.penetrative.missionary`) and omitted `act.breast` and `act.grind.her`. The list used is the real one
   (`content/drama/Storylet/act.*.md` minus the six already varied) — 24 rungs, matching the brief's "24 remaining".
4. **No `register{kind}` fact** for the small families (same as batches 2-3): each row writes its base's committed fact;
   a new unconsumed type would trip the orphan audit. §8's "different facts (`act-register{kind}…`)" is honoured only for
   the act family (the fact that already exists).
5. **Family-level lint collisions remain** where two different pivots share a top dim (§18.4). Closing them means
   re-pricing bases, which no batch has done.
6. **Not re-stamped here:** the HOLISTIC page and `CHARACTER-DRIVEN-OUTCOMES-PLAN.md` §7 (the lead coordinates the phase
   set, as in §16/§17 note 5). **Phase 3 is complete:** all measured pivots and all thirty act rungs are covered.

---

## 19. Correction — the two grind rungs are hip-to-hip, not thigh-riding (2026-12-02, operator)

The operator read the family and corrected the act itself: `act.grind.clothed` (1g) is *"them rubbing and grinding
their hips together, cock and pussy against each other over the clothes, their hips pushed together, not her humping
his leg"*, and `act.grind.naked` (2e) is *"them rubbing their cock and pussy, her wet pussy sliding up and down his hard
cock, not her rubbing on his thigh like a teenager"*. The authored payloads said the opposite — clothed: *"her back to
the wall or the door, one of his thighs between hers"*; naked: *"her straddling his thigh, grinding herself against
it"*.

**Landed 2026-12-02, pack `drama-core@1.9.20`.**
- **Bases:** clothed body = *"both of them dressed, her hips pushed into his, his cock pressed hard along her through
  the cloth, the whole length of them grinding"*; naked body = *"both naked, her pussy sliding up and down the length of
  his cock, wet along him, her hips rolling into the drag"*. Both must-includes name the contact, and the 2e one carries
  the depth guard — *"nothing between them and neither of them inside the other"* — so bare grinding cannot be written
  as the penetration that follows it. Hands/sound/response/pacing adjusted to match; the stop lines are unchanged.
- **The six register rows** (`*.hesitant/hungry/performative`) are regenerated from the same text; only `response`
  changes (base + the register's sentence), exactly as §9.1 designs it.
- **The converter:** `ActRegisterConverter.BaseActs` (clothed) and the naked entry restate the bases, so the same
  strings are in the spec a future `convert` emits from. This is the only place the register rows can be edited — the
  published `act.*.md` variants are generated.
- **Mojibake:** the two bases' untouched contract clauses carried JSON-escaped `â€"`; repaired here (14 other act bases
  still carry it — not this correction's scope).

**Evidence:** `GrindContentTests` (new, 4 cases) — each base names the contact and never says "thigh"; each register of
each base keeps the base's hands/body/sound/pacing/stop line, changes only the response, and carries the base's clauses
verbatim. `Phase3FinalBatchTests` 2/2 green; `Pack_ManifestHash_MatchesTheEntryPayloads` green at 1.9.20 (847 entries,
hash `0baca319…`). No engine code changed.

**Owed:** `drama-seed` + a new session (the dev DB still serves 1.9.19) — the acceptance night reads a drawn 1g/2e whose
prose is hips-together cock/pussy, not a thigh. Open for the operator: `act.grind.her` (4c) is his hand to her orgasm,
not a grind, and `FinishOptionMetadata` still offers *"His Thigh"* as a her-finish place for the `grinding` family.

**Later the same day (§19a).** The operator then ruled the model behind the correction: an act is a KIND of act, and the
position and the state of dress are staging, not identity. The staging moved out of the act rows into data
(`ActStaging`, pack `1.9.21`); the two grind rows now state the contact only, and the contract composes `Staged: …` from
the place's surfaces and undress limit. The next content pass — including the extractor's missing code→act vocabulary as
gate zero — is scoped in `ACT-STAGING-AND-NEXT-CONTENT-PASS.md`.
