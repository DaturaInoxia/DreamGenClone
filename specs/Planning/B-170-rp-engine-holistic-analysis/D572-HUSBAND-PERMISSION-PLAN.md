# D-572 — the husband's passive permission: record the stance, let it shape the night (plan for discussion)

**Status:** DESIGN DRAFT / OPEN QUESTIONS — operator concept, 2026-12-25. No code, content, pack or database change.
**Related:** D-063 (claim modes + husband-stance), D-124 (stance is one monotonic state), D-154 (claim modes /
`accepted`), D-214 (an oblivious display must not yield a passive-allow), D-544/D-547 (night acceptance).
**Session:** `827f0dcc-3978-49a6-bd05-6faa9e87b36c`, Running, head 31, pack `drama-core@2.0.9`, step 18.
**Notes:** [827f0dcc-beat-by-beat-notes.md](../../../artifacts/analysis/827f0dcc-beat-by-beat-notes.md).

## 0. Operator concept (verbatim)

> "step 18 is good beat, it means the husband has given 'passive' permission to her, meaning he his saying go and have
> sex and have a good time I am ok with it, Is this Recorded as Fact? Will this shape the session from here on? it
> should and lets create a new plan to further plan and discuss this engine concept."

## 1. What the night shows

- [journal] Session `827f0dcc` (Running, head 31 at this analysis, pack `drama-core@2.0.9`, scenario
  `a3f6e87d-a6b0-4161-9888-efec7db35039`), step 18 = `husband.couple-time`, `living-room`, roles husband
  `e5043e83-…` and wife `4a3e7417-…`.
- [journal] Facts committed at step 18: `told {a: husband, b: wife}` (Private, Engine), `thread-start {a: wife,
  b: husband, kind: social}`, `mode {name: wife-reawakening}`, `modifier-live {family: stag}` and
  `{family: exhibitionism}`, plus prose `moved` facts and Engine `seen` facts. **No `husband-stance` fact.** The
  only `husband-stance` recorded in the session so far is step 25 `watches` (Prose, Public, `knownToWife: true`).
- [journal] `hides-knows {a: husband, b: wife}` already exists from step 3: he knows and she does not know he knows.
- [code] Content `content/drama/Storylet/husband.couple-time.md`: title "Take a moment with his wife", mustInclude
  "Find a quiet minute with her", mustNot includes a kiss / sexual contact / confession / discovery. The `lands`
  effect is `told {a: husband, b: wife}` (Private) + `add(agent(husband).affect.tension, 2)`. **It writes no stance
  and its contract does not ask for permission.**
- [journal] The step-18 render contract did carry the state-derived clauses "He knows what she has been doing: he
  watched it tonight, and she does not know he knows. He shows her the ordinary surface, and what he saw lives in his
  private — never in the room's words" and "Find a quiet minute with her". The page the operator liked gave the
  permission speech: "Whatever it is you've got in you tonight — go on and have it. I've been the one stood in the way
  of it for twenty years, and I'm tired of the job." The wife hears it. Verification: pass, zero violations.
- [journal] The extraction call **was offered `husband-stance`** in its fact-type list; its response emitted `told`
  (with `plannedCheckId: beat`), three `moved` facts and an `intention` — **no stance**. So the permission exists
  only in the prose; the journal records the generic disclosure `told`, not "he permits".
- [code] `told` is generic: `husband.encourage` ("Say the thing that makes it allowed") and `husband.couple-time`
  write it, and `husband.reveals` writes it too — for a confrontation. Content reads `fact('told', …)` only in
  `cuckold.excludes-him` and `husband.boundary-assert`, both gated on an existing `intimacy-step`. It is not a
  permission fact and cannot tell permission from confrontation.

## 2. Existing machinery — reuse it, do not invent a parallel layer

### 2.1 `husband-stance` (D-063 Axis B)

- [code] Fact type `content/drama/FactType/husband-stance.md`: `{a: husband, b: wife, stance, source, knownToWife}`;
  stance is one of `unaware`, `suspects`, `knows-and-ignores`, `confronts`, `permits`, `passive-allow`,
  `prefers-not-to-know`, `watches`, `joins`, `refuses`. `knownToWife: true` = "she has seen or heard his position";
  false = he decided without telling her. The extraction hint explicitly says a permission is a reason to write it.
