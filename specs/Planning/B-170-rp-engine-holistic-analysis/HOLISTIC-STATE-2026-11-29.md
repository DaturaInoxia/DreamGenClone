# HOLISTIC STATE — 2026-11-29

**How to use this page (read this first, then follow the rule for the job):**

1. **Orientation — always.** §1–§3 first: what is in flight, and therefore what is currently *unproven*. This is the
   fastest way not to re-diagnose a fixed item or trust an unlanded one.
2. **Diagnosing an issue — this page, then the item.** Find the id in §4. If it is closed, the item's evidence says
   why: do not re-open it without new evidence. If it is open, read the item's section in `DRAMA-BACKLOG.md` — that is
   where the evidence lives (session id, test, file). This page gives priority, not proof.
3. **Analysing a prose — the session is the authority.** Read the journal/render first; use this page only to know
   what has already been diagnosed. A night can contradict this page (it is a snapshot); when it does, the night wins
   and the page gets corrected.
4. **Implementing a work item — the item's handoff and its code sites first** (`D122-ACT-CHAIN-HANDOFF.md`,
   `D123-ACTS-HANDOFF.md`, or the item's section), then this page for order and dependencies. Do not implement from
   this page: it carries no specification.
5. **Never cite this page as evidence.** Cite the session id, the test name or the file line. This page is an index.
6. **When anything lands, update it in the same pass** — the item *and* §2/§4 here. An index that is not re-stamped
   becomes the next stale document, which is exactly the problem it exists to solve.

**One entry point.** Everything else in this folder is evidence for a line below. If a fact here disagrees with an
older document, this page is newer and wins; the older document is still the evidence.

---

## 1. Where the system stands in one paragraph

The engine runs end to end: sessions, prose, extraction, facts, journals, the web app, 2,145 orchestrator/unit tests
green. The **act chain** — the sex-ladder the whole product depends on — is the one thing that has never worked
through a night: acts repeated, failed on the rung check, and after the latest work stopped advancing at all. The
cause of the "stops advancing" was found and fixed at the root (a duplicated code extraction returning a digit), and
a night is playing to prove it. Everything else — the husband's awareness, the theme variety, the length, the role
state — is downstream of that chain and is organised below.

---

## 2. What landed this week (code + content)

