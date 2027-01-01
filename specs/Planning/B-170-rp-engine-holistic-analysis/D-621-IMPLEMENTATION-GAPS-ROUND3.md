# D-621 — Round 3 Implementation Audit, Validation, Fix Plan & Coding-Agent Handover

**Date:** 2027-01-01
**Status:** READY FOR OPERATOR APPROVAL & CODING-AGENT EXECUTION (R3W1–R3W8 code/content/tests; R3W9 live acceptance strictly opt-in behind separate operator authorization per DQ-17 = A)
**Audited baseline:** Commit `2df997e1` (`Husband Agengy Round 1`, clean working tree), pack `drama-core@2.0.50` (983 entries, payload hash `c8df98a0ce003e54bb1be5046ee89fd6151efdb89c09fb0af5d4581f5683bf5b`).
**Live sessions verified against dev DB:**
- `5ab5552d-7455-4f29-b4b3-74305210995a` (M3B caring-swinger, seed `-424814440817248545`, head 19) — notes: `artifacts/analysis/5ab5552d-beat-by-beat-notes.md` (**S7, S8, D-623**)
- `e686b98e-e63d-47c4-bd92-b7ba76441063` (observer/voyeur, head 11) — notes: `artifacts/analysis/e686b98e-beat-by-beat-notes.md` (**E7, E8, E9, E10, Operator Ruling on `conceal.watcher.trail`, cross-refs F9/F14/F16**)
- `b5d2f0d1-e728-410d-b664-4e7da3b97805` (M2A observer, seed `7465577684448317490`, failed at step 7) — report: `artifacts/tmp/harness/r2-09-m2a/report.json` (**D-624**)
**Authority:** Every claim is verified directly against `DreamGenClone.Web/data/dreamgenclone.dev.db` via `DreamGenClone.DbQuery`, working-tree C# and `content/drama/` files, and targeted tests, tagged `[code]`, `[journal]`, `[test]`, or `[inference]`.
**Reference docs:** [DRAMA-ENGINE-INTENT.md](DRAMA-ENGINE-INTENT.md); `DECISIONS.md` (D-621, D-621a–D-621s); [HUSBAND-AGENCY-PLAN.md](HUSBAND-AGENCY-PLAN.md); [D-621-IMPLEMENTATION-GAPS-ROUND2.md](D-621-IMPLEMENTATION-GAPS-ROUND2.md); [CHARACTER-DRIVEN-OUTCOMES-PLAN.md](CHARACTER-DRIVEN-OUTCOMES-PLAN.md) (§5/§7); [ENCOUNTER-ENGINE-REFERENCE.md](ENCOUNTER-ENGINE-REFERENCE.md); [ENCOUNTER-ACT-SELECTION-ORDER-COOLDOWN-SPEC.md](ENCOUNTER-ACT-SELECTION-ORDER-COOLDOWN-SPEC.md); [DRAMA-BACKLOG.md](DRAMA-BACKLOG.md) (D-608, D-621, D-623, D-624).

---

## 0. Executive Summary & Issue Validation Matrix

All stated issues from `5ab5552d` (**S7, S8, D-623**), `e686b98e` (**E7, E8, E9, E10, Operator Ruling on `conceal.watcher.trail`, F14/F16**), and `b5d2f0d1` (**D-624**, R2-09 live verification failure) were **independently verified** against the live SQLite journal and current source code. **100% of the stated symptoms are real, reproducible defects** — and tracing the full pipeline (P7) uncovered **six deeper root causes** that explain why multiple seemingly separate symptoms happened together:

1. **S7 (`5ab5552d` step 7 — Dean gave the key and left while Ken stayed seated)** was caused by two hidden `ContractBuilder` bugs colliding with the unanchored S8 contract: `BeatIsAboutTheOtherMan` matches *any* `theme:*` tag (including `theme:stag-vixen` on 18 husband-initiated storylets!) and injected *"In this beat the other man is Dean, and he is who this beat is about... Anyone else in the room is background - present, not a party - and takes no part in it"* directly into Ken's facilitator beat, while `PairPlacementIntegrity.MoversOf` ignores `withdraw('`, causing `ScenePlaceClause` to inject *"do not move anyone out of it"* right above `stopCondition: "he has withdrawn from it"` (`[journal; code]`).
2. **D-623 (`5ab5552d` steps 7–19 — encounter stuck in clothed touch & watch for 13 beats on an `actBudget: 2` frame)** was caused by three compounding bugs: (a) `world.commit.a-private-room.md` requires static `agent(wife).disposition.riskTolerance >= 45`, which permanently locks out **100% of `wife.devoted` (20–40) and `wife.reserved` (15–35)** (Becky is `28.15` while her arousal reached `100.0`!); (b) `StoryletSelector.ApplyLadderOwnsTheOpenAct` early-returns `false` unconditionally as soon as `FinishPending == true`, dropping open-encounter protection when neither a finish nor a route is eligible; and (c) `ApplyNoWatchExclusion` omits `husband.look-for-wife`, `husband.watchful`, and `husband.hears-something`, so at step 12 `husband.look-for-wife` walked Ken right back from `garden` into the room he had just given them (`mode: 'no-watch'`) and started a `watch` thread (`[journal; code]`).
3. **E7a (`e686b98e` step 7) and D-624 (`b5d2f0d1` step 7)** share the **exact same root cause**: at step 6 (`cover.pair.take`, `living-room`), `HusbandWitness` resolved `heard` -> prose wrote Ken hearing them -> the extractor emitted a `Prose/Public` `overheard` fact while all three were in `living-room`. On step 7, `WatcherTrailCue.Pending` returned `true` on `fresh == true` **before** checking co-location (`husband.LocationId == wife.LocationId`), and `conceal.watcher.trail.md` checked `not together(husband, wife)` (true because of dyad `cover`) instead of `not colocated(husband, wife)` — force-reserving `conceal.watcher.trail` in the exact same room (`[journal; code]`).
4. **E10 / F16 (`e686b98e` step 11 — voyeur husband STILL did not follow after `world.commit.a-private-room`)** was caused by a D-608 regression left inside `conceal.watcher.follow{,.hunting,.ashamed}.md`: at step 11, BOTH `conceal.watcher.follow` and `conceal.watcher.trail` failed **solely on `["hidden(husband)"]`** because D-608 had inverted `hidden(husband)` to `not hidden(husband)` instead of removing it — making `StoryletSelector.ApplyWatcherFollowReservation`'s D-609 concealed-watcher carve-out dead code! Additionally, `HusbandWitness.Resolve` returns `null` for a concealed husband, so an already-concealed watcher at the origin room got **no** `observed-interaction{kind: 'departure'}` on `world.commit.a-private-room` (`[journal; code]`).
5. **E8 (`e686b98e` beats 8–9) + F14 (`f16be111` beats 8–9 — no husband channel on covered facade acts):** For a concealed watcher (E8), `WatcherPov.AgentId` calls `concealment.Perceives(husband, wife)`, which treats a waist-down `scope: 'facade'` sideboard cover as 100% opaque (identical to a private `blanket`). For an open observer (F14 — which becomes the default beat-8/9 path once R3-03 stops `trail` from firing in the same room!), `HusbandWitness.Resolve` rejects all `PublicContact.Covered` / ladder beats outright, silencing even the audible/above-cover public surface (`[journal; code]`).
6. **E7b (`e686b98e` step 7 — covert prose invented a kiss & ignored waist-down cover) + D-624 (`b5d2f0d1` step 7 verifier rejections):** `ContractBuilder` appends `SceneBrief`'s `"someone heard"` must-not directly onto sound-cued watcher beats (`"the sound he followed"`); `FactReconciler` / `MustNotFactFamilies` matches `"another character touching either of them"` (a third-party clause) against `forbidden-touch` between the bound `wife` and bound `other`; and `conceal.watcher.*` contracts lack an explicit no-unplayed-kiss guard and active facade cover-zone geometry (`[journal; code]`).

### Validation & Classification Table (Drama Protocol P2)

| R3 ID | Severity | Stated Issue(s) | Validation | P2 Classification | Primary Root-Cause Site(s) |
|---|---|---|---|---|---|
| **R3-01** | BLOCKER | **S7, S8** (`5ab5552d` step 7) | **VALIDATED** `[journal; code]` | **IMPLEMENTATION BUG + OPERATOR RULING (S8)** | `ContractBuilder.cs:511,4140`, `PairPlacementIntegrity.cs:48`, `facilitate.give-the-room{,.eager,.reluctant}.md` |
| **R3-02** | BLOCKER | **D-623** (`5ab5552d` steps 7–19 stall) | **VALIDATED** `[journal; code]` | **IMPLEMENTATION BUG + CONTENT BUG** | `world.commit.a-private-room.md:16`, `StoryletSelector.cs:2171,6219`, `PrivateRouteContentTests.cs:33` |
| **R3-03** | BLOCKER | **E7a** (`e686b98e` step 7), **D-624** (`b5d2f0d1` step 7), **Trail Ruling #1** | **VALIDATED** `[journal; code]` | **IMPLEMENTATION BUG** | `WatcherTrailCue.cs:92,111`, `conceal.watcher.trail.md:16`, `StoryletSelector.cs:6346`, `EncounterSeam.cs:244` |
| **R3-04** | BLOCKER | **E10, F16** (`e686b98e` step 11), **Trail Ruling #2 & #3** | **VALIDATED** `[journal; code]` | **IMPLEMENTATION BUG (D-608 regression)** | `conceal.watcher.follow{,.hunting,.ashamed}.md:16`, `DiscoveryObservation.cs:101` |
| **R3-05** | HIGH | **E9** (`e686b98e` step 10 private route — no husband channel) | **VALIDATED** `[journal; code]` | **IMPLEMENTATION BUG** | `WatcherPov.cs:92,145`, `HusbandWitness.cs:157`, `ContractBuilder.cs:1547,3098`, `DramaStepOrchestrator.cs:1244,1719` |
| **R3-06** | HIGH | **E8** (`e686b98e` steps 8–9) + **F14** (`f16be111` steps 8–9) | **VALIDATED** `[journal; code]` | **IMPLEMENTATION BUG (E8) + NARROW R3/Q8 AMENDMENT (F14, D-534 preserved)** | `WatcherPov.cs:111,179`, `HusbandWitness.cs:96,178`, `ContractBuilder.cs:1547,3098` |
| **R3-07** | HIGH | **E7b** (`e686b98e` step 7 covert kiss/cover) + **D-624** (`b5d2f0d1` step 7 verifier) + **F10** | **VALIDATED** `[journal; code]` | **IMPLEMENTATION BUG + CONTENT BUG** | `ContractBuilder.cs:531,786`, `ContractContradictionGuard.cs`, `FactReconciler.cs:1252`, `conceal.watcher.{trail,follow*,take*}.md` |
| **R3-08** | MEDIUM | Affected test updates, new consumer tests, pack `2.0.51`, seed | **VALIDATED** `[test]` | **TEST & PACK MAINTENANCE** | `PrivateRouteContentTests.cs`, `ConcealmentContentTests.cs`, `WatcherTrailTests.cs`, `HusbandDispositionTests.cs`, `content/drama/pack.json` |
| **R3-09** | HIGH (Gated) | **R2-09** live verification (M2A + M3B) | **OPEN / GATED** `[journal]` | **LIVE ACCEPTANCE (OPT-IN, DQ-17 = A)** | SessionHarness (ONLY after explicit operator authorization) |

---

## 1. Blockers (Must Fix Before Re-Attempting Live Acceptance)

### R3-01 (BLOCKER) — `facilitate.give-the-room*` Mis-Staged Dean as Giver/Leaver (S7) & Must Re-Stage to Leaving the Space (S8)

- **Journal evidence `[journal]` (`5ab5552d` step 7, `facilitate.give-the-room.eager`):**
  - Selected cleanly by Ken (`agentDirection.chosenAgentId = e5043e83...`, utility `1.0`, `positions = [Ken]`). Engine effects committed `facilitated{a: Ken, b: 'wife', what: 'give-the-room', mode: 'no-watch'}`, `opportunity-change{to: 'long', why: 'husband-left'}`, and `withdraw('husband')` (moving Ken to `garden`).
  - Yet the rendered scene had **Dean** take a brass key from his trouser pocket (*"It's mine while I'm under this roof"*), offer the lockable room to Becky *and Ken*, and walk away to the hearth, while **Ken's private** said *"I'll stay in my seat and let her have the room."* Attempt 1 passed verification with `violations: []`.
  - Inspecting `PlanJson.positions[0].contract` on step 7 exposed **two injected contradictory clauses** sitting right next to the unanchored `"he"` storylet text:
    1. `"This beat happens in Living and Dining Room: the page opens there and stays there. Do not open in another place and do not move anyone out of it."`
    2. `"In this beat the other man is Dean, and he is who this beat is about: she is drawn to HIM, so her attention, her words and everything the beat stages are aimed at Dean and at nobody else. Anyone else in the room is background - present, not a party - and takes no part in it."`
- **Code root causes `[code]`:**
  1. **`ContractBuilder.BeatIsAboutTheOtherMan` (`ContractBuilder.cs:4140-4161`)**: line 4154 matches **any** `theme:*` tag (`tag.StartsWith("theme:", StringComparison.Ordinal)`), with no initiator check. **18 husband-initiated storylets** carry a `theme:*` tag (`facilitate.give-the-room*`, `facilitate.look-away*`, `facilitate.retire-early`, `facilitate.encourage-him`, `facilitate.arrange-to-watch`, `facilitate.ask-for-it`, `facilitate.stay-the-night`, `stag.*`, `humiliate.admit-it`). Every one of them silently injects `TheOtherManIsTheTargetClause` into the husband's own contract, demoting the husband to `"background - present, not a party - and takes no part in it"`.
  2. **`PairPlacementIntegrity.MoversOf` (`PairPlacementIntegrity.cs:48-77`) vs `ContractBuilder.ScenePlaceClause` (`ContractBuilder.cs:511-514, 2794-2799`)**: `MoversOf` scans only `"move_to('"` and `"move('"`, ignoring `"withdraw('"`. So `ContractBuilder.cs:513` passes `movement: false` on `facilitate.give-the-room*` and `facilitate.retire-early`, emitting `"do not move anyone out of it"` — directly contradicting `withdraw('husband')` and `stopCondition`.
     - **CRITICAL TRAP TO AVOID `[code: PairPlacementIntegrity.cs:109-145]`:** Do **NOT** add `"withdraw('"` to `PairPlacementIntegrity.MoversOf`! `StateCommitter.cs:481` passes `MoversOf` into `PairPlacementIntegrity.Filter` as `beatMovers`, and line 109 (`if (beatMovers.Contains(move.AgentId)) { kept.Add(move); continue; }`) returns **before** the R2-06 authored-withdrawal prose-move-back guard (`plannedMoverIds`) at line 122! Adding `"withdraw('"` to `MoversOf` would silently break R2-06!
  3. **Missing bound-husband actor anchor on `content:facilitate` beats (`ContractBuilder.cs:531-545`)**: D-313 (`HusbandWatcherClause`) and D-589 (`CameraSubjectClause`) anchor the bound husband by name and forbid another man/guest from taking his part; `content:facilitate` lacks that anchor.
  4. **Operator ruling S8 (`5ab5552d-beat-by-beat-notes.md`)**: `facilitate.give-the-room`, `.eager`, and `.reluctant` currently stage *"his own bed, the key, the only door in the house that locks"* — wrong for a party/shared room and wrong per operator ruling.
- **Required fix:**
  1. **`ContractBuilder.BeatIsAboutTheOtherMan` (`ContractBuilder.cs:4140`):** return `false` immediately whenever `string.Equals(storylet.Payload.Initiator?.Role, DramaRoles.Husband, StringComparison.Ordinal)`.
  2. **Withdrawal place clause (separate from `MoversOf`!):** add `PairPlacementIntegrity.WithdrawersOf(StoryletEntry)` (scanning `"withdraw('"`) and a `SceneWithdrawalPlaceClause(string label, string departingName)` in `ContractBuilder` (e.g., *"This beat opens in {label}: {departingName} leaves {label} during the beat so the others are left there without him; nobody else relocates out of {label}."*). Keep `PairPlacementIntegrity.MoversOf` unchanged so R2-06 (`PairPlacementIntegrityTests` + `StateCommitterTests`) remains 100% enforced!
  3. **Bound-husband facilitator anchor (`ContractBuilder.cs:546`):** for `content:facilitate` storylets initiated by `husband` on the husband's position, inject `HusbandFacilitatorClause(request)` (naming `{husband}` as the husband who makes the facilitating move / withdraws) and `HusbandFacilitatorSubstitutionProhibition(request)` (forbidding `{other}` or any background guest from making the move or withdrawing in `{husband}`'s place).
  4. **`ContractContradictionGuard.Validate` (`ContractContradictionGuard.cs`):** add two new `DRAMA-CFG-006` checks:
     - a `husband`-initiated storylet must never carry `OtherManImpersonationProhibition` / `"In this beat the other man is ... and he is who this beat is about"`;
     - a storylet carrying a `withdraw(` effect must never carry `"do not move anyone out of it"`.
  5. **Re-stage `facilitate.give-the-room.md`, `facilitate.give-the-room.eager.md`, `facilitate.give-the-room.reluctant.md` (per S8):**
     - Replace the key/bed/lockable-door contract text with **the husband deliberately excusing himself and leaving the room or space where his wife and the other man are, so the two of them are left there without him** (preserving `"The register is eager:"` and `"The register is reluctant:"` prefixes required by `HusbandDispositionTests.cs:128`).
     - Update `## Description` and `title` to match leaving the space (still naming `facilitated what=give-the-room mode=no-watch`).
     - Clarify the stale must-not `"the wife or the other man seeing or hearing about this act before the beat lets them"` -> `"the husband naming or explaining his ulterior motive for leaving, or confronting them"` (they naturally see him excuse himself and leave the room; what stays unspoken is *why* he is leaving them together).
     - Keep all CEL `preconditions`, `intention`, `interest`, and `effects` (`opportunity >= 60`, `opportunity-change{to:'long', why:'husband-left'}`, `facilitated{what:'give-the-room', mode:'no-watch'}`, `withdraw('husband')`) intact.

---

### R3-02 (BLOCKER) — `5ab5552d` Encounter Stall at Clothed Touch & Watch (D-623)

- **Journal evidence `[journal]` (`5ab5552d` steps 6–19):**
  - Step 6 (`cover.pair.take`) opened `enc:6:1` in `living-room` behind `living-room.drinks-sideboard` (`policy.public.covered.brief`, `actBudget: 2`, `mayRouteToPrivate: 1`, `finishAllowed: 1`).
  - Step 7 (`facilitate.give-the-room.eager`) moved Ken to `garden`; `encounter-frame` updated `husbandRole: Absent` (guests `guest-1;guest-3;host` remained in `living-room`, keeping `Public/Covered/Absent/Brief`, `actBudget: 2`).
  - Steps 8 & 9 landed 2 `1f` acts (`act.touch.clothed.other`, `act.touch.clothed.other.hungry`) — exhausting `actBudget: 2` (`brief.beatsRemaining = 0`, `FinishPending = true` from step 10 onward).
  - At every step 10–19:
    - `finish.him` was ineligible (`["finish:no-permitted-move"]` — `1f` is a warm-up in no finish family, `FinishMoveSelector.cs:402`);
    - `act.manual.him` (`3a`, `Bare`) failed `["exposure:bare-contact-not-allowed-here"]` in `living-room` (step 11; on steps 12/13/16/17 `EligibilityJson` recorded the re-selection report with `PickedStoryletId` — in the baseline proposal pool Becky never proposed `act.manual.him`);
    - `brief.slip-away` failed `["fact:scene-open", "fact:scene-close"]` (pre-encounter opener only);
    - **`world.commit.a-private-room` failed EVERY SINGLE STEP 10–19 SOLELY on `["agent(wife).disposition.riskTolerance"]`** — Becky (`wife.devoted`) has static genesis `riskTolerance = 28.15 < 45`, while her arousal rose from `66.43` (step 10) to **`100.0`** (step 19) and `arousal >= 45`, `tension >= 35`, `attraction >= 55` ALL passed from step 10 onward!
    - Meanwhile, on steps 12, 13, 16, 17, `husband.look-for-wife` (utility `0.808`), `husband.watchful` (`0.864`), and `husband.hears-something` (`0.864`) survived into the open encounter and outscored Becky (`0.47–0.60`) and Dean (`0.51–0.65`) — with step 12 `husband.look-for-wife` walking Ken **back from `garden` into `living-room`** despite his step-7 `mode: 'no-watch'` withdrawal!
- **Code & content root causes `[code]`:**
  1. **Static `riskTolerance >= 45` gate on `world.commit.a-private-room.md:16`:** Across `content/drama/CharacterPreset/wife.*.md`, `wife.reserved` has `riskTolerance` **15–35** (0% eligible ever), `wife.devoted` has **20–40** (0% eligible ever), `wife.conflicted` has **30–50** (75% blocked), `wife.drifting` has **35–55** (50% blocked), and `wife.curious` has **40–60** (25% blocked). Because `disposition.riskTolerance` is static (never raised by acts), any devoted/reserved/cautious wife who opens a covered facade encounter is **permanently trapped in a 1f loop** — unable to do bare contact in public AND unable to move to a private room! In world logic this is inverted: going to a private room with a closing door is the *discreet / lower-risk* option, not a high-risk exhibitionist move.
  2. **Unconditional `if (request.Scene.FinishPending) return false;` in `StoryletSelector.ApplyLadderOwnsTheOpenAct` (`StoryletSelector.cs:2171-2174`):** Lines 2231 and 2263 of `ApplyLadderOwnsTheOpenAct` *already* preserve promoted finishes (`finishIsPromoted`) and D-284 exit relocations (`sceneExitNeeded || coverBlockedEscalation`). Returning `false` unconditionally whenever `FinishPending` is true drops all open-encounter protection whenever the budget is spent and neither a finish nor a route is immediately eligible — letting `husband.look-for-wife`, `husband.watchful`, and `husband.hears-something` hijack the open encounter.
  3. **Incomplete `ApplyNoWatchExclusion` (`StoryletSelector.cs:6219-6245`):** Excludes only `conceal.watcher.*`, `watch.*`, and `facilitate.arrange-to-watch.covert`, leaving `husband.look-for-wife`, `husband.hears-something`, and `husband.watchful` eligible during an open encounter after the husband explicitly withdrew / gave them space (`facilitated{mode: 'no-watch'}`).
  4. **Pre-existing D-621 Slice 2 test drift verified `[test]`:** `PrivateRouteContentTests.PrivateRoomCommit_IsScenarioGenericAndPreservesConcealment` (`PrivateRouteContentTests.cs:33`) currently fails because it still asserts `"hidden or unnoticed"` which D-621 Slice 2 intentionally removed from `world.commit.a-private-room.md`.
- **Required fix:**
  1. **`content/drama/Storylet/world.commit.a-private-room.md:16`:** Remove `and agent(wife).disposition.riskTolerance >= 45` from `preconditions`, keeping `present(wife) and present(other) and together(wife, other) and agent(wife).affect.arousal >= 45 and agent(wife).affect.tension >= 35 and dyad(wife, other).attraction >= 55`. (Update comment in `PrivateRouteTests.cs:135`; its `warmPair: false` test still fails on cold arousal/tension/attraction and stays green.)
  2. **`StoryletSelector.ApplyLadderOwnsTheOpenAct` (`StoryletSelector.cs:2171`):** Do **not** skip open-act ownership merely because `FinishPending == true`! Only return `false` when an eligible promoted his-finish OR an eligible D-284 scene-exit route (`SceneExitRouteNeeded && eligible encounter relocation`) is actually present in `evaluations` to take the beat; otherwise let the pass run (keeping its existing preserve branches for promoted finishes, relocations, concealment, and S2/S3 husband seam moves, while excluding non-encounter household/watchful/search beats).
  3. **`StoryletSelector.ApplyNoWatchExclusion` (`StoryletSelector.cs:6219-6245`):** When `HasNoWatchMarker` is true AND `request.Scene is { IsOpen: true }`, also exclude `husband.look-for-wife`, `husband.hears-something`, and `husband.watchful` with the no-watch failure reason. Once `scene-close` commits, `HasNoWatchMarker` clears automatically (`EncounterSeam.cs:58`), restoring all three beats after the encounter.
  4. **`PrivateRouteContentTests.cs:33`:** Update the stale `"hidden or unnoticed"` assertion to match the D-621 Slice 2 witness-resolved departure contract (`"plausible cover for leaving"` / `"resolved witness outcome"`).

---

### R3-03 (BLOCKER) — `conceal.watcher.trail` Falsely Fires in the Same Room Right After `cover.pair.take` (E7a, D-624, Operator Ruling #1)

- **Operator ruling (2027-01-01, `e686b98e-beat-by-beat-notes.md`):**
  > *"`conceal.watcher.trail` should NOT follow `cover.pair.take` if the husband is in the same room. In e686 the trail fired at beat 7 right after the cover beat (beat 6) while Ken was in the same room and could already see them — that firing is wrong. The trail is for following/trailing, not for watching from the same room he is already in."*
- **Journal evidence `[journal]` (identical failure in BOTH `e686b98e` step 7 and `b5d2f0d1` step 7):**
  - At step 6 (`cover.pair.take`, `living-room`), Becky, Dean, and Ken are all in `living-room`. `HusbandWitness` resolved `perception: heard`, `knowledge: knows`, `response: thrills` -> the prose wrote Ken hearing Becky/Dean -> prose extraction emitted `overheard {a: Becky, by: Ken, ...}` (`Provenance: Prose`, `Channel: Public`).
  - At step 7, `WatcherTrailCue.Pending` returned `true`, `conceal.watcher.trail` passed preconditions, and `ApplyWatcherTrailReservation` excluded every other candidate (`act.touch.clothed*`, `facilitate.arrange-to-watch.covert`, `husband.*`) with `"watcher:trail-reserved"`!
  - In `b5d2f0d1` step 7 (**D-624**), forcing `"He leaves the place he was in and follows them to where they are"` + `"Its first new movement is Ken's"` while all three were still in `living-room` caused the writer to fail verification 3 times (`DRAMA-VER-001`, harness exit 4), aborting M2A before any private departure could occur!
  - In `e686b98e` step 7 (**E7**), it forced Ken into `concealed{cover: dark}` inside `living-room`, which then cascaded directly into **E8, E9, and E10**!
- **Code & content root causes `[code]`:**
  1. **`WatcherTrailCue.Pending` (`WatcherTrailCue.cs:111-125`):**
     ```csharp
     if (fresh)
     {
         return true;
     }
     if (!cue || ... || string.Equals(husband.LocationId, wife.LocationId, StringComparison.Ordinal) || ...)
     ```
     Because `if (fresh) return true;` executes **before** the co-location (`husband.LocationId == wife.LocationId`) and concealment (`IsConcealed(husband)`) guards, any fresh `overheard` on `stepIndex - 1` bypasses co-location completely!
  2. **`content/drama/Storylet/conceal.watcher.trail.md:16`:** Precondition checks **`not together(husband, wife)`** instead of **`not colocated(husband, wife)`**. Under D-340 (`CelFunctions.Together`, `CelFunctions.cs:238`), `cover.pair.take`'s dyad `cover` makes `together(husband, wife) == false` even though `colocated(husband, wife) == true` (both in `living-room`)!
  3. **`Prose`-originated `overheard` accepted as a load-bearing departure/trail cue (`WatcherTrailCue.cs:92`, `StoryletSelector.cs:6346`, `EncounterSeam.cs:244`):** Violates Drama Engine Hard Rule #6 (*"The prose model never decides a load-bearing outcome"*). Even after fixing co-location, a same-room `Prose` `overheard` extracted on step 6 (`cover.pair.take`) stays in `state.Facts` after `cueCutoff`, so if Ken later *misses* a step-10 departure to `bunkies`, that stale step-6 same-room prose `overheard` would falsely unlock `trail`/`follow`! Every existing `overheard` test fixture (`WatcherTrailCueTests`, `WatcherTrailTests`, `CrossingContentTests`) uses `Provenance == "Engine"` (`husband.hears-something` / `husband.listens`).
- **Required fix:**
  1. **`WatcherTrailCue.Pending` (`WatcherTrailCue.cs:80-125`):**
     - Move the location & concealment checks **above** `if (fresh)`: require `wife.LocationId is not null && husband.LocationId is not null && !string.Equals(husband.LocationId, wife.LocationId, StringComparison.Ordinal)` and `!ConcealmentState.InForce(facts, stepIndex).IsConcealed(husband.AgentId)` for **both** fresh and repeat cues! (Keep the `wife.LocationId == other.LocationId` check on the repeat branch so `WatcherTrailCueTests.cs:90` — fresh slip before `other` arrives — stays green!)
     - Restrict `isOverheard` to `string.Equals(fact.Provenance, StateCommitter.Provenance, StringComparison.Ordinal)` (`"Engine"`).
  2. **`StoryletSelector.HasPerceivedDepartureCue` (`StoryletSelector.cs:6346`) & `EncounterSeam.HasFreshDepartureCue` (`EncounterSeam.cs:244`):** Restrict the `overheard` branch to `Provenance == "Engine"` (`StateCommitter.Provenance`) so prose-extracted same-room overheard lines never masquerade as cross-room departure cues.
  3. **`content/drama/Storylet/conceal.watcher.trail.md:16`:** Replace `not together(husband, wife)` with **`not colocated(husband, wife)`** (matching `conceal.watcher.follow*.md`).
     - **Shared-primitive check:** When Ken IS in a different room during `cover.pair.take` (e.g., he is in `kitchen` or the pair relocated rooms to take cover under D-601), `not colocated(husband, wife)` IS `true`, so `trail` still fires cleanly. When Ken is in the same room during `cover.pair.take`, `trail` does NOT fire — leaving S2 open for `facilitate.arrange-to-watch.covert` (voyeur) or the pair's covered act!

---

### R3-04 (BLOCKER) — Already-Concealed Voyeur Cannot Follow After `world.commit.a-private-room` (E10, F16, Operator Ruling #2 & #3)

- **Operator ruling (2027-01-01, `e686b98e-beat-by-beat-notes.md`):**
  > *"`conceal.watcher.trail` should also fire after `commit-private-room` — the voyeur follow: he follows the pair after they commit to the private room. So there could be 2 trail beats or just 1 — one after the cover and one after the private-room commit, or just the private-room one — depending on the husband's stats (the voyeur path)."*
- **Journal evidence `[journal]` (`e686b98e` steps 10–11):**
  - At step 10 (`world.commit.a-private-room`, `living-room` -> `bunkies`), Ken was `concealed{cover: dark}` in `living-room`; `HusbandWitness` was `null`, so **no** `witness-response` and **no** `observed-interaction{kind: 'departure'}` committed.
  - At step 11 (`act.oral.her`, `bunkies`), `EligibilityJson` proved the exact cause of E10:
    - `conceal.watcher.follow`: `eligible = 0`, `failed = ["preconditions"]`, **`failedClauses = ["hidden(husband)"]`** (every other clause passed!);
    - `conceal.watcher.trail`: `eligible = 0`, `failed = ["preconditions"]`, **`failedClauses = ["hidden(husband)"]`** (every other clause passed!).
- **Code & content root causes `[code]`:**
  1. **D-608 overcorrection in `conceal.watcher.follow{,.hunting,.ashamed}.md:16`:** D-608 Q5 (`DRAMA-BACKLOG.md:6476`) intended to *remove* the `hidden(husband)` prerequisite so an unconcealed husband could also follow — instead it replaced `hidden(husband)` with **`not hidden(husband)`**, inverting the gate and breaking every already-concealed watcher! That directly contradicts `StoryletSelector.ApplyWatcherFollowReservation` (`StoryletSelector.cs:6252`), which explicitly preserves `var concealed = HusbandConcealed(request)` as the D-609 concealed-watcher carve-out.
  2. **Concealed-watcher departure cue gap (`DiscoveryObservation.cs:101-160` + `HusbandWitness.cs:112`):** `conceal.watcher.follow*.md:16` requires `(observed-interaction{kind:'departure'} or overheard or slipped-away)`. If the husband became concealed via `conceal.watcher.take` (no `overheard`, no `slipped-away`) and the pair then relocates via `world.commit.a-private-room` (writes no `slipped-away`), `HusbandWitness.Resolve` returns `null` because `concealment.IsConcealed(husband) == true` — so `DiscoveryObservation` writes **no** `observed-interaction{kind: 'departure'}`, and `conceal.watcher.follow*` STILL fails its cue precondition even after `not hidden(husband)` is removed!
- **Required fix:**
  1. **`content/drama/Storylet/conceal.watcher.follow.md`, `.hunting.md`, `.ashamed.md`:** **Remove `and not hidden(husband)`** from `preconditions` (neither requiring nor forbidding `hidden(husband)`). Keep `not colocated(husband, wife)` (which prevents re-firing once `move_to('husband', 'wife')` places him in the destination room!), `together(wife, other)`, `count(fact('scene-open', {})) > count(fact('scene-close', {}))`, the cue disjunction, and the D-621 R1 motive gates (`voyeurism >= 45` / `jealousy >= 45` / `humiliation >= 45`).
     - Also check `exists(fact('intimacy-step', {a: wife, b: other}))` on `follow*`: keep it for `follow*` (since `trail` has no `intimacy-step` requirement and handles pre-act departures for unconcealed watchers, while `conceal.watcher.take` already requires `intimacy-step` — or if a concealed watcher from an earlier cross-room `trail` follows a pre-act private-room commit, allow `(exists(fact('intimacy-step', {a: wife, b: other})) or hidden(husband))` so a 2-beat trail → private-room → follow never stalls before the first act!). **Recommendation:** use `(exists(fact('intimacy-step', {a: wife, b: other})) or hidden(husband))` so the 2-beat concealed path is gap-free even when `world.commit.a-private-room` runs before the first act.
  2. **`DiscoveryObservation.Apply` (`DiscoveryObservation.cs:101-160`):** When `IsDepartureBeat(storylet)` is true and `husbandWitness is null`, if the husband is **concealed** AND was at the pair's **origin** location before the relocation (`state.Agents[husbandId].LocationId == state.Agents[wifeId].LocationId`, i.e., he was hiding in the room they just left), emit `observed-interaction{a: husband, b: wife, c: other, how: 'saw', kind: 'departure', loc: approachable ? wifeDepartureLoc : 'unknown', source: plan.StepId, scene}`!
  3. **End-to-end verification of BOTH voyeur paths (Operator Ruling #2 & #3):**
     - **1-beat voyeur path (unconcealed in `living-room` -> `world.commit.a-private-room` to `bunkies`):** Step 10 `HusbandWitness` perceives departure at origin `living-room` -> `DiscoveryObservation` writes `observed-interaction{kind: 'departure'}` -> Step 11 `WatcherTrailCue.Pending == true` (`living-room != bunkies`, `!concealed`) -> `ApplyWatcherTrailReservation` reserves **`conceal.watcher.trail`** (or `ApplyWatcherFollowReservation` reserves **`conceal.watcher.follow`** if `trail` is on cooldown/ineligible) -> moves Ken to `bunkies` + commits `concealed{dark}` -> every cabin act gets `WatcherPov`!
     - **2-beat voyeur path (concealed in room A via cross-room `trail` or `take` -> `world.commit.a-private-room` to `bunkies`):** Step 10 concealed watcher at origin gets `WatcherPov` (R3-05) + `DiscoveryObservation` writes `observed-interaction{kind: 'departure'}` -> Step 11 `conceal.watcher.follow` is eligible (`not colocated(living-room, bunkies)`, cue present, `voyeurism >= 45`) -> `ApplyWatcherFollowReservation` reserves **`conceal.watcher.follow`** -> moves Ken to `bunkies`, stays concealed -> every cabin act gets `WatcherPov`!
  4. **Threshold alignment note (see §5):** `conceal.watcher.trail.md:16` still carries `voyeurism >= 20` (pre-D-621) whereas D-621 R1 set `conceal.watcher.follow` and `conceal.watcher.take` to `voyeurism >= 45` (and `facilitate.arrange-to-watch.covert` is `>= 45`). Aligning `conceal.watcher.trail` to `voyeurism >= 45` (or keeping `>= 20` if lower-voyeurism husbands should still trail) is surfaced in §5 so the operator can confirm or veto cleanly (under D-621a, keeping `ConcealmentContentTests.TrailState()` at `40m` vs raising to `45m` is explicitly documented).

---

## 2. High-Severity Code & Contract Findings

### R3-05 (HIGH) — Private-Route Departure Beat (`world.commit.a-private-room` / `brief.slip-away*`) Gives the Husband No Channel (E9)

- **Journal evidence `[journal]` (`e686b98e` step 10; `f16be111` step 10):**
  - On `e686b98e` step 10 (`world.commit.a-private-room`, `living-room` -> `bunkies`), `positions = [Becky, Dean]` only, `husbandWitness = null`, `watcherPovId = null`. Ken had no `<covert>` or `<private>` channel showing whether he saw them leave or kept watching the oak.
  - Even for an **unconcealed** observer husband (`f16be111` step 10), `HusbandWitness.Resolve` resolved `heard/knows/thrills` at `originLocationId = living-room`, yet `RendersObserverPosition` returned **`false`** because `HusbandWitness.cs:157` defines `inScene = sameRoom && string.Equals(husbandLoc, sceneLocationId)` (`"living-room" == "bunkies"` -> `false`), so he STILL got no `<private>` channel!
- **Code root causes `[code]`:**
  1. **Concealed watcher path (`WatcherPov.cs:92-114, 145-169`):** `WatcherPov.AgentId` checks `watcher.LocationId == sceneLocationId` (the *destination* `bunkies`, not the *origin* `living-room`) AND `IsEncounterBeat` only admits `intimacy-step`, `finish`, `finish-renderer`, and `content:finish-resolve` — never a relocation beat.
  2. **Open witness path (`HusbandWitness.cs:157`):** D-621k gated `RendersObserverPosition` on `inScene = sameRoom && husbandLoc == sceneLocationId` specifically to avoid teleporting the husband into the destination room. Yet on a departure beat, the beat's own contract opens in the origin room (*"If her husband is present, she gives him a plausible cover for leaving and handles his attention before she goes"*), and `StateCommitter.cs:287` only relocates `plan.ArrivedAgentIds` (NEVER everyone in `RoleBindings`!) — so giving an origin-room witness his own position does **not** move him to `bunkies`!
- **Required fix:**
  1. **Concealed watcher on departure beats (`WatcherPov.cs`, `DramaStepOrchestrator.cs:1719`, `ContractBuilder.cs:3098`):**
     - Add `IsDepartureRelocation(Storylet)` (`Relocation is not null || Tags.Contains("content:relocation")`).
     - In `WatcherPov.AgentId`, when `IsDepartureRelocation(storylet.Payload)` is true, compare `watcher.LocationId` against the pair's **origin** location (`wife.LocationId` in `state` before relocation, provided `wife.LocationId == other.LocationId`), and allow the concealed watcher in that origin room (even behind a partial `scope: 'facade'` cover — see R3-06) to receive `PositionKind.WatcherPov`!
     - In `ContractBuilder.WatcherPovPosition`, when `IsDepartureRelocation(request.Storylet.Payload)` is true, emit a **departure-watch** covert/private contract: he stays hidden in the origin room (`originLocationLabel`), watches them leave the room/cover and registers what he can see/hear of their departure, and **must not** follow them into `{place}`, leave his hiding spot, or see what happens behind the closed door in `{place}` (his follow is the next beat, R3-04!).
  2. **Open witness on departure beats (`HusbandWitness.cs:157`, `ContractBuilder.cs:1547`, `DramaStepOrchestrator.cs:1244`):**
     - In `HusbandWitness.Resolve`, for a relocating beat where `sameRoom` is true (husband is physically at `originLocationId` with the pair as they leave), set `inScene = true` (or add `bool AtOrigin = sameRoom` and have `RendersObserverPosition` return `(witness.InScene || witness.AtOrigin) && ReactionWorthRendering(witness)` while still keeping sound-adjacent witnesses non-rendered!).
     - In `ContractBuilder.Build` (`:1547`), when appending the observer position on a relocating beat (`storylet.Payload.Relocation is not null || tags.Contains("content:relocation")`), add an explicit origin-anchor mustInclude (*"{husband} remains in {originLabel} as they leave; his private reacts only to what he saw or heard of their departure from {originLabel}"*) and mustNot (*"{husband} following them to {place}, leaving {originLabel}, or seeing anything after the door closes in {place}"*).
     - **Placement-safety guard (`PairPlacementIntegrity.cs`):** Remember `world.commit.a-private-room` starts with `"world."`, so `PairPlacementIntegrity.IsWorldMovement` currently returns `true` (`PairPlacementIntegrity.cs:81`) and lets prose moves pass! Add a narrow protection in `PairPlacementIntegrity.Filter` (or `DramaStepOrchestrator`): on a pair-relocation route (`Storylet.Payload.Relocation is not null`), a non-arriving principal (`!plannedMoverIds.Contains(move.AgentId)`) — specifically an origin-room witness/watcher husband who is NOT in `ArrivedAgentIds` — must NEVER be moved into `sceneLocationId` (`bunkies`) by prose extraction (`DRAMA-PLACE-002`)! (Update `HusbandWitnessTests.ARelocatingWitnessAtTheOrigin_StaysOutOfTheDestinationScene` -> verify he gets his origin-anchored observer position while remaining at `LivingRoom` in committed state!)

---

### R3-06 (HIGH) — Covered Facade Acts Silence the Husband Completely (E8 Concealed Watcher + F14 Open Observer; D-534 Preserved)

- **Journal evidence `[journal]`:**
  - **E8 (`e686b98e` steps 8–9):** Ken was `concealed{cover: dark}` in `living-room` (since step 7), yet on `act.touch.clothed.other` (step 8) and `act.touch.clothed` (step 9), `WatcherPov.AgentId` returned `null` and `positions = [Becky, Dean]` — Ken had no covert/private channel on the very acts he was hiding to watch.
  - **F14 (`f16be111` steps 8–9 — and the new default path for `e686b98e` once R3-03 stops `trail` from firing in the same room!):** On `act.touch.clothed*` in `living-room`, Ken was an unconcealed observer in the same room; `HusbandWitness.Resolve` returned `null`, so Ken had no witness decision and no `<private>` channel even though the prose itself staged the audible/visible public surface (her shallow breath, rustle of cloth, *"If he turned his head, he would see their faces and nothing else"*).
- **Code root causes `[code]`:**
  1. **E8 (`WatcherPov.cs:111-114, 179-203`):** `SeesAParticipant` calls `concealment.Perceives(husband, pair.Value)`. `ConcealmentState.Perceives` (`Concealment.cs:115`) returns `false` whenever the target has **any** dyad `cover` fact — treating a waist-down `scope: 'facade'` sideboard (`living-room.drinks-sideboard`, `Covers: ["lower-body"]`) identically to a whole-body private `blanket`.
  2. **F14 (`HusbandWitness.cs:96-102`):** Excludes every `ladder` / `PublicContact.Covered` / `ActRungs.CodeOf` beat unconditionally (implementing D-621 R3/Q8's original blanket exclusion).
- **Required fix (preserving D-534 100% — he NEVER sees the covered contact behind/below the cover, and the pair's `Hidden` stance is NEVER changed to `Watches`):**
  1. **E8 — Concealed watcher on partial facade covers (`WatcherPov.cs`, `DramaStepOrchestrator.cs:1719`, `ContractBuilder.cs:3098`):**
     - Pass optional `CoverZone? facadeCoverZone = null` (or check `FacadeCover.IsFacadeScopedCover(state.Facts, ...)` + `facadeCoverZone` not covering `whole-body`) into `WatcherPov.AgentId`.
     - When `concealment.Perceives(husband, participant)` is `false` **solely** because of a `scope: 'facade'` cover whose active `CoverZone` does NOT cover `"whole-body"` (e.g., `lower-body` sideboard), `SeesAParticipant` returns **`true`** (a non-facade `blanket` or a `whole-body` cover still returns **`false`**, preserving `WatcherPovTests.APairUnderTheirOwnCover_IsNotVisibleToTheWatcher`!).
     - In `ContractBuilder.WatcherPovPosition`, when a facade cover zone is active (`request.FacadeCoverZone` / `request.Brief?.FacadeSightline`), inject a strict cover-limit clause into his `<covert id="watch">` contract: *"The {zone.Label} hides {covers} from every angle in the room; his covert describes only what rises above or escapes the cover ({sightline.Reveals} — faces, shoulders, posture, breath, shifts in cloth, muffled sound) and NEVER claims he sees hands or contact behind/below {zone.Label}."*
  2. **F14 — Open observer on covered facade acts (narrow D-621 R3/Q8 amendment — explicitly noted in §5, operator-vetoable under D-621a):**
     - In `HusbandWitness.Resolve`, keep blanket exclusion for `finish`, `content:display`, `display:witness`, and non-facade / private acts (`PublicContact != PublicContact.Covered` or no active `scope: 'facade'` cover).
     - For a **covered facade act** (`PublicContact == PublicContact.Covered` with an active `scope: 'facade'` cover in the husband's room, where the husband is openly present and NOT concealed), allow `HusbandWitness.Resolve` to run with `sourceKind = "facade-surface"` — evaluating **audible + above-cover visible surface** ONLY (using `originPlace` audibility / sightline when the zone does not cover `"whole-body"`).
     - **Strict D-534 guardrails on `sourceKind == "facade-surface"`:**
       - `ClauseOf` emits cover-bounded observer clauses: *"The {zone} hides what is happening below/behind it from {husband}; he cannot see the covered touch itself, only the surface around it (her face, her shoulders, her breath, how close they stand, the sound that carries) — and the pair's cover holds."*
       - `MustNot` explicitly forbids *"the husband seeing behind or below the cover, seeing the hidden hands/contact, or catching the act"*.
       - `DiscoveryObservation.Apply` MUST **NOT** emit an affair-sighting `observed-interaction` from `sourceKind == "facade-surface"` (the cover still held — `facade.near-catch` / cover slips remain the only discovery path!).
       - `SituationStance.Of` (`DramaStepOrchestrator.cs:1703-1713`) stays **`SceneStance.Hidden`** (D-534 untouched!).
       - When `ReactionWorthRendering(witness)` is `true`, `ContractBuilder.Build` appends his `<private>` observer channel (`PositionKind.Scene`) voicing his private reaction to the tension/closeness/sound around the cover, while the pair's own contract stays 100% unchanged!
     - Update `HusbandWitnessTests.CoveredContact_*` to verify that a covered facade act produces a `facade-surface` cover-bounded witness (with explicit mustNot against seeing below the cover, zero `observed-interaction`, and D-534 `Hidden` stance intact), while a private/non-facade ladder act still returns `null`!

---

### R3-07 (HIGH) — `conceal.watcher.*` Covert Prose Invented a Kiss / Ignored Waist-Down Cover (E7b) & Verifier Contradictions (D-624, F10)

- **Journal evidence `[journal]`:**
  - **E7b (`e686b98e` step 7, `conceal.watcher.trail`):** Public & `<covert id="watch">` prose staged *"Dean's head bent, and his mouth found hers, and her hand went up into the short hair at the back of his neck and held on"* and *"the dress slid a half-inch at her shoulder"* — even though **no kiss had occurred** and the pair was at a **waist-down covered** public sideboard! Attempt 1 passed verification; extraction discarded `intimacy-step` as non-escalation, leaving a fabricated kiss on the page.
  - **D-624 (`b5d2f0d1` step 7, `conceal.watcher.trail`, 3 failed attempts -> `DRAMA-VER-001`):**
    - Attempt 1 & 2 failed `Commitment`: `FactReconciler` rejected `forbidden-touch` (**Dean's thumb on Becky's jaw**; **Becky's palm on Dean's chest**) against the must-not **`"another character touching either of them"`** (same over-broad match reported in `f16be111` **F10** on `cover.pair.take`!).
    - Attempt 2 LLM verifier flagged `mustNot: "someone heard"` (injected by `SceneBriefBuilder.OverheardClause` into `ContractBuilder.cs:786`) on *"heard it — his wife's laugh... and the creak of a floorboard"* — directly contradicting the trail's own mustInclude `"the sound he followed"`!
    - Attempt 3 failed `Continuity`: `"Its first new movement is Ken's..."` (caused primarily by R3-03's impossible same-room firing, plus hardcoded `"Ken's"` in `conceal.watcher.trail.md:16`).
- **Code & content root causes `[code]`:**
  1. **`ContractBuilder.cs:786-792`:** Blindly appends every `brief.MustNotClauses` item — including `SceneBriefBuilder.OverheardClause` (`"someone heard"`) — onto husband watcher/search/heard-witness beats whose own contract explicitly requires hearing a sound!
  2. **`FactReconciler.cs:1252-1271` & `MustNotFactFamilies.cs:35-79`:** `MustNotFactFamilies` matches `"touching"` in `"another character touching either of them"` / `"another character touching either of the pair"` against **any** `forbidden-touch` fact without checking whether the touch is between the bound pair (`wife` + `other*`) vs a third party!
  3. **`conceal.watcher.{trail,follow*,take*}.md` & `ContractBuilder.cs:448-565`:** None of the `conceal.watcher.*` storylets forbid `"a kiss"` or inventing an unplayed intimate escalation in their `mustNot` (unlike `world.commit.a-private-room`, `husband.look-for-wife`, `husband.hears-something`, `husband.watchful`), and `ContractBuilder` does not pass active facade cover-zone bounds (`request.FacadeCoverZone` / `request.Brief?.FacadeSightline`) onto `concealWatcherBeat` contracts!
- **Required fix:**
  1. **Suppress contradictory `"someone heard"` brief clause (`ContractBuilder.cs:786-792` + `ContractContradictionGuard.cs`):**
     - Do not append `SceneBriefBuilder.OverheardClause` (`"someone heard"`) when the beat is a sound-cued husband watcher/search beat (`conceal.watcher.*`, `husband.hears-something`) OR when `request.HusbandWitness is { Perception: HusbandWitness.PerceptionHeard }`.
     - Add a `ContractContradictionGuard` (`DRAMA-CFG-006`) check forbidding `"someone heard"` when `mustInclude` carries `"the sound he followed"` or `"hears the interaction"`.
  2. **Scope third-party touch clauses in `FactReconciler.ViolatedMustNotClause` (`FactReconciler.cs:1252-1285`):**
     - Recognize third-party touch clauses (`IsThirdPartyTouchClause(clause)`: contains `"another character touching"` or `"touching either of"`).
     - For a `forbidden-touch` fact whose `a` and `b` are BOTH bound members of the encounter pair (`wife` + any bound `other*` in `plan.RoleBindings`), do **not** match a third-party touch clause! If either `a` or `b` is NOT in the bound pair (e.g., a guest, host, or husband), it STILL rejects as `mustNotPresent`.
     - (Note: beats that genuinely forbid pair contact — like `brief.slip-away`'s `"physical contact between her and the other man"` or `"a kiss"` / `"sexual contact"` — are NOT third-party clauses and continue to reject pair contact!)
  3. **Forbid unplayed kiss/escalation & enforce facade cover geometry on `conceal.watcher.*` (`ContractBuilder.cs:531-565`, `conceal.watcher.{trail,follow*,take*}.md`):**
     - In `ContractBuilder.Build`, for `concealWatcherBeat` (take / trail / follow*):
       - When `request.ActInProgress is null`, append to `mustNot`: `"a kiss, undressing, or sexual contact that the previous page did not already establish"` (so the hiding/trailing beat shows ONLY their closeness/talk/posture from the previous page and never fabricates a kiss in public or covert prose!). When `request.ActInProgress is { } openAct`, append to `mustInclude`: *"He sees only what the open act ({openAct.What}) and his angle actually give him; do not invent a new act or kiss beyond it."*
       - When `request.FacadeCoverZone is { } zone` and `request.Brief?.FacadeSightline is { } sightline`, append a cover-geometry clause to `mustInclude` and `mustNot` stating that `{zone.Label}` hides `{string.Join(", ", zone.Covers)}` (e.g. `lower-body`) and exposes only `{sightline.Reveals}`, so neither public nor `<covert id="watch">` prose ignores the room's cover!
     - In `conceal.watcher.trail.md`, `conceal.watcher.follow{,.hunting,.ashamed}.md`, and `conceal.watcher.take{,.predatory,.reluctant}.md`: keep `"a discovery of the affair"` etc., and ensure no hardcoded character name leaks (note: if replacing hardcoded `"Ken's"` in `conceal.watcher.trail.md:16` with `"the husband's"`, update `WatcherTrailTests.cs:54` in the same pass!).

---

## 3. Test Updates, Pack Bump & Hygiene (R3-08)

### R3-08 (MEDIUM) — Pin Exact Existing Test Changes, Add Consumer-Family Regressions, Bump Pack to `drama-core@2.0.51`

- **Existing tests intentionally updated by R3-01..R3-07 `[code; test]`:**
  1. `PrivateRouteContentTests.cs:33` — replace stale `"hidden or unnoticed"` check with D-621 Slice 2 witness-resolved departure check (fixes existing D-621 Slice 2 drift).
  2. `PrivateRouteTests.cs:135` — update comment (`riskTolerance >= 45` removed; `warmPair: false` still fails preconditions on arousal/tension/attraction).
  3. `ConcealmentContentTests.cs:256` — remove `Assert.Contains("not hidden(husband)", ...)` on `conceal.watcher.follow*`; assert instead that neither `hidden(husband)` nor `not hidden(husband)` blocks either concealed or unconcealed follow paths while `not colocated(husband, wife)` + open scene + motive `>= 45` stay asserted.
  4. `WatcherTrailTests.cs:40` (and `:54` if `"Ken's"` -> `"the husband's"`) — update `Assert.Contains("not together(husband, wife)", ...)` to `Assert.Contains("not colocated(husband, wife)", ...)`.
  5. `HusbandWitnessTests.cs` — update `ARelocatingWitnessAtTheOrigin_StaysOutOfTheDestinationScene` (now renders an origin-anchored observer position while forbidding relocation to destination) and `CoveredContact_*` (facade-covered act yields cover-bounded `facade-surface` witness with D-534 guardrails; non-facade/private act still returns `null`).
  6. `HusbandDispositionTests.cs` / `HusbandAgencyContentTests.cs` — confirm all assertions pass on re-staged `facilitate.give-the-room*` (register prefixes preserved, single `facilitated` fact with `mode: 'no-watch'`, `withdraw('husband')` intact).
- **Mandatory new targeted tests (one per changed shared primitive & consumer family — AGENTS.md):**
  1. **R3-01:** `ContractBuilderTests` / `HusbandAgencyContentTests` / `ContractContradictionGuardTests`:
     - `GiveTheRoom_DoesNotCarryOtherManFocusClause_OrDoNotMoveClause_AndAnchorsBoundHusband`
     - `GiveTheRoom_AllThreeRegisters_StageLeavingTheSpace_WithoutKeyOrBed`
     - `ContractContradictionGuard_RejectsOtherManFocusOnHusbandBeat_AndRejectsStayPutOnWithdrawBeat`
     - `PairPlacementIntegrityTests`: confirm R2-06 prose-return-to-pair-room guard STILL drops a prose move back into `living-room` after `withdraw('husband')`!
  2. **R3-02:** `PrivateRouteTests` / `EncounterSeamTests`:
     - `DevotedWife_WithLowRiskTolerance_CanCommitToPrivateRoom_WhenArousedAndAttracted`
     - `ApplyLadderOwnsTheOpenAct_StillExcludesHusbandIdleBeats_WhenFinishPendingHasNoEligibleFinishOrRoute`
     - `ApplyNoWatchExclusion_ExcludesHusbandSearchAndWatchful_DuringOpenEncounter_AndReopensAfterClose`
  3. **R3-03:** `WatcherTrailCueTests` / `WatcherTrailTests` / `EncounterSeamTests`:
     - `FreshProseOverheardInSameRoom_DoesNotArmWatcherTrailCue_OrLeaveTrailEligible`
     - `SameRoomCoverTake_DoesNotFireTrail_WhileCrossRoomCoverTake_CanFireTrail`
     - `ProseOverheard_IsIgnoredAsDepartureCue_WhileEngineOverheard_StillCounts`
  4. **R3-04:** `WatcherFollowReservationTests` / `DiscoveryObservationTests` / `EncounterSeamTests`:
     - `AlreadyConcealedWatcher_AtOriginRoom_RecordsDepartureCue_AndReservesFollowAfterPrivateRoomCommit`
     - `UnconcealedVoyeur_AfterPrivateRoomCommit_ReservesTrail_AndDoesNotReFireAfterArrival`
  5. **R3-05:** `WatcherPovTests` / `HusbandWitnessTests` / `PairPlacementIntegrityTests`:
     - `ConcealedWatcherAtOrigin_GetsDepartureWatcherPov_WithoutFollowingInSameBeat`
     - `OpenWitnessAtOrigin_GetsOriginAnchoredPrivateChannel_AndStaysAtOriginOnCommit`
     - `PairPlacementIntegrity_BlocksProseMovingOriginObserverIntoRelocationDestination`
  6. **R3-06:** `WatcherPovTests` / `WatcherPovContractTests` / `HusbandWitnessTests`:
     - `ConcealedWatcher_WatchesPartialFacadeCoverAct_WithCoverBoundedContract_WhileBlanketStaysInvisible`
     - `OpenObserver_OnCoveredFacadeAct_GetsCoverBoundedFacadeSurfaceWitness_WithNoObservedInteraction_AndHiddenStanceIntact`
  7. **R3-07:** `ContractBuilderTests` / `ContractContradictionGuardTests` / `FactReconcilerTests`:
     - `SoundCuedWatcherBeat_SuppressesSomeoneHeardBriefClause_AndGuardRejectsContradiction`
     - `ThirdPartyTouchMustNot_AllowsBoundPairTouch_AndStillRejectsThirdPartyTouch`
     - `ConcealWatcherTrail_ForbidsUnplayedKiss_AndCarriesActiveFacadeCoverGeometry`
- **Pack & DB:** Re-manifest `content/drama/pack.json` to **`drama-core@2.0.51`** and seed `DreamGenClone.Web/data/dreamgenclone.dev.db` ONLY (never `dreamgenclone.snapshot.db`). Verify active pack state via `helpers/dbq.ps1`.

---

## 4. Live Acceptance Gate (R3-09 — STRICTLY OPT-IN, DQ-17 = A)

### R3-09 (HIGH — Gated) — Fresh-Seed M2A & M3B Live Verification (Closes R2-09 / D-623 / D-624)

- **Hard gate (DQ-17 = A & D-621s stop instruction):** Do **NOT** execute SessionHarness runs during the R3W1–R3W8 code pass unless the operator explicitly authorizes them. Report R3W1–R3W8 completion first and await operator authorization (or the operator's own app session on a separately authorized publish/restart).
- **When explicitly authorized by the operator:**
  1. Run mandatory `icacls DreamGenClone.SessionHarness\bin\Debug\net9.0\DreamGenClone.SessionHarness.exe` Medium-integrity preflight (must NOT print `Mandatory Label\Low Mandatory Level`).
  2. Run **1 fresh-seed** live dev-DB M2A (observer cast, max-steps 30, no `--seed`) and **1 fresh-seed** live dev-DB M3B (caring-swinger cast, max-steps 30, no `--seed`).
  3. Verify via `helpers/dbq.ps1` (`r2-09-*.sql`) against this concrete acceptance rubric:
     - **M2A (Observer / Voyeur):**
       - After same-room `cover.pair.take`, `conceal.watcher.trail` does **NOT** fire in `living-room` (R3-03 / E7a / D-624 closed);
       - On covered facade acts (`act.touch.clothed*`), Ken gets his cover-bounded channel without seeing below the cover or inventing a kiss (R3-06 / R3-07 / E7b / E8 / F14 closed);
       - On `world.commit.a-private-room`, Ken gets his origin-anchored witness/POV channel AND commits `observed-interaction{kind: 'departure'}` (R3-05 / E9 closed);
       - Immediately after `world.commit.a-private-room`, `conceal.watcher.trail` or `conceal.watcher.follow` reserves and moves Ken to the private room (`bunkies`), and subsequent private acts carry his `<covert id="watch">` POV (R3-04 / E10 / F16 closed).
     - **M3B (Caring-Swinger / `wife.devoted`):**
       - `facilitate.give-the-room*` stages **Ken** excusing himself and leaving the room/space (zero key/bed, zero Dean swap), moving Ken to another room (`garden`/etc.) with `facilitated{mode: 'no-watch'}` (R3-01 / S7 / S8 closed);
       - `no-watch` holds across the entire open encounter — zero `conceal.watcher.*`/`watch.*` AND zero `husband.look-for-wife`/`husband.watchful`/`husband.hears-something` mid-encounter (R3-02 / D-623 closed);
       - After `actBudget: 2` exhausts in `living-room`, `world.commit.a-private-room` is eligible for `wife.devoted` (`riskTolerance < 45`) and routes the pair to a private room, where the encounter escalates past `1f` to `finish.him` -> `finish-resolved` -> `finishresolve.return` (R3-02 / D-623 / R2-09 closed).

---

## 5. Operator-Vetoable Choices Surfaced Explicitly (Per D-621a & Protocol P2)

No silent design changes. Two explicit policy choices are flagged here for operator review/veto:

1. **R3-06 (F14) — Narrow D-621 R3/Q8 amendment for open-observer `facade-surface` witness on covered facade acts:**
   - *Why:* Once R3-03 stops `conceal.watcher.trail` from firing in the same room after `cover.pair.take`, an in-room observer husband on beats 8–9 (`act.touch.clothed*` behind the sideboard) is NOT concealed. Without `facade-surface`, beats 8–9 have zero husband observer prose — reproducing both `f16be111` F14 and `e686b98e` E8 (*"neither the hidden nor the observer prose from the husband"*).
   - *Recommended (included in R3W6):* Permit `HusbandWitness` with `sourceKind: 'facade-surface'` on partial facade covers ONLY, strictly bounded to audible + above-cover surface (forbidding seeing behind/below cover, preserving D-534 `Hidden` stance, writing zero affair `observed-interaction`).
   - *Alternative (if vetoed):* Keep R3/Q8 strictly silent on covered acts for open observers and ship only the E8 concealed-watcher half of R3W6.
2. **R3-04 — `conceal.watcher.trail.md` `voyeurism >= 20` vs D-621 R1 `voyeurism >= 45`:**
   - *Why:* `conceal.watcher.follow*`, `conceal.watcher.take*`, and `facilitate.arrange-to-watch.covert` all require `>= 45` (D-621 R1), while `conceal.watcher.trail.md:16` still sits at `>= 20`, which falls inside `husband.caring` (`20–40`) and `husband.controlling` (`10–30`).
   - *Recommended (included in R3W4, operator-vetoable under D-621a):* Align `conceal.watcher.trail.md` to `agent(husband).disposition.voyeurism >= 45` (updating `ConcealmentContentTests.TrailState()` from `40m` to `50m`), so non-voyeur husbands never auto-trail into dark corners while voyeur husbands (`70–90`) always do.
   - *Alternative (if vetoed):* Leave `conceal.watcher.trail.md` at `>= 20`.

---

## 6. Pre-Existing Unrelated Reds (Do NOT Conflate With D-621 Round 3)

Verified unrelated to D-621 Round 3 — report separately if encountered in broader filters, never absorb or hide:
1. `AgentPolicyTests` (3 failures): `FileNotFoundException: content/drama/Storylet/act.grind.her.md` (pre-existing deletion).
2. `S3StartRungFrameTests.OpeningBeat_ResolvesTheProspectivePacketCellsStartRung` (1 failure): `Expected: Low, Actual: null` (D-620 ledger).
3. `MarkdownPackIoTests.ReadAsync_CatalogValidatorRejectsACrossEntryProblem_AndWritesNothing` (1 failure): `DRAMA-CFG-002: Kind='ScenarioSetup'` precedes `V-007` (Round 2 §5).
4. `PurposeBuiltEditorWiringTests.EngineCap_ReadsTheEngineEntry_AndReportsAbsenceWithoutSubstituting` (1 failure): `Payloads.EngineSettings` fixture missing `maxCoverDiscoverRisk` (D-601 drift).
5. `PrivateRouteContentTests.ContinuationAct_NoLongerResolvesPrivateRouteOnItsOwn` (`opening:response-compromise:dean`, D-513 drift) and `PrivateRouteContentTests.SubsequentAct_ReadsTheRoutedLocation_NotItsOwnPrivateIfNeeded` (`DRAMA-CFG-002: maxOtherMen`, D-527 drift) — verified red at HEAD `2df997e1` before any Round 3 edit.
6. `DiscoveryAfterWatchTests.AHusbandNoticingBeat_RefusesAPairHeAlreadyWatches` (×2, stale `hides-knows` assertions from D-621 IG-12) and `WatcherPovContractTests.AClothedTouchOfHisCock_PrivateCarriesHisEndowmentAndTheWantToSeeItBare` (null collection, recorded in DECISIONS D-621l).

---

## 7. Coding-Agent Round 3 Handover (Self-Contained Execution Brief)

You are the coding agent executing **Round 3 remediation for D-621 — Husband Agency (S7, S8, D-623, D-624, E7–E10, F10, F14, F16)** in `D:\src\DreamGenClone`.
Execute **R3W1 -> R3W8** in one forward-only pass once the operator approves this plan. **STOP before R3W9** (do NOT run SessionHarness live nights or publish/restart the web app unless the operator explicitly authorizes them).

### 7.1 Binding Rules (Non-Negotiable)
1. **Forward-only edits only:** NEVER run `git restore`, `git checkout --`, `git reset --hard`, or `git stash`.
2. **No fallbacks (I-01):** Never invent literal threshold defaults or silent recovery branches; missing required config throws its named `DRAMA-CFG-*` diagnostic.
3. **No converter edits (D-002):** Edit `content/drama/**` only; NEVER touch migration converters.
4. **Never touch the running web app:** NEVER kill `dotnet`, stop/start, publish, or restart the app.
5. **No script (I-18):** All fixes read committed state/locations/facts/dimensions only — never turn counters or scripted sequences.
6. **Targeted tests only:** Never run the full `DreamGenClone.Tests` suite; run the exact filters in §7.3 and report any §6 pre-existing reds separately.
7. **Database safety:** Re-manifest `content/drama/pack.json` to **`2.0.51`** via `DreamGenClone.SessionHarness -- pack-manifest`, and run `helpers/dbq.ps1 drama-seed` against `DreamGenClone.Web/data/dreamgenclone.dev.db` ONLY — NEVER touch `dreamgenclone.snapshot.db`. Run `helpers/dbq.ps1` calls sequentially (never in parallel, to avoid concurrent build locks on `DbQuery.exe`).
8. **Code change = design doc change (same pass):** Update every affected design doc listed in §7.2 R3W8 in the same pass, append a `DECISIONS.md` entry (`D-621t`) tagging any agent choices `"agent decision — operator-vetoable"`, update `DRAMA-BACKLOG.md` (D-621, D-623, D-624), `HOLISTIC-STATE-2026-11-29.md` (§2/§4), `HUSBAND-AGENCY-PLAN.md`, `CHARACTER-DRIVEN-OUTCOMES-PLAN.md` §7, and check off R3W1–R3W8 in this file (`D-621-IMPLEMENTATION-GAPS-ROUND3.md`).
9. **Tag every claim** `[code]` / `[test]` / `[journal]` / `[inference]`.

### 7.2 Ordered Work Items (R3W1–R3W9)

- [x] **R3W1 (R3-01 — Fix S7 Contract Bugs & Re-Stage S8 `facilitate.give-the-room*`) — IMPLEMENTED:**
  - `DreamGenClone.Domain/RolePlay/Drama/Director/ContractBuilder.cs`:
    - `BeatIsAboutTheOtherMan` (`:4140`): return `false` when `string.Equals(storylet.Payload.Initiator?.Role, DramaRoles.Husband, StringComparison.Ordinal)`.
    - Add `SceneWithdrawalPlaceClause(label, departingName)` and invoke it at `:511` when `PairPlacementIntegrity.WithdrawersOf(request.Storylet).Count > 0` (resolving the bound agent's display name via `NameOf`). **Do NOT modify `PairPlacementIntegrity.MoversOf`!**
    - Add `IsHusbandFacilitatorBeat(request.Storylet)` (`content:facilitate` + initiator `husband`) -> append `HusbandFacilitatorClause(request)` and `HusbandFacilitatorSubstitutionProhibition(request)` on the husband's position (mirroring D-313 `HusbandWatcherClause` / D-589 `CameraSubjectClause`).
  - `DreamGenClone.Domain/RolePlay/Drama/Journal/PairPlacementIntegrity.cs`:
    - Add pure `WithdrawersOf(StoryletEntry)` scanning `"withdraw('"` (separate from `MoversOf` so `StateCommitter`'s `beatMovers` keeps R2-06 intact!).
  - `DreamGenClone.Domain/RolePlay/Drama/Director/ContractContradictionGuard.cs`:
    - Reject (`DRAMA-CFG-006`) `TheOtherManIsTheTargetClause` / `OtherManImpersonationProhibition` on any husband-initiated beat, and reject `"do not move anyone out of it"` on any storylet with `PairPlacementIntegrity.WithdrawersOf(storylet).Count > 0`.
  - `content/drama/Storylet/facilitate.give-the-room.md`, `.eager.md`, `.reluctant.md`:
    - Re-stage all three per S8 (husband excuses himself and leaves the room/space where the pair are, leaving them there without him — zero key/bed/lockable-door/couch handover; keep `"The register is eager:"` / `"The register is reluctant:"` prefixes; replace the self-contradictory `"seeing or hearing about this act"` mustNot with forbidding him naming his ulterior motive or confronting them; keep all effects unchanged).
  - Add R3-01 unit tests in `ContractBuilderTests`, `ContractContradictionGuardTests`, `HusbandAgencyContentTests`, and confirm `PairPlacementIntegrityTests` + `HusbandDispositionTests` stay green.

- [x] **R3W2 (R3-02 — Fix D-623 `5ab5552d` Encounter Stall) — IMPLEMENTED:**
  - `content/drama/Storylet/world.commit.a-private-room.md`: remove `and agent(wife).disposition.riskTolerance >= 45` from `preconditions`.
  - `DreamGenClone.Domain/RolePlay/Drama/Director/StoryletSelector.cs`:
    - `ApplyLadderOwnsTheOpenAct` (`:2171`): replace unconditional `if (request.Scene.FinishPending) return false;` with skipping ONLY when an eligible promoted his-finish OR an eligible D-284 scene-exit relocation (`SceneExitRouteNeeded(evaluations, request)` + at least one eligible `IsEncounterRelocation` with `Salience > 0m`) is present to own the beat. Verify every existing `FinishPending` test stays green.
    - `ApplyNoWatchExclusion` (`:6219-6245`): when `HasNoWatchMarker` is true AND `request.Scene is { IsOpen: true }`, also exclude `husband.look-for-wife`, `husband.hears-something`, and `husband.watchful`.
  - `DreamGenClone.Tests/RolePlay/Drama/Content/PrivateRouteContentTests.cs:33`: fix stale `"hidden or unnoticed"` assertion; `PrivateRouteTests.cs:135`: update comment.
  - Add R3-02 unit tests in `PrivateRouteTests` and `EncounterSeamTests`.

- [x] **R3W3 (R3-03 — Block Same-Room `conceal.watcher.trail` Firing & Prose `overheard` Leakage) — IMPLEMENTED:**
  - `DreamGenClone.Domain/RolePlay/Drama/Director/WatcherTrailCue.cs`:
    - Check `wife.LocationId is not null && husband.LocationId is not null && !string.Equals(husband.LocationId, wife.LocationId, StringComparison.Ordinal)` and `!ConcealmentState.InForce(facts, stepIndex).IsConcealed(husband.AgentId)` **before** `if (fresh) return true;`.
    - Require `string.Equals(fact.Provenance, StateCommitter.Provenance, StringComparison.Ordinal)` on `isOverheard`.
  - `DreamGenClone.Domain/RolePlay/Drama/Director/StoryletSelector.cs` (`HasPerceivedDepartureCue`, `:6346`) and `EncounterSeam.cs` (`HasFreshDepartureCue`, `:244`):
    - Require `string.Equals(fact.Provenance, StateCommitter.Provenance, StringComparison.Ordinal)` on `overheard` cues.
  - `content/drama/Storylet/conceal.watcher.trail.md:16`: replace `not together(husband, wife)` with `not colocated(husband, wife)`.
  - Update `WatcherTrailTests.cs:40` (`not colocated(husband, wife)`) and add R3-03 regressions in `WatcherTrailCueTests`, `WatcherTrailTests`, and `EncounterSeamTests`.

- [x] **R3W4 (R3-04 — Restore Concealed-Watcher Follow After `world.commit.a-private-room` & Emit Concealed Departure Cue) — IMPLEMENTED:**
  - `content/drama/Storylet/conceal.watcher.follow.md`, `.hunting.md`, `.ashamed.md`:
    - Remove `and not hidden(husband)` from `preconditions`.
    - Widen `exists(fact('intimacy-step', {a: wife, b: other}))` to `(exists(fact('intimacy-step', {a: wife, b: other})) or hidden(husband))` so a concealed watcher can follow a private-room relocation even before the first act.
    - Keep `not colocated(husband, wife)`, open scene, cue disjunction, and R1 motive gates (`>= 45`).
  - `content/drama/Storylet/conceal.watcher.trail.md`: align `agent(husband).disposition.voyeurism >= 20` -> `>= 45` (unless operator vetoes §5 #2; if aligned, update `ConcealmentContentTests.TrailState()` from `40m` to `50m` and record in `DECISIONS.md` D-621t).
  - `DreamGenClone.Domain/RolePlay/Drama/Journal/DiscoveryObservation.cs`:
    - In the departure-cue block (`:101-160`), add the concealed-watcher branch: when `IsDepartureBeat(storylet)` and `husbandWitness is null` and `concealment.IsConcealed(husbandId)`, if `state.Agents[husbandId].LocationId` equals the pair's pre-relocation origin (`state.Agents[wifeId].LocationId` and equals `state.Agents[otherId].LocationId`), emit `observed-interaction{a: husbandId, b: wifeId, c: otherId, how: 'saw', kind: 'departure', loc: approachable ? wifeLoc : 'unknown', source: plan.StepId, scene}`.
  - Update `ConcealmentContentTests.cs:256` and add R3-04 regressions in `WatcherFollowReservationTests`, `DiscoveryObservationTests` (or `StateCommitterTests`), and `EncounterSeamTests`.

- [x] **R3W5 (R3-05 — Husband Channel on Private-Route Departure Beats for Both Concealed & Open Origin Witnesses) — IMPLEMENTED:**
  - `DreamGenClone.Domain/RolePlay/Drama/Director/WatcherPov.cs`:
    - Add `IsDepartureRelocation(Storylet)`. When true, allow `WatcherPov.AgentId` to resolve the concealed husband at the pair's **origin** location (`wife.LocationId == other.LocationId == watcher.LocationId` in `state`).
  - `DreamGenClone.Domain/RolePlay/Drama/Director/HusbandWitness.cs`:
    - Track `bool AtOrigin` (or set `InScene` / `RendersObserverPosition` to return `true` when `sameRoom && ReactionWorthRendering(witness)` on relocating beats while keeping sound-adjacent non-rendered). Record `OriginLocationId` (already `LocationId` since R2-07) so `ContractBuilder` can name the origin room.
  - `DreamGenClone.Domain/RolePlay/Drama/Director/ContractBuilder.cs`:
    - Pass `OriginLocationLabel` (from `DramaStepOrchestrator`) into `ContractRequest`.
    - On departure relocations: give `WatcherPovPosition` a departure-watch contract anchored in `OriginLocationLabel` (mustNot: following to `{place}` or seeing behind the closed door in `{place}`); give the appended `HusbandWitness` observer position an origin-anchored contract (mustNot: following to `{place}` or leaving `OriginLocationLabel`).
  - `DreamGenClone.Domain/RolePlay/Drama/Journal/PairPlacementIntegrity.cs` & `StateCommitter.cs`:
    - On a relocation beat (`Storylet.Payload.Relocation is not null`), reject (`DRAMA-PLACE-002`) any prose `moved` that places a non-arriving principal (`!plannedMoverIds.Contains(move.AgentId)`) into `sceneLocationId`, even when `IsWorldMovement` is true (`world.commit.a-private-room`)!
  - `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs` (and `Retry.cs` / `HeadlessSimulator.cs` parity check): pass `OriginLocationLabel` and ensure `bindings[Husband]` + `controls[Husband]` do not alter `arrivedAgentIds`.
  - Update `HusbandWitnessTests.ARelocatingWitnessAtTheOrigin_StaysOutOfTheDestinationScene` and add R3-05 tests in `WatcherPovTests`, `HusbandWitnessTests`, and `PairPlacementIntegrityTests`.

- [x] **R3W6 (R3-06 — Covered Facade Acts: Concealed Watcher E8 & Cover-Bounded Open Observer F14, D-534 Preserved) — IMPLEMENTED:**
  - `DreamGenClone.Domain/RolePlay/Drama/Director/WatcherPov.cs`:
    - Accept optional `CoverZone? facadeCoverZone = null` (or check `FacadeCover.IsFacadeScopedCover` + partial `facadeCoverZone` not covering `"whole-body"`). When a concealed co-located husband is blocked from `Perceives` only by a partial `scope: 'facade'` cover, return `husband` (keep non-facade `blanket` and `whole-body` covers returning `null`).
    - Pass `facadeCoverZone` from `DramaStepOrchestrator.cs:1719` (compute `facadeCoverZone` before `WatcherPov.AgentId`!).
  - `DreamGenClone.Domain/RolePlay/Drama/Director/ContractBuilder.cs` (`WatcherPovPosition`):
    - When `request.FacadeCoverZone` / `request.Brief?.FacadeSightline` is present on a covered facade act, append the cover-bounded sightline limit to `mustInclude` and forbid seeing hidden hands/contact below/behind `{zone.Label}` in `mustNot`.
  - `DreamGenClone.Domain/RolePlay/Drama/Director/HusbandWitness.cs` & `DiscoveryObservation.cs` (unless operator vetoes §5 #1):
    - Allow `HusbandWitness.Resolve` on `PublicContact.Covered` facade acts when an active `scope: 'facade'` cover is in force in the husband's room (and the husband is NOT concealed), emitting `sourceKind: "facade-surface"` with strict cover-bounded `mustInclude`/`mustNot` (sees/hears only surface around cover; NEVER sees hands/contact behind/below cover).
    - Ensure `DiscoveryObservation.Apply` skips affair `observed-interaction` when `plan.HusbandWitness?.SourceKind == "facade-surface"`.
    - Confirm `DramaStepOrchestrator.cs:1703-1713` keeps `sceneStance == SceneStance.Hidden` (D-534 unchanged!).
  - Add R3-06 tests in `WatcherPovTests`, `WatcherPovContractTests`, `HusbandWitnessTests`, and `StateCommitterTests` (zero `observed-interaction` on `facade-surface`).

- [x] **R3W7 (R3-07 — Suppress `"someone heard"` Contradiction, Fix Third-Party Touch Matching & Stop Covert Kiss Fabrication) — IMPLEMENTED:**
  - `DreamGenClone.Domain/RolePlay/Drama/Director/ContractBuilder.cs`:
    - At `:786-792`, skip `SceneBriefBuilder.OverheardClause` (`"someone heard"`) when `concealWatcherBeat`, `storylet.Id == "husband.hears-something"`, or `request.HusbandWitness?.Perception == HusbandWitness.PerceptionHeard`.
    - For `concealWatcherBeat` (`:531-565`): when `request.ActInProgress is null`, append `"a kiss, undressing, or sexual contact that the previous page did not already establish"` to `mustNot`; when `request.ActInProgress is { } openAct`, bind the covert view to `openAct.What` without inventing escalation; when `request.FacadeCoverZone` + `request.Brief?.FacadeSightline` are present, inject the active facade cover-zone geometry into `mustInclude` and `mustNot`.
  - `DreamGenClone.Domain/RolePlay/Drama/Director/ContractContradictionGuard.cs`:
    - Reject (`DRAMA-CFG-006`) `SceneBriefBuilder.OverheardClause` alongside `"the sound he followed"` or `"hears the interaction"`.
  - `DreamGenClone.Domain/RolePlay/Drama/Extraction/FactReconciler.cs` (`ViolatedMustNotClause`, `:1252-1285`):
    - Add `IsThirdPartyTouchClause(clause)` (`another character touching` / `touching either of`) + `IsBoundPairTouch(plan.RoleBindings, fact)` (both `a` and `b` are in `{wife} U OtherBindings`). Skip `MustNotFactFamilies.Matches` for `forbidden-touch` when both hold; continue rejecting any third party touching either of the pair!
  - `content/drama/Storylet/conceal.watcher.trail.md`: replace hardcoded `"Ken's"` with `"the husband's"` (update `WatcherTrailTests.cs:54`).
  - Add R3-07 tests in `ContractBuilderTests`, `ContractContradictionGuardTests`, and `FactReconcilerTests`.

- [x] **R3W8 (R3-08 — Pack `2.0.51`, Dev DB Seed, Targeted Verification & Same-Pass Design-Doc Closeout) — IMPLEMENTED:**
  - Re-manifest `content/drama/pack.json` to **`2.0.51`** and seed `dreamgenclone.dev.db` ONLY (commands in §7.3).
  - Run all targeted test filters in §7.3; confirm **0** D-621 / Round 3 failures and report any §6 pre-existing reds separately.
  - Same-pass design-doc updates (Hard Rule: Code Change = Design Doc Change):
    - `DECISIONS.md` — append `D-621t` recording R3-01..R3-08 + vetoable choices (§5).
    - `DRAMA-BACKLOG.md` — update **D-621**, **D-623**, **D-624**.
    - `HOLISTIC-STATE-2026-11-29.md` — re-stamp §2/§4.
    - `HUSBAND-AGENCY-PLAN.md` — append Round 3 remediation status under §15.
    - `DRAMA-ENGINE-INTENT.md`, `ENCOUNTER-ENGINE-REFERENCE.md`, `ENCOUNTER-ACT-SELECTION-ORDER-COOLDOWN-SPEC.md`, `WATCHER-HUSBAND-PATH-PLAN.md` — update the trail/follow, facade watcher/observer, and withdrawal contract rules.
    - `CHARACTER-DRIVEN-OUTCOMES-PLAN.md` — append §7 SESSION LOG entry (not logged = not done).
    - `D-621-IMPLEMENTATION-GAPS-ROUND2.md` (cross-link Round 3) & check off R3W1–R3W8 in this file (`D-621-IMPLEMENTATION-GAPS-ROUND3.md`).

- [ ] **R3W9 (R3-09 — GATED: Fresh-Seed M2A & M3B Live Verification) — NOT STARTED: separate authorization required.**
  - **DO NOT RUN without explicit operator authorization.** When authorized, run `icacls` preflight + 1 fresh M2A + 1 fresh M3B and verify §4 rubric via `helpers/dbq.ps1`.

### 7.3 Exact Build, Test, Manifest & Seed Commands

```powershell
# 1. Build tests
dotnet build DreamGenClone.Tests --nologo

# 2. Core D-621 Round 3 & Watcher/Contract/Reconciler/Placement filters
if ($?) {
  dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~HusbandWitness|FullyQualifiedName~EncounterSeam|FullyQualifiedName~HusbandAgencyContent|FullyQualifiedName~HusbandDispositionTests|FullyQualifiedName~WatcherTrail|FullyQualifiedName~WatcherFollowReservation|FullyQualifiedName~WatcherPovTests|FullyQualifiedName~WatcherPovContractTests|FullyQualifiedName~ConcealmentContentTests|FullyQualifiedName~PrivateRouteTests|FullyQualifiedName~PrivateRouteContentTests|FullyQualifiedName~PairPlacementIntegrity|FullyQualifiedName~FactReconciler|FullyQualifiedName~ContractContradictionGuard"
}

# 3. ContractBuilder, Selector, Committer, Pack & Orchestrator regression filters
if ($?) {
  dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~ContractBuilderTests|FullyQualifiedName~SelectionAlternationTests|FullyQualifiedName~StateCommitterTests|FullyQualifiedName~PackValidityTests|FullyQualifiedName~PayloadSchemaValidatorTests|FullyQualifiedName~ObservabilityCatalogueTests|FullyQualifiedName~DramaStepOrchestratorTests|FullyQualifiedName~HeadlessCommandTests"
}

# 4. Re-manifest pack 2.0.51 and seed dev DB ONLY (sequential!)
if ($?) {
  dotnet run --project DreamGenClone.SessionHarness -- pack-manifest --dir content/drama --version 2.0.51
}
if ($?) {
  helpers\dbq.ps1 drama-seed
}
```

---

## 8. Round 3 follow-up addendum (2027-01-01, session `3018b7e7` step 15)

R3W1's guard exposed an incomplete R3-01 implementation: `ContractBuilder` still emitted the generic `ScenePlaceClause(..., movement: false)` ("do not move anyone out of it") on a `withdraw('husband')` beat, so the new `DRAMA-CFG-006` check failed `facilitate.give-the-room.reluctant` before a step row was journaled (session `3018b7e7-507b-47fa-9740-5bc29a76545c`, Running at head 14). The same pass also found the `.reluctant` must-include had kept the old key/bed handover that S8 says to replace.

Fixed: `ContractBuilder` now emits only `SceneWithdrawalPlaceClause` on a withdrawal beat (departing name from role or agent id); `content/drama/Storylet/facilitate.give-the-room.reluctant.md` must-include re-staged to leaving the space; pack `drama-core@2.0.52` re-manifested and seeded. New tests: `ContractBuilderTests.ContradictionGuard_RejectsAStayPutClauseOnAWithdrawalBeat`, `ContractBuilderTests.Build_AWithdrawalBeat_CarriesTheDeparturePlaceClause_NotTheStayPutClause`, `HusbandAgencyContentTests.GiveTheRoom_AllThreeRegisters_StageTheHusbandLeavingTheSpace_NotAKeyAndBed` (3/3); ContractBuilder+ScenePlaceClause+PackValidity 94/97 (3 pre-existing missing-grind-file reds); content/placement/committer/place 78/79 (pre-existing `AnObliviousHusband...`). Evidence: DECISIONS D-621u; DRAMA-BACKLOG D-621u/D-623; HOLISTIC section 2/4; `ENCOUNTER-ENGINE-REFERENCE.md` contract contradiction audit. Acceptance owed: rebuild/restart and retry step 15 of `3018b7e7` or a new session; the session pins reluctant v4, so the corrected v5 content needs an operator re-pin or a new session. No app publish/restart; no harness run. [code; content; test; journal]