- [code] `DreamGenClone.Domain/RolePlay/Drama/Journal/HusbandStance.cs`: one reader, newest-wins; knowledge ladder
  `unaware < suspects < knows-and-ignores < confronts` never goes down; participation stances (`watches`, `refuses`,
  `joins`, `passive-allow`, `permits`, `prefers-not-to-know`) are off the ladder; `Regresses` filters prose-extracted
  regressions only. `HusbandStance.Note` is the writer's line "…'s stance right now: …".
- [code] Writers today: `husband.reads` → `suspects`; `husband.keeps-it-secret` → `knows-and-ignores`;
  `husband.reveals` → `confronts`; `husband.interrupt-unaware` → `unaware`; `claim.test-him` → `watches` /
  `refuses`; prose extraction. **No storylet writes `permits` or `passive-allow`.**
- [code] Readers today: `husband.interrupt-unaware` excludes every non-`unaware` stance (including `permits` and
  `passive-allow`); `ClaimModes` reads only `watches` / `joins`; `HusbandStance.Note` puts the stance in the prompt;
  `ExtractionClaimGate` guards regressions. **`permits` and `passive-allow` have no behaviour consumer.**
- [code] The D-063 handoff's downstream table (discovery risk, theme gates) is only partly wired. `ClaimModes.Planned`
  gates `include` on `HusbandWatches`/`HusbandJoins`; `permitted` is gated only on the session's genesis `Arrangement`
  (`HasStandingPermission`), not on any stance; discovery/exposure does not read the stance.
- [code] The claim-mode plan is computed only when `storylet.Id is "om.claim" or "wife.test-him"`
  (`DramaStepOrchestrator.cs` ~1574); the content file id is `claim.test-him` (no `wife.test-him` exists), so the
  claim plan is not applied to the test-him beat. Pre-existing gap in the same area; not this item's scope but the
  plan must not assume `ClaimModes` currently sees the test-him beat.
- [doc] D-063 handoff §1 lists seven stances (no `permits`, `knows-and-ignores`, `confronts`); the FactType lists ten.
  This plan uses the FactType list; the handoff should be corrected when a decision lands.

### 2.2 The other approval facts (what this concept is not)

| fact | what it means | why it is not the passive permission |
|---|---|---|
| `told {a: husband, b: wife}` | generic "he told her"; also a confrontation (`husband.reveals`) | does not say what was told; reads after intimacy in two beats |
| `accepted` / `encouragement-known` | stag-vixen arrangement ("he accepts / wants her to have it"), read by `SituationKnowledge.Open` and by stag watch/join content | a permitting husband is not automatically a stag/vixen husband (watch/join) |
| `husband-stance watches` / `joins` | he watches / participates | the operator's permission is non-participating |
| `arrangement` (genesis/session) | standing open-marriage setting | static for the session; this is a permission given tonight |

[code] `SituationKnowledge.Of` returns `Open` for `accepted` or `encouragement-known`, `Secret` for
`knows-she-does-not`/`hides-knows`, `Mutual` for `mutual-pretense`. It does **not** read `husband-stance`. The
`Open` state is consumed by `EncounterLegalityEvaluator` (`openKnowledge`), `ExposureRisk` (husband term off),
`ActFrames` (the `conceal` frame is only for `Unaware`/`Secret`), `EncounterIntentBuilder` (secrecy `shared`) and
`PostEncounterState`. `HusbandAcceptance` writes `accepted` at `disposition.acceptance >= 65` from evidence (its own
ladder), not from permission.

## 3. The concept, stated cleanly

The husband tells her — plainly or indirectly — that he is okay with her having sex with the other man (tonight),
that he will not stand in the way. It is **permission, not participation**: he is not necessarily watching, joining
or arranging a stag/vixen night. Two distinctions the design must keep:

1. **Spoken vs silent.** Step 18 is spoken and heard by her (`knownToWife: true`). D-063's `passive-allow` is
   defined as "he knows and gives no sign — permission by silence"; its `permits` is the explicit-permission word.
   The operator's phrase "passive permission" needs a ruling (Q1).
2. **Permission vs evidence.** He can give permission while still hiding what he already saw (`hides-knows`), and
   the wife may know he permits without knowing he watched. `knownToWife` should mean "she knows his position",
   leaving `hides-knows`/`watched` as the separate evidence state (Q5).