| change | what it does | where | status |
|---|---|---|---|
| **D-123 A — mechanics clause** | acts carry a structured `mechanics` (hands/body/sound/response/pacing/stop) composed into the clause | `Storylet.Mechanics`, `ContractBuilder.MechanicsClause` | landed, 29 acts carry it |
| **D-123 A — bodies block** | `BODIES IN THIS SCENE` from the character profile, in words | `CharacterBodyProjection`, `DramaPromptBuilder` | landed |
| **D-123 A — stop point** | `stop-at-act` / `finish-in-act`, `endsEncounter`, narrow verifier suppression | `ContractBuilder`, `DeterministicVerifier`, `StateCommitter` | landed |
| **D-122 1.1 — act ceiling** | the heat ceiling and style text now come from the act's own code, not the plan's band | `ActRungs.CeilingOf`, orchestrator | landed |
| **Register split** | style register from the code **family** (1x/2x/3x…), ceiling from the code number | `ActRegisters` | landed |
| **D-122 4 — rung earned** | a failed beat writes no `intimacy-step`; `CommitInput.Verified` | `StateCommitter` | landed |
| **D-122 5 — monotonic ladder** | next act is exactly the next code; a finish closes the scene; 1x opens it | `LadderPolicy`, `LadderGate` | landed, gate wired |
| **the gate's code (lead)** | `IntimacyCode` returned only the digit, so every act was denied "anchor 1c, expected 1d". Now delegates to `ActRungs.CodeOf` | `StoryletSelector` | **fixed 2026-11-29, tests 67/67** |
| **D-131 — first-time guard** | `not exists(fact('finish'))` on `fling.first-time` | content | landed |
| **D-132 — test debt** | retired ladder fixtures moved to `Tests/Fixtures/retired-storylets`, scoped quarantine list | tests | 2145 pass / 79 skipped |
| **D-133 — act bands** | truncated to 1..5 mechanically | content | placeholder, not authored |
| **D-142 — act in progress (spec v2, operator choice (a))** | a new `ActSituation` kind (facade/brief/private/open, actBudget/finishAllowed/privacyFloor); the kind derived per beat from journal facts; `act-in-progress`/`act-closed` engine records with I-17 provenance; the contract suppresses the act's "one act per beat" rule while an act is open and replaces it with a continuity clause (named for the pair, soft for the husband, dressed by the place); the selector promotes the matching finish once the kind's budget is spent (`BudgetFinishBonus` ×4.5 with the ceiling term, exempt from the reservation once per scene, journaled) | `ActSituation`, `ActSituationDerivation`, `ActContinuity`, `SceneBrief`/`SceneBriefBuilder`, `ContractBuilder`, `StoryletSelector`, `SceneBoundary`, `DramaStepCatalog`; pack `drama-core@1.7.0` | landed 2026-11-29 — unit 13/13, orchestrator 1/1 on the real pack, night `368f2886` derives all four kinds; **the brief/private acceptance waits on act selection (D-139/D-140)** |
| **B1 — the cast-divergence instruments** (program Phase B) | two dose–response tests on the real pack: three shipped wife profiles ordered by MEASURED starting-dimension distance, one seed, opening beats and mid-scene beats. Changed beats are monotone but SATURATED (5/6→5/6 opening, 4/4→4/4 mid-scene); the graded end-state distance grows with the dose (613.9→1172.5; 492.3→995.7). The class also moved to the D-134 projected setup, which un-reddened its two existing tests | `ProfileDrivenDivergenceTests`; baseline `B1-DIVERGENCE-BASELINE.md`; D-148 | landed 2026-12-01 — class green 4/4, no production code |
| **B2 — the husband-noticing instrument** (program Phase B) | oblivious vs observer husband on one seed, low-libido held for both, the noticing beat pinned on the first ordinary beat: **RED as expected** — perceptiveness/attentiveness 10/10 vs 85/85 resolve the identical `husband.watchful` propensity (0.2000), draw (0.4422) and branch (`falls-flat`), because the check reads `sex.libido` (F-003 Point 2). The acceptance assertion is quarantined with the measured red; C2 removes the Skip | `ProfileDrivenDivergenceTests`; baseline `B2-HUSBAND-DIVERGENCE-BASELINE.md`; D-148 | landed 2026-12-01 — 5 passed / 1 skipped / 0 failed |
| **B3 — the other-man divergence instrument** (program Phase B) | nice-guy vs dominant other man on one seed, balanced libido held for both: his own checks move (`om.flirt`/`om.pursue` 0.4818→0.2901, `om.claim` 0.60→0.925) but the beats HE initiates are **IDENTICAL** (steps 5/6/7/18) — the same draws landed the same branches and selection does not read his dims. Behavioural assertion quarantined; C5 removes the Skip | `ProfileDrivenDivergenceTests`; baseline `B3-OM-DIVERGENCE-BASELINE.md`; D-148 | landed 2026-12-01 — mechanism green / behaviour red |
| **B4–B6 — the Phase B audits and protocol** (program Phase B) | read-only OM wiring audit: origin 0 readers, entanglement absent, discretion 0 for him, pursuit 9 readers (interest only), persistence 1; +1 casting check: `other2` already supported by the pool/slot machinery and genesis (per cast member + per declared pair), no shipped scenario casts one; night protocol: every acceptance night now runs twice, one preset flip, and records the divergence column | `B4-OM-WIRING-AUDIT.md`, `B5-SECOND-OTHER-MAN-CHECK.md`, `NEEDS-A-NIGHT-MATRIX.md`, this page §6 | landed 2026-12-01 — B4/B5 read-only, B6 protocol only; unexecuted on a night |
| **D-137 — prompt voice** (program Phase C1) | every bound agent's state line is `"Name: …"` in the voice the role declares: husband/other men masculine (`hard`, not `wet`), wife feminine (text unchanged), background pronoun-free; the scene prompt heading is `STATE RIGHT NOW` (was `HER STATE RIGHT NOW`); the role→sex mapping is one truth (`DramaRoles.SexOf`, which the verification surface now delegates to) | `AffectMood`, `DramaRoles.SexOf`, `BoundarySexes.OfRole`, `DramaScenePromptBuilder`; `D137MoodVoiceTests`; D-137 | landed 2026-12-01 — tests green, **prose effect night-unproven** |
| **C2 — F-003 routes 1–2** (program Phase C, husband) | the husband's noticing reads his ABILITY: `husband.watchful`/`husband.games` propensities replaced the legacy desire term with perceptiveness AND attentiveness; a husband's missed perception contracts the explain-away (not the flat null); the scene PRESENT block names each present agent's genesis personality as authored voice; **B2 goes green** (0.1000 `falls-flat` vs 0.8500 `lands`); `husband.confront`'s D-117 gate restored at the converter (it had been lost in the 11-30 regeneration) | `AgendaStoryletConverter`, `AgendaPropensityDerivation.Replacing`, `BranchWording`, `DramaScenePromptBuilder`, `GenesisPresetNotes`; pack **`drama-core@1.9.2`**; `C2NoticingContentTests`, `HusbandStancePresetTests`; plan C2 | landed 2026-12-01 — dev DB reseeded (`upgraded=5`); **prose effect + stance (D-149) night-unproven** |
| **C3 — D-124 + D-090 (+ D-149)** (program Phase C, husband) | the stance is one monotonic state again: `affair.near-miss` writes `suspects`, `husband.confront` writes `confronts` (both at the converters, so no regeneration can drop them — closes D-149); one reader/rule `HusbandStance` (newest wins, ladder `unaware < suspects < knows-and-ignores < confronts`, participation off it); a PROSE-EXTRACTED regression is refused `DRAMA-STANCE-001` at commit (the beat's own effect never is); the scene prompt states `Ken's stance right now: …` in D-137's style | `HusbandStance`, `StateCommitter`, `AffairFlingActConverter`, `AgendaStoryletConverter`, `DramaScenePromptBuilder`; pack **`drama-core@1.9.3`**; `HusbandStanceTests`, `StateCommitterTests`, `HusbandStanceCarryTests` | landed 2026-12-01 — dev DB reseeded (`upgraded=3`); **night unproven** |
| **D-151 — cast removal left dangling references** | removing a cast row in the Scenario Editor left the `pairs`/`couples`/`startPresence` rows naming that agent, so the setup saved but could not start a session (GEN-011, raw ids, after the session record was created). One rule (`ScenarioSetupReferences`) now refuses an uncast reference as `DRAMA-SEED-001` at the earliest load (options screen, seeder, editor save, converter), and the card's Remove now takes the agent's rows with it and says what it removed; GEN-011 names the section/row as the defensive tail. The operator's Party setup was repaired to v12 | `ScenarioSetupReferences`, `PayloadSchemaValidator`, `ScenarioDramaSetup.RemoveCastMember` + card, `GenesisDraftBuilder`; `PayloadSchemaValidatorTests`, `ScenarioDramaSetupTests` | landed 2026-12-01 — affected set 87/87; **the operator's next session creation is the acceptance** |
| **D-152 — a storylet read an unbound role** | `group.husband-joins` (roles wife/other/husband) read `agent(other2)` in its interest, so a one-suitor Party died at selection (session `882f9755` step 4, `DRAMA-CEL-003 unknown binding 'other2'`). Fixed in the converter (only the bound man) + pack `drama-core@1.9.9`; a new static pack test forbids any storylet naming a role it does not declare (CEL fields + check subject roles) | `GroupCollectionConverter`, `content/drama/Storylet/group.husband-joins.md`; `PackValidityTests` | landed 2026-12-01 — 25/25; **existing sessions must re-pin or be recreated** |
| **D-154 — the decided question retires** (from step-6 analysis of `882f9755`) | both claim beats (`om.claim`, `claim.test-him`) gate `not exists(fact('accepted', {a: husband, b: wife}))` — the `stag.propose` one-shot shape — so a night that has accepted the arrangement can no longer draw a beat that re-plans her refusal; `om.claim` also declares the husband as a NON-rendering role (the placement gate now requires him in the room, the beat's own "in front of Ken" shape); the claim-mode live-theme flags read the journal through ONE reader (`ClaimModes.ThemeLive`, `theme-ignited {theme}`) — the old `theme.`-dot scan never matched anything; pack `drama-core@1.9.10` (om.claim v7, claim.test-him v2), dev DB reseeded `upgraded=5`; **the dead `wife.test-him` claim-plan arm recorded (the entry is `claim.test-him`), not activated — operator decision** | `AgendaStoryletConverter`, `ClaimModes.cs`, `DramaStepOrchestrator.ClaimModeReadings`; `PackValidityTests.Pack_ClaimBeats_RetireOnceTheArrangementIsAccepted`, `ClaimModesTests.ThemeLive_*` | landed 2026-12-01 — targeted 33/33 green; **prose effect night-unproven; the `Arrangement` input still reads the static setup field (dormant while the question is retired)** |
| **D-153 — every walker gets their own move fact** (from step-6 analysis of `882f9755`) | the extraction states the every-walker relocation rule in both messages and the `moved`/`following`/`arrived` hints carry it, so a prose walk-out can no longer move one agent and strand the pair indoors (the step-5/6 shape that refused `stag.joins`/`stag.watches` on `presence:other` + `together(wife, other)`, 94/266 candidates); pack `drama-core@1.9.10` (the three fact types v2) | `ExtractionPromptTemplate`, `content/drama/FactType/moved.md`/`following.md`/`arrived.md`; `PresenceLocationVocabularyTests.ExtractionPrompt_RelocationRuleNamesEveryWalker` | landed 2026-12-01 (prompt); **acceptance = a night: the beat after a group walk-out shows every walker in the new place and the `together`-gated arc beats eligible** |
| **D-156 — the sanctioned ask: the couple puts it to HIM** (operator ruling 2026-12-01) | two offer acts (`stag.husband-offers`, `stag.wife-offers`) put the couple's proposition to the other man once the knowledge pair is made — one-shot, eligible before any intimacy; HIS answer is the beat's decided check (Commitment, subject `other`, from his attraction to her + his trust in the husband + his libido) writing the new `offer-answered` fact; the four sanctioned modes (`stag.watches`, `stag.joins`, `facilitate.arrange-to-watch`, `group.husband-joins`) all gate on his accepted answer, and his decline closes the family for the night without breaking anything; pack `drama-core@1.9.11` (678 clean entries — the 707 of 1.9.9/1.9.10 had counted 29 scratch duplicates in `content/drama/working/`) | `StagActConverter`, `HusbandDispositionStoryletConverter`, `GroupCollectionConverter`; `StagOfferTests` (5 proofs incl. the modes' before/after); fixtures: `StagCompleteTests`, `GroupCollectionCompleteTests` | landed 2026-12-01 — stag/group/pack classes 37/38 (the 1 red is the pre-existing arena failure); **the acceptance night: the ask says it plainly, his journaled answer opens or closes the family** |
| **D-153 — Sam bound by an id the scenario no longer has** | a one-off restore of the pack's Party setup (`CreatedBy='g1-night-fix'`) re-introduced the legacy Sam id `28d673b0`, while the scenario's Sam is `20655e1e` → GEN-011 at cast. The dev setup is repaired to v14 (every Sam reference re-pointed); the pack/spec still hardcode the legacy id, so a future pack restore re-breaks it and `convert` refuses until the operator picks which id is canonical | dev DB `ScenarioSetup` v14; `artifacts/analysis/D153-party-setup-v13-before.json` | repaired 2026-12-01 — **the pack/scenario id decision is open** |
| **D-156 — the retired ladder family removed for good** | `ConvertRunner` no longer calls `LadderConverter` (the D-146 precedent; the converter stays in the tree), the 32 `content/drama/Storylet/ladder.*.md` are deleted, the manifest is `drama-core@1.9.11` (675 entries) and `drama-seed` pruned all 32 rows; a 12-beat acceptance night (`f596effb`) pins and draws no `ladder.*` | `ConvertRunner`, `content/drama/Storylet`, `pack.json`, dev DB | landed 2026-12-01 — 0 catalog rows, acceptance night clean; sessions that pinned a rung must be re-created |
| **D-157 — the scene frame's open test** | the brief carries `SceneOpen`/`SceneOpens` from `SceneFrame.HasOpenScene` + `OpensScene`, prints open / opening / none with the number the beat will open, and `ContinueEncounterClause` keys on `SceneOpen` (was `SceneNumber > 0`, true for a closed pair) | `SceneBrief`, `SceneBriefBuilder`, `ContractBuilder`, `DramaStepOrchestrator`; `SceneFrameContentTests` | landed 2026-12-01 — 351/351 Director+Prompts; **night unproven** |
| **D-158 — the encounter keeps a floor (option (c))** | `OpeningGate`: after a finish, no escalation beat opens a scene inside his recovery refractory, and across a `declared` close while the pair stay together the new scene starts at/above the code the last one reached; the brief prints "The last encounter ended N minutes ago" | `StoryletSelector`, `LadderPolicy`, `FinishRefractory`, `SceneSelectionContext`, `SceneBriefBuilder`; `D158PostFinishTests` | landed 2026-12-01; **night unproven** |

### Late 2026-11-29 — D-142 landed, then the act chain was made to START (two more fixes, two nights)

- **D-142 (spec v2, operator choice (a))** is in: a new `ActSituation` kind (facade/brief/private/open with
  actBudget/finishAllowed/privacyFloor), the per-beat kind derivation from journal facts, `act-in-progress`/`act-closed`
  as engine-written state with I-17 provenance, the contract's suppression of "one act per beat" while an act is open
  (continuity clause named for the pair, soft for the husband, dressed by the place), and the selector's act-budget
  promotion (×4.5 with the ceiling term, exempt from the reservation once per scene, journaled). Evidence: unit 15/15,
  real-pack orchestrator 1/1 (the record is written, closed `escalated`, and the next contract carries the clause), pack
  `drama-core@1.7.0`. The brief-path eligibility audit ran FIRST and is now a dated artifact: only the four
  `finish.*.her` variants are reachable in a brief; his-finishes are accepted as unreachable (his readiness gate is 80.0
  for the seeded Dean).
- **The first night exposed the real bug (session `368f2886`, 40 beats):** the kind derivation ran on every beat
  (facade 17, brief 4, private 8, open 6) and **no act was played all night** — 29 act candidates on every beat, eligible on
  one, *drawable* on none. The journal's own failure strings named the cause: `thread:exposure` and
  `theme:reserved:public-facade` excluded the ladder, and no scene can open without a first act.
- **The fix (three parts):** the thread pass and the live theme's act reservation may not exclude an eligible escalation
  beat **while no scene is open** (the bootstrap; in-scene precedence is unchanged and the theme sweeps still pass);
  the act record is now written at the commit and **gated on the rung** (an act whose prose did not earn its `intimacy-step`
  writes no record); `SceneBoundary` closes the act `finished` when the step's own `finish` fact says so.
- **Two nights prove the chain now runs.** `316170b2` (40 beats): 15 act/finish beats, 12 rungs, **3 `finish.grinding`
  beats**. `0a8b2607` (40 beats, final build): 8 act beats, 5 rungs, **2 finishes** (both finish-in-act). Records
  correct across scenes 1–5 (`escalated`, `finished`, `separated`, `scene-closed`).
- **Named, not fixed:** three act beats still earn no rung; the writer over-performs (`ladderRungOutrun`, 7 attempts on
  some beats) — D-122 change 3's territory; and the night's slip-away was never superseded, so the kind stayed `brief`
  for 22 beats (the return beat is not reachable for that long — a content item).


### Late 2026-11-29 — two root fixes landed by the lead

- **`IntimacyCode` returned only the digit** (`"1"` instead of `"1d"`), so every act was denied "anchor 1c, expected
  1d". It now delegates to `ActRungs.CodeOf` — one derivation, not two.
- **D-139 — the ladder has holes** (2c, 4a, 4b and 4d are in the 32-code order but no act carries them). A strict
  next-code rule dead-ends in the first hole. The policy now advances to the **next implemented code** (forward only,
  never backwards, never a repeat, may cross a hole); the gate supplies the implemented set from the candidate
  universe. Test: `LadderPolicyTests.TheNextImplementedCode_CrossesTheLadderHoles` — 55/55 green with the selector and
  ceiling suites.

**What that means for the running night:** it is the first night on a build where the gate is fed a real code and the
ladder can cross its holes. If it still stalls, the next suspect is eligibility, not the ladder.

### 2026-11-30 — D-145: a prose move undid the gather (live session `2ba96e0f`)

A live web session (24 beats, head step 23) fired two acts and then stalled: `act.bare-skin` `2a` at step 7, `act.neck`
`1d` at step 22, and `fling.first-time` at step 23 rendered but wrote no rung and no `act-closed`.

The cause was not the ladder. `world.gather-back` wrote `gathered(wife, other, husband)` and placed the pair in the
living room (stage-0 moves in the `moves` delta), then the **prose's presence facts** moved the wife, the husband and two
guests to the game room and left the other man behind. The journal asserted a gather the location map denied;
`together(wife, other)` is location equality, so all 30 act candidates were refused `preconditions` for **13 consecutive
beats** (9-21), and `DramaCastIsolated` logged him "alone ... for 12 beat(s)".

**Landed:** `GatheredIntegrity` + `StateCommitter` stage 1d — a presence move that takes an agent a same-step `gathered`
fact names out of the room the beat already placed the group in is dropped (`DRAMA-GATH-001`), the same shape as
`MovementIntegrity`; authored `move()` effects are untouched, and the guard only arms when the beat gathered them first.
Unit 7/7, `HusbandApproachTests` 5/5 (two earlier drafts regressed it 3/5 and were rejected); night unproven.

**Refuted, recorded so nobody re-chases it:** at step 23 the theme reservation was *not* a defect. `reservation: honoured`
with `actIds = [fling.aftermath, fling.first-time]` means a theme act was drawable and drawn (`picked=false`); the ladder's
0 drawable is the theme outranking it by design. Whether a theme act that cannot end an encounter may outrank the ladder
inside an open encounter is an operator decision.

## 3. What is in flight (do not assume it works)

1. **The acceptance night** — running now (`tools/acceptance-night.ps1 -Seed 51 -MaxSteps 40`, log
   `artifacts/analysis/acceptance-after-1d-fix.log`). It decides whether the act chain climbs. **Until it is read,
   the chain is unproven.**
2. **`lovers-before` effect** — the fact that stops `fling.first-time` repeating. Adding it crashes the harness before
   the journal opens; cause unknown; reverted. The fix must be captured from process stderr.
3. **D-137 — prompt voice** — **LANDED 2026-12-01 (rendering; the prose effect is night-unproven).** The scene prompt's mood
   section is now `STATE RIGHT NOW`, and every line is `"Name: …"` in the voice the role declares: the husband and every
   other man masculine (`hard`, not `wet`), the wife feminine (text unchanged), a background extra pronoun-free. The
   role→sex mapping is one truth (`DramaRoles.SexOf`; the verification surface delegates to it). Evidence:
   `D137MoodVoiceTests` 7/7 including a real step's prompt, prompt/step regression 33 passed (only the pre-existing D-134
   `PrologueTests` reds). **What is still owed: a night showing the writer uses the attribution.**
4. **F-003 routes 1–2 — LANDED 2026-12-01 (C2).** The husband's Perception propensities (`husband.watchful`,
   `husband.games`) now read perceptiveness AND attentiveness instead of desire; a husband's missed perception contracts
   the explain-away, not the flat null; and the scene render's PRESENT block names each present agent's genesis
   personality as authored voice (the §25 point). **B2 is green** (0.1000 falls flat / 0.8500 lands on the same draw).
   The D-117 confront gate, lost in the 11-30 regeneration, was restored at the converter. Pack `drama-core@1.9.2`,
   dev DB reseeded. **Still owed: a night (the prose effect).** The stance work (D-124/D-090 + D-149) landed in C3.
5. **D-136 — role-state parity** — the engine's live state channel was the wife's (539/108/122 storylets; 446 vs 62
   arousal writers). **D-136a landed + verified (probe ≈2:1, 113/58/18)**; **C5 landed the other man's own readers and
   made B3 green**; D-136b/c/d are C6's scope.
6. **The cast-variety instruments (program Phase B — COMPLETE 2026-12-01).** **B1** (baseline `B1-DIVERGENCE-BASELINE.md`):
   the graded outcome grows with the character distance, but the changed-beat count saturates and the mid-scene window is
   four beats of one seed. **B2** (`B2-HUSBAND-DIVERGENCE-BASELINE.md`): at the baseline the oblivious and observer
   husbands resolved the identical noticing outcome (the check read `sex.libido`); **C2 flipped it green** (0.1000
   `falls-flat` vs 0.8500 `lands`). **B3**
   (`B3-OM-DIVERGENCE-BASELINE.md`): the other man's checks move with his character but the beats he initiates are
   identical; quarantined, **C5 makes it green**. **B4/B5** read-only (`B4-OM-WIRING-AUDIT.md`,
   `B5-SECOND-OTHER-MAN-CHECK.md`); **B6** the night protocol now runs every night twice with one preset flip. **Next is
   Phase C1 (D-137).** C1–C6, D1, E, F, G unproven until run.

## 4. The backlog, organised

**Closed and verified (do not re-open without new evidence):** D-004, D-021, D-022, D-025, D-027, D-028, D-030, D-033,
D-034, D-039, D-045, D-047, D-049, D-055, D-056, D-057, D-060, D-062, D-063, D-064, D-065, D-067, D-073, D-100,
D-114, D-116. **Withdrawn:** D-072, D-089, D-120. **Deferred:** D-075.

**P0 — the act chain and the state it depends on**

| id | item | state |
|---|---|---|
| D-122 | act beats fail and repeat: ceiling/advance/relocation/verifier | ceiling + register + rung + ladder landed; **relocation clause still fires in the right room; "advance" still in the style directive** |
| D-123 | act detail + bodies | A/B landed; **Part C (finishes) ruled: fallback + bodies sentence, no 12 rewrites** |
| D-121 | a finish must end the encounter | partly in (`endsEncounter`), act gate not |
| D-145 | a prose move undid a same-step gather, so `together(wife, other)` was false for 13 beats and 0 of 30 acts were eligible (session `2ba96e0f`) | prose-move guard landed 2026-11-30, unit 7/7 + `HusbandApproachTests` 5/5; **night unproven** |
| D-146 | `finish-locations` (the move catalog) was designed and authored, then bypassed by twelve per-act finish beats with a hard-coded place rotation | move catalog wired 2026-11-30 (two renderers, engine-written `finish` fact, her limits + dominance override); per-act beats deleted; **test migration landed 2026-12-01** (`FinishWillingGateTests` 3/3 against the renderers); **night unproven** |
| D-153 | a prose relocation that records only one walker (step 5's walk to the patio: only Dean's move entered the map) left the pair "in the living-room" and the other man "in the garden", so `presence:other` + `together(wife, other)` refused `stag.joins`/`stag.watches` — the sanctioned arc's own continuation — and the step-6 draw fell to the affair-track `om.claim` (the operator's threesome-setup night turned into Dean's unilateral claim + her refusal) | **prompt landed 2026-12-01** — the every-walker relocation rule in the extraction system+user prompts and the `moved`/`following`/`arrived` hints, pack 1.9.10 (`ExtractionPrompt_RelocationRuleNamesEveryWalker`); **night pending: the beat after a walk-out must show every walker moved and the `together`-gated arc beats eligible** |
| D-154 | the claim-mode policy (D-063) planned her REFUSAL on `om.claim` step 6 while the journal held the accepted arrangement (`accepted` f3:11+f4:6, `husband-allows` f3:13, live stag-vixen theme, stance `watches`) | **landed 2026-12-01** — both claim beats gate `not exists(fact('accepted', {a: husband, b: wife}))` (the `stag.propose` one-shot shape, at the converter), `om.claim` declares the husband (non-rendering; the placement gate requires him in the room), and the live-theme flags read the journal through `ClaimModes.ThemeLive` (the dead `theme.`-dot scan removed); pack 1.9.10, targeted 33/33 green; **night unproven; the dead `wife.test-him` claim-plan arm recorded, not activated — operator decision** |
| D-156 | the sanctioned ask was missing: no beat put the couple's proposition to the other man, so a night that had accepted (`882f9755` steps 3-6) could only fall to the affair-track `om.claim` | **landed 2026-12-01 (pack 1.9.11)** — two offer acts (`stag.husband-offers`, `stag.wife-offers`) ask HIM once the knowledge pair is made, one-shot, eligible before any intimacy; HIS answer is the decided check (Commitment on the other man, from his attraction/trust/libido) writing the new `offer-answered` fact; `stag.watches`/`stag.joins`/`facilitate.arrange-to-watch`/`group.husband-joins` all gate on his accepted answer; `StagOfferTests` 5 proofs incl. the before/after of the modes; **night unproven — the acceptance night reads: the ask says it plainly, his journaled answer opens or closes the family** |
| D-130 | a clause demands a witness nobody bound | open |
| D-131 | first-time fires twice | guard in; `lovers-before` blocked by the crash |
| D-083 | rung sequence no repeat/no skip | policy landed; night unproven |
| D-108 | theme ignites into an empty room | open |
| D-124 + D-090 | husband's stance flips with no transition | **landed 2026-12-01 (C3)**: the stance facts are back at the converters, one reader/rule (`HusbandStance`, monotonic knowledge ladder), a prose-extracted regression is refused (`DRAMA-STANCE-001`), and the prompt states `Ken's stance right now: …`; `HusbandStanceCarryTests` 4/4 — night unproven |
| D-117 | knowing confront on an oblivious husband | **landed 2026-11-28, gate lost in the 11-30 regeneration, restored at the converter by C2 2026-12-01** (`HusbandStancePresetTests` 6/6); the unaware-interruption NIGHT is still placement-blocked |
| D-149 | the 11-30 regeneration dropped the stance facts (`husband.confront`, `affair.near-miss`) | **landed 2026-12-01 (C3)** — emitted by the converters, pack `1.9.3`, `HusbandStanceCarryTests` 4/4 |
| D-118 | consent fork lost after a spoken desire for both | open |
| D-119 | a character in the room not on the page | open |
| D-128 | acts play but write no `betrayal-act` | open |
| D-138 | `discovery.someone-notices` has no checks | open |
| D-137 | state printed in the wrong voice | **landed 2026-12-01** — named lines in each agent's voice (`DramaRoles.SexOf`), neutral `STATE RIGHT NOW` heading, `D137MoodVoiceTests` 7/7; **the prose effect is night-unproven** |
| D-136 (C4+C5+C6 slice) | role-state asymmetry: the wife was the only live state channel | **C4:** D-136a verified (probe: wife 113 / other 58 / husband 18 arousal writers, ≈2:1; `D136HisStateTests` 2/2). **C5:** his `om.*` interests read his dims, the origin's dyad seeds are read, `om.brag` reads his discretion — **B3 green**, divergence 8/8 no skips. **C6:** affect parity verified by construction (every Agent drift rule is `agent(self)`, the prompt state is per-agent, every intention reads the initiator; `AffectParityTests` 3/3) — the audit reports **57 storylets with no intention** (D-136b) and **1/69** non-wife checks reading `agent(wife)` (D-136d otherwise clean); D-136b's authoring is open |
| D-150 | a second other man cannot be cast: a principal must be a legacy scenario character (`DRAMA-CFG-002` / `GEN-011`) | **open 2026-12-01** — E1 attempted and reverted cleanly; two implementation options in the item (legacy-row data migration, recommended; or extend `Scenario.Characters`/GEN-011 to pack-authored principals) — operator decision; E2–E4 depend on it |
| D-151 | removing a cast row left the `pairs`/`couples`/`startPresence` rows naming it, so a saved setup could not start a session (GEN-011, raw ids, after the record existed) | **landed 2026-12-01** — `ScenarioSetupReferences` refused at every load (`DRAMA-SEED-001`, every field named), the card's Remove cascades + reports, GEN-011 names the section/row; Party setup repaired to v12; affected set 87/87. **Acceptance = the next session creation.** Open finding: `EditAsync` leaves the previous version Active |
| G1 | the four-flip acceptance table (W / H / OM / +1) | **recorded 2026-12-01** in `VERIFICATION-LOG.md`: three columns GREEN as measured, the OM mechanism green with its sequence RED (the +1 lever), the +1 green at unit level; **the night (live prose across the four flips) is the one step owed to the operator** |

**P0 — integrity**

| D-040 | failed beats are published (41 in three sessions) | open |
| D-042 | `world.arrival` always eligible | open |
| D-074 | heat ceiling from the plan rung (same as D-122 1.1) | fixed by the ceiling change; confirm on a night |
| D-132 | ladder test debt | **the four remaining test families cleared 2026-12-01** (prologue 24/24, approach 5/5, finish 3/3, propensity 12/12; round-close regression 82/0/12) |
| D-135 | garment continuity as Drama session state (D-134's wardrobe sibling; operator scope expanded 2026-11-30 to the production studio, state of dress, garment hints, invented garments) | plan authored 2026-11-30 (`D135-WARDROBE-STATE-PLAN.md`), all six rulings taken (§10 RULING LOG), decision-complete; awaiting go-ahead; no code touched |
| D-155 | the close's own reconciliation re-judges the step's planned checks and its `unconfirmedWithheld` deviation merges into the committed row, which then claims branch effects were WITHHELD that were applied (`withheldOutcomes: []` in the same row) | **open 2026-12-01** — diagnosed on session `882f9755` step 6; observability only (state and replay correct); every landed close-bearing beat journals one spurious deviation |
| D-156 | the retired `ladder.*` family (32 rungs) is back in the pack and playing: `ConvertRunner` still calls `LadderConverter`, so the 2026-11-30 convert run re-emitted all 32; session `b08d5e8d` step 4 drew `ladder.1a` and step 14 `ladder.2a` | **fixed 2026-12-01 (operator "DO IT")** — the converter call is commented (D-146 precedent), the 32 files deleted, manifest `drama-core@1.9.11` (675), `drama-seed` pruned all 32 rows, and acceptance night `f596effb` (12 beats) pins and draws no `ladder.*`; sessions that pinned a rung must be re-created. The code ladder (`LadderPolicy`/`ActRungs`) is *not* retired |
| D-157 | the scene brief reads "a scene is open" as `SceneNumber > 0`, but a **closed** pair returns the last scene's number — so the first beat of every scene after the first is told *"the encounter is already open… do not restart"*, and the first scene's first beat is told no encounter exists (session `b08d5e8d` steps 4/14/16) | **fixed 2026-12-01** — `SceneBrief` carries `SceneOpen`/`SceneOpens`, the render has the three states, the printed number is the scene the beat opens, and `ContinueEncounterClause` keys on `SceneOpen`; `SceneFrameContentTests` + 351/351 Director+Prompts. **Night unproven** (the prompt effect) |
| D-158 | a finish ends only its scene: the ladder's anchor is per scene, so 39 minutes after intercourse the next scene opened at `ladder.2a` (undressing) and then at `act.gaze` (1a) in the same room; the retired rung's own must-include ("they did not have sex") was extracted as `boundary-asserted` and closed the scene it had just opened | **landed 2026-12-01 (option (c))** — floor across a `declared` close + his recovery refractory (`OpeningGate`, `LadderPolicy.DenyOpening`, `FinishRefractory`) and the brief's "ended N minutes ago"; `D158PostFinishTests`. **Night unproven** |

**P1 — quality, verify on new sessions:** D-005, D-006, D-009, D-023, D-038, D-050, D-051, D-061, D-076, D-079,
D-082, D-086, D-091, D-112, D-113, D-115, D-125, D-126, D-127, D-129, D-133.

**P1 — RULED 2026-12-02; T0.1 + T0.2 LANDED:** **D-161** (open commitments / F-007, 2026-12-02) — a promise stated on the
page is never carried: the adjudicator refuses a correctly-extracted appointment because it is handed the fact-type id
without its meaning; the next-beat promise is not extracted at all; and the one live mechanism treats "a beat binds the
named person" as discharge, so s10 silently satisfied a promise it never kept or marked. Three code defects (T0.1–T0.3,
no architecture change) plus the **ruled policy**: keep, with anticipation and an acknowledged lapse; multiple concurrent commitments, prioritised, horizons next-beat to next-day; early fulfilment is legitimate and marked; lapses are mentioned (D-161 §5 RULING LOG). Plan: `D161-PROMISE-LEDGER-PLAN.md`. **T0.1 + T0.2 landed 2026-12-02** (adjudicator carries the type's definition + a commitment rule; the two hints name the promise and deferred-acceptance shapes; pack `1.9.24`, seeded; adapter+prompt suite **68/68**); **T0.3 and B1—B7 remain**.

**The cast-variety program (Phase B — COMPLETE 2026-12-01):** D-148 — B1 (dose–response, `B1-DIVERGENCE-BASELINE.md`),
B2 (husband noticing, red+quarantined, `B2-HUSBAND-DIVERGENCE-BASELINE.md`), B3 (other man, mechanism green / behaviour
red+quarantined, `B3-OM-DIVERGENCE-BASELINE.md`), B4 (OM wiring audit), B5 (+1 casting check), B6 (every night runs
twice, one preset flip). **C1 (D-137) landed 2026-12-01; next is C2.** The program's §7 SESSION LOG is the cross-session resume point.

**P2/P3 — features or later:** D-008, D-012, D-013, D-014, D-020, D-031, D-037, D-043, D-058, D-060, D-066, D-069,
D-073, D-081, D-088, D-101–D-107 (implementer's own rows).

**Needs a night (test matrix):** `NEEDS-A-NIGHT-MATRIX.md` — 16 rows, 7 proven, 8 inconclusive (condition gaps), 1
blocked by D-129. Rows 3/10/13/16 must re-run after the act-chain build.

**Housekeeping:** the backlog now contains ~10 duplicate/obsolete rows (D-059, D-068, D-070, D-071, D-076–D-079 appear
twice; D-003 is re-scoped as not-a-defect). Archive them on the next pass so the open count is real.

## 5. Document map (what to read, in what order)

| document | role |
|---|---|
| **HOLISTIC-STATE-2026-11-29.md** (this) | the entry point; status, priorities, plan |
| `DRAMA-BACKLOG.md` | the item ledger; every item has evidence and a section |
| `NEEDS-A-NIGHT-MATRIX.md` | the 16 things that can only be proven by a night |
| `D122-ACT-CHAIN-HANDOFF.md`, `D123-ACTS-HANDOFF.md` | the two recent implementation briefs (what was asked and why) |
| `docs/drama-code-analysis/findings/F-003-preset-rendering.md`, `docs/drama-code-analysis/findings/F-014-role-state-asymmetry.md` | the two new analyses: husband preset/noticing; wife-only state |
| **`CHARACTER-DRIVEN-OUTCOMES-PLAN.md`** | **the all-cast program (operator-accepted 2026-11-29)**: the goal in the operator's words, the binding decision protocol, phases A–G, the DECISION QUEUE, the RULING LOG — read before scheduling any Wave 2/3 item |
| `B1-DIVERGENCE-BASELINE.md` | the program's Phase B instrument baseline: three-profile dose–response on the real pack, opening and mid-scene beats (B1) |
| `B2-HUSBAND-DIVERGENCE-BASELINE.md` | the husband-noticing baseline: oblivious vs observer, the identical-propensity red, and the quarantined acceptance bar (B2, F-003's acceptance) |
| `B3-OM-DIVERGENCE-BASELINE.md` | the other-man baseline: his checks move, the beats he initiates do not; the quarantined bar (B3, C5's acceptance) |
| `B4-OM-WIRING-AUDIT.md`, `B5-SECOND-OTHER-MAN-CHECK.md` | the read-only Phase B audits: which storylets read origin/entanglement/discretion/pursuit/persistence (scopes C5), and what the engine already supports for a second other man (scopes Phase E) |
| `SESSION-45bbdd2b-PASS6.md`, `SESSION-a0be8977-PASS4.md` | beat-by-beat prose analysis of two nights; the source of many items |
| `THEME-MODEL.md`, `OM-FAMILY-DESIGN.md`, `TIME-SYSTEM-DESIGN.md` | design references |
| `D064-AFFECT-EROSION-HANDOFF.md`, `D063-*` | the affect and claim-modes designs |
| `VERIFICATION-LOG.md` | the log of every verification (long; search by item) |
| `ISSUES.md` | the older drift ledger; superseded by the backlog for items, still useful for the 2026-11-08 genesis/themes history |
| `REMEDIATION-PLAN.md` | historical programme plan; superseded by this page |

## 6. The validation plan for the new sessions

**Every night runs TWICE (B6, 2026-12-01).** Same seed, same scenario, same build, with exactly **one character's preset
flipped** (`drama-create --wife-personality` / `--husband-personality` / `--other-personality` / `--other2-personality`).
The run's report carries the **divergence column**: the flipped character and the two preset ids, the first ordinary beat
where the two runs' beat sequences differ (and what differs), the number of differing beats, and what moved — or
`identical`, which is a finding, not a pass. The full protocol is the section of the same name in
`NEEDS-A-NIGHT-MATRIX.md`; the D-142 nights (`368f2886`, `0a8b2607`) predate it, and the next acceptance night is the
first to carry it.

**Per session, in this order — and only this order, because each step depends on the one above:**

1. **Does the act chain climb?** Read the `intimacy-step` codes in beat order. Pass = strictly increasing, no repeat,
   no backwards step, within a scene. Fail = the same code twice, or a lower code after a higher one.
2. **Does a beat pass on the first attempt?** Read `VerificationJson.attempts`. Pass = one attempt with `pass=true` for
   act beats. Fail = 3–4 attempts or `pass=false` published.
3. **Does the prose deliver the act?** Read one act beat's prose against its code and the register: is the act named
   and performed, with the bodies from the profile (*"long and thick… both hands and still not cover it"*)?
4. **Does a finish end the encounter?** After a `finish`, no act until a new scene-open; the aftermath is next.
5. **Is the husband a person?** His state exists in the prompt (his own arousal/tension, not hers); his stance does not
   flip without a beat; he does not "forget" what he saw.
6. **Are the themes varied?** Two themes ignite in a night, not one; a display uses the other man as the audience.
7. **Is the prose the right length?** Within the tempo band, and the band is printed in the prompt.
8. **Did the flipped character change the night?** The divergence column above — the two runs against each other, not
   against a memory of the page.

**What to record per session:** the id, the beat table (act → code → attempts → pass), the rung sequence, the themes
ignited, the three worst prose lines, and the divergence column (run A vs run B). That becomes the next verification log
entry.

## 7. The plan after the commit

**Wave 1 — prove the chain (this week).**
1. Read the running night. If the chain climbs: D-122/D-083/D-074 are proven; close them.
2. If it fails: the failure names an act code; trace the gate's input (the extraction is now single-sourced).
3. Land **D-121** (finish closes the encounter) and **D-130** (witness clause only when bound).
4. Capture the `lovers-before` crash from process stderr, then land **D-131**.

**Wave 2 — make the people real.**
5. **D-137 landed 2026-12-01** (prompt voice/attribution; the prose effect awaits a night), and **F-003 routes 1–2
   landed 2026-12-01** (the propensity reads perceptiveness + attentiveness; the explain-away; the preset line in the
   scene render; **B2 green**; pack `1.9.2`).
6. **D-124 + D-090 landed 2026-12-01 (C3)**; **D-136a verified (C4)**; **C5's OM wiring landed** (B3 green, pack
   `1.9.4`); **C6's parity verified** (drift is `agent(self)` for every agent, the prompt state is per-agent, every
   intention reads the initiator) and **D1's acceptance met** (200-seed re-run: 0 dead hands, High reachable). Next:
   **E1** (second other man) and **F** (funnel audit, trial budget needed).
7. **D-118** (consent fork), **D-119** (present character on the page), **D-128** (betrayal-act facts), **D-138**
   (discovery needs a check).

**Wave 2/3 are scheduled by `CHARACTER-DRIVEN-OUTCOMES-PLAN.md` (operator-accepted 2026-11-29).** That plan expands
"make the people real" to the whole cast (wife / husband / other man / second other man), adds the divergence
instruments, and carries the operator DECISION QUEUE — agents present its options (pros/cons, outcome language)
before starting any step, and its RULING LOG binds once ruled. **The queue was ruled the same day** (O-CD-4..O-CD-8:
binding calibration-first gate; hard wife-first freeze; raise the click distribution; enable the second man as
Phase E once C1–C4 land; audit all six funnels trial-gated). DQ-4 (opening freshness) keeps its current by-design
ruling. The plan's §7 SESSION LOG is the cross-session resume point — every program session reads its tail, starts
at its **Next:** line, and appends its own entry in the same pass (not logged = not done).

**Wave 3 — the quality pass.**
8. **D-050** (identical openings), **D-038** (`"the next room"`), **D-061** (takes-no-part false positive), **D-091**
   (phrase false positive), **D-126** (arousal pinned at 100), **D-113** (length band printed), **D-125** (cast the
   watcher), **D-127** (background POV).
9. **D-136a** (state writes in the 41 acts/finishes), then **D-136c** (affect parity), then D-136b/d.
10. Re-run the needs-a-night matrix rows 1/3/5/10/12/13 on the fixed build; close or itemise each.

**Wave 4 — hygiene.** Archive the duplicate rows, keep D-132's quarantine shrinking, and re-read this page each week.

---

## 8. The honest risks

- **The chain may still not climb** after the gate fix — the night will say. The next suspect is the *anchor* (a scene
  whose recorded code is stale) or an act's eligibility (a 1x act may not be eligible in the room).
- **`lovers-before` has an unexplained crash** — until it is understood, `first-time` can repeat.
- **The act prose may read tame** after the ceiling clamp (D-123's caveat): the register split mitigates it; a night
  decides.
- **The state asymmetry (D-136) is the deepest item** — until it lands, the husband is described, not alive.

### 2026-11-30 — operator ruling B landed: the Asset Manager is the single author of a Drama place (D-134)

The D-134 split authority (asset prose vs authored-setup affordances/owner role, the `9373e52d` garden teleport) is
dismantled. The projector reads the six affordances and the owner role from the asset row (shared affordance rule set,
fail-fast by node name); the S2-19 authored-place gate is gone, so sub-rooms project with no setup authoring;
`SceneAssets` gained the seven affordance columns (Location Studio edits them); the pack's `ScenarioSetup.locations[]`
is drama-only only (both shipped setups now `[]`), with the arena/presence place checks moved into the projection; a
one-time idempotent DbQuery migration valued the 18 linked rows (sub-rooms inherited their nearest complete ancestor);
the pack regenerated as `drama-core@1.9.0` with a new `pack-manifest` harness command replacing the hand-maintained
manifest. Evidence: `DramaLocationsProjectorTests` 9/9, converter/validator/B168 tests green, solution 0 errors, dev DB
rows verified. **Open:** the content-test migration to the projected-setup pattern (~35 test files read the pack setup
or create snapshot-less sessions — ~40 failures; helper `DramaPartyAssets` is built and the failing files are listed in
D-134's update); the D-146 session's in-flight finish-model migration shares the same suite with its own reds; the
in-session set-dressing decision (D-134 fix part 3) is still an operator call. Full record: DRAMA-BACKLOG D-134,
DRAMA-LOCATION-BRIDGE-PLAN §13.
### 2026-11-30 (late) - live-night read of the ruling-B build: mechanics green, one content defect filed (D-147)

Session `5e926fee-e0b8-4352-b5a0-fe5284f0b898` (created on the new build, pack 1.9.0 at creation): all 12 places in the
projected map (bunkies included), every prompt carries the right ## PLACE (id, asset prose, present cast), moves commit,
the ladder records its rungs (1c, 2e, 1d, 4c, 3a, 2e across four scenes - cross-scene repeats are allowed), the
facade slips the pair to the garden and the ladder stays there (privacy 90 suppresses `private-if-needed`, by design).
The operator-reported defect at step 4 - a living-room door and lock the place does not have - is the `brief.slip-away`
family staging where the pair are while its authored must-include orders a departure; the writer invented the door.
Filed as D-147 with three fix options (engine-authored destination, reworded contract, or accept-by-design). Also
noted: the concurrent D-146 session reseeded the pack to `drama-core@1.8.4` after the ruling-B 1.9.0 build - its note
at the backlog tail is the current pack lineage.
### 2026-11-30 (latest) - D-147 landed: slip-away is an engine-authored move

The operator ruled "do 1": `brief.slip-away` declares `relocation: "private-if-needed"` and its must-include no longer
names corridor/stair/garden, so the plan resolves the destination, carries the arrival and composes the relocation
clause - the writer never needs to invent a door (the step-4 defect in session `5e926fee`). `return-composed` and
`hide-mark` unchanged (they fire on co-presence with the husband). Pack regenerated + reseeded `drama-core@1.9.1`
(`upgraded=1`); the running build already carries the relocation machinery, so no restart is needed for new sessions.
`ThemeFocusActTests` + `RelocationTests` 54/54; the night acceptance is still due.

### 2026-12-01 — D-006 ruled: the four speeds are the band law

The `TIME-SYSTEM-DESIGN.md` §11 decisions are closed (operator): band legality is per `TempoMode` (Scene → the
in-scene band, Summary → an authored span, Ellipsis → declared skip, Pause → 0), `PayloadSchemaValidator`-enforced at
pack load with the §3.3 kind rows demoted to advice; the prologue is tied to its own content; no random minute after
B (cue or midpoint, the draw ends with C); a player time-skip lands after C as a journaled declared-skip source;
exact minutes everywhere. `TIME-SYSTEM-DESIGN.md` owns clock mechanics, so D-006's band rows defer to its §3.3. No
code changed: B–E are unblocked design-wise, each still gated on its own night (and headless must first share the
orchestrator's band resolution — §9 Phase C).

### 2026-12-01 (late) — D-156: the retired ladder is back in the pack and playing (session `b08d5e8d`, step 14)

The operator asked whether the ladder was meant to be retired for the acts: **it was**, and the current pack has undone that
by accident. `ladder.*` (32 rungs) was retired on 2026-11-27 (D-089: the acts cover every code; the two families competed for
the same escalation share), and the repo still treats it as retired (D-132 fixtures, `D123-ACTS-HANDOFF.md:18`). The code
ladder (`ActRungs`, `LadderPolicy`, `LadderGate`) is a different thing and is alive by design.

What happened: `ConvertRunner.cs:305` still calls `LadderConverter.ConvertAsync` (unlike the finish family, which D-146
deliberately unhooked at `:329-332` for exactly this reason). The 2026-11-30 convert run re-emitted all 32 rungs into
`content/drama/Storylet/` (committed `671450d3` over the `4d93a5be` deletion), `drama-seed` inserted them Active at pack
`1.9.0`, and the new session `b08d5e8d` pinned them: step 4 played `ladder.1a`, step 14 played `ladder.2a` (committed; its
three attempts all failed `ladderRungOutrun` yet wrote `intimacy-step 2a`). They now collide with the acts on the same codes
(`ladder.1a`/`act.gaze` = `1a`; `ladder.2a`/`act.bare-skin` = `2a`).

**Next action:** **DONE 2026-12-01 (operator "DO IT")** — the converter call is commented out, the 32 files are deleted, the
manifest is `drama-core@1.9.11` (675 entries), `drama-seed` pruned all 32 rows, and the acceptance night (`f596effb`, 12
beats) pins and draws no `ladder.*`. Sessions that pinned a rung (like `b08d5e8d`) must be re-created. Full evidence:
DRAMA-BACKLOG D-156.

### 2026-12-01 (later) — the same night read closely: D-157 and D-158 (session `b08d5e8d` steps 10–16)

The operator read step 14 as *"totally out of order, no memory of past events, teleported to the location — they already had
sex 15 minutes ago and now they get together and kiss?"*. The journal agrees with the operator, not the prose:

- **They had sex at clock 138** (step 10: `finish` + `climax-event`, prose intercourse); the scene closed at 149 (separation);
  she rejoined Ken at the card table at 162–172 (step 13).
- **Step 14 (177) opened scene 2 at Bunkie One with `ladder.2a` (undressing)** — the rung's `relocation: private-if-needed`
  authored the move ("Becky leaves where this beat started and goes to Bunkie One during it"), and its fifth must-include
  ordered the line *"we did not have sex"*, which the prose said and the extractor recorded as `boundary-asserted` — closing
  the scene it had just opened, while `intimacy-step 2a` and `betrayal-act` still committed.
- **Step 16 (205) opened scene 3 at the same place with `act.gaze` (1a)** — a backwards step from 2a, same room.

Two engine defects make this happen on any cast, and they are now logged: **D-157** (the brief treats a *closed* pair's last
scene number as "the encounter is already open", so every scene-opening escalation beat after the first is ordered not to
restart — and the first scene's opening beat is told no encounter exists) and **D-158** (the ladder anchor is per scene, no
act reads a previous finish, and no aftermath is required). D-156's rungs are not neutral duplicates of the acts: the rung
carries the relocation and the first-time rationalisation, `act.bare-skin` (same code `2a`) carries neither — so removing the
rungs is a prerequisite for a coherent post-first-time night, not just cleanup.

**Next action:** (1) D-156 is **done** (2026-12-01, operator "DO IT"): the converter is unhooked, the 32 files are deleted,
pack `1.9.11` is seeded, the 32 rows are pruned, and the acceptance night `f596effb` pins and draws no `ladder.*`; sessions
that pinned a rung must be re-created. (2) **D-157 and D-158(c) landed 2026-12-01** (351/351 Director+Prompts; the floor, the
refractory and the three-state frame are in). Both are **night-unproven**: the next acceptance night is the one that reads
whether a scene's first beat now opens a new scene instead of continuing a closed one, and whether a post-finish beat keeps
the floor. (3) The ledger tail has a NUMBER COLLISION — a concurrent session also created a "D-156" (the sanctioned ask);
one of the two needs a fresh id. Full evidence: DRAMA-BACKLOG D-156/D-157/D-158.
| EROTIC-ARC | Phase 1 landed (acceptance cause clause wired into the verifier-checked must-include for every
acceptance-formula beat, both branches, tests green); Phase 2 landed (`after.*` aftermath family from generated rows,
`drama-core@1.9.12`, the husband rendered in the aftermath so his POV has a position); Phase 3 first batch landed (11 pivots:
humiliate/om rows + 18 act-register storylets; `SiblingInterestLintTests` in the suite); the remaining ~17 pivot groups
and 24 act rungs are batch work on the same pattern. Phase 4 dropped by operator ruling (no
cross-session continuity). See `EROTIC-ARC-PLAN.md`. |

| EROTIC-ARC | Phase 3 first batch landed 2026-12-02 (`drama-core@1.9.13`, 711 entries): 6 humiliate registers, 2 om
registers, a new `ActRegisterConverter` (18 act-register storylets), `act-register` FactType, the aftermath reading the
hesitant register, and `SiblingInterestLintTests` (4/4) guarding the fixed families. Remaining scope: ~17 pivot groups
and 24 act rungs. |

| EROTIC-ARC | **All three build phases landed 2026-12-02** (`drama-core@1.9.16`, 847 entries): Phase 1 (acceptance
cause clause wired both branches), Phase 2 (`after.*` aftermath family, husband rendered), Phase 3 (opposed registers
at every measured pivot + 90 act-register storylets, `SiblingInterestLintTests` 4/4, 67 pivot groups 0 violations).
Phase 4 dropped by operator ruling. Residuals are pre-existing suite debt, listed in the plan §7. |

### 2026-12-02 — D-159: the two grind rungs are hip-to-hip, not thigh-riding (pack `drama-core@1.9.20`)

The operator corrected the act: `act.grind.clothed` (1g) is hips pushed together, cock hard against her through the
cloth; `act.grind.naked` (2e) is her wet pussy sliding along his cock — **not** her riding his thigh, which is what the
authored mechanics said (*"one of his thighs between hers"*, *"straddling his thigh"*). Both bases, their six register
rows and the converter's restated spec are retexted; the 2e contract now says neither of them is inside the other, so
bare grinding cannot be written as the penetration rungs that follow it. The two bases' mojibake em dashes repaired;
14 other act bases still carry it. Manifest rebuilt at **1.9.20** (847 entries, hash `0baca319…`), new
`GrindContentTests` 4/4, `Phase3FinalBatchTests` 2/2. **Owed: `drama-seed` + a night** (the dev DB still serves 1.9.19).
Open for the operator: `act.grind.her` (4c) is a manual act misnamed "grind", and the finish family still offers "His
Thigh" as her grinding-finish place. Full record: DRAMA-BACKLOG D-159, EROTIC-ARC-PLAN §19.

### 2026-12-02 (later) — D-159 update: THE STAGING IS DATA (pack `drama-core@1.9.21`)

The operator ruled the model behind the correction: **an act is a kind of act** — grinding, a handjob, a mouth, fingering,
intercourse — and a kind does not own a position or a state of dress. So the staging moved out of the act rows into data:
`ActStaging` reads the act's code (family + depth), the place's surface tags and its undress limit, and composes one
`Staged: …` clause into the act beat's contract. Position from `FrameBands.Positions` (the 25 the finish system already
admits; `PositionRule` gained `Control`/`Hint`; `SceneBrief` gained `PlaceSurfaces`); exposure is what is between them at
the contact (`cloth` / `freed` / `bare` / `undressed`), capped by the place's undress limit; the register picks the
position rather than adding a fourth axis. Act beats only — a finish has its own move and a warm-up rung belongs to no
family. The two grind rows now state the contact only; the thigh is gone from the pack. Evidence: `ActStagingTests`
10/10, `GrindContentTests` 4/4, `SceneFrameContentTests` 11/11 (wiring proof), Director+Prompts **364/364**, manifest
**1.9.21** (847, hash `34055463…`). **Owed: `drama-seed` + a night.** The next content pass is scoped in
`ACT-STAGING-AND-NEXT-CONTENT-PASS.md`; **gate zero is the extractor's missing code→act vocabulary** (grind prose reads
as 5a/6a; 21 of 33 grind beats needed three attempts) and nothing in that pass starts before it closes. Open decisions:
DQ-1..DQ-5 in that document.

### 2026-12-02 (latest) — D-160: the grind family's four defects corrected and guarded (pack `drama-core@1.9.23`)

- **`act.grind.her` was not a grind** (his hand to her orgasm, code `4c` classified manual, duplicating
  `act.manual.her`). The retired ladder's table says `4c` = *grinding naked*, so the act is re-authored as a real grind
  at `4c` and `4c` is reclassified **grinding** — the grinding finishes now end it.
- **The 4x holes are declared**: `4a`/`4b`/`4d` would duplicate `3a`/`3b`/`3c` (their content moved one band earlier);
  `ActRungs.NoActCodes` names them, and an undeclared hole now fails the suite.
- **The hesitant register** no longer says the act was interrupted (it contradicted the rung it wrote); converter +
  all 30 rows + the fact-type description corrected.
- **Mojibake** in act must-includes reached a live prompt (`20175167` step 6); every pack entry repaired, 16 → 0.
- **Guards:** `ActFamilyHygieneTests` 5/5 (name vs family, code vs act, register vs converter, no interruption, no
  mojibake), with `ActStagingTests` 10/10, `GrindContentTests` 4/4, `Phase3FinalBatchTests` 2/2. Manifest **1.9.23**
  (847, hash `55ee829a…`; a parallel session's `intention`/`planned` hint edit is folded in). **Owed: reseed + a night.**
  Full record: DRAMA-BACKLOG D-160.

  **Follow-up, same day:** the acts were still *named* for the dress (`act.grind.clothed`/`act.grind.naked`), which is
  staging. Renamed to name the contact — **`act.grind.through-cloth`** (1g) and **`act.grind.bare`** (2e) — with their
  register rows, converter and every test updated; manifest **1.9.24** (847, hash unchanged `55ee829a…`; the pack hash
  covers payloads, not ids). Pinned sessions keep their old ids; new sessions get the new names.

### 2026-12-02 - D-147 closed done-done by the operator

`brief.slip-away` (engine-authored `private-if-needed` move, `drama-core@1.9.1`, no invented architecture in the
contract) is closed DONE-DONE by the operator`s ruling - the night acceptance superseded (reproduction evidence:
session `5e926fee` step 4). D-134 (the asset-single-author program) remains LANDED with its named follow-up open: the
content-test migration to the projected-setup pattern (~35 files, helper `DramaPartyAssets`) and the in-session
set-dressing operator decision.
### 2026-12-02 — D-161: the promise ledger, analysed and costed (F-007; no code changed)

F-007 was a stub suspecting a DESIGN GAP. It is now traced to three links and routed. **The appointment was not lost in writing: it was thrown away.** s5's "Ask me at two in the morning" was reported by the extractor as `planned` + `decided` and **both were refused by the adjudicator** — which is handed only the fact-type id, never the meaning ("A future was promised"; "deferred is a real answer"), and so asks whether the future event *happened*. s9's promise was never reported at all. And even a committed intention is live for exactly one beat, while `ApplyStatedIntention` treats "a candidate binds the named person" as discharge — which is why s10, binding Ken in the living room for its own reasons, silently satisfied a promise it never kept or marked. planned, decided and intention.horizon have no reader anywhere; only offer-answered is read, by four stag.* preconditions.

**The stub's classification is corrected:** this is **not** an I-18 architecture gap. A promise is a recorded fact, read as the character's own state (§11.1; A-40's own-state parenthetical), due by the scenario clock (A-40 "clock time ... only as world facts"), surfaced as a this-moment clause with both branches (A-43) — all inside the existing mechanisms, so §25's first branch is satisfied and nothing needs amending. What remains is two implementation gaps (adjudicator semantics; one-beat false discharge), one content gap (the promise shapes are missing from the extraction hints), and one **operator policy ruling** on what the engine owes the reader.

**Recorded:** DRAMA-BACKLOG **D-161** (`planned`, P1) with the full implementation plan in `D161-PROMISE-LEDGER-PLAN.md`; ISSUES **I-26a/b/c**; finding `docs/drama-code-analysis/findings/F-007-no-promise-ledger.md` (stub — routed). **Next action:** the operator rules DQ-A..DQ-F (plan §6); then T0.1 (no gate) and T0.2 (rides gate zero) execute in one pass, T0.3 after D-132/D-146. **Unproven:** everything — no code changed and no night has tested the mechanism.
### 2026-12-02 (later) — D-161 RULED: commitments are real, prioritised, and must create anticipation

The operator's ruling (verbatim in `D161-PROMISE-LEDGER-PLAN.md` ) is broader than the four options put to them. Recorded as binding: appointments are **kept** and are real obligations; **many may be open and not all can be kept**; **some are more important than others**; the timing is honoured **next beat, or hours away (many beats), or the next day**; appointments **build anticipation and excitement** (the sexual appointment they are excited about); **they may not be able to wait**, so early fulfilment is legitimate and must be marked; **missed appointments must still be mentioned**. The named defect is that today a promise is made and forgotten on the next beat, with no anticipation — which breaks realism.

**Expressed with existing mechanisms (still no architecture change).** `planned` gains `horizon` + `importance`, `intention` gains `importance` with a pinned horizon set, and a new `commitment-settled` fact records `kept`/`kept-early`/`broken`/`superseded`/`lapsed`; a pure `OpenCommitments` helper computes due from the commit clock plus a configured band offset (CEL cannot read a fact's argument, DATA-MODEL .4) and ranks by importance then urgency; at most N commitments reach one contract, always offering both branches; **anticipation is a drift rule on existing dimensions** (`affect.thrill`/`affect.arousal`/`need.sexual`) rendered by the landed per-agent `STATE RIGHT NOW` channel — no new dimension, no new channel; the closing acknowledges an appointment still open at the timeline end. A `tomorrow` band is reachable inside the night because `timeframe.the-party` spans 19:00 to 11:00 (960 minutes, `days: 1`).

**Recorded:** D-161 state `designed` (ruled); ISSUES I-26c **RULED**; plan  B1— B7 and  N-1— N-8. **Next action:** the operator's 'go ahead' for the implementation; T0.1 can start immediately, T0.2 rides gate zero, T0.3/B3/B4 after D-132/D-146. **Unproven:** everything — no code changed.
### 2026-12-02 (implementation) — D-161 T0.1 + T0.2 landed

**T0.1 — the adjudicator now receives the claimed fact type's `outcomeClass` and its `definition` (the pinned `extractionHint`), and its system prompt names COMMITMENT as the one kind established by the utterance rather than by the event: *"a deferred answer is still an answer"*. The strict reading is unchanged for every other class (a rule of a game, an idiom, a mood stay false), so the B8 poker-rule guard is intact. `RequireFactType` fails by name (`DRAMA-CFG-002`) when a claim names a type outside the pinned catalog.

**T0.2 — `intention` names the promise to another person about the next beat ("I'll be right behind you") and the rule that the words make the commitment; `planned` names the deferred acceptance ("ask me at two in the morning") and that the meeting need not happen on the page. The extraction system prompt gains the same exception next to the existing "only when the prose shows it happening" rule.

**Pack:** rebuilt and reseeded at **`drama-core@1.9.24`** (847 entries, `55ee829a…`). A concurrent session created its own D-160 (the grind family) in the same minutes; that item keeps the number and this one is **D-161**; the 1.9.23 manifest was re-stamped to 1.9.24 so one version carries one hash. Dev DB verified: both hints Active at v2.

**Tests:** `AdjudicationPromptTests` 2/2 (new), `CommitmentExtractionTests` 2/2 (new), `DramaExtractionClientTests` 12/12 incl. the wiring proof that the adjudication request carries the definition; the LLM-adapter + prompt-content set **68/68**. Solution build 0 errors.

**Next:** T0.3 (false discharge: live commitment, address-aware preference, clause on every live commitment) and B1—B7. T0.3/B3/B4 wait for the D-132/D-146 working set. **Unproven:** the recall and the prose effect — both need a night (plan §8 N-1..N-3).