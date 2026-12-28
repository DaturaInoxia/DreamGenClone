# ACT STAGING + THE NEXT CONTENT PASS

**Status 2026-12-02.** The staging layer is landed (this session). This document is the brief for the pass that follows
it, and it is written so the pass can be picked up cold. The first section is the model the operator ruled; the second
is what landed; **§3 is gate zero and nothing in §4 starts before it closes**; §5 is the decision queue.

---

## 1. The model (operator ruling, 2026-12-02)

An act is a **kind** of sex act — grinding, a handjob, a mouth, fingering, intercourse. A kind does not own a position
or a state of dress: a handjob happens behind a table, lying beside him, standing behind him; the same act is the same
act with everything on or nothing. The concepts are four, and they are independent:

| concept | what it answers | where it lives |
|---|---|---|
| **kind** | what act is this | the ladder code's family (`FinishMoveSelector.ActFamilyOf`) |
| **depth** | how far the encounter has gone | the ladder code (`ActRungs`) |
| **position** | how the bodies are arranged | `FrameBands.Positions` + the place's surfaces |
| **exposure** | what is between them where they touch | `ActStaging` + the place's undress limit |

Exposure is **not nudity**. Four states answer the one question that matters at the contact: `cloth` (the cloth is
the contact), `freed` (his cock out, her cloth still between), `bare` (skin at the contact, whatever else is on), and
`undressed` (both out of everything). A woman in a dress with her underwear moved aside is `bare` with almost
everything still on; two undressed people hip to hip through a sheet are `cloth`.