3. **A permission is a standing fact; the stance is a moving position.** `HusbandStance.Current` is newest-wins, and
   the session already records step 25 `watches` (Prose) — that would replace `permits` for any reader that looks only
   at `Current`. If the permission must keep shaping the rest of the session while he later watches, refuses or
   joins, readers must look for the permission fact in the history (has a `permits`/`passive-allow` fact with
   `knownToWife: true`) and treat a later `watches`/`joins`/`refuses` as his current position, not as erasing the
   permission. This is Q6.

Proposed model: **one existing fact** — `husband-stance {a: husband, b: wife, stance: permits|passive-allow,
source: engine|prose, knownToWife: true|false}` — written at the beat that gives it. No new fact type unless Q1/Q5
rules otherwise; D-124's one-state rule and the no-new-layer direction apply.

## 4. How it should shape the session (proposals — every point is a ruling in §6)

If the permission is recorded, these are the candidate consequences, in order of how directly they follow:

| # | effect | current machinery | proposal |
|---|---|---|---|
| A | husband's stance for the rest of the night | `HusbandStance.Current`; `husband.interrupt-unaware` already excludes `permits`/`passive-allow` | writes the stance → unaware/interrupt beats stop; the writer sees "Ken's stance right now: permits/passive-allow" | 
| B | her claim mode `permitted` becomes reachable | `ClaimModes.Planned` gates `permitted` on the static `Arrangement` | a live `knownToWife` permission is a standing permission for the claim-mode input (add a flag; Q3) |
| C | the next encounter's knowledge state | `SituationKnowledge.Open` only from `accepted`/`encouragement-known` | if permission means "she knows he is okay with it", teach `SituationKnowledge` the permission stance (→ Open) **or** a distinct `Permitted` state; this is what turns off the husband-caution term in `ExposureRisk`, changes legality/frames/intent. Big blast radius — Q3 |
| D | discovery / near-miss / unaware beats | discovery beats gate on `encouragement-known` (not stance); `husband.interrupt-unaware` on stances | unaware beats already stop with the stance; decide whether discovery/near-miss beats should be suppressed or reframed when he has permitted (Q3) |
| E | watch / join / stag-vixen content | gates on `watches`/`joins`, `accepted`, `encouragement-known` | keep closed: permission to have sex is not permission to watch/join; a later `watches`/`joins` stance can open them (Q4) |
| F | cheating / betrayal framing | `crossed`, `cheating-line`, `betrayal-act`, guilt/theme content | tonal decision: is a permitted night still an affair? does the theme change? (Q9) |
| G | persistence / retraction | stance newest-wins; knowledge ladder monotonic; off-ladder stances interchangeable | session-scoped; a later `refuses`/`confronts` retracts; no carry to a new session's genesis (Q6) |

## 5. Where the change would live (sketch only — no implementation)

