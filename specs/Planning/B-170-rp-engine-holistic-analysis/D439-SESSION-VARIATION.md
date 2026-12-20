# D-439 — session-to-session variation with the same character presets

**Status:** OPEN — diagnosis and proposal only; no implementation.
**Date:** 2026-12-18.
**Operator expectation:** sessions created with the same character presets should still vary in beats and locations from session to session.

---

## 1. Evidence: the seeds differ

Recent sessions with the same scenario and the same resolved setup (`009e7dd8`) have different seeds: [journal]

| Session | Seed |
|---|---|
| `dc4505d7` | −2494366268677185195 |
| `342075a9` | −6388161842876656530 |
| `8adaf99c` | 3177413331724782429 |
| `d87df4c5` | −4362704166197955807 |
| `eaeab176` | 2517659960849577899 |

So the repetition is not a copied seed.

## 2. Evidence: the same opening chain

The five sessions share almost the same opening:

```
prologue
world.join-the-party
display.kneel
om.flirt / compete.courted        <-- varies
act.gaze
act.grind.through-cloth / act.hand-brush  <-- varies
brief.slip-away.hungry
conceal.watcher.trail / conceal.watcher.take.reluctant  <-- varies
...
```

The encounter chain from the slip-away onward is also largely the same: the same location (hot-tub in four of five; garden once), the same kinds of acts, the same finish/resolve shape. [journal]

The meaningful variation that does appear is at the edges: the step-4 approach storylet, one act variant, the slip-away location, act positions, and occasional finish-resolve variants. [journal]

## 3. Why

### 3.1 The opening is a designed chain

The prologue, arrival and display are structural. The pair/other-man approach and the first ladder acts are gated by their authored preconditions and enter the same state. The same presets start the same state; the same state produces the same legal chain. [code]

### 3.2 The manager's pick is law; exact utility ties now take a seeded draw (D-458)

`AgentDirector` builds proposals from utility. It does not choose the storylet by a seeded weighted draw; it chooses a **proposal**, whose candidate is a storylet. The orchestrator then re-selects that candidate with `PickedStoryletId`, so the selector's seeded weighted draw is bypassed and the candidate is pinned.

D-458 (operator, 2026-12-18: "Do Seeded tiebreak"): an **exact equal-utility tie** in `AgentPolicy.Propose` is now broken by a seeded draw from the new `director.agent-tiebreak` stream, one draw per agent per agent-directed beat, journaled in the plan's draws. Before this, the policy kept the first candidate and the catalog's alphabetical order decided the tie (session d568ec45 step 31: the tied kiss/neck/touch/grind always returned grind). The near-tie **utility window** (option A below) is still NOT applied; this change only replaces the first-wins tie at exactly equal utility. The recent-use preference is recorded as a good option in D-459, not implemented. [code]

The weighted draw can vary the **baseline** result when no proposal is pinned, and seeds also affect checks/state. But when the manager's proposal is the beat (the common case), the same state and presets produce the same pick unless the top proposals tie exactly. [code]

### 3.3 Locations are chosen by suitability, not a seeded draw

The slip-away/private relocation destination comes from the highest-scoring suitable location (`AffairPlacement.Choose`/`ChooseRoom`); the route is deterministic. A location can differ if the earlier state differs enough to change the score, but seed alone does not select among otherwise equal destinations. That is why hot-tub dominates and garden appears only once. [code]

## 4. What would create the variation the operator expects

There are three separable levers.

### A. Seed variation in the manager's pick (recommended, needs a ruling)

When the top proposals are within a small **utility window**, let the seeded `director.tiebreak`/a new manager draw select among them. The chosen pick remains the law; the character and eligibility gates remain unchanged. This changes **which valid beat** the manager proposes, not whether a beat can be refused.

- Same seed + same setup + same state: still reproducible.
- Different seed: can select a different valid approach/act.
- Character gates and hard conditions still rule.

This is a change to the meaning of "the manager decides", so it needs an operator ruling. A tight window (e.g. proposals within a few percent) preserves character-driven choice better than a large jitter.

### B. Seeded destination choice (recommended, lower risk)

When several destinations pass all suitability/occupancy/privacy gates in the same top band, let the seeded draw choose among them. This gives location variety (hot-tub vs garden vs bunkie vs den) while never selecting an unsafe or occupied destination.

### C. Add alternate opening/approach content

The first three beats are structural by design. More variation before the ladder needs more authored branches: a second display entry, another approach family, or an alternate opening route. Seeding cannot create a branch that does not exist.