The recorded artefact of the old model is the thigh: the act family was cut by dress state ("clothed grind", "naked
grind"), so the second row had to justify its name by undressing, and when the writer would not undress them it reached
for a leg. The remedy is not better wording of the row; it is that the row no longer owns the picture.

---

## 1b. THE RULE THAT MUST NOT BE REVERTED (D-192, 2026-12-05)

**The act owns the contact; the staging owns the position + the exposure — but the staging may never contradict the
act's own identity.**

- `act.penetrative.lap` is a **lap**: the staging must put her in his lap (Seated Lap / Cowgirl / Cradle), never "on
  her back". The position is derived from the act's own id **before** the register/order fallback
  (`ActStaging.ChooseForAct`); the register only chooses among the positions the act permits.
- the **wardrobe line is the act's exposure minimum**, not a hard maximum. The staging records the transition the act
  needs (for a bare act, `garment-adjusted` — open, pulled aside — not a stripping order). The page may undress
  **further** than the staging needs: the extractor records the removal, and the state follows. A removal is a
  `wardrobeStateRegression` only when the staging line explicitly says the garment stays on (a clothed act), or when a
  garment recorded removed appears worn. (Operator ruling 2026-12-06, session `abb4649d` step 42.)
- a cast clause (the husband outside) is only in the contract when the plan actually stages him; a clause requiring an
  absent character can never be satisfied. `ContractBuilder` suppresses the `excluded`/`watch` frame when the beat has
  no rendering husband position (and no watcher position for `watch`).
- **the staging is SEVERAL must-includes, and only the short position clause is the hard one** (D-258, 2026-12-08). The
  contract carries `Staged: <position>.` on its own; the way into that position, the control, the exposure line, the
  body naming, the garment line and the stay are separate clauses. The parser promotes a missed must-include that quotes
  `Staged:` to the hard `Staging` class; when the whole staging was one clause, a model that found only the body naming
  missing quoted the `Staged:` clause and refused an act that had staged its position (session `a68df937` step 16).
  `ActStaging.Clauses` is the one composer; `ActStaging.Clause` is their joined form for a caller that prints one line.
  The way-in clause has two forms (D-505, session `cfaf5d9f` step 5): `StagingEntryClause` ("Get them into it from where
  the previous page left them: show the small move that takes them there ... do not open already in this staging") when
  the previous page was not already there, and `StagingContinuationClause` ("They are already in this staging from the
  previous page: continue in it and do not replay the move that took them there.") when an act is already open and the
  previous committed page's `stagingPosition` equals this beat's position. The entry clause otherwise contradicted the
  `Continue:` clause and made the writer replay the previous page.

**Evidence (2026-12-05, session `abb4649d` step 25):** the pinned plan for the lap act carried *"Staged: on her back
beneath him"*, *"Wardrobe this beat: … dress is off"*, and *"He is outside it and kept there"* while its only positions
were the wife and the other man. The staging now derives the lap from the act id, adjusts the dress instead of removing
it, and drops the excluded-husband clause when he is not staged.

**Correction (2026-12-06, session `abb4649d` step 42):** the actor removed his trousers, which the staging had recorded
`garment-adjusted` ("open at the waist"). The operator ruled that this is not a contradiction: the staging is the
minimum the act needs, and the page may undress further; the extraction records the removal. The verifier no longer
flags a Worn/Adjusted → removed on its own. The short-lived "everything else stays on" bare clause was reverted; only a
staging line that explicitly says a garment stays on can make a removal a regression. This is the rule that must not be
reverted now.

**The one-act instruction may never read as the climax.** The old must-include "The beat ends on this act" was read as
*the sexual act ends here* and the writer wrote the orgasm in an intermediate act's beat. The authored act rows still
carry the older sentence ("This beat covers this act only: show the act, then stop at its completion..."), but
**D-506 (2026-12-20)** removes that sentence from an open-act beat's built contract and replaces the authored base stop
condition and mechanics `StopHint` with ONE clause, **`ContractBuilder.OpenActStopClause`**:
*"the act is on the page and continues while it is in progress; stop the beat before his orgasm or finish, and do not
repeat the act or advance to another act"*. It is the scene's and every position's only open-act stop instruction; it
never says `finished` while the same contract says `still in progress`. Finish beats keep their own stop semantics. The
structural one-act rule lives in the beat model, not in the content's must-include; the migration converter's old
`BaseStopCondition` is left untouched (its source is outside D-506's approved scope). [code: `ContractBuilder.OpenActStopClause`,
`IsLegacyActStopClause`; tests: `ContractBuilderTests.OpenAct_ContractHasOneConsistentStopInstruction_AndNeverSaysFinished`,
`FinishContract_NeverContainsTheOpenActStopInstruction`]

**The wardrobe clause is a transition, not a state.** `WHAT EVERYONE IS WEARING` (scene) and SELF (position) are the
baseline. `StagingGarments.Clause` now labels its lines **`Wardrobe transition this beat (from the state above, not the
whole wardrobe):`** and says, per assertion, that an adjusted article *is moved to the target state and is not removed*
(`open`, `pulled aside`, `pushed down`) or that a removed article *is taken off this beat - show it coming off on the
page*. The trigger is unchanged: nothing is asserted when the baseline already meets the exposure or no garment is
recorded. The configurable D-507 instruction is not implemented (not approved); the wording is fixed C#. [code:
`StagingGarments.Clause`; tests: `ActStagingTests.TheBareGrind_DeclaresTheExposureCap_NotAStrippingOrder`,
`ARemovedGarmentClause_SaysItComesOffAndMustBeShownOnThePage`,
`TheWardrobeClause_IsIndependentOfTheBaselineAndHasNoClauseAtTheTargetState`]

**Why this is recorded here:** the staging-vs-act contradiction and the "ends = orgasm" misreading both produced
`DRAMA-VER-001` failures that could only be "fixed" by rewriting the contract; this section is the authority that
prevents the regression.

**D-594 (session `1e8c835b` step 6).** The `3a` act's authored mechanics sit or kneel at his hip; its staging must
not say she is on her back or standing. `ActStaging.Select` restricts this code to its explicitly hosted staging rows;
`FrameBands.Positions` supplies the staging-only `At His Hip` row for bed, floor, seat and bench. With no supported
surface the existing no-staging result applies, not an incompatible position. Facade cover remains an independent
must-include and hard staging verification is unchanged. `[code: ActStaging.Select, FrameBands.Positions;
test: ActStagingTests.ManualOnHim_UsesItsOwnPosition_ForEveryRegisterAndSupportedSurface,
SceneFrameContentTests.CoveredManualOnHim_KeepsActStagingAndFacadeCoverInTheSameContract]`

---

## 2. What landed (2026-12-02, pack `drama-core@1.9.21`)

- **`ActStaging`** (Domain/Director): the exposure vocabulary, the selection, and the one-line contract clause.
  Selection reads the act's code (family + depth), the place's surface tags (`SceneBrief.PlaceSurfaces`, new) and the
  place's undress limit; the position comes from `FrameBands.Positions`, which already carried each position's hosted
  acts and required surfaces. `FrameBands.PositionRule` gained `Control` and `Hint` — who drives and the phrase the
  contract prints.
- **The contract**: an act beat's `mustInclude` now carries `Staged: …` after the physical clause. A finish has its own
  move; a warm-up rung (1a-1f, 2a-2d) belongs to no family and gets no staging line. A caller with no brief gets none:
  the stage is never guessed.
- **The register shapes the staging**, not a fourth axis: performative prefers the room-facing arrangement
  (Cowgirl / Chair Straddle / Amazon), hesitant the close one (Missionary / Lotus / Side-by-side), hungry whichever
  gets contact fastest. Same act, same code, different picture.
- **The two grind rows** now state the contact only — `act.grind.clothed` (1g) is his cock pressed along her with the
  cloth between them, `act.grind.naked` (2e) is her pussy sliding on his cock with neither inside the other. Their
  six register rows and the converter's restated spec match. The thigh is gone from the pack.
- **Evidence**: `ActStagingTests` 10/10 (exposure by depth and place cap, register→position, room-only positions,
  warm-ups and no-brief get nothing, the unknown-limit error), `GrindContentTests` 4/4, `SceneFrameContentTests` 11/11
  including the end-to-end wiring proof, Director+Prompts 364/364, manifest 1.9.21.

**Known conflict, named not hidden:** a place that allows no undress can still host a bare-rung act (the place table
only restricts *penetrative* by undress limit). The staging clause then says the cloth stays, so the contradiction is
visible in the beat rather than defaulted away. Closing it means deciding whether `FrameBands.Hosts` should cap
non-penetrative families by the undress limit — a one-line rule with content consequences (an outdoor bare grind would
become illegal). Operator call.

**D-413 (2026-12-16) — an inside finish keeps the open act's staging.** Session `beb2e274` steps 10-11: the `legs-up`
act staged "on her back, him over her or beside her"; the `finish.him` beat opened in the lap position with no
repositioning. The finish contract had no position and `StepPlan` did not record the chosen one. Act plans now carry
`StagingPosition` (`ContractSet.Staging`), and for a `finish-renderer` whose landing is in
`FrameBands.InsideFinishLocations` (`Creampie`, `Inside Her`) `DramaStepOrchestrator.OpenActStagingHint` reads the open
act's plan at its `act-in-progress` start step — the stored position, or the old plan's `Staged:` clause for a live
retry — and `ContractBuilder` prints a concrete `Staged:` + "Stay in that staging through the finish" clause. A
landing off her body may still reposition and the finish writer stages that move. Tests:
`FinishContractDirectnessTests.AnInsideFinish_InheritsTheOpenActsStaging_AndAnOffBodyFinishDoesNot` and
`FinishStagingInheritanceTests` (field, old-plan fallback, no-plan null). Position memory is the half of D-411 now
landed; the `pounding` positionless-act rule stays open. `[code/test/session beb2e274]`

**Also landed with it (D-160), the family hygiene that must not resurface in the pass:**
- `act.grind.her` is now a real grind at `4c` (she grinds on his cock to her own finish) and `4c` is classified
  **grinding**, so the grinding finishes end it and it no longer duplicates `act.manual.her`.
- The 4x holes are **declared** (`ActRungs.NoActCodes`): `4a`/`4b`/`4d` would duplicate `3a`/`3b`/`3c`, whose content was
  authored one band earlier. Any undeclared hole now fails the suite.
- The hesitant register no longer says the act was interrupted (it contradicted the rung it paid for); all 30 rows and
  the converter say the same thing.
- No pack entry carries mojibake; the contract a writer reads is clean.
- The two grind acts are named for the **contact**, not the dress (D-160 follow-up): `act.grind.through-cloth` (1g) and
  `act.grind.bare` (2e). The old `act.grind.clothed`/`act.grind.naked` named staging, which is the model this pass
  exists to undo.
- Guards: `ActFamilyHygieneTests` (5) — family vs name, code vs act, register vs converter, no-interruption, no-mojibake.

---

## 3. GATE ZERO — the extractor's code vocabulary (nothing below starts before this)

**The defect, measured.** The extraction prompt lists fact types with hints; `intimacy-step`'s hint reads *"one coded
step of the pair escalation ladder (codes 1a..8g) that the prose actually depicts at the code's depth"*. There is **no
code → act mapping anywhere in the prompt**. The model is asked to name a code from a scale it has never been shown.
Measured consequence, dev DB:

| evidence | number |
|---|---|
| `act.grind` beats across sessions | 33 |
| beats that needed 3 attempts (all `ladderRungOutrun`) | 21 (plus 1×5 and 1×7) |
| prose codes reported instead, on grind beats | `5a` (his mouth on her) 13, `6a` (mutual oral) 12, others 18 |
| session `20175167` step 5 | clothed grinding prose → reported **5a** |
| session `20175167` step 21 | *"his fingers curled inside her"* → reported **6a** |

The engine survives this — the prose rung is discarded (D-122 2c) and the planned code is committed with Engine
provenance — so the ladder is right and the *journal* is noise: three LLM calls per act beat, a deviation on every one,
and an "outrun" signal that fires on correct prose. The richer the prose gets (the whole point of the EROTIC-ARC pass),
the worse this gets. It is also the one input that would make a future "did the prose run past its act?" check
worth anything.

**Options.**

| option | what it does | cost | risk |
|---|---|---|---|
| **A — give the extractor the table** (recommended) | derive the code → act line from the pinned act rows and put it in the `intimacy-step` hint ("1a: a look held too long; 1b: a deliberate touch through cloth; …; 1g: hips grinding, clothed; 2e: bare grinding…") | one derivation + a longer hint | the holes (4a/4b/4d) need naming; a long hint uses prompt budget |
| **B — stop extracting the code** | the extractor reports *that* an escalation happened and its evidence; the engine assigns the beat's own code | removes the judgement entirely | loses the over-run detector; the stop-at-act verifier needs another signal |
| **C — contact names instead of digits** | the prompt speaks in act names (`cloth-grind`, `bare-grind`, …) and a mapping converts | a vocabulary + a mapper | a second naming layer to keep in step |

**Recommendation: A**, because it is the only option that keeps the over-run signal, and it must be *derived from the
pinned acts* so a new act cannot drift out of the table. C is the fallback if A still mislabels; B is the fallback if
the retry rate does not fall.

**Acceptance for gate zero (all three):**
1. A scripted night where every act family is played, and **attempt 1 passes on every act beat** with no
   `ladderRungOutrun`.
2. The 33-beat grind baseline re-run: the reported prose codes for 1g/2e are **1g/2e**, not 5a/6a.
3. The deviation count per act beat drops from ~1 to 0 (the `DRAMA-EXT-015 proseRung` line disappears).

**Where:** `ExtractionPromptTemplate` (the hint is built from the fact type), plus the derivation from the pinned
catalog. Tests: a new `ExtractionPromptLadderVocabularyTests` (every implemented code appears with an act name; every
act's code appears; the holes are named as holes).

---

## 4. The pass after gate zero

### Phase 1 — staging for the hand and mouth acts (manual 3a/3b/3c/4c, oral 5a/5b/6a)
The same treatment the grind rows just got: strip the position and the state of dress out of the mechanics, keep the
contact, the rhythm, the stop line and the act's own prohibition, and let `Staged:` supply the rest. `ActStaging` already
knows these families (their exposure floor is `bare`); the work is content plus a per-row check that no row names a
position ("astride", "on his knees", "against the wall") in its own mechanics.
**Acceptance:** a static test (no position phrase in a ladder act's mechanics; the pack's own `FrameBands.PositionRule`
hints are the only place a position is named) + a night where a handjob is written in two different places and reads
differently.
**Not in this phase:** `act.grind.her`'s misnomer (it is a manual act named grind) — decision DQ-1 below.

### Phase 2 — the positional intercourse rows (operator's own decision)
Eleven rows are the same act staged differently (missionary, from behind, bent over, standing, legs up, prone, against a
wall, riding, spooning, on the lap, pounding), each with its own code. Under the model they are either
**(a)** kept as the heat ladder they have become — legitimate, but then their names are positions and their codes are
heat, and the staging clause should be suppressed for them so the act's own position is the truth; or
**(b)** collapsed into one act with the position as staging — the model applied consistently, but it changes the ladder,
`LadderPolicy`, the finish reachability audit and every rung the nightly journal has recorded. This is the operator's
call and the pass does not pre-empt it.

### Phase 3 — garment state (depends on D-135)
`ActStaging` writes conditionals today ("whatever is still on them elsewhere stays on") because no state records what
anyone is wearing. The wardrobe item is planned, not built. When it lands, exposure can read the actual garment: a dress
versus trousers, an open fly, underwear aside. Until then the staging is honest but leaves the writer to resolve the
dress question — which is exactly where the old thigh came from, so this is the phase that makes the model *reliable*
rather than merely correct.

### Phase 4 — the finish side against the staging model
- **`His Thigh`** is still a her-finish place for the `grinding` family. It described the act that no longer exists;
  the natural place is against his cock / across his stomach. DQ-2.
- The finish **positions** and the act **positions** share one table, and the pin covers the pack's 25
  `finish-positions` entries. Any new **finish** position must be added to both, and the pin will say so. A position
  added for an act's own body variant (D-285's `Seated Braced`) is **staging-only**: it is not a finish move, must not
  shadow a pack key, and must carry the act codes it is honest for (`PositionRule.HostedCodes`) so it cannot widen the
  finish system (D-297, 2026-12-10).

### Phase 5 — register × staging on a night
The register chooses the position; that claim is unit-proven and night-unproven. Acceptance: two registers of the same
rung drawn in the same room on the same night show different stagings (performative astride facing away or room-facing,
hesitant close and hidden), and the prose obeys the `Staged:` line rather than reverting to one picture.

---

## 5. Decision queue (operator)

| id | question | options |
|---|---|---|
| DQ-1 | ~~`act.grind.her` (4c) is his hand to her orgasm, named "grind"~~ | **RESOLVED 2026-12-02 (D-160):** re-authored as a real grind at 4c and `4c` reclassified as grinding; the retired ladder's table (`4c` = grinding naked) was the authority |
| DQ-2 | `His Thigh` as a her-finish place for grinding | now sharper — the corrected 4c ends with her coming on his cock: reword to *against his cock* / *on his stomach*; drop it; keep |
| DQ-3 | may a place with `undress: none` host a bare-rung act? | cap non-penetrative acts by the limit (content gets stricter: outdoor bare acts become illegal); keep the visible contradiction |
| DQ-4 | the eleven positional intercourse rows (§4 Phase 2) | keep as heat + suppress staging; collapse into one act + positions; defer |
| DQ-5 | gate-zero option (§3) | A (recommended), B, C |

---

## 6. Not in this pass

- No new act codes, no ladder-order change, no `LadderPolicy` change.
- No change to the finish move catalog beyond DQ-2.
- No garment state (D-135's own plan owns it).
- No prompt-budget redesign beyond the `intimacy-step` hint that gate zero adds.

**D-243 (2026-12-08, session `2f921cd8` step 10): the act's MECHANICS also name the position when the id does not.** The
`act.grind.her` body said "keeping her over him; she is over him" and the id-only D-192 rule fell through to the
register/order ("on her back beneath him"); the writer followed the act and the verifier failed the staging for three
attempts. `ActStaging.Select` now reads `Storylet.Mechanics.Body`; "over him" stages the top positions (`Cowgirl` first)
before the register fallback. The same act's body said "naked" while its code (`4c`) is the `bare` exposure; it now says
the dress is up and the underwear pulled aside, so the act text, the staging and the wardrobe minimum agree.

## D-380 follow-up (2026-12-14, session b1ed44a5 step 13)

The body-words clause (`Name what is touching what, in the body's own words: …`) is the act's own contact, derived by
`ActStaging.ContactNaming` from the act's intimacy code (D-285). The warm-up 2x family now has its own words: `2a`
bare-skin → "his hands, her bare skin"; `2b` undress → "her hand, his cock, her breasts, her bare skin"; `2d` breast →
"his hands and his mouth, her breasts". The undress's special early-return `StagingChoice` must carry `ContactNaming(code)`
(it previously omitted it and fell to the generic "his cock, her pussy, the hand, the mouth", which names organs the
undress mechanics never put on the page). The bare-skin/breast acts publish no staging/naming clause at all
(`ActStaging.Select` returns null); their switch entries are family completeness. Tests:
`ActStagingTests.TheBodyWords_NameTheActsOwnContact_NotAGenericOrganList`.

The location check's companion fix (D-380 A) is in `ENCOUNTER-ENGINE-REFERENCE.md` §8.3: a background/modifier place
("the deck light", "the party in the living room") is not the page's opening place.

**D-427 mapping correction (session 8adaf99c step 9, 2026-12-17).** `act.penetrative.prone` was not in `ActStaging.ChooseForAct`'s act-id map, so it fell back to Missionary and emitted "Staged: on her back" against the act's own "On her front, lying face down." The act now maps to `Prone Bone`, whose surfaces are bed/floor. The Hot Tub has floor but not Prone Bone-approved water; the corrected staging is prone on the floor, not in the water. A face-down-in-water position would be a new position/surface rule. See D-427.

**D-492 mapping correction (app session 933d9c50 step 27, 2026-12-19).** The same defect for `act.penetrative.bent-over`: the id had no mapping, so the base act fell to Missionary ("on her back") and the performative register to Cowgirl ("astride him, facing him", "She sets the rhythm"), while the act's own body says "she is on her feet, bent over, him behind her". The id now maps to `Standing Rear Entry` -> `Over the Edge` -> `Standing` -> `Doggy Style`; the base and every register stage `Standing Rear Entry` with him in control. The generic penetrative (6x-8x) body-word clause is now "his cock, her pussy/cunt", matching the system prompt's "pussy/cunt" wording (the step failed the clause on the writer's "cunt" for three attempts). See D-492; test `ActStagingTests.TheBentOverAct_IsStagedBentOver_NotAstrideOrOnHerBack`.

**D-493 mapping correction (app session 933d9c50 step 39, 2026-12-19).** The rest of the penetrative position ids were still unmapped. `act.penetrative.standing` staged Cowgirl ("astride him, facing him", "She sets the rhythm") against its own "lifted against the wall, her feet off the floor"; `ride` (id does not contain "cowgirl") fell to Missionary in non-performative registers; `legs-up` fell to Missionary/Cowgirl; and `pounding` (a PACE whose body says "in any position except her on top, he is the one driving into her") fell to Cowgirl in the performative register — the one position it forbids. Fix: `ride` -> Cowgirl/Reverse Cowgirl/Amazon/Seated Lap; `standing` -> Suspended (Lifted)/Against the Wall/Standing; `legs-up` -> Butterfly (Legs Raised)/Piledriver/Missionary; `pounding` -> Doggy Style/Against the Wall/Standing/Prone Bone/Butterfly (Legs Raised)/Missionary. Tests: `ActStagingTests.TheStandingAct_IsStagedLifted_NotAstrideOrOnHerBack`, `TheRideAct_IsStagedOnTop_InEveryRegister`, `TheLegsUpAct_IsStagedLegsRaised_NotFlatOnHerBack`, `ThePoundingAct_IsNeverStagedWithHerOnTop`. See D-493.
## Addendum (2026-12-26) - the initiator/content owns the control (D-577)

The position's `Control` is a default, not the authority. The storylet's `initiator` and authored active words decide who
acts; the staging may not contradict them. `act.grind.*.other*` (initiator `other`, mechanics "his hands on her hips,
moving her", register "he moves first") stages "He sets the rhythm."; the wife-initiated `act.grind.her` stays "She sets
the rhythm."; the other-initiated `act.penetrative.ride.other` stays hers because its content says "letting her ride:
his first pace, then hers". The other-initiated grind's `betrayalWhat`/body/contract are other-active. The target's answer
says "accepts the act", not "takes the act". `ContractContradictionGuard` (`DRAMA-CFG-006`) fails an other-initiated grind
that carries "She sets the rhythm" or the base "grinding herself"/"against him" words. The audit is
[CONTRACT-CONTRADICTION-AUDIT.md](CONTRACT-CONTRADICTION-AUDIT.md). Tests:
`ActStagingTests.OtherInitiatedGrind_IsHisRhythm_TheBaseGrindIsHers`,
`ContractBuilderTests.Build_TheOtherInitiatedGrind_IsHisActAndHisRhythm`, `ActAgencyContentTests` other-initiated active
words.