- **Content (source of the fact).** A beat whose contract actually asks him to give the permission and whose `lands`
  effect writes `husband-stance {…, stance: permits|passive-allow, source: engine, knownToWife: true}`. The closest
  existing beat is `husband.encourage` ("Say the thing that makes it allowed", mustInclude "Say the thing that makes
  it allowed", currently writes only `told`). `husband.couple-time` is generic ("Find a quiet minute with her") and
  its step-18 contract deliberately said she does not know he knows; it should not silently become the permission
  source. Options: retarget `husband.encourage`; add a permission variant/beat; or a new `husband.*` beat. Q2.
  - [journal] If a beat is meant to give the permission, its contract must say so and scope the concealment to the
    already-watched acts; the author must not depend on the writer inventing it as at step 18.
- **Code (readers).** One shared predicate/reader for "the husband has given a live permission" (stance
  `permits`/`passive-allow` + `knownToWife`) and only the consumers the operator rules (B/C/D). If it changes
  `ClaimModes`/`SituationKnowledge`/frames/exposure, those are shared primitives: list the consumers, add one test
  per consumer family, update the design docs in the same pass (AGENTS shared-primitive rule). Missing state must
  fail loudly; no default/fallback for a gate input.
- **Extraction.** If prose-invented permission is to be recorded (not recommended for a load-bearing fact), the
  extraction must be allowed to emit `husband-stance` even when the planned check wrote `told`, and the contract must
  not say "she does not know he knows" without scoping that to the evidence. Otherwise keep it engine-only.
- **Tests / pack / acceptance.** Unit tests for stance write/read, the claim-mode flag, the knowledge-state effect,
  and each ruled consumer; content tests for the beat's contract + effects; targeted filters only; pack bump +
  `drama-seed`; one new operator session where the permission beat writes the stance and the next beats show the
  ruled consequences (and a later refusal changes the stance). The old session is evidence, not a test bed.

## 6. Open questions for the operator (ruling needed before build)

- **Q1 — vocabulary.** Which stance name carries the operator's "passive permission"? (A) `permits` = spoken
  permission heard by her, `passive-allow` = silent; (B) use `passive-allow` for step 18 and reserve `permits` for a
  formal arrangement; (C) a new stance/fact. Recommend **A**, and correct the D-063 handoff's stance list.
- **Q2 — source of record.** (A) an authored engine effect on a dedicated permission beat; (B) prose extraction;
  (C) both. Which beat: `husband.encourage`, a variant of `husband.couple-time`, or a new beat? Recommend **A**, on
  `husband.encourage` or a dedicated/variant beat — not the generic `couple-time`.
- **Q3 — what permission changes.** Tick the consequences in §4: (A) stance/prompt onward; (B) claim mode
  `permitted`; (C) knowledge state Open / new Permitted state; (D) discovery/unaware beat suppression; (E) keep
  watch/join closed; (F) cheating/betrayal framing; (G) persistence. Recommend **A, B, E** and a careful **C**; leave
  **D** and **F** to the operator's ruling.
- **Q4 — relation to `accepted`/`encouragement-known`/`disposition.acceptance`.** Should the permission write or raise
  them, or stay independent? Recommend **independent**; those are the stag/vixen arrangement and unlock watch/join
  content. If Open is wanted, read the permission stance in `SituationKnowledge` rather than writing `accepted`.
- **Q5 — evidence vs permission.** Keep one `knownToWife` meaning "she knows his position", leaving `hides-knows`/
  `watched` separate? Or add an evidence-known flag? Recommend **keep one flag**; no new fact.
- **Q6 — duration, retraction and supersession.** Rest of the session? Until a later `refuses`/`confronts`? Does a
  later `watches`/`joins` supersede the permission (newest-wins `Current`) or coexist as his current position while
  the permission fact stands? Re-given/withdrawn? Carry into a new session's genesis? Recommend **session-scoped,
  retractable by a later `refuses`/`confronts`; a later `watches`/`joins` moves his current position without erasing
  the permission; no genesis carry-over**.
- **Q7 — content contract.** For the permission beat: require the permission speech; keep the already-watched acts
  in his private while he gives permission; let her hear "I'm okay with it" but not "I saw you"? Recommend **yes**,
  and fix the step-18 tension between "never in the room's words" and a permission speech.
- **Q8 — extraction of prose-invented permission.** Should an accidental permission in a generic beat be extracted
  (which requires relaxing the "she does not know he knows" presentation and the planned-`told` priority), or is
  that a content-authoring defect to avoid? Recommend **avoid**; engine-authored only.
- **Q9 — genre/tonal.** Is a permitted night still cheating/betrayal? Do `crossed`, guilt, `betrayal-act` and the
  NTR frame stay, shift, or become a separate theme? Design direction, not a defect.

## 7. Explicit non-goals

- No new fact type, layer, gate, counter or manager rewrite if the existing `husband-stance` fits.
- Not re-opening D-441/D-442 or changing D-447's accepted-advance rule.
- Not the D-552 pacing/display items, D-546 keep-hiding, D-564 watcher interference, D-566/D-567, or D-571's
  first-time prose.
- No change to `watches`/`joins`/stag-vixen semantics unless Q4 rules otherwise.
- No code, content, pack, seed or app change from this plan pass; the plan is for discussion.

---

## D-621 bridge (2026-12-31)

`husband.encourage`'s landed outcome now writes `husband-stance{a: husband, b: wife, stance: 'permits', source:
'engine', knownToWife: 'true'}`, and `reason.permission` reads wife-perceivable facilitation, `encouragement-known` and
the spoken permit history-aware (exiting on confronts/refuses). This is the minimal Option A bridge ruled in D-621 R4;
D-572's heavier `SituationKnowledge`/`ExposureRisk` work remains separate. See backlog D-621.