## 5. Recommended first slice

1. Add a **manager near-tie seeded selection** with a configured utility window (A).
2. Add **seeded choice among top-band legal destinations** (B).
3. Add tests: same seed/setup reproduces; different seeds can change the manager's valid pick and location; an ineligible/blocked candidate is never chosen; a single legal candidate still picks itself.
4. One new session per acceptance claim.

No change to the core ladder or the encounter's requirement to reach the finish. The first three structural beats stay fixed unless we also do C.

## 6. Open questions for the operator

1. Should variation start at the **manager's pick** (A), or only at **route/location** (B)?
2. If A: what utility window counts as a near tie (for example 0.05, 0.10, or 10% relative)? The window is the main character-preservation control.
3. Should the first three beats stay fixed, or do you want alternate opening/approach content (C)?
4. Should locations vary among the top legal band, or should hot-tub remain the intended default with only occasional alternatives?
5. Is the desired variation **different beats** with the same arc, or also a different **route to the encounter** (rooms, intermediate beats)?

---

## 7. Near-tie audit before implementing A (2026-12-18)

The audit questioned whether a near-tie window would actually change the five same-setup sessions.

After the manager's acted-agent filter, only one step has two competitive proposals:

| Step | Top usable proposal | Runner-up | Gap |
|---|---|---|---|
| 4 (`om.flirt` / `compete.courted`) | other-man approach, 0.85 | husband discovery, 0.80 | **0.05** |
| 5 (`act.gaze`) | wife act, about 1.91-2.10 | other-man approach, 0.85 | **>1.06** |
| 8 (`342075a9`, `conceal.watcher.take.reluctant`) | husband watch, 0.80 | background games, 0.20 | **0.60** |

The wife's step-4 proposal (0.997/0.948/etc.) is **excluded by `roundActed`**; it is not a usable second choice. Other multi-proposal steps either have a large gap or only one proposal. [journal]

**Consequences:**
- A window **below 0.05** (for example 0.02) would have **no effect** on these five sessions.
- A window **of 0.05 or more** would allow a seeded choice at step 4 between the other-man approach and the husband's discovery. That is a real early branch, not a cosmetic change; it should be tested for its effect on the rest of the arc.
- A alone would **not** change locations in these sessions. B (destination choice) is still needed for location variation.
- A must be applied **after** the acted-agent and serving-act rules. Applying it to raw top utilities would pull in the wife's already-acted proposal and risk the round/serving-act invariants.

**Recommendation:** if A is the first slice, use a deliberately small window (0.05) and restrict it to the usable post-acted pool, with a test that an already-acted proposal or a serving act can never be chosen by the near-tie draw. Expect step-4 variation only in these five sessions; do not claim location or later-beat variation from A alone.
---

## 8. Utility decomposition and why husband/world beats score low (2026-12-18)

The manager utility is not a probability and is not capped at 1. `AgentPolicy` computes:

> **utility = Alignment × effectiveUrgency × Feasibility × managerBias × startRung**

The current session's encounter frame uses `startRungMode: "State"`, and `StartRungRanking.State` gives **2.5×** (1 + 1.5) to the ladder act whose band equals the current state frontier. [code]

For the wife's act:

- `OwnPleasure` alignment for a ladder act: `0.90 + 0.01 × rung`, capped at 1.0;
- urgency: `max(affect.arousal, need.climax)` / 100, near 1;
- feasibility: `0.5 + riskTolerance / 200`, roughly 0.8-1.0;
- managerBias: 1;
- startRung: **2.5** for the state-frontier band.

That is roughly **1.91-2.10**. It is the intended state-band preference, not an accidental score. [code]

By contrast:

- Other man's approach (`PursueSex`, an agenda beat): alignment **0.85**; startRung **1**; utility ≈ **0.85**.
- Husband's discovery (`HisAgenda`, tag `agenda:watchful`): alignment **0.80**; startRung **1**; utility ≈ **0.80**.
- Background games: `HisAgenda` with no matching `agenda:couple-time|watchful|confront`; alignment **0.20**; startRung **1**; utility ≈ **0.20**.

The authored `Interest`/`Salience` is **not in the manager utility formula**; it drives the selector's baseline weighted draw, which the manager's `PickedStoryletId` pin bypasses. Raising a world beat's authored interest alone will not make the manager propose it. [code]

### What can be raised or added

- **Adding husband storylets is possible and already common** (`husband.reads`, `husband.watchful`, `husband.confront`, etc.). Their manager utility depends on the `HisAgenda` tags: matching `couple-time`, `watchful`, or `confront` gets **0.80**; other husband/world content gets **0.20**. Adding content alone does not raise it.
- **Raising a husband beat from 0.80 toward the 0.85 approach** requires changing its alignment/utility class, not its authored interest.
- **World/background beats** are even lower unless they carry a matching agenda tag. Raising the global 0.20 default, or giving all world beats matching tags, would let party/world filler compete with the encounter. That conflicts with "the encounter is the goal." Target only the storylets that are legitimate alternative beats, and test the manager's resulting pool.
- **The state-start 2.5× multiplier is the dominant act lever.** Changing it is a policy decision, because it exists to make the state-admitted ladder act lead. It should not be removed just to make the cast look more varied.
- **A targeted alternative route:** add legitimate husband/world storylets with matching agenda tags and strong preconditions, and use A's near-tie window only when those proposals are actually legal and after the acted/serving-act filters.

### Implication for A

At step 4 the top usable proposals are approach **0.85** and husband discovery **0.80**; the 0.05 gap is exactly the near-tie window. Adding a new husband storylet at 0.80 would create another proposal in the same band but would still need A to choose among them. Raising world background beats above the encounter acts would be a separate, larger policy change and should not be bundled with A.
---

## 9. Provenance of the 2.5× State factor (2026-12-18)

The 2.5× is **not a separate operator requirement that says "2.5"**. It is the implementation of the D-379 start-rung preference:

- **Requirement:** `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md` §6 "Start-rung preference" — `Any | State | Low | High`; `State` prefers the act the current state opens, while the manager still chooses among eligible acts. §S3 records the requirement and its implementation. [code/design]
- **Implementation:** `StartRungRanking` uses `StateFrontierBoost = 1.5`; `State` returns `1 + 1.5 = 2.5` for the state-frontier band and 1 below it. The S3 record §13.13 states that exact factor; `AgentPolicy.Propose` applies it to the agent's utility. The exact 1.5 was the implementation choice for "prefer", not a separate operator-authored number. [code]
- **The session's `startRungMode=State`** comes from the selected encounter frame (`actbudget.facade.ordinary`), so the state-frontier act gets the boost. [journal/code]

**Actual defect/fix linked to it:** D-390 (session `8ea8c5b2`, step 3) was caused by the same 2.5× outbidding a legal display entry. D-390 fixed that by not applying the start-rung multiplier to an agent's ladder candidates when that agent has a legal `content:display` candidate; the preference resumes after the display family is consumed. [journal/decisions] D-379 itself is still marked not accepted in the design header; a fresh non-harness night is owed. [design]

**Implication.** Lowering the 2.5, or exempting non-display alternatives from it, is a new policy decision. It is not part of D-439's A/B variation slice. The requirement says "prefer"; it does not demand the current strength.
---

## 10. Scope correction: what the start-rung boost does not explain (2026-12-18)

The start-rung multiplier applies only to **ladder acts**. It does not apply to the pre-encounter display or approach beats, which are not acts. [code]

The five same-setup sessions show three distinct causes:

| Beat | What was chosen | Why it was the same |
|---|---|---|
| 3 | `display.kneel` | The wife's own-pleasure display proposal scores 0.948-0.997, above the other man's 0.85 and husband's 0.80; the same pre-encounter state produces the same display proposal. No start-rung factor is involved. [journal/code] |
| 4 | `om.flirt` / `compete.courted` | The wife has already acted that round, so her display is excluded. The other man's approach 0.85 beats the husband's discovery 0.80 by 0.05. No start-rung factor. [journal/code] |
| 5 | `act.gaze` | This is the **first ladder act**, and `sceneOpens: true`: it is the beat that opens the encounter. The State start-rung factor 2.5 makes the wife's act 1.91-2.10 against the other man's 0.85. [journal/code] |

So beats 3 and 4 are same because of the manager's pre-encounter proposal and acted filter, not start-rung. Beat 5 is where the start-rung boost matters, and that beat is the encounter's opening act.

If beats 3-5 varied, the encounter could indeed open differently: the display/approach shape the state and the legal proposals for the opening act. Start-rung cannot vary beats 3-4; the levers there are display/approach content or a seeded manager choice, while the encounter-opening act is the start-rung lever.
---

## 11. Session 5144f2e1 destination window check (2026-12-18)

**Question:** if B were implemented, would hot-tub / garden / bunkie / den have had a top-band window in this session?

**Recorded inputs [journal].** Step 6 (before the step-7 route): wife, other and husband all in `living-room`; wife exhibitionism 82.27, thrill 50, boundaryFirmness 0, other pursuit 45.05, assertiveness 70.99; risk tolerance **67.72%**. Environment `party`: traffic **high**, discretion **critical**; opportunity reading 50 (brief), so the house is not quiet. Husband is visible. Step 7 chose `brief.slip-away.hungry` -> `hot-tub` with `private-if-needed`. [code/journal]

**Scores [inference from the recorded state + `AffairPlacement.Score`; not journaled as a score record]:**

| Destination | Privacy | Authored risk | Husband factor | Effective risk | Score |
|---|---:|---:|---:|---:|---:|
| hot-tub | 85 | 35 | Elsewhere 0.90 | 13.45 | **72** |
| garden | 90 | 40 | Nearby 1.15 (adjacent to living-room) | 19.64 | **70** |
| den | 80 | 35 | Elsewhere 0.90 | 13.45 | **67** |
| bunkie-one / two / three | 90 | 80 | Elsewhere 0.90 | 30.74 | **59** |
| bunkies (aggregate location) | 85 | 80 | Elsewhere 0.90 | 30.74 | **54** |

**Window implication.** B has no authored band width; "same top band" is still an open question in this document. Given these scores:

- a band of **2+ points** from hot-tub includes **garden** (gap 2);
- a band of **5+ points** also includes **den** (gap 5);
- including a bunkie requires a band of **13+ points** (or 18 for the aggregate `bunkies`);
- a band below 2 picks only the deterministic hot-tub.

One more guard: `AffairPlacement.SuitableEnoughScore` is **67**. `Choose` uses that threshold to decide whether the current place is good enough to stay in, not as a general destination filter; but if B defines "suitable" as at or above that edge, the 59-point bunkie is not a legal top-band destination at all. [code]

Current implementation deterministically chose the top score (hot-tub, 72); B was not implemented. The route picked hot-tub over garden because garden is adjacent to the living-room where the husband is, raising its husband factor from 0.90 to 1.15; garden's higher privacy 90 does not recover the 2-point gap.

---

## 12. Seeded tiebreak implemented (D-458, 2026-12-18)

Operator: "Do Seeded tiebreak, remember Recent-use preference as a good option as well".

**What landed.** `AgentPolicy.Propose` now collects every candidate at the top utility; on an exact tie it picks by the seeded uniform draw in `AgentPolicyInput.Tiebreak` (index = floor(draw x tie count)). The draw comes from the new stream `director.agent-tiebreak`, one draw per agent per agent-directed beat, generated by `AgentPolicy.TiebreakDraw(sessionSeed, index)`; `DramaStepOrchestrator` passes `NextIndex(driftState, AgentPolicy.TiebreakStream)` as `SelectionRequest.AgentTiebreakDrawIndex` and appends the draws to the `SelectionResult.Draws`, so they are journaled and the state's RNG counter advances like every other draw. The manager's pick is still pinned; this is not the near-tie utility window (section 4A), which remains unimplemented and needs a window ruling. [code]

**Evidence.** Session d568ec45 step 31: kiss/neck/touch/grind tied at the thread classifier's `continue` x3 and the agent policy's utility; the old first-wins loop always returned the alphabetically first `act.grind.through-cloth`. The new tests: `AgentPolicyTests.AnEqualUtilityTie_IsBrokenByTheSeededDraw`, `AgentPolicyTests.TheAgentTiebreakDraw_IsSeededPerStreamAndIndex`, `AgentDirectorTests.TheDirector_UsesEachAgentsSeededTiebreakDraw` (3/3 pass). [journal + code + test]

**Recent-use preference (D-459 - recorded as a good option, NOT implemented).** On a tie (or as a soft preference), prefer the candidate that the agent/beat has not played recently, e.g. a slight utility penalty for an act already landed in the current encounter or the last N committed beats, or a recency weight in the tiebreak. It directly targets the observed loop of the same grind act and the "why is this one always picked" complaint; it needs a ruling about the window (how recent, which beats count) and a test that a repeated act never beats an equally valid fresh one when the preference is on. The seeded tiebreak is the first, less opinionated slice.

**Not done / owed.** The running app has not been republished or restarted; the plan's RNG stream will be live on the next agent-directed beat after a restart. One operator night (or a new session after republish) should show the new `director.agent-tiebreak` draws in the plan and a different pick among equal-utility candidates for a different seed.