# DRAMA ENGINE - BACKLOG

**Purpose:** the open work in the Drama engine, so the top item is the one that blocks a playable session. Kept separate from `specs/Planning/B-*` feature docs (those describe a design; this describes work).

**Closed sections and session history are not here.** They live in `DRAMA-BACKLOG-ARCHIVE-2026-Q4.md` (~227694 tokens). Read this file; open the archive only when chasing history.

## Status at 2026-12-13 - read this before anything below

- The newest ruling is the **2026-12-11 re-stamp** at the end of `HOLISTIC-STATE-2026-11-29.md` (~450 tokens).
  D-303 to D-308 **landed**: the opening predicate is the scene position, the near-catch is of the act, `discovered` requires `what`, near-catch adjacency is a preference, the verifier sees the previous page,
  and the policy editor offers thirteen classes.
- **Filed:** D-318 - the deferred skip leaves the concealed watcher behind.
- **Night-invariant contract:** `NIGHT-INVARIANTS.md` is the one page that ties the six night invariants to their code,
  targeted tests and night acceptance. It is the canonical checklist after the D-334/D-357 per-family patches and D-363's
  single open-act ownership rule. The D-142 revision header now points to it instead of saying "Nothing implemented".
- **Encounter lifecycle correction (2026-12-13, session `093d0854`):** an in-act finish no longer closes a scene; the
  D-358 fallback is bounded to the open scene; the act budget counts distinct act steps; and the watcher return now
  runs after the boundary's `scene-close` (Stage 6a-prelude). Shared and watcher-specific targeted tests: **78 passed
  / 0 failed / 1 pre-existing skip**. Night acceptance on the republished build is owed (both non-watcher and watcher
  paths).
- **Open:** discovery severity (advisory vs hard); near-catch magnitudes and the `what` register; the anticipation/rebuff/adjacency weights; `modifier-live` test-fixture drift (concurrent, not that plan).
- **Remainder plan (2026-12-13):** `DISCOVERY-CLOSURE-PLAN.md` — the D-302 cluster's closure as one feature unit: R1 the
  near-catch geometry check (filed **D-364**), R2 the severity-Q2 packet, R3 the proposal registrations, R4 the owed
  one-night acceptance. D-303..D-308 verified landed against the working tree on 2026-12-13 (plan §0).
- The sections below are the item record up to 2026-12-13. The re-stamp is the authority on current state.

## How to use this file

- **IDs** are `D-nnn`, stable, never reused.
- **Status**: `open` / `in-progress` / `blocked` / `done` / `dropped`.
- **Priority**: `P0` blocks a playable session; `P1` corrupts or hides behaviour; `P2` quality;
  `P3` nice-to-have; `P4` design/paper only.
- **Evidence** must name the artefact (session id, test name, JSON field). An item without evidence is a claim, not a bug.
- **Acceptance** is the condition that closes the item, at the highest level that can observe it
  (`unit` < `orchestrator` < `real night` < `browser`).
- **Do not** mark an item done on a unit test alone if its failure mode was observed in a real session.
- **Searching:** if an item is not a section here, it is in the archive - the index below says which items are.
- **Cost:** this file is ~55660 tokens. Never paste it whole into a chat; read the one section you need.

---

## Archived item index (186 items now in the archive)

Everything not listed here has a section in this file. Each line names the archived section that owns the item - grep that id in the archive to read it.

- D-001 - D-001 — The prose runs ahead of the planned rung, and the engine discards the...
- D-002 - D-002 — Nights never reach a finish or a closing
- D-003 - D-003 — Per-beat presence is not recorded
- D-004 - D-004 — First-approach acts fire after intimacy
- D-005 - D-005 — Competition rarely catches
- D-007 - D-007 — Style word-band misses
- D-008 - D-008 — Group / Collection unverified in a real night
- D-009 - D-009 — Knowledge variants unverified in prose
- D-010 - D-010 — No one-command acceptance script
- D-013 - D-013 — Session page night board
- D-014 - D-014 — Whole-kind removal is not pruned
- D-016 - D-016 — "Alone" contradicts a two-person PRESENT list
- D-017 - D-017 — The prologue's word floor is unreachable and retries shrink the prose
- D-019 - D-019 — Dyad vectors are asymmetric
- D-020 - D-020 — The other man's origin is a workplace relation at a house party
- D-021 - D-021 — `DramaNarrativeClose` on every beat
- D-022 - D-022 — The prologue does not establish the couple's sexual situation
- D-023 - D-023 — The prologue should allow a longer scene
- D-025 - D-025 — The "not alone" line names only the background guests
- D-027 - D-027 — Two prompt rules contradict each other
- D-028 - D-028 — Husband-sees-display clause: no rule was broken; the evidence can sti...
- D-029 - D-029 — The prose relocates the scene; the plan keeps the original place
- D-030 - D-030 — A display under-specifies what is revealed, and loses its innocent de...
- D-031 - D-031 — Scene and private need not match (observation, not a defect)
- D-033 - D-033 — A beat's arrival clause can contradict the act it chose
- D-034 - D-034 — The narrative-close prose moves people and the state never learns it
- D-035 - D-035 — A skipped activity produces a beat with no prose
- D-036 - D-036 — World `TimeSkip` beats consume beats and render nothing
- D-037 - D-037 — The buffet is skipped because nobody is in the kitchen
- D-038 - D-038 — `facade-stepped-aside` records a placeholder place
- D-039 - D-039 — The extractor can return an empty fact list and nothing notices
- D-040 - D-040 — A must-not violation is published anyway
- D-041 - D-041 — "No other character touches either of them" forbids a husband holding...
- D-042 - D-042 — `world.arrival` is always eligible, describes the night's first momen...
- D-043 - D-043 — The premise's conflict line is recited as dialogue
- D-045 - D-045 — Scenes close at the peak, and the next beat rewinds past the close
- D-047 - D-047 — No `finish` is ever written, so the scene can never end
- D-048 - D-048 — The director plays eight consecutive intimacy beats
- D-049 - D-049 — The husband is never bound after beat 18
- D-050 - D-050 — Consecutive beats open with the same sentence template
- D-052 - D-052 — The night never ends
- D-053 - D-053 — The Party programme has no late night and no breakfast
- D-054 - Remediation log — 2026-11-25 / 26 (session `b170-drama-engine`, uncommitted)
- D-055 - D-055 — `om.claim` has no concrete object
- D-056 - D-056 — There is no act for flirting, a suggestive line, a leading question, ...
- D-057 - D-057 — The prose casts a background guest in the other man's role, and the f...
- D-058 - D-058 — Re-Write: re-render the head beat, optionally steered
- D-059 - D-068 / D-059 closed — one word target, and length never fails a beat (2026-1...
- D-060 - P0 QUEUE (ordered, 2026-11-28)
- D-061 - P0 QUEUE (ordered, 2026-11-28)
- D-062 - D-062 — The writer copies the previous scene verbatim
- D-063 - D-063 — `om.claim` mixes two decisions: being alone, and the husband
- D-064 - D-064 — The affect model is inert, so the cast's stats do not reach the night
- D-065 - D-065 — Disabling a theme is possible, but not practical
- D-066 - D-066 — CONCEPT: "awakening" is a wife state, not a theme
- D-067 - RENAMES DROPPED (2026-11-27, operator)
- D-068 - D-068 / D-059 closed — one word target, and length never fails a beat (2026-1...
- D-069 - P0 QUEUE (ordered, 2026-11-28)
- D-070 - D-071 and D-070 closed (2026-11-26, Pass 4 beat 4)
- D-071 - D-071 and D-070 closed (2026-11-26, Pass 4 beat 4)
- D-072 - RENAMES DROPPED (2026-11-27, operator)
- D-073 - P0 QUEUE (ordered, 2026-11-28)
- D-074 - D-074 — The contract instructs what the verifier rejects
- D-075 - D-075 — The same beat twice, with 51 minutes of clock for five minutes of action
- D-076 - D-076 — A beat can contradict the previous beat's close (she was leading him ...
- D-077 - D-077 closed — the seeder no longer writes what it cannot read back (2026-11-26)
- D-078 - D-078 — The failed-check clause names the check's subject, not the act's actor
- D-079 - D-079 — Refusal is a dice roll, not a reason
- D-080 - D-122 — The act beat is asked to do four things that contradict each other
- D-083 - D-083 — The `fling` "easy path" stalls: one active beat, then four paused
- D-084 - D-084 closed — the escalation families no longer cancel each other (2026-11-27)
- D-086 - D-086 — The style directive overrides the act, and the cast leaves the beat's...
- D-087 - D-087 — Awakening must not be available (operator decision, 2026-11-27)
- D-091 - D-089 / D-090 / D-091 — the sex is capped, the husband's stance is missing, a...
- D-100 - Recently closed (with evidence — do not reopen without new evidence)
- D-101 - Recently closed (with evidence — do not reopen without new evidence)
- D-102 - Recently closed (with evidence — do not reopen without new evidence)
- D-103 - Recently closed (with evidence — do not reopen without new evidence)
- D-104 - Recently closed (with evidence — do not reopen without new evidence)
- D-105 - Recently closed (with evidence — do not reopen without new evidence)
- D-106 - Recently closed (with evidence — do not reopen without new evidence)
- D-107 - Recently closed (with evidence — do not reopen without new evidence)
- D-108 - D-108 — The theme ignites into an empty room, its window admits one act, and ...
- D-110 - D-117 — A knowing act must not be handed to a man who never notices
- D-112 - D-112 — Presence is not tracked across a location move (re-scoped on operator...
- D-113 - D-113 — The sex scenes are short because the tempo target is a moment, and it...
- D-114 - D-114 — One boundary line disables every act for the rest of the night
- D-116 - P0 QUEUE (ordered, 2026-11-28)
- D-118 - D-118 — The consent fork is lost to the conceal act
- D-119 - P0 QUEUE (ordered, 2026-11-28)
- D-121 - D-121 — One finish, and the finish ends the encounter
- D-123 - D-123 — The act clause must describe the act, and the prompt must give the bo...
- D-125 - D-125 — An uncast woman watches through the wall, and the fact names the wron...
- D-126 - P0 QUEUE (ordered, 2026-11-28)
- D-127 - P0 QUEUE (ordered, 2026-11-28)
- D-129 - ARCHIVE — verified closed (2026-11-28)
- D-130 - ARCHIVE — verified closed (2026-11-28)
- D-131 - ARCHIVE — verified closed (2026-11-28)
- D-133 - D-132 execution pass (2026-11-28) — 8 quarantined, a real pack defect fixed, ...
- D-135 - D-135 — Character Wardrobe: garment continuity as Drama session state (GARMEN...
- D-138 - D-132 clearing pass 2 (2026-11-29) — a hidden content regression found and fi...
- D-141 - D-122 wave: the trace landed the diagnosis upstream (2026-11-29)
- D-143 - D-122 wave: the trace landed the diagnosis upstream (2026-11-29)
- D-144 - D-142 — Act-in-progress continuity: investigate the existing cohesion design ...
- D-145 - D-145 -- A PROSE MOVE UNDID THE GATHER: all 30 acts refused for 13 beats (ses...
- D-147 - D-147 - The brief-family beats stage where the pair already are while their c...
- D-148 - D-148 — the cast-divergence instruments and their first baselines (B1 + B2, 2...
- D-149 - D-149 — the 11-30 pack regeneration dropped the stance-writing facts (D-124/D...
- D-151 - D-151 — removing a cast row leaves the relationships, marriage and start pres...
- D-154 - D-154 -- the claim-mode policy re-decides a question the journal already answ...
- D-159 - D-159 — the two grind rungs described thigh-riding, not grinding (operator co...
- D-162 - D-162 — the b27823f8 read: the grind night's eight corrections (2026-12-02; p...
- D-163 - D-163 — the arc model v2: situations over content libraries, frames and segme...
- D-164 - D-164 — the content seeder's prune deleted an entry's ACTIVE version when a R...
- D-165 - D-165 — the wardrobe catalogue was never pinned on the UI create path, so no ...
- D-166 - D-166 — the wardrobe lean never matched, and nothing said what the cast was d...
- D-169 - D-169 — the writer gets words for the ten prose-driving dimensions (landed 20...
- D-171 - D-171 — the scene prompt gets the characters' appearance and observable body ...
- D-173 - D-173 — the character prompt leads with the engine's decision (landed 2026-12...
- D-177 - D-177 — the manager filters the candidates BEFORE the proposal (landed 2026-1...
- D-182 - D-182 — the wife never proposed her own display: the policy aligned a display...
- D-184 - D-184 — a directed re-selection dropped the ignition's effects: the theme was...
- D-191 - D-225 - the D-189 routing may only pick an eligible beat; a pinned beat with ...
- D-192 - D-192 — staging contradicted the act, the wardrobe cap and the cast (2026-12-...
- D-193 - D-193 — the `pretends` closing lets the writer state the knowledge and run in...
- D-195 - D-195 - the pre-scene pursuit, the complete round, and the arrival (session f...
- D-199 - D-297 - mutual oral was staged as a one-way position, and the conceal frame a...
- D-206 - D-223 - the round goes empty after the first scene close, so one agent's appr...
- D-208 - D-228 - a removed garment has no current fit (session ad34b608 step 13's ward...
- D-209 - D-223 - the round goes empty after the first scene close, so one agent's appr...
- D-211 - D-223 - the round goes empty after the first scene close, so one agent's appr...
- D-214 - D-220 - `husband.check-in` still walks the husband into the private room (rou...
- D-219 - D-219 - the finish outcome space (review item 3): the landing is a state rout...
- D-220 - D-220 - `husband.check-in` still walks the husband into the private room (rou...
- D-221 - D-221 - the mouth and the face are not position-specific; the reaction is the...
- D-222 - D-222 - the submission landings are offered to every man; the line sets the r...
- D-223 - D-223 - the round goes empty after the first scene close, so one agent's appr...
- D-224 - D-224 - the return to the husband is a session expectation; a finish ends the...
- D-225 - D-225 - the D-189 routing may only pick an eligible beat; a pinned beat with ...
- D-227 - D-227 - the finish mints no rung; the staging is its own class; the refusal f...
- D-230 - D-230 - the return's private thought stays in her render; the return's re-dre...
- D-231 - D-231 - a beat continues the previous page; the staging shows the way in; a q...
- D-232 - D-232 - the continuation opening is scoped to the encounter's sex acts, not e...
- D-233 - D-233 - om.follow-her is the first approach; after the return it is ineligible
- D-235 - D-235 - the facade scene opened but its act went private; the facade beat nev...
- D-236 - D-235 - the facade scene opened but its act went private; the facade beat nev...
- D-238 - D-238 - D-233 withdrawn; the continuity and staging clauses get hard classes
- D-263 - D-263 - the encounter risk: the private relocation ranks by the cost of being...
- D-264 - D-263 - the encounter risk: the private relocation ranks by the cost of being...
- D-265 - D-263 - the encounter risk: the private relocation ranks by the cost of being...
- D-266 - D-263 - the encounter risk: the private relocation ranks by the cost of being...
- D-267 - D-263 - the encounter risk: the private relocation ranks by the cost of being...
- D-283 - D-283 - the post-crossing state: the crossing is a fact, the release is the p...
- D-285 - D-285 - the staging must offer every position the act names, and the body wor...
- D-286 - D-286 - the follow's contract is a direction, not a house chase (landed 2026-...
- D-287 - D-287 - `finishresolve.mouth.show` is the show of the swallow, not a spit (la...
- D-288 - D-288 - "In Mouth No Swallow" does not record a swallow (landed 2026-12-09)
- D-289 - D-289 - the return settles (landed 2026-12-09)
- D-291 - D-291 - the return ends the slip, not a beat that may never play (landed 2026...
- D-292 - D-292 - the discovery chain is one-way (landed 2026-12-09)
- D-297 - D-297 - mutual oral was staged as a one-way position, and the conceal frame a...
- D-302 - D-308 - the VerifierPolicy editor is missing `Staging` and `Continuity` (file...
- D-303 - D-303 - the page opens where the last one ended: the opening predicate (filed...
- D-304 - D-304 - the near-catch is of the act, moves her, and records what it nearly e...
- D-305 - D-305 - the find is a find: `look-for-wife` ends on it, and `discovered` says...
- D-306 - D-306 - the near's separation is staged, and its adjacency is read (filed 202...
- D-308 - D-308 - the VerifierPolicy editor is missing `Staging` and `Continuity` (file...
- D-309 - D-308 - the VerifierPolicy editor is missing `Staging` and `Continuity` (file...
- D-310 - D-310 - the watchful husband clears the gates he was failing, and the display...
- D-311 - D-311 - the display's husband side is decided, not forbidden (D landed 2026-1...
- D-324 - D-324 - the verifier may always attribute a violation to the scene (landed, s...
- D-326 - D-326 - a repaired position is given the page it answers (landed, session `06...
- D-330 - D-330 - a place probe matches on word boundaries, down to three letters (land...
- D-331 - D-331 - a prose movement may not undo the placement the beat made (landed, se...
- D-332 - D-332 - numerals and ordinals are not place probes (landed, session `45e7a979...
- D-333 - D-333 - the trail's contract is two short clauses and a stop that names the l...
- D-336 - D-336 - the husband-noticing family refuses a husband who already knows (land...
- D-337 - D-337 - the page is the record for the rung (landed, 2026-12-13)
- D-338 - D-338 - a prose movement may not walk a principal out of the staged place (la...
- D-339 - D-339 - the watcher's vantage is a fact, not prose (landed, 2026-12-13)
- D-340 - D-340 - a concealed agent is not "together" with someone who cannot perceive ...
- D-341 - D-341 - where the beat names the body, a euphemism is a miss (landed, 2026-12...
- D-342 - D-342 - the watcher's deliberate call-off (landed, operator D-329, 2026-12-13)
- D-343 - D-343 - the scene contract states its place (landed, 2026-12-13)
- D-344 - D-344 - a beat names where it goes (landed, 2026-12-13)
- D-345 - D-345 - the drift scan reads the first sentence, not the first 320 characters...

---

## Open work (53 sections)

## SESSION 4b579265 — A4 progress: shape violations are repairable at last (2026-11-28)

A4's root cause was not the policy: `SceneRepairInstructions` only ever built an instruction for classes configured
`RejectStep`. A missed word band and a stop overrun are `AcceptWithDeviation`, so the loop **never asked the writer to fix
either** and published them with `pass=false` — exactly the two published failures in the audit night.

**What changed (all in `RepairLoop`):**

1. `Repairable` / `RepairableThoughAccepted` — a violation may be repaired even when the policy allows it to publish. The
   policy owns "may publish", not "may be repaired". Band, stop and tempo overruns are now repairable.
2. `SceneCorrection(violation, attempt)` — every attempt gets a **different** instruction. The word-band correction is
   **quantitative**: it reads the numbers out of the evidence and says *"You wrote 817 words and the floor is 935: add at least
   118 more words"* instead of "lengthen into the band". Attempt 2 (and later) says *"THIS ATTEMPT MUST DIFFER"* and forbids
   repeating the same paragraph.
3. **Shape-only failures get two extra passes** (`bandPasses = MaxRepairs + 3`), because the writer converges on shape
   incrementally — measured 473 → 708 words over two corrections against a 935 floor. The extension is recomputed each pass, so
   an extra pass that introduces a real violation loses it immediately.
4. **Render `maxTokens` 1200 → 4000** in the pack (converter mirrored, hash `fc51104…`). At 1200 tokens (~900 words) the
   prologue's 935-word floor was **physically unreachable**, which is also the prerequisite for A3's 1,500–2,500 band.

**Measured on a 3-beat run (the cheap engine instrument):**

| beat | before | after |
|---|---|---|
| 1 prologue | 3 attempts, **published `pass=false`** (756 → 817 words, floor 935) | **4 attempts, `pass=true`** (band repaired from 517 words into range) |
| 2 | pass | pass |
| 3 | pass | 3 attempts, `pass=false` — `stopOverrun` |

So the band failure is now **fixed rather than published**, and the remaining published failure is a **stop overrun**: the
writer ran past the stop condition three times. That is the next thing to fix (the stop correction needs to be as concrete as
the band one: name the sentence where the stop condition is met and require the scene to end there), and only after it does the
withhold in A4.2 make sense — withholding today would simply fail the beat.

**Still open in A4:** withhold-and-replan (A4.2), the hard-class set (A4.3: no-climax, "she must not know", "a stranger
watching" are not verification classes today), and the published-violation count in the night summary (A4.4).


## Testing discipline (learned the hard way, 2026-11-28)

**Use the cheapest instrument that can see the change.**

| instrument | cost | use it for |
|---|---|---|
| `dotnet test --filter "FullyQualifiedName~<area>"` | **1–12 s** | every iteration. NEVER run the whole `RolePlay.Drama` suite (12–15 min) to check one change. |
| `tools/acceptance-night.ps1 -MaxSteps 3` | **~1 min**, real model | anything per-beat: the close, the frame, extraction, must-nots, selection. This is the engine path the app runs, and 3 beats is enough because the close (and every other per-beat pass) runs per beat, not per session. |
| `tools/acceptance-night.ps1` (full, 60) | **~25 min** | only the end-of-night behaviours: reaches breakfast, no silent beats, repeat window across a night, call cost. |
| the app on `localhost:5003` | ~2 min to boot | start-up database and pack identity, pages serving, no server errors. |

**A failing test is a diagnosis to finish, not a file to delete.** Three rounds were lost to guessing at a fixture whose
engine setting never reached the orchestrator; one thrown probe inside the suspect block found it in a single run. **Make the
path observable before guessing again.**

**Check the wiring, then the logic.** The close-extraction bug was `BuildCatalog(...)` receiving a new parameter the caller
never passed. A test that "proves" a feature behind an unset flag proves nothing.

**Four changes are unit-verified and ENGINE-UNCONFIRMED** — they have no real-session run: `D-018`/`D-024` (marriage trust),
`D-044` (the consent gate on `group.husband-joins`), `D-046` (the gradient reading the staged act), `D-032`
(`display.pretends` on first sighting). Each needs a state a 3-beat Party opening will not reach; confirm them with a longer
session or a targeted harness state before calling them done.


## D-012 — Open-ended spans

**P3 · time / scenarios · planned**

Design only (`TIME-AND-OCCASIONS-DESIGN.md` §3.2, §6.7): `span = open`, a weekly rhythm generating
occasions indefinitely. Only Party (1 night) and Campground (14 days) exist.

---



## D-120 — WITHDRAWN: `fling.first-time` stays as it is

> **Operator ruling (2026-11-28).** No change to `fling.first-time`. It has not misfired: in `5da5c499` the act has
> not played at all (no `finish`, rungs only 1c/1e/1g), and in `45bbdd2b` the prose handled the "newness" register
> correctly even after a kiss. The defect that was actually witnessed is the **ordering**: `fling.aftermath` played at
> beat 6 after a hold, before any first time — that is **D-085**, and that is where the fix belongs.
>
> The analysis below is kept for the record only. Do not implement it.


## D-120 — "First time" means first sex, never a first kiss

**Operator ruling (2026-11-28):** *"If they have had sex before and finished, then it must not be the first time.
Kissing should not be the first time."*

**Today `fling.first-time` is two contradictory things:**

- precondition: `â€¦ and exists(fact('desire-spoken', {a: wife, b: other})) and exists(fact('intimacy-step',
  {a: wife, b: other}))` — it **requires** that something has happened;
- clause: *"The first time with this man: **nothing between them has happened before tonight**, so every discovery is
  new… and the beat must read as a first time and not as a return."* — it **asserts** that nothing has happened.

And there is no "not yet finished" gate at all, so it can fire after the night's first finish and call it the first
time again.

**The rule.** First time = the first time he **has her** (intercourse). Kissing, holding, grinding, undressing are the
run-up, and they stay allowed — they are what makes it a first time when it happens. After a `finish` with this man,
`first-time` is **over for the night**: `aftermath` takes the beats from there.

**HANDOFF — content only.**

1. **Precondition** — keep `exists(desire-spoken)` and `exists(intimacy-step 1x)`, and add:
   - `not exists(fact('finish', {a: other}))` — nothing has finished with him yet, and
   - `not exists(fact('intimacy-step', {a: wife, b: other, code: 2a…8g}))` — no penetration rung has played.
2. **Clause** — replace the "nothing has happened" wording with the true one:

   > *They have kissed and touched tonight and he still has not had her — that is the line this beat crosses. Show the
   > newness of **this**: the first time his body is inside hers, what she has to learn about that. Do not write it as
   > though they have never touched, and do not write it as a return.*
3. **Keep the mustNot list** (the practised phrasings) and the "stop at the first time" stop condition.
4. **`aftermath` keeps its own gate** (`exists(intimacy-step)`, and D-085's "requires a finish") so the pair
   `first-time` → `finish` → `aftermath` cannot run out of order.

**Tests.**
1. Content — the new conjuncts are present; the clause no longer says nothing has happened.
2. Eligibility — with a kiss and a hold only, `first-time` is eligible; with a penetration rung, it is not; with a
   `finish` fact, it is not.
3. Real night — a night that reaches a first finish does not present a second "first time" afterwards.

**Acceptance.** A kiss can never trigger the first-time act; a night with one finish has exactly one first time, and
`aftermath` is what follows it.
---



## D-140 — The CAST must shape the night (operator correction, 2026-11-29)

**Operator, verbatim:** *"you are taking my expectation too literally and now baking it into the engine. I meant this is
one possible outcome of what may happen, not change the code to make what I described happen. I am trying to emphasize
that the wife and husband and other man characters should shape it, and a wife who is uninhibited and high libido is
essentially guaranteed to go to erotic acts."*

**So the item is not "scene shapes".** A facade flash, a brief handjob, a long private scene are *possible* outcomes —
they must emerge from the cast, not be authored as the session's shape. The defect is that the cast's dimensions barely
move the outcome.

**The root cause is in the design, not in the ladder.** D-088's gate is:

```
arousal >= min(base * (0.5 + (boundary + conscience)/2), 92)
```

with the design note *"every act reachable for every seed"*. That sentence is the bug: a Â±50% multiplier on the base
means a reserved, low-libido wife and an uninhibited, high-libido wife have nearly the same reachable set, and an
arousal of 66 clears almost every base. Her dimensions change the *threshold* by a few points; they should change the
*ladder she can reach at all* and the *likelihood* of each act.

**What must change.**

1. **A hard band, not a soft multiplier.** Her `boundaryFirmness`, `conscience`, `libido` and `uninhibited` preset decide
   the **highest tier she can reach in this night** (e.g. a reserved/low-libido wife: 1–2; uninhibited/high-libido:
   1–8), not merely a threshold scaled by ±50%. The band is a night-level draw from her dimensions, journaled.
2. **Propensity per act reads the cast.** The weight of `act.manual.him` must rise with her libido and her arousal and
   fall with her boundary; the other man's assertiveness/experience must raise approach/pursuit weights; the husband's
   perceptiveness must raise the interruption risk. Today `om.proposition` has a two-sided formula but the acts
   themselves are flat.
3. **The ladder must not override her.** With a high band, an act at 3a can be the *first* act of a scene (no forced
   1x opener). With a low band, the 5x+ acts are never eligible even at arousal 100.
4. **The same preset may still differ night to night** (draws, the other man, the husband) — variation, not a script.

**Correction (2026-11-29, operator ruling):** the item is **willingness to cheat**, not a cap on the act. Stage A: will
she cross — a threshold on `boundaryFirmness`, `conscience`, `attachment` against temptation (his pursuit, her arousal,
alcohol, erosion, the husband's distance). A devoted wife has the **highest threshold** but **can decide to cheat and
have sex** — once crossed, the whole menu is open. Stage B: **arousal and situation** decide the act (high arousal +
private → the bold act; public → the facade; low → the build). Her signature is the **cost** (guilt, secrecy,
aftermath), not a limit. The "hard band / base + 1 ceiling" reading is withdrawn — see `MATRIX-SEX-SCENES.md` §7.1.
**Acceptance (the real test):** two seeds, same scenario and profile: an uninhibited + high-libido wife reaches an
erotic act (3a or higher) early and often; a reserved + low-libido wife does not get past the warm-up. Same cast,
different nights → different shapes, not the same ladder.



## D-136 — what it is, and why it is large (2026-11-29)

**The defect.** The engine's live state channel is the wife's. The dimension registry is role-agnostic and
`RoleBaseExtras` is keyed wife/husband/other, so the *base* layer is symmetric — but the content and the machinery
that write and read that state are not:

| measure | number |
|---|---|
| storylets reading `agent(wife)` / `agent(husband)` / `agent(other)` / `self` | 539 / 108 / 122 / 0 (of 633) |
| storylets writing `wife.arousal` / `other.arousal` | 446 / 62 |
| storylets writing any husband sex dimension | 2 |
| storylets writing `husband-stance` | 4 |

So the other man exists as a target of her state and almost never as a state of his own; the husband barely exists at
all. It shows on the page as the husband being inert — no arousal, no tension, no appetite — which is why his stance
and his reactions have to be re-derived from per-beat checks (D-090/D-124) instead of being carried.

**It is large, and it is four different jobs.** Keep D-136 as the umbrella and split it:

- **D-136a — state writes in the act/finish families (41 storylets).** Every `act.*` / `finish.*` writes her
  `intimacy-step`, her arousal, her wet; almost none write *his* arousal/tension/finish-readiness. This is the slice the
  acts need, and the one that makes the husband and the other man live through the scene. **Size: medium** (41 payloads,
  one effect group each).
- **D-136b — the husband/other arcs (`husband.*`, `om.*`, `wife.*` couples).** The husband's own families exist but are
  thin; his reactions are stances, not state. **Size: large** (authorial, ~30–40 storylets).
- **D-136c — the affect machinery.** Erosion drift → appetite → affect-in-words is her arousal/tension/thrill (part 5 of
  `D064-AFFECT-EROSION-HANDOFF.md` is titled *"HER STATE RIGHT NOW"*). Parity means the same machinery runs for every
  bound agent. **Size: medium** (code, one policy + per-agent feed).
- **D-136d — the CEL surface.** Any helper that reads or writes a state dimension with the wife hardcoded (`agent(wife)`
  in a pack-level check). **Size: small** — audit, then per-site edits.

**Sequence:** D-136a first (it is the acts), then D-136c (so the state actually erodes and feeds back), then D-136b,
then D-136d. D-137 (the prompt voice/attribution) is separate and smaller, and should land before any of this so the
new state is not printed in the wrong voice.

**First slice, precisely:** for the 29 `act.*` and 12 `finish.*`, add to each act's outcome the counterpart's effect —
`fact('intimacy-step', â€¦)` already exists for the pair; what is missing is `affect(arousal, tension)` for the bound
`husband`/`other` and, on `finish.*`, the counterpart's `finish`-readiness. That is one effect group per act, and it
makes the husband's state exist *before* any new storylet is written.

### D-136a — landed (2026-11-29): the man is a state channel in the acts and finishes

**What changed.** All 29 `act.*` and all 12 `finish.*` payloads now write the bound man's state, one effect group each:

| family | his arousal | his tension |
|---|---|---|
| `act.*` 1x | +3 to +5 | +4 |
| `act.*` 2x | +5 to +6 | +3 |
| `act.*` 3x–4x | +6 to +7 | +2–3 |
| `act.*` 5x–6x | +7 to +8 | +2 |
| `act.*` 7x–8x | +8 to +9 | +1 |
| `finish.*.him` | +4 | +2 |
| `finish.*.her` | +6 | +4 |

The act values are derived from the act's own effect on her (`add(agent(wife).affect.arousal, n)` halved, rounded, bounded
3–9), so the man's state tracks the act's depth instead of a second authored scale. Tension falls by family: he is most
charged before the act is explicit, and settles into it.

**His finish-readiness is now read.** The 8 finish payloads whose finisher is `other` carry FINISH-SYSTEM-DESIGN A.4's
readiness in the precondition:

```
agent(other).affect.arousal >= 45 + 0.35 * agent(other).sex.stamina
```

The 4 `finish.*.her` payloads deliberately do not: her climax is not gated on whether he is at the edge. The acts' new
arousal writes are what arm the gate — the predicate was designed in A.4 but had no writer and was never wired.

**One source, two surfaces.** The 12 `finish.*` files are generated, so the change is in `FinishStoryletConverter`
(`HisReadinessExpression`, `HisFinishArousal/Tension`, `HerFinishHisArousal/Tension`) and in the content. A parity test
(`TheFinishPack_IsTheConvertersOutput`) fails if a later `convert` would revert the payload.

**Evidence (unit/content, `D136HisStateTests` 5/5):** every act and finish writes both dimensions; exactly 8 his-finish
payloads read readiness and 4 her-finish payloads do not; the gate is false at readiness−1 and true at readiness for
stamina 20 and 100; the converter/pack parity holds. `FinishWillingGateTests` now pins his arousal in its fixture
(stamina 100 → 90 > 80) so her-willingness tests are not accidentally testing his readiness too. Pack `drama-core@1.6.28`,
hash `52421b5dâ€¦`.

**Not done, named:** `act.penetrative.pounding` carries an embedded `finish` effect but is an act, so it does not yet read
his readiness — a follow-up if the embedded finish should follow the same gate. D-137 (prompt voice/attribution) is still
open, so nothing renders the new state in his voice yet; D-136c (per-agent affect feed into selection) is what makes it
erode and feed back. D-136b/d remain after that. **Evidence level: unit/content only; no real night yet.**

---


## D-132 — rulings on the ladder test debt (2026-11-28)

**1. Default = B (quarantine); A where the assertion's subject still exists; C never.**

- **A (repoint)** — the behaviour exists in the act model: `RelocationTests` (the policy now lives on the acts as
  `relocation: private-if-needed` / `exclusivePair`), `ExclusivePairContractTests` (the acts carry the split),
  `LadderCrossingPropensityTests` where it measures the escalation family rather than a rung's own check, and any
  "escalation family membership" test.
- **B (quarantine)** — the subject existed only in the ladder data: `BetrayalGravityTests` (the authored per-rung
  weights are gone; the gravity sequence is D-051/D-128's subject now), and any test asserting rung numbering, rung
  weights or the retired chain.
- **C (delete)** — never. The record stays.

**Every quarantine is a debt entry, not a mute:** `[Fact(Skip = "D-132: retired-ladder fixture — <what it asserted>")]`
plus a D-132 line naming **the behaviour now uncovered** and whether a replacement test is owed. A quarantined class
may never be the reason a product regression passes unnoticed; the list is reviewed every pass and may only shrink.

**2. The union = the drama suite minus the recorded quarantine list, and it must be zero.** That list is the baseline;
it is defined by D-132 and by nothing else. Adding to it requires a D-132 entry with a reason — no silent skips.

**3. The night does not wait for the full debt pass.** Once the scoped union is zero and the quarantine list is
recorded, run the night: the gate is the night, and a fixture-only debt cannot validate or invalidate it. Read the
night's acceptance against the product (rungs strictly increase, no repeat/backwards, no act after a finish, one
`fling.first-time`) — not against the quarantined tests.


## Standing rules for anyone working this list

1. **Name the evidence level** for every claim: unit / orchestrator / real night / browser.
2. **One pack owner at a time.** Concurrent agents writing `content/drama` broke the tree once.
3. **Never call `fast` evidence of a working session.** It has never caught a wiring or lifecycle bug.
4. **A real night is the gate** for anything marked P0/P1 that is observed in play.
5. **Use the app's own path** for UI claims; an HTTP fetch of a Blazor page proves little.
6. Small changes: edit directly, build, run the targeted tests, publish — no agent, no full suite.


---



## D-134 — The place-description channel contradicts the authored setup and the session's established prose (asset-backed locations)

**P0 · content / projection / prompt · landed 2026-11-30 (operator ruling B; prose seam closed, in-session set dressing still open) · found by drama-code-analysis F-001a (prose session `9373e52d` s6; finding file `docs/drama-code-analysis/findings/F-001-unbridged-state-changes.md`)**

`DramaLocationsProjector` takes every asset-backed location's reader-facing description from the Asset Manager
node's `NarrativeDescription` (its doc comment: "asset-backed locations come from the Asset Manager"), and
nothing keeps that text consistent with the authored Drama ScenarioSetup's description for the same place or with
what a session's prose has established. Measured: the linked node "Secluded Garden — Hot Tub Overlook"
(`SceneAssets` `9ad981ccâ€¦`, legacy id `7c08e220`) fed every s6/s7 render prompt of session `9373e52d` "A walled
garden behind the house… wisteria-draped pergola… small fountain… bamboo… hot tub deck", while the authored
setup's own garden ("Gravel, a lit path, a trellis… bench under the tree… the smoke of the firepit") reached NO
prompt, and the session's established garden (patio, string bulbs, hedge, shed light — itself model-invented at
s2 because no prompt described the garden at all) said otherwise. The render obeyed the prompt; the reader saw
the garden teleport; the step passed verification (the verifier checks character placement only, Â§16.1 rule 5).

**Fix.** (1) Data: reconcile the linked asset descriptions with the authored setup through the guided editor
(P9 — never hand-edited; sessions pin the setup at creation, so fixes reach new sessions only). (2) A fail-fast
validation at session creation when authored and asset descriptions conflict for the same Drama place
(`DRAMA-CFG-002` naming both texts; no silent precedence — rule 1). (3) Operator decision (§25, spec silent in
§16.1/§12.3): whether a place's in-session established set dressing may be reconciled into the prompt's PLACE
text.

**Update 2026-11-30 — operator ruling B (this chat): the Asset Manager is the single author of a Drama place.** The
split authority the finding measured is dismantled forward-only:

- `DramaLocationsProjector` no longer reads the authored setup for any asset-backed place: the six affordances and
  the owner role are read from the asset row, each validated by the ONE shared affordance rule set
  (`PayloadSchemaValidator.ValidatePlaceAffordanceSet` — the same presence/vocabulary rules the pack validator
  runs, `DRAMA-CFG-002` naming the asset node). The `AuthoredLocation` lookup and the S2-19 authored-place gate are
  deleted: sub-rooms (descendants of a linked node) project exactly like directly linked places — author the place
  once in Location Studio; no scenario-list or pack change is needed.
- `SceneAssets` carries the seven new columns (`DramaSurfacesJson`, `DramaUndressLimit`, `DramaFacilitiesJson`,
  `DramaSound`, `DramaWalkIn`, `DramaOpportunity`, `DramaOwnerRole`); Location Studio's Drama card edits all of them
  (pickers for the bands and the owner, `CommittedTextInput` for the two lists, an "offers nothing" flag authoring
  the deliberate empty facilities list). Saved through `SetDramaLocationMetadataAsync` (seven new arguments across
  the service chain); persisted via the `DramaAdjacentJson`-precedent additive migration in `SceneAssetRepository`.
- The pack's `ScenarioSetup.locations[]` carries only drama-only places now (both shipped scenarios author none, so
  both payloads project `"locations": []`): `ScenarioConversionSpecs` lost the nine authored places per scenario,
  and `ScenarioSetupConverter.BuildLocations` keeps the six-affordance guard only for the remaining drama-only
  entries. The arena→place checks (V-013 in `CatalogValidator`, the same check inside `BuildActivities`, and
  `BuildPresence`'s place membership) moved to the projection, the only code that sees the asset tree
  (`DRAMA-CFG-002` naming the activity and the place; the cast-role halves stay pack-level).
- Data migration (one-time, idempotent: `dotnet run --project DreamGenClone.DbQuery -- drama-location-affordances`):
  copied the affordances + owner role from the ACTIVE ScenarioSetup payloads onto the 18 linked asset rows by Drama
  id; the 15 un-authored sub-rooms (the three bunkies, the twelve Campground descendants) inherited their nearest
  complete ancestor's row — a documented one-time data rule, editable in Location Studio; the projection itself
  never defaults. Verified by re-run (18 skipped, 0 changed) and by inspection (all 12 Party rows carry values, the
  bunkies inheriting `none`/`full`/`[lock]`/`muffled`/`long`). Pre-write backup:
  `artifacts/tmp/db-backup-affordances-20261201-021523.db`.
- Pack: regenerated from the current converters, and the manifest rebuilt over the full directory — the pack is the
  union of converter output and the 55 authored entries (ActSituation, the act chain, the engine fact types) the
  converters never emit, and the 1.8.1 manifest had been hand-maintained. New permanent harness command
  `pack-manifest --dir --version` rebuilds `pack.json` from the entry files (reads and validates every entry, the
  converter's own count/hash recipe); documented in `tools/drama-conversion/README.md`. Pack `drama-core@1.9.0`.
- Evidence: `DramaLocationsProjectorTests` 9/9 (asset-sourced affordances, sub-room projection without setup
  authoring, named failures for a missing surface and for an activity naming an unknown place, drama-only retention,
  privacy derivation, owner from the asset row); `ScenarioSetupConverterTests` (empty locations asserted),
  `ConvertCommandTests`, `CatalogValidatorTests`, `PayloadSchemaValidatorTests`,
  `B168LocationNodePersistenceTests` (affordance round-trip survives an ordinary upsert) green; the solution builds
  0 errors. The one remaining unvalued Drama-included row (`Trailer Park`, asset `0658bfbeâ€¦`, no Drama id) is linked
  by no scenario and is inert.

**Not closed by this landing:** (1) the content-test migration — every real-pack test that reads a runnable setup
must run the projection the app runs (`DramaPartyAssets` in the test project carries both scenarios' linked asset
trees and the projector call; ~35 `Content`/`Awareness` test files still read the pack setup directly or create
snapshot-less sessions — ~40 failures in the 2026-11-30 run are this shape, mixed in the same suite with the D-146
session's in-flight finish-model migration); **2026-12-01: one of them is migrated** —
`ProfileDrivenDivergenceTests` now links the Party tree, stores the projected setup snapshot and passes
`resolvedSetupJson`, and its four tests are green in the class (its two existing tests were red with
`DRAMA-CFG-002 … the prologue opens at 'hallway' … declares no such location` before). The rest still read the pack
setup directly; (2) original fix part (3) — whether in-session established set dressing
may be reconciled into PLACE text — remains an open operator decision; (3) the prose half is closed by REMOVAL (the
authored setup prose is gone from the pack), so each asset's `NarrativeDescription` is now a place's only prose — if
the operator wants the garden's authored prose ("Gravel, a lit path, a trellisâ€¦") instead of the asset's ("walled
garden… pergola… hot tub deck"), that is a Location Studio data edit, not code.

**Acceptance.** A new the-party session renders the garden its setup describes; a conflicting asset description
fails session creation with a named diagnostic; replay and pinned sessions unaffected.

**Related:** D-082 (whose room it is), B-179/B-188, D-006 (the time analogue of the same
"engine-recorded vs page-established" seam).



## D-132 triage report (2026-11-29) — one test bug, three D-115 fixtures, one open

**1. `DesireAcceptanceTests` — traced, TEST BUG, fixed (6/6).** The formula reads `location(wife).privacy`; the fixture varied
`dyad(wife,other).concealment` (which the formula never reads) AND never placed the wife, so `location(wife).privacy` resolved to
`0` in every arm and both exposure arms came out identical (`0.68975`). No formula change: the fixture now places the cast in
`LivingRoom` and varies the place's privacy (`90` vs `5`), and the audit-cast proof's "well hidden" premise is expressed the same way.
A temporary probe (`view.LocationPrivacy(wife) == 5`) confirmed the input does reach the evaluator before the fixture was changed.

**2. The four theme classes are NOT ladder debt - three are the D-115 sightline.** Their fixtures keep the cast in one room and
expect a DISPLAY act (`display.kneel`) to own the beat; under D-115 a display is legal only where the husband cannot see it, so the
display is correctly ineligible and the ordinary beat wins (`Expected: "display.kneel" / Actual: "wife.socialize"`).

- `ThemeLifeTests` — **A, fixed 4/4**: the fixture now hides the wife (`concealed`), no assertion changed.
- `ThemeLivenessTests` + `ThemeSecondaryActsTests` — **A, fixed 12/12**: same fixture fix.
- `ThemeDudReleaseOrchestratorTests` — **OPEN**: an orchestrator night-reproduction test ("the test night did not reproduce the
  session's last act (max 3)"); it plays 26 real beats and expects the theme to act by step 7. Subject exists, cause not yet
  identified - it needs its own trace (it is the heaviest test in the set).

**So of the 25 reds:** 13 are now green (2 Desire + 4 Life + 3 Liveness + 4 Secondary), 1 theme class remains open, and ~11 belong to
`AgendaPropensityDerivationTests`, `BeatChangesTheWorldTests`, `ConcealmentContentTests`, `ConsequenceWiringTests`,
`FinishWillingGateTests`, `ObservabilityCatalogueTests`, `DramaEditorChecklistTests` - none of which is ladder content by name, so the
D-115/act-change pattern is a likely common cause there too and they should be triaged the same way, not quarantined.
| D-136 | Role-state asymmetry, content half: the engine's live state channel is the wife's (`agent(wife)` 539 storylets / `husband` 108 / `other` 122; `wife.arousal` written by 446 vs `other.arousal` 62; husband sex-writes 2). Husband/other need write parity in the act/ladder families | content / state | **P0** | **in progress** — D-136a landed 2026-11-29, verified 2026-12-01 (probe 113/58/18, ≈2:1); **C5 slice landed 2026-12-01**: his `om.*` interests read his dims, the origin dyad seeds are read, `om.brag` reads his discretion — **B3 green**, divergence 8/8 no skips; **C6 verified 2026-12-01**: affect parity by construction (`AffectParityTests` 3/3 — every Agent drift rule is `agent(self)`, the prompt state is per-agent, every intention reads the initiator), the audit reports 57 storylets with no intention and 1/69 non-wife checks reading `agent(wife)`; **D-136b's authoring (his arcs + the 57 intentions) is the open slice** |
| D-137 | `AffectMood` renders every agent's state in a feminine voice under a "HER STATE RIGHT NOW" heading (s8: Ken told as "she is cold to it"; s6: Dean as "she is warm"). Needs role-voiced/neutral sentences, per-agent attribution and a neutral heading | rendering | **P0** | **landed 2026-12-01** - each line is now `"Name: â€¦"` in the voice the role declares (husband/other men masculine, wife feminine, background pronoun-free), under the neutral heading `STATE RIGHT NOW`; the role->sex mapping is one truth in `DramaRoles.SexOf` (the verification surface reads it too). Evidence: `D137MoodVoiceTests` 7/7 (incl. a real step's scene prompt), `AffectMoodTests` + `DramaScenePromptBuilderTests` 28/28 in the set, prompt/step regression 33 passed (the 13 `PrologueTests` reds are the D-134 location shape); **night unproven** - the prose effect still needs a night |

**Preset correction (2026-11-29, verified):** in `65f7ef4d` the seeded husband preset is **`husband.oblivious`**
(perceptiveness 5.8, attentiveness 17.6) — not `husband.observer`. Any stance/awareness analysis must state the
session's *seeded* preset; the oblivious blindness in that night is preset-consistent, and the b8141d12 flip is the
stance issue (D-090/D-124), not a preset mismatch.


## D-132 clearing pass 3 (2026-11-29) — scoped union 2 red / 2218, both named

**Result:** `Failed 2, Passed 2138, Skipped 78, Total 2218` (11m04s). Down from 89 failures at the baseline.

**Fixed in this pass (each with its evidence):**

- **`ConsequenceWiringTests`** - `271 -> 265` storylet entries. 265 is exactly the file count under
  `content/drama/Storylet` (32 ladder rungs retired, 31 acts added); the constant predated the retirement. The husband family bar
  moved `6/8 -> 7/9` because D-117 added `husband.interrupt-unaware`.
- **`AgendaPropensityDerivationTests`** - `32 -> 33` entries (+`husband.interrupt-unaware`), and the beat is now EXCLUDED from the
  derived-propensity loop with a comment: it is UNCONDITIONAL by design (he registers nothing), so any check on it would have to
  admit the noticing its contract forbids.
- **`BeatChangesTheWorldTests`** - two separate faults. The `Pack_GatherOutranksTheAgendaBeats` failure was REAL: the interest I had
  raised to get D-117 seen in a night (cap 60) outranked `world.gather` (interest 10) in a cold room, so the cast would never be drawn
  together. Lowered to `clamp(3 + 4*(...)+1*(...), 0, 8)`. The other test PINS `ladder.1a` (retired): repointing to `act.gaze` fails
  the fixture's preconditions, so it is quarantined with that reason (the playability proof needs a current-act rewrite).
- **`ObservabilityCatalogueTests`** (`149`, `56`) and **`DramaEditorChecklistTests`** (descriptor gained `mechanics.*`, `stopPoint`,
  `disabled`) - counts and descriptor fields updated with reasons.

**TWO REDS REMAIN, both open with a named cause:**

1. **`PurposeBuiltEditorWiringTests.EveryLayout_CoversEveryDescriptorPropertyExactlyOnce`** - the purpose-built editor layout does not
   cover the new payload properties (`mechanics.*`, `stopPoint`, and the tendency bundle's `disabled`). I tried adding them to the
   existing cards and the layout's own `claimed vs actual` count then failed (`Expected 5, Actual 4`), so the edit was REVERTED. This
   needs a proper editor pass - a new card per payload addition - not a guess at the card metadata.
2. **`ThemeDudReleaseOrchestratorTests.LiveThemeWithOneActThenNoActs_...`** - "the test night did not reproduce the session's last act
   (max 3)": the 26-beat scripted night now produces the theme's first act only at step 3. The mechanism assertions are untouched; the
   open question is whether the theme's second act is now ineligible (a product change, e.g. the D-115 sightline) or the draws moved.
   Untraced.

**So the scoped union is not yet zero.** The re-wire of change 5 and the night still wait, per the rule. The two remaining reds are
recorded here with their causes rather than quarantined, because neither is proven to be fixture-only.


## D-150 — a second other man cannot be cast: a principal must be a legacy scenario character (E1's blocker, found 2026-12-01)

**P0 · genesis / content · open · found while attempting E1 (the second other man, ruled O-CD-7)**

E1 needs the Party to cast **two other men**. Every way of doing it in content fails at one of two validation points,
both by design:

1. **The conversion spec (`ScenarioConversionSpecs.Party`).** A cast member with `Principal: true` must match a
   `<c>ScenarioCharacter</c>` row of the legacy scenario: `ScenarioSetupConverter.BuildCast` refuses
   `DRAMA-CFG-002: scenario 'a3f6e87dâ€¦' has no character 'guest-2' for principal cast member 'char.marcus'`. Marcus was a
   *background* guest, so he has no scenario-character row.
2. **The runtime.** Even a pack-authored definition (a `char.marcus` entry) is refused at session creation:
   `GEN-011: the setup binds an agent that is not a character of this scenario` (`DramaSessionCreation.LoadCastControls`
   requires every setup cast agent to be listed in the `Scenario` entry's characters). The `Scenario` entry's characters
   are converter-emitted from the legacy row too.

**Two implementation options (operator decision, not an agent's):**

- **(a) Data migration (P9-faithful, recommended).** Add a `ScenarioCharacter` row for Marcus to the legacy
  `Scenarios.Characters` JSON in the source DB (the dev DB), with a deterministic id, name, role and its per-scenario
  character entry; then the existing converters emit him as a scenario character and the spec's cast entry and the two
  new pairs can reference him normally. Cost: a one-time data edit to the legacy source, and every environment's DB needs
  the same row; the generator's legacy data is then no longer purely "as received".
- **(b) Extend the contract to pack-authored principals.** Let `Scenario.Characters` (and `BuildCast`/`LoadCastControls`)
  accept a principal that has no legacy row, declared in the spec with its authored name and role. Cost: a rule change in
  two validation layers (converter + runtime), and the `Scenario` entry's characters list must carry pack-authored entries
  — a broader shape change than one migration, touching GEN-011's invariant.

**What was tried and reverted:** the full E1 content edit (Marcus as a principal other, `char.marcus`, two extra pairs,
the proposal entries and the test pins) was implemented, measured, and **reverted cleanly** — the pack is back to
`drama-core@1.9.4` (hash `e914887aâ€¦`), the genesis measurement is green again (23 passed / 12 pre-existing skips), and no
half-cast scenario is left in the tree. Nothing of E1 remains except this finding.

**Related:** O-CD-7 (the ruling that enables E1), B5 (the second-man check), the Party setup
(`a3f6e87d-a6b0-4161-9888-efec7db35039`).

### D-146 test migration — landed (2026-12-01)

The old per-act finish tests were the last red family D-146 left behind. `FinishWillingGateTests` is migrated to the
TWO RENDERERS (D-146's model) and green **3/3**:

- `TheHimRenderer_IsEligible_UntilARefusalIsCommittedInThisScene` — the scene-scoped refusal gate (decision 24), now
  against `finish.him`'s real precondition;
- `TheHimRenderer_NeedsThePairInOneRoom` — replaces the deleted "the finish belongs to this act" with D-146's actual
  rule: the renderers require `together(wife, other)`, so a separation closes the gate and a reunion re-opens it;
- `TheFinishRenderer_RequiresTheActToBeUnobservable` — the cover/uncover gate, unchanged in intent.

The comply twin (`finish.*.comply`) no longer exists, so its test was deleted rather than faked. The recovery window is
the engine's own gate (asserted elsewhere). The remaining `finish.*.<who>` strings in tests are the `finish` FACT's
`act`/`place` arguments, not storylet ids — the migration is complete.

### The `HusbandApproachTests` 5 reds — cause named (2026-12-01), fixture migration still owed

The five reds are a **fixture gap created by the Asset Manager ruling**, not a content defect. The test seeds the real
pack and calls `DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario)` directly, so its Party setup is the pack's —
and since the Asset Manager is the single author of a place, the pack's setup authors `locations: []`. The prologue
builder then refuses by name:

```
DRAMA-CFG-002: Prologue: field 'locations': the prologue opens at 'hallway' (where 'Becky' starts) and the setup
declares no such location.
```

The live app is unaffected: it projects the nine asset-backed places into the setup at session creation. The migration is
in the fixture, and it has two acceptable shapes: (a) seed a Party `ScenarioSetup` copy with the nine places populated for
these tests (the same trick `SeedStoryletAsync` uses for storylets), or (b) build the service and create the session
through the path that applies a projector that injects them. **Do not author the places back into the pack** — that is the
Asset Manager duplication the ruling removed.



## D-155 -- the close's reconciliation re-judges the step's checks and journals a spurious `unconfirmedWithheld` (session 882f9755, step 6, 2026-12-01)

**P1 - observability / journal truth - open (diagnosed; state correct, the record lies)**

**Observed.** Step 6's committed row carries the deviation *"unconfirmedWithheld: the plan decided 'beat=lands' ... the
planned branch's effects and outcome-gated milestones were WITHHELD (not applied)"* - and the same row carries
`withheldOutcomes: []` and the branch's own effects (f6:10 `asked`, Engine/Private, plus the belief row sourced from it).
The journal contradicts itself: the branch WAS applied.

**Cause.** With `closeExtraction: true` the close is mined into its own gate, and its reconciliation runs
`FactReconciler.Reconcile` AGAINST THE SAME PLAN over close-only facts (here: one `backed-off`). That pass cannot
re-confirm the plan's checks, so its unconfirmed loop journals `unconfirmedWithheld` for `beat`; the orchestrator's merge
(`gateState.Reconciliation = stepReconciliation with { Accepted = ..., Deviations = ... }`) appends the close's
DEVIATIONS but deliberately not its unconfirmed keys. The step's own pass HAD confirmed the check (extraction fact `asked`
with `plannedCheckId='beat'`, adjudicated true: *"Dean directly asks Becky to come upstairs with him in the passage."*),
so the withheld set was empty and the effects committed - but the merged journal now claims they were withheld. Every
close-bearing beat that lands a check journals one spurious `unconfirmedWithheld`, and the D-026 tally and the Director
panel read the label.

**Next action (operator decision, not yet taken):** one of - pass the step's confirmed-check set into the close's
reconcile; filter `unconfirmedWithheld` out of the close's mergeable deviations; or run the close's reconcile with an
empty checks view (the close owes facts, not outcome confirmations). Scripted orchestrator proof: a landed beat with
`closeExtraction` on must journal ZERO `unconfirmedWithheld` for a check its own pass confirmed.




## D-153 — the setup bound Sam by an id the scenario no longer has (GEN-011 after the pack setup was restored, 2026-12-01)

**P0 · data / genesis · repaired in the dev DB (the structural mismatch is open)**

**Observed.** After the run at 00:41Z the active `ScenarioSetup` for the Party was **v13**, origin `ContentPack`,
`CreatedBy='g1-night-fix'`, payload identical to the pack's (`hash 4d036f1aâ€¦`). Session creation / the genesis step then
failed with `GEN-011: Kind='ScenarioSetup', Field='cast', AgentId='28d673b0-â€¦': the setup binds an agent that is not a
character of this scenario` — correctly: the scenario's `Characters` now carry Sam as
`20655e1e-d6d4-4c9e-82bb-4186d6ca6a83` (the operator's scenario payload was updated at 00:04Z), while the pack's setup
still names the legacy `28d673b0-88ce-4932-a99e-65c5b4957412`.

**Cause.** The id that identifies Sam exists in two places that must agree: the scenario row (`Scenarios.PayloadJson`
→ `Characters[].Id`) and every setup that casts him (`cast`, `pairs`, `startPresence`). A one-off restore of the pack's
setup (`g1-night-fix`) copied the pack payload verbatim, so it re-introduced the legacy id that the scenario no longer
has. The runtime check is the fail-fast one and is behaving as designed (`GEN-011`, `LoadCastControls`); the loader even
tells the operator to open the Drama card, which cannot fix an id mismatch by itself.

**Repaired (dev DB).** Setup **v14** (Operator, Active) = v13 with every Sam reference re-pointed to the scenario's
current Sam id (cast, both pairs, start presence); v13 retired. Verified: every non-background cast agent is a scenario
character, every pair/couple/presence names a cast member, no `28d673b0` remains. Pre-repair payload:
`artifacts/analysis/D153-party-setup-v13-before.json`.

**Open (operator decision): the pack and this scenario disagree about Sam's identity.** `ScenarioConversionSpecs.Party`
and the generated pack setup still cast `28d673b0`; this DB's scenario has `20655e1e`. Consequences today: `convert`
fails (`CharacterDefinitionConverter` refuses `char.sam` as a principal with no matching scenario character), and any
future pack-seed/revert of the setup will reintroduce GEN-011. The two ways out:
(a) point the spec + pack at `20655e1e` (an E1 content edit; the Sam-agent fixtures across ~35 test files also hardcode
the legacy id), or (b) move the scenario's Sam back to `28d673b0` (one JSON edit in `Scenarios.PayloadJson`, and every
existing reference lines up again). Not decided here — it changes which identity is canonical.

**Also relevant:** session `882f9755` pins pack `1.9.8` (created 00:25Z), so it still carries the pre-D-152
`group.husband-joins`; retrying its step 4 needs a re-pin or a new session.



## D-156 — the retired ladder family is back in the pack, and a new session plays it (session `b08d5e8d`, step 14, 2026-12-01)

**P0 · content / conversion · open (the retirement was real; the resurrection is a convert-run side effect nothing guards)**

**The retirement was intended.** `ladder.*` is the 32-rung storylet family the acts replaced; the repo records it as retired,
not deprecated:

- D-089 (2026-11-27, this file, "the ladder above 1x retired, then all of it"): *"Retired: all 32 `ladder.*` rungs, in two
  steps - first `2x`-`8x` (25), then the `1x` warm-up (7), because the acts cover every code and the two families were
  competing for the same escalation share."* The rungs and their three test classes were parked in
  `artifacts/analysis/parked/ladder-retired/`.
- D-088 (2026-11-27, `:6259`): *"all 18 acts carry the `ladder` tag - they ARE the ladder now."*
- D-132 (`:6769`, `:6782`): the fixtures moved to `Tests/Fixtures/retired-storylets` because *"`content/drama/Storylet/ladder.*.md`
  â€¦ the D-089 retirement deleted"*.
- `D123-ACTS-HANDOFF.md:18`: *"The field exists only on the retired `ladder.*` rungs."*
- No later note in this ledger, the holistic page, or the program's RULING LOG reverses it. The 2026-11-29 operator
  clarification *"THE LADDER IS A GUIDE, NOT A SCRIPT"* (`:7459`) is about `LadderPolicy` (code ordering for **acts**); it
  does not restore the storylet family. The code ladder (`ActRungs`, `LadderPolicy`, `LadderGate`) is alive by design and is
  **not** what is wrong here.

**Observed (live session `b08d5e8d-7081-4b8c-a9b0-e563a919c5ce`, created 2026-12-02T01:36:36Z, pack `1.9.10`).** The draw
records a rung from the retired family twice:

| step | storylet | rung | facts written |
|---|---|---|---|
| 4 | `ladder.1a` | 1 | `intimacy-step 1a` (Engine), `act-in-progress 1a` (Engine) |
| 9 | `act.grind.clothed` | 1 | `intimacy-step 1g` (Engine), `act-closed 1a`, `act-in-progress 1g` |
| 14 | **`ladder.2a`** | 2 | `intimacy-step 2a` (Engine), `act-in-progress 2a`, `act-closed 2a` |
| 16 | `act.gaze` | 1 | `intimacy-step 1a` (Engine), `act-in-progress 1a` |

Step 14 is committed (`DramaSteps.Status='Committed'`) with `VerificationJson` attempts 1-3 all `pass=false`
(`ladderRungOutrun: the prose landed rung '4a'… '3a'… '3a' on a beat whose own rung is '2a'`) and yet wrote `intimacy-step 2a`
— the D-122 change 4 gap noted at `:7692` (a rung lands without an earned one) is visible on a retired beat.

**Cause: the pack is regenerating the retired family, exactly as it did the retired twelve.** `ConvertRunner.RunAsync` still
calls `LadderConverter.ConvertAsync` (`DreamGenClone.SessionHarness/Convert/ConvertRunner.cs:305`), and `LadderConverter`
writes `"ladder." + beat.BeatCode` (`DreamGenClone.Infrastructure/RolePlay/Drama/Migration/LadderConverter.cs:805`). Only the
**finish** family got the guard that prevents this: D-146 commented out `FinishStoryletConverter.Convert()`
(`ConvertRunner.cs:329-332`) after *"the converter was regenerating the retired twelve"* (`:7621`). The ladder call was never
commented out. The chain of record:

1. 2026-11-27 — D-089 deletes the 32 rungs from `content/drama/Storylet/`.
2. 2026-11-29 11:25 local — commit `4d93a5be` ("Checkpoint") commits the 32 deletions.
3. 2026-11-30 ~22:57 — a `convert` run rewrites 232 converter-owned storylet files (mtime), including all 32 `ladder.*`
   (every one is converter output: `## Source - legacy: ClimaxBeatEntries#â€¦`).
4. 2026-12-01 00:04 — commit `671450d3` ("checkpoint") commits the 32 re-additions (`git log --diff-filter=A/D`).
5. 2026-12-01T02:57:30Z — `drama-seed` applies pack `1.9.0` and inserts all 32 as **new Active `Version=1`** rows
   (`CreatedBy='seeder:1.9.0'`); `DramaContentPackState` latest apply is `1.9.10` at 2026-12-02T01:34:53Z.
6. 2026-12-02T01:36:36Z — session `b08d5e8d` is created and pins `ladder.1a`/`ladder.2a` at version 1
   (`DramaSessions.PinnedCatalogJson`), so it can and does draw them.
7. The catalog now holds 32 Active `ladder.*` rows beside 30 `act.*`; the pack manifest is `drama-core@1.9.10`, 707 entries.

**Consequence beyond "retired content is back".** The two families collide again on the same codes: `ladder.1a` and `act.gaze`
both write `1a`; `ladder.2a` and `act.bare-skin` both write `2a`. Because `ActRungs.CodeOf` derives the code from the
`intimacy-step` effect and `LadderGate` gates **any** storylet that writes one (`:7570`), a rung is treated as an act: it opens
and closes `act-in-progress` records (step 4, step 14) and competes with the acts for the escalation draw — the exact
"two families competing for the same escalation share" D-089 retired.

**Next action (operator decision — content deletion + a reseed, so not taken here).** The durable fix is the D-146 pattern:
(1) remove `entries.AddRange(await LadderConverter.ConvertAsync(...))` from `ConvertRunner`, leaving the converter in the tree
for the record; (2) delete `content/drama/Storylet/ladder.*.md` (32 files) and re-run `pack-manifest` to bump the pack version;
(3) reseed and confirm the 32 catalog rows are Retired/pruned; (4) acceptance = a new session's draw table contains no
`ladder.*` and the acts alone cover the codes. Alternative (weaker) if the rungs are wanted back as reference content: keep
the files but stop seeding them — rejected by D-089's own reason unless the operator reverses that retirement.

### D-156 — the rungs are NOT equivalent to the acts (session `b08d5e8d` step 14, 2026-12-01)

The collision is not cosmetic: the retired rung carries content the acts deliberately do not, and the difference decided the
beat. `ladder.2a` (`content/drama/Storylet/ladder.2a.md`) declares **`relocation: private-if-needed`** and a fifth must-include:

> *"She tells herself it is not really cheating: whatever they just did, they did not have sex, and she holds on to thatâ€¦
> the line she says they did not cross."*

`act.bare-skin` (the act with the same code `2a`) has **no relocation** and its must-includes are only "hands on bare skin",
"willing participant", "one act per beat". So when the draw picked the rung:

- the plan authored the relocation clause the act never would: *"Becky leaves where this beat started and goes to Bunkie One
  during it: show the leaving, the walk and the moment of arriving there, not a cut to a new place"* — moving her out of the
  living-room where she had just rejoined Ken and Graham (`brief.return-composed`, step 13);
- the contract **ordered the writer to assert a history the journal contradicts** — she had intercourse 39 engine-minutes
  earlier (step 10 prose; `finish` + `climax-event` facts at clock 138), and the prose then produced *"We didn't— this isn't—
  â€¦ We're not doing that"*.

That line was extracted as `boundary-asserted` (Prose), which by the 2026-11-29 ruling closes the encounter in the same step
(`SceneBoundary.CloseReason`, `Journal/SceneBoundary.cs:613-624`) — so the rung opened scene 2 and its own required
rationalisation closed it. See D-157/D-158 for the two engine defects this exposes. **This is why the removal is P0, not
cleanup:** keeping the rungs re-arms first-time content against a post-first-time session.

**FIXED (2026-12-01, operator "DO IT").** The D-146 pattern applied:

1. `ConvertRunner` no longer calls `LadderConverter` — the call is commented at `ConvertRunner.cs:309` with the D-089/D-156
   reason; the converter stays in the tree for the record, as `FinishStoryletConverter` does. `ConvertRunner.PackVersion`
   bumped `1.9.4 → 1.9.11`.
2. All 32 `content/drama/Storylet/ladder.*.md` deleted (Storylet files 289 → 257).
3. `pack-manifest --dir content/drama --version 1.9.11` → 675 entries, hash
   `d2da43777403c7df7aacca6e9ccdd4e3ea87d3a0594c747090eeea5320719b29`.
4. `drama-seed` → `inserted=0 upgraded=0 skippedOperatorEdited=1 unchanged=674 pruned=32`, pack `drama-core@1.9.11`;
   `SELECT count(*) FROM DramaCatalogEntries WHERE EntryId LIKE 'ladder.%'` = **0**.
5. **Acceptance night** (`artifacts/analysis/night-d156-acceptance`, seed 51, 12-beat cap): session
   `f596effb-01c4-4e19-bafd-4c8e0758a5f2` — 13 steps, **0** `ladder.` references in the pinned catalog, the plans, the
   eligibility lists, the draws and the intentions; the escalation beats came from `act.kiss`, `act.grind.clothed`,
   `act.neck`, `act.undress`. (The acceptance script's two red items — "ends by itself" and "last beat is a Closing" — are
   the 12-beat cap, not pack health.)

**Consequences to tell the operator:** a session that pinned a rung (like `b08d5e8d`) has lost that entry and must be
re-created or re-pinned; the next pack regeneration cannot re-add the rungs unless someone un-comments the converter call.
**Test debt paid:** `ConsequenceWiringTests` storylet-count constant 265 → 257 (the 2026-11-30 regeneration had also moved
it; the delta is explained in the test, not silently bumped). The remaining content-test reds are the pre-existing
GEN-011/GEN-009 (D-153) and `DRAMA-CFG-002` prologue (D-134 projection) families, not this change.



## D-157 — the brief's "is a scene open?" test is the LAST scene's number, so a scene's first beat is framed wrong in both directions (session `b08d5e8d` steps 4/14/16, 2026-12-01)

**P0 · code / scene frame · open · the writer is ordered to continue an encounter that does not exist (or told none exists when the beat opens one)**

**Measured, same session, three scene-opening beats:**

| step | the journal did | plan `brief.sceneNumber` | the prompt said |
|---|---|---|---|
| 4 | opened **scene 1** (`ladder.1a`) | 0, beat 1 | *"This beat opens nothing between them yet: no private moment is open…"* — no "Possible here", no continuation clause |
| 14 | opened **scene 2** (`ladder.2a`) | 1, beat 1 | *"The scene: number 1, beat 1 of up to 8 â€¦ 8 beats left of this encounter"* + *"This encounter is already open: this beat is the next part of the same act, not a cut back to the party and not a restart of the moment. Continue from what just happened; do not skip time forward."* + the full "Possible here / Undress limit / Cover" block |
| 16 | opened **scene 3** (`act.gaze`) | 2, beat 1 | *"number 2, beat 1 of up to 8 … already open … not a restart of the moment…"* |

Counted at the render-call level: `ContractBuilder.ContinueEncounterClause` is in **0 of 3** step-4 calls, **9 of 9** step-14
calls and **3 of 3** step-16 calls (`DramaLlmCalls.RequestJson`).

**Cause.** `SceneBoundary.PairState` returns `SceneNumber = totalOpens` even when the pair's scene is **closed**
(`Journal/SceneBoundary.cs:146-195`: `openScene = totalOpens`, `IsOpen = opens > closes`). The brief then reads
`SceneNumber > 0` as *"the pair are already in an encounter"* (`Director/SceneBrief.cs:223-248`, and the D-015 guard at
`:294-310`), and `ContractBuilder` adds its enforceable continuation clause on the same test (`Director/ContractBuilder.cs:494-501`).
The correct signal already exists — `SceneFrame.HasOpenScene` (`Director/SceneBrief.cs:18-28`, passed from `pair.IsOpen` by
`DramaStepOrchestrator.cs:2795`) — but it is not consulted at any of those sites, and `SceneBrief` does not carry it. So:

- **before any scene** (number 0): the D-015 "no encounter frame" sentence prints on the beat that is about to open one — the
  writer is told no private moment is open, on the opening act;
- **after any scene** (number > 0, closed): the full encounter frame prints on the beat that opens the next one, and the
  contract *orders* the writer to continue an encounter that does not exist. At step 14 the previous beat was a card game
  (scene 1 had closed at step 11); the prompt's only history was step 13's card-table prose, and it forbade cutting back to
  the party.

The printed number is also the last one, not the one the beat opens (step 14 printed 1, committed 2; step 16 printed 2,
committed 3).

**Consequence at step 14.** "Continue the encounter already openâ€¦ not a restart of the moment" + the retired rung's contract
(D-156) is what produced the incoherent beat: a fresh walk to a cabin and an undressing immediately after she rejoined Ken at
the table, with no memory of the intercourse 39 engine-minutes earlier.

**Fix (code, no operator decision).** Carry `HasOpenScene` into `SceneBrief` and key on it: the scene/budget line, the
"Possible here / Undress limit / Cover / Odds" blocks, the "already open" paragraph and `ContinueEncounterClause`. Three
states, not two: **open** (mid-scene), **opening** (this beat opens one — print its number as `totalOpens + 1` and drop the
"already open" wording), **none** (ordinary beat, D-015 sentence). Tests: a scene-1 opening carries no D-015 sentence and no
continuation clause; a scene-N (N>1) opening carries no continuation clause and prints N; a mid-scene beat carries both; the
printed number equals the committed `scene-open` number. Acceptance: a new session's first beat of each scene has no
"already open" instruction.

**FIXED (2026-12-01).** `SceneFrame.HasOpenScene` is now the one truth and the brief carries it:

- `SceneBrief` gained `SceneOpen` / `SceneOpens` / `AftermathNote` (`Director/SceneBrief.cs`); `SceneBriefBuilder` sets them
  from the frame (`frame.HasOpenScene`, `frame.OpensScene`, the new `AftermathNote(frame)`), and `SceneFrame` carries
  `OpensScene` + `ClockMinute`. The render has the three states: open → "number N, beat B" + the "already open" paragraph;
  opening → "number {last+1}, beat 1" + *"This beat opens the encounter: … not a continuation of the last one"*; none → the
  D-015 sentence and no encounter half. The printed number is now the scene the beat will open (session `b08d5e8d` printed 1
  for the scene the journal stamped 2).
- `ContractBuilder` adds `ContinueEncounterClause` only on `Brief.SceneOpen` (was `SceneNumber > 0`).
- `DramaStepOrchestrator` computes `OpensScene = !pair.IsOpen && OpensEncounter(storylet)` (a finish, or any beat whose
  effects write an `intimacy-step` — the selector's own test) and passes `clockStart` for the aftermath note.
- Tests: `SceneFrameContentTests.TheSceneFrame_ReadsOpenOpeningAndNone_FromTheOpenFlagNotTheSceneNumber` (three states, and
  the `ContinueEncounterClause` on the closed/opening briefs is gone); the brief-builder fixture now derives
  `HasOpenScene` from its `sceneNumber` (351/351 Director+Prompts). **Night unproven:** the acceptance is a new session whose
  first beat of each scene prints a new number and carries no "already open" instruction.



## D-160 — the grind family's four content defects, corrected and guarded (2026-12-02; pack `drama-core@1.9.23`)

All four were found by the operator reading the family after the staging work. Each correction has a guard in
`ActFamilyHygieneTests`, so the defect cannot reappear silently.

**1. `act.grind.her` was not a grind.** Its must-include was *"His hand or his thigh worked against her until she
comes"*, code `4c` was classified **manual** by `FinishMoveSelector`, and it committed `finish:manual` (session
`20175167` step 21) — a second fingering act two rungs after `act.manual.her` (3b). The retired ladder's own table
settles what `4c` is: `4a` a handjob, `4b` fingering, `4c` **grinding naked**, `4d` two hands at once
(`LadderConverter`). **Fixed:** the act is re-authored at `4c` as she grinds herself on his cock until she comes, bare,
not inside her (betrayal 35→30, "grinding herself on his cock"), and `4c` is reclassified as **grinding** in
`ActFamilyOf`/`CodesOfFamily`, so the grinding finishes are the ones that can end it. **Guard:**
`EveryActNamedForAFamily_IsCodedInThatFamily` (80 named act rows) and the `FinishMoveSelectorTests` pin.

**2. The 4x band was one act.** `4a`/`4b`/`4d` have no storylet (D-139's holes). They are **declared**, not filled:
their retired-ladder content (handjob / fingering / two hands at once) was authored one band earlier as `3a`/`3b`/`3c`
when the acts replaced the ladder, so filling them today would recreate exactly the duplicate defect #1 removed.
`ActRungs.NoActCodes` names them with that reason, `LadderPolicy` crosses them, and **guard**
`EveryLadderCodeHasAnAct_OrIsDeclaredAbsent` fails on any *undeclared* hole or a stale declaration.

**3. The hesitant register contradicted itself.** Its sentence said *"the act is interrupted by herself"* while the same
row wrote the rung, the arousal and the betrayal weight of a finished act, under a stop condition that says the act is
on the page and finished. **Fixed** in the converter (one place) and in all 30 generated rows: *"the page shows the
moment she almost stops, and then she goes on"*, response suffix *"â€¦and does not stop"*; the generated `act-register`
fact-type description updated too. **Guards:** `EveryActRegister_IsItsBasePlusOneRegisterSentence` (all 90 rows against
the converter) and `NoRegisterRowSaysTheActWasInterrupted`.

**4. Mojibake reached a live prompt.** The escaped `\u00e2\u20ac\u201d` in act must-includes was in the contract a writer
read (session `20175167` step 6). **Fixed:** every pack entry repaired — the escaped form, the cp1252 form and the
double-encoded form; **16 → 0**. **Guard:** `NoPackEntryCarriesMojibake` scans all 847 entries (payload and prose).

**Evidence:** `ActFamilyHygieneTests` 5/5, `ActStagingTests` 10/10, `GrindContentTests` 4/4, `Phase3FinalBatchTests`
2/2, `FinishMoveSelectorTests` green (its `4c` pin now reads grinding); manifest **1.9.23** (847 entries, hash
`55ee829aâ€¦`). The drama Content/Director/Prompts/Journal set remains at its pre-existing reds (the D-134 fixture
migration, the legacy Sam id, `engine.md`'s CRLF/BOM, the pack-gate fixtures); no new red is attributable to D-160.

**Concurrency note:** a parallel session edited `content/drama/FactType/intention.md` and `planned.md` (extraction hints
for promises) between the first manifest and the hash test; the manifest was regenerated over it. Shared working tree —
re-run `pack-manifest` before trusting a hash.

**Owed:** `drama-seed` + a night (the dev DB still serves `1.9.19`). The night reads: a drawn `4c` beat is her grinding
on his cock to her own finish, and the hesitant register shows the hitch without stopping the act.

### D-160 follow-up (2026-12-02) — the act names stopped naming the staging

The operator's question: *"is it still called act.grind.clothed even though clothed and unclothed are not part of it
any more?"* It was, and that was the last piece of the old model left in the pack. The two ids named the exposure, which
is staging; the acts are distinguished by what is at the contact. **Renamed:**
`act.grind.clothed` → **`act.grind.through-cloth`** (1g: the cloth is the contact, his cock may come out, her cloth stays)
and `act.grind.naked` → **`act.grind.bare`** (2e: skin at the contact, whatever else is on). The three register rows each
follow (`act.grind.through-cloth.hungry`, `act.grind.bare.performative`, â€¦). Converter `BaseActs`, the converted
references and every test updated; `pack-manifest` **1.9.24** (847 entries; the hash is unchanged at `55ee829aâ€¦` because
the pack hash covers payloads, not ids). Pinned sessions keep their old ids in their own snapshot, so nothing running
breaks; a session created from 1.9.24 on gets the new names.

**Evidence:** the suites that name the acts — hygiene, staging, grind content, register parity, relocation, ceiling,
sibling lint, frame content, pack validity — **85 passed / 4 failed**, and all four are the known pre-existing reds
(`finish.penetrative.her` missing ×2, `ActCycleTests.APublicPlace…`, `engine.md`'s CRLF/BOM).



## D-161 — Open commitments: the engine forgets a stated promise (F-007), 2026-12-02

**Number collision (2026-12-02):** a concurrent session created its own `D-160` (the grind family`s four content defects) and it landed first, so it keeps the number and **this item is D-161**. The plan file is `D161-PROMISE-LEDGER-PLAN.md`. Pack lineage: the concurrent 1.9.23 manifest (`e9c3e7a…`) predated these hint edits and was superseded by a 1.9.23 rebuild (`55ee829a…`) covering BOTH changes; it is re-stamped as **`drama-core@1.9.24`** (847 entries, `55ee829a…`) so one version carries one hash.

| field | value |
|---|---|
| **State** | **`designed` — RULED 2026-12-02; T0.1—T0.3 and B1—B4 LANDED 2026-12-02** (pack `drama-core@1.9.25`, seeded). **B5 (anticipation drift) and B7 (closing) + the nights remain.** |
| **Priority** | **P1** (operator-named continuity cluster: F-006..F-011) |
| **Classification** | **3 code defects** (adjudicator semantics, extraction recall, false discharge) **+ 1 ruled policy** (keep, with anticipation and acknowledged lapse). **No architecture change**: ARCHITECTURE-V2 's first branch is satisfied (fact types + a state predicate + a this-moment contract clause + existing drift dimensions + a clock-keyed world storylet). |
| **Finding** | `docs/drama-code-analysis/findings/F-007-no-promise-ledger.md` |
| **Binding plan** | `specs/Planning/B-170-rp-engine-holistic-analysis/D161-PROMISE-LEDGER-PLAN.md` |
| **Prose evidence** | session `9373e52d-d2b5-401d-b92d-3adc81f1d747` s5— s10 (the 2 a.m. appointment; the s9 promise broken-unmarked in s10) |

**The defect, in one paragraph.** A promise stated on the page is never carried by the engine. Measured end to end on
`9373e52d`: s5's appointment ("Ask me at two in the morningâ€¦") **was reported by the extractor** as `planned` + `decided`
and **both were refused by the adjudicator** ("no planned event between them is shown occurring") because the judge is
handed only the fact-type id — never its meaning ("A future was promised"; "deferred is a real answer"). s9's promise
("I'll be right behind youâ€¦") was **not reported at all** (six facts, none a commitment). Even when an `intention` does
commit, `StatedIntention` is live for exactly one beat (`StepIndex < stepIndex - 1`), and `ApplyStatedIntention` counts
**"a candidate binds the person"** as discharge — so s10, which binds Ken in the living room for unrelated reasons,
silently satisfies the promise with no obligation to keep it or mark it broken. `planned`, `decided` and `intention.horizon`
have **no reader at all**; the only commitment fact with a consumer is `offer-answered`, read by four `stag.*` preconditions.

**THE RULING (operator, 2026-12-02)** — appointments are **kept** and are real obligations; **many may be open and not
all can be kept**; **some are more important than others**; some promises **will be kept**; the timing is honoured **next
beat, or hours away (many beats), or the next day**; appointments **build anticipation and excitement** (the sexual
appointment they are excited about); **they may not be able to wait** (early fulfilment is legitimate); **missed
appointments must still be mentioned**; today they are made and forgotten in the next beat, with no anticipation or
mention, which breaks realism.

**The ruled model (plan ).**

- **B1 vocabulary** — `planned` gains `horizon` (`soon`/`later-tonight`/`tomorrow`) and `importance`
  (`minor`/`major`/`critical`); `intention` gains `importance` and its one-beat `horizon` is pinned to an
  enforced set; a new `commitment-settled` fact records the outcome (`kept`/`kept-early`/`broken`/
  `superseded`/`lapsed`). **B1b** adds allowed-value validation to Tag args (today `horizon` holds free text —
  that is why s1— s4 wrote `tonight`/`now`/`immediate`).
- **B2** a pure `OpenCommitments` helper (the `ActContinuity` pattern): who owes what, still open, ranked by
  importance then urgency; **due is computed** as commit clock + the band's configured offset (CEL cannot read a fact's
  argument — DATA-MODEL .4), never stored.
- **B3 settlement** is engine-authored and journaled: `kept` / `kept-early` (R7) / `broken` / `superseded` (the kiss
  vs the 2 a.m.) / `lapsed` (due + configured grace passed untouched).
- **B4 the contract clause** — at most **N** commitments (configured, default 2) reach one beat, ranked; one clause,
  always offering both branches (keep it, or break it and the break is on the page); a lapse must be **noticed**; an early
  fulfilment must name what the standing time now is.
- **B5 anticipation** — a drift rule on **existing** dimensions (`agent.affect.thrill`, `agent.affect.arousal`,
  `agent.need.sexual`) raises the charge while a commitment is open and approaching; the landed per-agent
  `STATE RIGHT NOW` rendering makes it legible in every prompt. **No new dimension, no new channel**; the drift stops
  when the commitment settles.
- **B6 settings** (DB catalog, I-02, fail fast): band offsets, grace, N, importance order, anticipation amounts.
- **B7 closing** — an appointment still open at the timeline end is acknowledged by the closing storylet. A `tomorrow`
  band is reachable inside a night: `timeframe.the-party` spans 19:00 to 11:00 (960 minutes, `days: 1`).

**Decisions resolved:** DQ-A keep + anticipation + acknowledged lapse; DQ-B horizon bands with configured offsets;
DQ-C owner state + contract (+ the closing at the timeline end); DQ-D early fulfilment = `kept-early` + supersede
clause; DQ-E lapse must be mentioned; DQ-F prose-reported appointments **and** the engine path where a claim beat's
`deferred` answer is itself an appointment (`decided{answer:deferred, until:…}`) — no genesis-declared appointments in
this cut.

**Why it is not a script (I-18).** A commitment is a recorded fact with provenance; selection reads the initiator's own
state (.1); the due time is the scenario clock read as a world fact (A-40); the contract clause is a this-moment
obligation offering both branches (A-43); anticipation is existing drift on existing dimensions (A-40's pressure rule);
arcs, stages, cursors and step counters are untouched. The shipped precedent for clock-elapsed content is the rungs'
`since(fact('intimacy-step', â€¦)) >= 10` minutes, judged CONFORMANT-with-note (`AREA-3-DIRECTOR.md` F-3-17).

**Acceptance (one night per claim, plan ):** N-1 appointment commits; N-2 next-beat promise commits on attempt 1;
N-3 a broken promise is marked; **N-4 anticipation rises across the intervening beats**; N-5 early fulfilment is settled
and named; N-6 a lapse is noticed on the page; N-7 priority decides which of two commitments reaches the contract when
N = 1; N-8 a `tomorrow` horizon is honoured inside the span.

**Sequencing:** T0.1 no gate; T0.2 rides gate zero (`ACT-STAGING-AND-NEXT-CONTENT-PASS.md` , shared file); T0.3 and
B3/B4 need the RP-engine approval and land after D-132/D-146; B1/B1b need a pack manifest bump + `drama-seed`.

**Related:** F-001 (unbridged state changes — the same "the journal only knows what extraction reported" root), D-081 (a
skipped stage leaves a question unanswered — same reader expectation, different mechanism), B-173/D-006 (the clock that
makes a due time meaningful), D-157/D-158 (scene/finish continuity — adjacent), D-137 (the per-agent state render that
makes anticipation legible).


## D-167 — the facial model never reached the finish contract (2026-12-03)

**Evidence.** Session `b820505c-a468-4d7e-9b5b-10e3850f3cda` step 18 (`finish.him`): the engine selected `Facial Eyes
Closed`, but the contract carried only the label *"The finish: he comes Facial Eyes Closed"* plus control/receptivity
labels. The full facial model existed all along — the `finish-facial` vocabulary (six states: Open Mouth, Eyes Closed,
Eyes Open, Tongue Out, Cringing Turn-away, Smiling Acceptance, each with authored cues and a sentence, converted from the
legacy `RPFinishFacialTypes`) — and the writer never received it. It reached for euphemism instead: *"took himself in his
hand"*, *"it landed where the move put it"* (echoing the generic `finish.him` mechanics verbatim), *"the wet"*. The
operator's verdict: *"it reads like a CNN news report just reporting the facts."*

**Fix (landed).** The catalog exposes `FinishFacialTypes` (required when the pack carries the ending renderer, no code
fallback); the orchestrator resolves the chosen state's model and passes it as `FinishFacialDetail`; the finish contract
now composes *"Her face as it lands: <cues + sentence>"* and, for any facial landing, *"Name what lands: the cum itself,
where it goes — cheek, lips, under the eye, chin — and how she takes it. No 'it', no 'the wet', no euphemism, no cut
away."* `ContractBuilder` + `DramaStepCatalog` + the orchestrator; test
`SceneFrameContentTests.Contract_AFacialFinishCarriesTheFacialModel_AndNamesTheSubstance`.

**Still open.** The generic finish mechanics (`finish.him`: *"his hand finishing what the act startedâ€¦ he comes where the
move puts it, and she feels it land"*) still reach the contract, and the writer echoes them; they should be
place/facial-aware or removed in favour of the model. The `finish-locations` descriptions are metadata, not prose, so the
target/coverage sentence exists only in the new explicit clause.

### D-167 (continued) — the finish-resolve reservation (2026-12-03)

Session `b820505c` step 19 (`publicfacade.slip-aside`) walked the pair away with her face still wet: the cum was set
dressing (*"the night air was cool on her face where it was still wet"*), then the story moved on. The engine had no
obligation to resolve a finish.

**Landed.**
- **Reservation**: `SceneSelectionContext.FinishUnresolved` / `FinishPlace` (read from the newest `finish` and any
  `finish-resolved` after it) + `StoryletSelector.ApplyFinishResolveReservation`. While an unresolved finish exists and a
  `content:finish-resolve` beat is eligible, every other candidate is excluded (`finish:resolve-reserved`); if none is
  eligible the pass changes nothing (no deadlock), and a pinned beat is never displaced.
- **Resolve beats**: `finishresolve.facial.eat`, `.feed`, `.wipe` — each names the residue (cum on her cheek, lips, under
  her eye), tags `content:finish-resolve`, writes `finish-resolved{how}` and carries the consequential state move (arousal
  for eat/feed, guilt/tension for wipe).
- **Fact type**: `finish-resolved{a, b, how}` (Texture/Interpretive/Commitment).
- **Contract clause**: each resolve contract names the cum and the choice, and forbids "a cut away before the residue is
  dealt with", "her face already clean with no cleaning shown", and "only a euphemism where the cum should be named".
- **Pack**: `drama-core@1.9.27`, 856 entries, hash `ac690a19â€¦`.

**Evidence**: `FinishSystemS1Tests.FinishResolveBeats_Exist_WithTheResidueNamed`, `FinishReservationTests`,
`SceneLoopTests`, `FinishMoveSelectorTests` **35/35**; Director+Prompts **395/395**; PackCatalogValidation green. The one
remaining pack red is the pre-existing `Pack_ManifestAndEntryFiles_Agree` CRLF drift on the EngineSettings entry.

**Not yet observed**: the dev DB still serves the old pinned pack, so a night cannot reach the new beats until the server
reseeds (or a new session is created after a restart). The first night with a facial should now be followed by the
resolve beat.

**Coverage + the return (2026-12-03, continued).** Ten residue beats now cover every landing the finish vocabulary can
select: facial **eat/feed/wipe**; body **leave/clean** (tits, stomach, back, ass, thighs, feet, pearl necklace, the
outside of her); pussy **hold/leak/clean** (creampie, in ass); mouth **swallow** / **show**. The **return** beat
(`finishresolve.return`, tag `content:finish-return`) is reserved after the resolve (finish within 3 beats, resolved,
husband present and together, no `aftermath{kind:'return'}` yet) and its contract carries the engine-composed sentence:
*"{minutes} minutes ago he finished {place}, and {resolved}. The ordinary conversation is the contrast: her private
thought names the act, the place, the residue and the lie, and the surface never breaks."* That is the operator's
example — *"I just let a guy come on my face two minutes ago and here I am sitting beside my husband talking about the
weather."* Pack `drama-core@1.9.28`, 864 entries, hash `4450226bâ€¦`. Evidence: 360/360 finish/selection/director,
28/29 pack (the one red is the pre-existing CRLF manifest drift); the new
`Pack_StoryletExpressions_NameOnlyTheRolesTheStoryletDeclares` caught the return's undeclared `other` role, fixed by
declaring it non-rendering.

**CEL binding fix (2026-12-03).** The new resolve/return beats threw `DRAMA-CEL-003 unknown binding 'other'` at the
select stage (session `b820505c` step 20): their preconditions matched the finish with `{a: wife, b: other}`, and the
select-stage evaluation can run a candidate's expressions with a binding map that lacks the pool role. Fix: the
preconditions now match on `a: wife` alone (`beats_since(fact('finish', {a: wife}), â€¦)`, `exists(fact('finish', {a:
wife, place: â€¦}))`), and the return beat no longer declares or binds `other` at all (`aftermath{a: wife, kind: 'return'}`,
`b` optional). The commit-time effects keep `b: other` where the pair is bound. Pack `drama-core@1.9.29`, 864 entries,
hash `69a5f373â€¦`. Pack validity 28/29 (one pre-existing CRLF red), FinishSystemS1 green.

**Place undress gate + undress staging (2026-12-03, operator: "living-room can't undress in the living-room full of
people").** The undress act was drawn in the party's living-room. `ActStaging.FloorOf` now maps every rung to the undress
depth it needs (2b = 3, bare rungs = 2, clothed = 0), `CapOf` maps the place's authored limit, and the selector refuses a
**stationary** act whose floor exceeds the beat place's cap (`place:undress`). Acts with a privacy-window arm or a
`private-if-needed` relocation are exempt: the window is the privacy, and the relocation makes the destination legal.
`act.undress` (2b, no relocation) is therefore ineligible in a no-undress room, and where it is legal it now declares its
garments off (`StagingGarments.ForHerUndress`). Evidence: staging/director 338/338 minus the pre-existing
`ActCycleTests.APublicPlaceâ€¦` fixture red; prompts/finish 91/91.

**D-167 finish-resolve matching (2026-12-03, session 320112be step 9).** The operator observed a `finish.him` at step 9
with no follow-up (step 10 was `publicfacade.slip-aside`). The finish fact was `{a: other, b: wife, place: 'On Ass'}`
(the engine's HIS order: `a=other, b=wife`; HER order is the reverse), while the resolve beats matched
`fact('finish', {a: wife, ...})` — the her convention — so no resolve was eligible and the reservation stood down. The
theme aftermath (`fling.aftermath`, step 12) then fired on a *prior* intimacy-step. Fixed in `drama-core@1.9.31`: the
resolve beats match the finish by **place** and **scene**, never by role order. Proven by
`FinishResolvePreconditionTests` (4: On Ass -> body, On Face -> facial, Creampie -> pussy, none -> none) and
`PackMappingAuditTests` (7, including the invariant that a resolve beat may not name a/b in the finish pattern and that
every precondition parses). OPEN: `fling.aftermath` is still keyed to "theme ignited + any intimacy-step"; it needs a
family-owned fact from `fling.first-time` (or the family retires behind the situation layer).



## D-170 — the finish contract as a scene direction (2026-12-04, operator: "that is not a good prompt for a finish orgasm")

**Trigger:** the operator read the `finish.him` prompt (session 320112be step 9) and the legacy prompt/response: the new
contract was a stack of quoted register enums, the generic act mechanics and a "lands where the beat's own finishing line
says" meta-clause; the legacy prompt carried one explicit staged direction ("Dean drives into Becky with fast, brutal
strokes and lets go with a low groan, spilling everything he has held back deep inside her").

**Change:**
- `content/drama/Storylet/finish.him.md` must-include is now ONE coherent direction: the driving and the release (the
  low groan, every held-back pulse), the landing named with its substance (no "it", no cut away), her answer (the
  clench, the voice breaking, the body taking it), the aftermath (the last pulses, the slow leak, the quiet) and the stop.
- `ContractBuilder`'s finish clause is direct: "The finish: he comes {landing}. He does not ask — he takes it, all of it,
  and she yields; the page does not pretend she wanted it." (or the non-overridden form), with `LandingPhrase` turning the
  move key into a body ("On Ass" -> "across her arse", "Creampie" -> "deep inside her", ...).
- The generic `PhysicalClause` ("The act: he finishes with her. Its mechanics: ...") is skipped for a finish; the
  storylet's finish paragraph replaces it. The facial model and the "name what lands" clause stay.
- Pack `drama-core@1.9.36`. Test: `FinishContractDirectnessTests` (green) — the storylet's direction, "He does not ask",
  "across her arse", and the absence of "Its mechanics"/"his control is"/"she reads as"/"finishing line"/"willing
  participant".

**Open:** the finish prompt is still leaner than the legacy's (no Interaction History / Session Memory block of the same
depth); the specific act/move is data-driven, so the prompt says "across her arse" rather than a per-scene staged line.
The finish-system content tests keep their pre-existing fixture reds (missing finish.penetrative.her, the her-finish
counts, the prologue 'hallway' setup drift) — unrelated to this change.

**D-170 continuation — the legacy Style Guide (2026-12-04).** The scene prompt printed only `Rung N: scene=...; heat=...`
while the rung entries carry the legacy Style Guide's full five fields. The scene `FormatStyle` now prints, for the beat's
rung: `Prose Style`, `Voice`, `Tone`, `Focus`, `Heat Level` (+ `Scene guidance`) — exactly the legacy's fields. The rung 5
(`Hardcore`) entry already carried the legacy's exact text; the finish beats resolved rung 2 (`Suggestive`) because their
`intensityBand` was [2,5], so the climax was written in the soft style. `finish.him`/`finish.her` are now `[5,5]` — the
climax is the Hardcore phase. Pack `drama-core@1.9.37`. Tests: `FinishSystemS1Tests` + `FinishContractDirectnessTests` +
`DramaScenePromptBuilderTests` 40/40. The dev DB needs the reseed to 1.9.37 and a fresh finish to see the hardcore prompt.



## D-172 — perceived appearance: a character knows another's body only when they have seen it (open, 2026-12-04)

**Trigger:** the operator: "till lack the perceived appearance of the others (and the own physical description). The
example is Becky does not know Dean has a large penis, until she is with him and sees it, then she does know."

**The rule:** the appearance is **knowledge**, not truth:
- the **own** body is known — the position prompt's `SELF` should carry the character's own physical description;
- the others' **observable** attributes (face, height, build, hair, the clothed figure) are known whenever they are
  present and visible;
- the others' **hidden** attributes (the endowment, the genitals, the body under the clothes) are known only after a
  `seen` / `exposed` / `naked` fact — the undress, the reveal, the glance the scene recorded.

**The observed leak:** the step-9 position prompt for **Becky** carried *"Dean (other): endowment length Long, girth
Thick…"* in `BODIES IN THIS SCENE` before any exposure — she is told his body before she has seen it. The scene's new
`CHARACTERS` block has it too (correct for the narrator's reference; the prose must not reveal it before the reveal).

**Where:** the position prompt's `SELF` (the own appearance) + the `LOCATION AND PRESENT AGENTS`/the perceived bodies
(the `ViewBuilder`/`ActorView`); the `Bodies` block filter (the current `BODIES IN THIS SCENE` lists every present agent's
full stats); the `seen`/`exposed` facts (the garment removal/`naked` state); the verifier (no prose of a hidden part before
the exposure).

**Next action:** add the `seen`/exposed fact (per body region or per agent), filter the `Bodies`/the description by the
perceived set, put the character's own appearance in `SELF`, and a test: Becky's prompt does not contain the endowment
before Dean undresses, and does after. Then a night: the reveal beat.

**Landed (own half, 2026-12-04):** the position prompt's `SELF` opens with the character's own appearance ("You look
like: ...") from their own `CharacterDefinition`; evidence `DramaPromptBuilderTests` (the own-appearance test). **Also landed (2026-12-04):** the **perceived body gate** — `WardrobeExposure.BodyExposed` reads the recorded wardrobe
(the man's lower/under adjusted or removed; the woman's under adjusted or removed), `PresentAgent.BodyExposed` carries it
into the view, and `BodiesBody` renders another agent's body only when exposed. A clothed body is not a knowledge the
character holds. Evidence: `WardrobeExposureTests` 5/5; prompt suites 57/57. **Still pending:** the perceived **history**
(D-174 position half) and the prompt-level gating test (the `ViewBuilder` from a state with the garment facts).



## D-174 — interaction history: the last 5 beats (scene half landed 2026-12-04; position half pending)

**Trigger:** the operator: "Ok how many should we include 5?" — the scene prompt currently has only the last scene
(`SCENE MEMORY`), so the finish/act is written from one scene of context; the legacy's *Interaction History* carried the
prior turns.

**Decision:** the last **5** beats' prose, bounded by `EngineSettings.SectionBudgets.History` (trim the oldest/truncate
with the existing marker). The scene prompt gets the public history; the position prompt gets the **perceived** history
(after the D-172 knowledge filter, so a character only sees what they witnessed).

**Landed:** the scene prompt's `INTERACTION HISTORY` section — `BuildInteractionHistory` (the last 5 committed beats
before the previous scene, oldest first, `[beat N]` prefixed), rendered after `SCENE MEMORY` and bounded by the history
budget (the oldest truncated with a marker). Evidence: `DramaScenePromptBuilderTests` 23/23. **Pending:** the position
prompt's perceived history — needs the knowledge audit first.



## D-175 — the theme layer is dead by beat 15 on this cast: one `asked` and a terminal basin end three families, and no other theme can ignite (session `c8bc01b4` step 17 read, 2026-12-03 late)

**Trigger.** The operator asked, on `c8bc01b4-bd1a-41ea-9922-5826481fa8f7` (18 journal rows, head 17, created
2026-12-04T01:37Z, pack pinned at creation), *what theme is active, why themes are not igniting, whether the manager
picked these beats, what beat is next, and why no encounter has completed a full cycle*. The journal answers all five,
and two of the answers are engine defects. Diagnosis only — no code changed in this pass.

**What the journal says.**

- **One theme ever ignited.** `theme-ignited {theme: fling, slot: dominant, step: 2}` (step 2 `FactsJson`). Its
  reservation was `honoured` at step 3 (`theme-window {window: active}`), `fulfilled` from step 5; its last act was step 8
  (`fling.aftermath`); `ignition.dudReleases = ["fling"]` first appears at **step 15** (`counters.duds` 0 → 1; deadline
  `max(ignition 2, last act 8) + DudBeats 6 = 14`). From step 15 every beat journals `ignition.advances = []` and
  `reservation = null`: **no live theme**, so the UI's Theme `-` is correct for the head.
- **The stage never advances, by construction.** Every beat 2–14 carries
  `advances[0] = {stage: "ignited", nextStage: "pattern"}`. `StoryletSelector` collects only `ThemeStage == "spark"`
  (line ~1919) and `RetireThemeChain` excludes every other `content:theme` entry as `theme:chain-retired` (line ~2205,
  `ThemeArc.IsChainEntry`). `fling` has only a spark in the pack (`theme.fling.spark.md`; no
  `theme.fling.{pattern,risk,peak,after}`), so "ignited -> pattern" is a target no beat can satisfy. The theme's real
  life is: ignite → its focus acts → dud/exhaust → cooldown.
- **Two arc gates end three families for the rest of the night.**
  - `exhibitionism` (spark probability 0.62–0.68, the highest of the nine) and `public-facade` (0.33–0.39) are refused
    `arc-gate:arc.discovery:past` on **every beat from step 10**. Cause: step 9's `fling.not-telling` prose recorded
    `asked({a: husband, b: wife})` (Ken asks where she has been); `arc.discovery`'s `confrontation` milestone pattern is
    `exists(fact('asked', {a: husband, b: wife})) or exists(fact('told', ...))` (label: "He says it out loud"), and
    `ThemeArc` lists `confrontation` among the two display families' `PastMilestones` (`ThemeArc.cs:139`, `:150`). The
    state snapshot at step 9 shows `arc.discovery.milestones = {confrontation: f9:2}`.
  - `wife-reawakening` (0.25–0.28) is refused `arc-gate:arc.affair:past` on **every beat from step 7**. Cause:
    `arc.affair` entered the **terminal ending basin** `hidden-ongoing` at step 6 (snapshot 6:
    `"basin":"hidden-ongoing"`), whose predicate is `count(fact('intimacy-step', {a: wife, b: other})) >= 3` — three
    rungs of ONE encounter (1a step 4, 1e step 5, 1g step 6) trip it. `ThemeArc.Past` (`ThemeArc.cs:217–247`) treats
    **any** basin as "past", so the affair's own "hidden ongoing affair" ending is reached on night one at beat 6. The
    same class was already fixed for `fling-ended` with a `since(...) >= 180` clause (`ArcBasinCompletionTests`); 
    `hidden-ongoing` still has no duration.
- **The rest cannot fire on this cast.** `affair` = `not-eligible:preconditions` (`lovers-before`, the fact whose effect
  still crashes — §3 item 2); `collection`/`competition` = `not-eligible:role:other2` (no second other man cast, D-150);
  `stag-vixen` = `arc-gate:state:disposition.compersion` (Ken's compersion 19.33 < 40); `threesome-exclusion` =
  `arc-gate:state:disposition.humiliation` (8.69 < 25, and < compersion 19.33, so the dominance clause also fails);
  `fling` = `cooldown` from step 15 (`+ CooldownBeats 4` → free ~step 19).
- **Result.** The ignitable set is empty from step 15 to ~step 19, and after that the only family that can ignite on
  this cast is `fling` again. The Â§6 checklist item 6 ("two themes ignite in a night") is unreachable here: this cast
  can produce one theme per night, and the engine's own arc reading says the affair has already reached an ending.

**The "manager" did not pick these beats.** The encounter manager (`EncounterManager`/`AgentDirector`, D-168) is only
reached when `DramaStepRequest.AgentDirected` is set; the only caller that sets it is the harness
(`drama-create --agent-directed`, `DramaCreateRunner.cs:744`). The Web play path never sets it, so the night's beats are
the selector's global argmax plus the ladder/thread/reservation passes. Evidence: every beat's `arenaChoice.card.verdict`
is `Play` (the chooser vetoed nothing); step 18's picks are `act.manual.her` / `act.manual.mutual`, the two eligible act
candidates at the ladder rung.

**What beat is next (reproduced, not guessed).** A deterministic re-run of the head state on a database copy
(`dotnet run --project DreamGenClone.SessionHarness -- drama --scripted --runs 1 --max-steps 1`) replays attempts 1–2
exactly (`act.manual.her`, `act.manual.mutual`, both `DRAMA-VER-001`), then selects **`act.manual.her` again** (attempt 3)
and commits `act.manual.mutual` (attempt 4) writing `intimacy-step 3c`, `act-closed 2d`. So the next beat is the same
step retrying, alternating the two manual acts — not a new story beat. The live retries fail because the contract stacks
the due "meet in the hall bathroom" promise, the relocation walk, the act staging, the conceal clause and wardrobe
continuity; the verbatim `mustIncludeMissing` lines are in step 18's `FailureJson`.

**What "the full cycle" means here.** Scene 1 *did* complete: `scene-open` step 4 → 1a/1e/1g → `finish` step 7 →
`act-closed {how: finished}` → `fling.aftermath` step 8 → `scene-close {reason: separation}` step 9. What has never
completed is the **theme** cycle (ignite → develop → release) — the stage chain is retired, so the theme dud-releases —
and the second encounter (scene 2, opened step 17) is stuck at step 18 failing verification. The rung ladder also does
not climb a scene: scene 1 went 1a → 1e → 1g and the finish beat's prose was extracted at **8a**
(`act.penetrative.legs-up`), so the ladder jumped 1g → 8a in one beat and scene 2 restarted at 2b/2d.

**Next action (operator decision first, then code).**
1. `hidden-ongoing` must not be reachable from a single encounter (a `since(...)`/scene-count clause like `fling-ended`'s
   180 minutes), and `Past()` must not treat a non-terminal basin as terminal — name which basins end a family.
2. `confrontation` must not be written by an ordinary `asked` — either the milestone needs concealment/evidence or
   `ThemeArc` must read the two discovery basins only, not the milestone.
3. Say whether "ignited -> pattern" is dead display text or a real target (fling has no stages at all).
Then a night on a fresh session; every fix is night-proven, not unit-proven.



## D-176 — the manager's privacy veto was band-blind: a gaze in a "none" place was blocked (fixed 2026-12-04)

**Trigger:** the operator on session `9726c493` step 3: "fuck suck why would the manager veto it?" / "the choice was
GAZE". The step's committed storylet was `display.kneel`; the wife's proposal `act.gaze` (band 1-2, NO undress) was
vetoed by `EncounterManager.Check` with `managerFailedCondition: privacy`.

**Cause:** the privacy condition vetoed **every** `ladder`-tagged act when the place's `undressLimit` was `"none"`,
without reading the act's own intensity band. `act.gaze` needs no undress, but the living room's `"none"` limit blocked
it — three steps in a row (3, 4, 5).

**Fix:** `EncounterManager.Check` compares the proposed storylet's `IntensityBand.Max` to `NoUndressBand` (2): an act at
band 1-2 needs no undress and passes even in a `"none"` place; band 3+ is still vetoed. The privacy condition is about
undressing, not about the tag.

**Evidence:** `AgentPolicyTests.TheManager_AllowsAGaze_InAPlaceWithNoUndressLimit` + the existing
`TheManager_VetoesAPublicAct_ButAllowsTheSlipAway` (the `act.grind.bare` band 5 still vetoed in "none").



## D-178 — blocked candidates are recorded, and the panel shows the director + manager with names (landed 2026-12-04)

**Trigger:** the operator: "record blocked candidates, update the inspect and Step Details to show all the Details of the
Director and Manager and whatever else they are called, use proper names not GUID's".

**What landed:**
- `AgentBlocked`/`AgentBlockedRecord` — every candidate the manager filtered out before the proposal, with the failed
  condition (`privacy`/`cast-exclusive`). The `AgentDirector.Journal` carries them; `StepPlan.AgentDirection` now
  serializes them (`blocked`), so "no proposal" is distinguishable from "the manager blocked every candidate".
- `DirectorAgentDirectionView` (+ the proposal/blocked rows) in `DirectorPanelView`, built by
  `DirectorPanelViewBuilder.BuildAgentDirection`: the chosen agent's **display name**, the goal in words, the storylet's
  own description, utility/urgency, the manager's verdict with the condition in words, and the blocked rows.
- `DirectorPanel.razor` — a new "The director and the manager (agent-directed)" section, rendered by both the **Inspect**
  page and the **Step Details** (they share the component). Names, not ids; ids fall back to the journal value when the
  caller has no lookup.

**Evidence:** the build; `AgentDirectorTests` + `AgentPolicyTests` 9/9 (the blocked assertion); the inspector panel tests.



## D-181 — a display never answers: the other man has no reaction, no branch and no say (session `9726c493` steps 3-5, 2026-12-04)

**Trigger.** The operator: "how are the Displays changing the shape of the story? The other man should be turned on by it
making him pursue her directly, or he is embarrassed, or he is not interested in a woman who would do that right in front
of her husband."

**What the displays actually do.**
- The three beats are `display.kneel` / `display.upskirt.daring` / `display.bend`. Every display payload has **no checks**
  — there is no decided outcome, so no branch. Their whole effect list is `fact('displayed', {a: wife, b: other, what,
  deniability, aim})`, `add(agent(wife).affect.thrill, 3)`, `add(agent(wife).affect.arousal, 1)` and
  `add(agent(other).affect.arousal, 2)` (upskirt.daring also +1 selfRegard).
- **Measured on the night.** Dean across steps 2→5 (state snapshots): arousal 23.93 → 25.60 → 27.13 → 28.83 (the +2 per
  display plus drift); tension 23.93 → 23.60 → 25.13 → 24.83 (noise); the `other→wife` dyad attraction 75.86 → 76.14
  (+0.28, drift only); his `appeal` unchanged. Her thrill 30 → 39. So the display moves **her**, and gives him a couple of
  arousal points; nothing about what he wants, thinks or does.
- **Nothing reads it as an answer.** `displayed` is a `Texture` fact with `milestoneCandidate: false` and no `influence`.
  Its only storylet readers are (i) the display chain itself — a `deniable` display needs an earlier `plain` one, and the
  `*.unaware` / `pretends` / `knows-she-does-not` variants track the HUSBAND's knowledge — and (ii) `act.show.him`, the
  other man's reciprocal display, which requires `what: 'flash.pussy'` specifically (none of the three qualifies).
  **`om.pursue` never reads `displayed`**: its precondition is `present(other) and present(wife)`, its check is his own
  libido/assertiveness/tension. So a display cannot make him pursue, and cannot make him not pursue.
- **The night's shape after them:** step 6 `ambient.more-guests`, step 7 `husband.check-in`. Three exposures in front of
  him and the story did not turn toward pursuit, embarrassment or refusal. The only reason the displays chained at all is
  the theme reservation + the exposure thread (D-180's fallback note), not his reaction.

**Why this matters.** The operator's three reactions are the story the display exists to tell — an offer whose answer
changes the shape (pursuit / embarrassment / refusal). Today the display is an inert page turn: the wife's state and the
theme move, the man is a camera. It is also why three in a row reads as repetition rather than escalation.

**Options (operator decides).**
- **A — the display carries a decided check ("his answer").** One check per display beat, subject `other`, propensity from
  his dims (arousal + attraction to her = turn-on; assertiveness + discretion + conscience = embarrassment;
  `disposition.standards` + attraction = put-off), three outcomes writing one fact
  `display-answer {a: other, b: wife, answer: pursues|embarrassed|uninterested}`:
  - `pursues` → arousal/tension up, and `om.pursue` / `om.opportunity` read the answer (gate or interest term) so the next
    beats turn direct;
  - `embarrassed` → he looks away / backs off (`backed-off` or a `withdrawn` fact), the concealment dyad moves, and the
    pursuit is gated out for a few beats;
  - `uninterested` → his attraction/respect toward her drops and the display path closes on him for the night (a gate on
    the display family / the theme), which is the honest "she has cost herself the man".
  This is one converter rule over the display family (all 15 rows) plus the `om.*` readers — content-level, testable.
- **B — a reaction BEAT instead.** The display stays the offer; the next beat is chosen from `display.answer.*` (his
  reaction), driven by his policy. More legible (his reaction gets the page), but it doubles the beats and the display
  itself still does not branch.
- **C — drift only.** The display moves his dims (arousal up, attraction down when his standards are high) via DriftRules
  and the pursuit follows emergently. Cheapest, but nothing is *decided*, and the operator's complaint ("why did he do
  that?") stays.

**Recommendation.** A for the mechanism, with the operator's three outcomes; B only if the reaction should be its own
beat. One genuine sub-decision: does `uninterested` close the display path for the night (and drop his attraction), or is
it only a gate on the next pursuit?

**Next action.** Await the ruling, then implement the check + the fact + the readers, with a test per outcome and a night.



## D-185 — the fallback could play a beat the manager had blocked; the blocked ids now go back into the selection (session `3027399c` step 5; **landed 2026-12-04**)

**Trigger.** Operator: "The Act Beats should not even be available to be picked — it should pick a story beat, move time,
do activities, move rooms, or other story beats we can create to handle these situations."

**Before.** `AgentDirectedSelection` returned the first pass when no proposal survived (`turn.Proposal is null`), and on a
veto it re-selected excluding only the vetoed id. Step 5: every ladder act blocked (`act.gaze`/`act.hand-brush`/`act.kiss`/
`act.neck` `@cast-exclusive`, `act.hold@privacy`), nobody proposed, and the fallback committed `act.hold` — the act the
plan itself journaled as blocked.

**Landed.** `ManagerBlockedIds(turn)` collects the manager's blocked ids (distinct, journal order, internal for the test);
the no-proposal path re-selects with them as `ExcludedStoryletIds`, and the veto path excludes blocked + vetoed. Two
consequences: (a) a blocked act can never be drawn by the fallback; (b) with the acts excluded, `ApplyThread`'s
`survivors == 0` escape hatch fires and releases the world/ambient/frame/brief beats the thread had pushed aside — the
"story beat / time / activity / room" pool the operator asked for. If the re-selection has nothing either, the ordinary
`DRAMA-SEL-001` is thrown rather than publishing a vetoed beat.

**Evidence.** `DirectedSelectionIgnitionTests.ManagerBlockedIds_AreDistinct_AndInJournalOrder`; orchestration + director
**445/445**. **Owed:** a night showing the fallback drawing a story beat (the thread escape hatch itself has no direct
test yet — candidate for one).



## D-186 — the manager's verdict is still outside selection; the fallback pool, and the beats that are missing (design, 2026-12-04)

**The structural problem.** Selection decides which candidates "survive"; the manager then filters the survivors; D-185
feeds the blocks back for one bounded re-selection. That works, but the order is still inverted: `ApplyThread` counts a
survivor before the manager ever sees it, so a thread can exclude every story beat on the strength of an act that the
manager then blocks — the two layers disagree about what is playable. The durable fix is to make manager-approval part of
the candidate set the selector reasons about (a candidate-level hard-condition flag, or a `SelectionRequest` allow-list
built from `EncounterManager.Check` before the thread pass), so `survivors` is counted over beats that can actually be
played. Then the escape hatch becomes a rarity instead of the load-bearing path it is now.

**What the fallback can already draw (the pack today).** The non-act families are the fallback pool, and most of it already
fits "nothing can happen here":
- **world (21):** `world.arrival`, `world.at-the-table`, `world.drinks-flow`, `world.games-start`, `world.hot-tub-opens`,
  `world.guests-thin-out`, `world.someone-leaves-the-room`, `world.interruption`, `world.gather`/`gather-back`,
  `world.misses-the-couple`, `world.movement.*` (husband-cards, husband-turns-in, other-follows, stays-in-conversation,
  wife-garden), `world.bedtime`, `world.overnight`, `world.morning`, `world.commit.a-private-room`, `world.join-the-party`.
- **ambient (4):** `ambient.more-guests`, `ambient.music`, `ambient.round`, `ambient.table-game` — the party's own texture
  and time-moving beats.
- **frame (19):** `frame.window.opens.last-guest`, `frame.window.shrinks.*`, `frame.window.ends.lock`, `frame.near.miss*`,
  `frame.noise.louder`/`quieter`, `frame.cover.*`, `frame.camera.*`.
- **brief (8)/conceal (6)/cover (2):** the movement and cover beats.
- **character beats:** `wife.keep-distance`, `wife.couple-time`, `husband.check-in`, `husband.couple-time`,
  `husband.socialize`, `om.pursue`, `om.opportunity`, `om.claim`.
A blocked-act beat should draw from these, not from the ladder.

**What is missing (proposed content).**
- **Husband:** `husband.look-for-wife` (he notices she is gone and moves toward her — the movement that makes a facade beat'
  risk real again), `husband.settle-in` (he sits with the guests and stays as the witness), `husband.drifts-off` (he leaves
  the room or falls asleep — opens the space), `husband.hears-something` (sound-based suspicion, a Watch beat).
- **Other man:** `om.wait-for-her` (his patience as a beat — a pursuit-kind beat that keeps him in the story),
  `om.read-the-room` (he clocks the husband/guests and adjusts), `om.back-off` (the embarrassed/declined outcome — the D-181
  `unanswered`/`refused` branch), `om.follow-her` (movement; can resolve a conceal/exposure thread).
- **World/ambient:** `ambient.time-pass` (a montage beat that advances the clock a band when nothing can happen here),
  `world.activity-moves` (the party shifts to the next scheduled activity/arena), `world.room-shift` (the principals move
  rooms together) — the "move time, do activities, move rooms" beats the operator named.

**The husband and the other man are silenced by the thread model (D-183's solution).** The other man's whole family is
kindless (`agenda:pursue`/`agenda:opportunity`/`agenda:claim` map to no `SceneThread` kind), and the husband's families are
kinded but cannot continue or resolve an `exposure` thread. Proposal: add a **`pursuit`** kind for the other man's family,
with `ResolvesTable[pursuit] = [exposure]` (her display is the offer; his pursuit answers and ends it); and let a husband
beat interrupt an exposure thread — `conflict` resolves `exposure` (he walks in), `watch` resolves `exposure` (he sees it,
which is the discovery branch). Both are one-table edits in `SceneThread`, but they change which threads can be interrupted,
so they are an operator ruling, not a default.

**Next action.** Operator rules on (i) the candidate-level manager filter (D-186's structural fix), (ii) the new beats, and
(iii) the kind table additions; then implement with a test per kind and a night.



## D-187 — cast exclusivity blocked the party's own low-band acts; it now reads the act's band (session `3027399c` step 5; **landed 2026-12-04**)

**Trigger.** Operator: "how do we make that happen or make it so they are not blocked."

**Cause.** `EncounterManager.Check` vetoed every ladder act when more than two agents were co-located, without reading the
act's band. At the party (wife, other, husband, two guests, host) that refused `act.gaze`, `act.hand-brush`, `act.kiss` and
`act.neck` — all **band 1-2**, the tier that needs neither undress nor seclusion, and exactly the public-facade premise.
Only `act.hold` additionally failed privacy (band 3 in a `none` place).

**Landed.** The cast-exclusive condition now applies only to an act whose `IntensityBand.Max > NoUndressBand` (2): a
band 1-2 act is legal with company around, a band 3+ act still requires the room. Same shape as D-176's privacy fix — the
band, not the tag, decides what a condition means.

**Effect.** The party's low-band ladder acts are playable again, so the beat can be Becky's `act.gaze`/`act.kiss` instead
of a fallback; the band-3 acts stay refused and fall to D-185's story-beat fallback. The two changes compose: legal acts
play, illegal ones hand the beat to the world/ambient pool.

**Evidence.** `AgentPolicyTests.TheManager_AllowsALowBandAct_InCompany` (the kiss passes with four co-located agents, the
hold is still vetoed `cast-exclusive`); Director + Orchestration **446/446**.

**Open.** A night: the party beat shows a band 1-2 act playing in company, and a band-3-only pool falls to a story beat.



## D-188 — the two display entries the operator read were still vague (2026-12-04; **landed**)

**Trigger.** Operator review of the committed entries: for `display.kneel`, *"she kneels ok, lets him look at what? what
does he see? ... the prose comes out vague"*; for `display.upskirt.daring`, *"not put what back? what does he see? ... she
is clearly flashing her underwear, is she wearing underwear? what do they look like? ... it needs to register more
explicit that it is coming out."*

**Cause.** The B6 fix (2026-11-28) existed only in this backlog and in `DisplayContentTests`; the converter and the
committed `display.kneel` entry still said only *"close enough to be looked at"*, with no reveal and no innocent reading.
The `display.upskirt.daring` clause said *"see between her legs"* and *"does not smooth it back"*, so the writer had to
invent what she was wearing, whether the skirt stayed up, and whether either of them looked.

**Landed.** `display.kneel` now names the concrete view (the neckline falls open and shows him the tops of her breasts;
the hem rides up the outside of her thigh), the plain register (not a flash, not quite an accident; she never arranges it
and never takes it back), and keeps the innocent reading (*it could have been only the way she knelt*) and the aim. `display.upskirt.daring` now names the
black lace panties, the front pulled taut and damp, the skirt bunched at her hip and **not** pulled back down, her knees
opened a finger's width, her eyes holding his, and his words stopping while his gaze drops and stays. The converter
(`DisplayStoryletConverter`) carries both strings, so a regeneration cannot drop them again; the committed entries and
the manifest are `drama-core@1.9.38` (865 entries; hash
`3fda68e0e27107ee7f34ba4ca7a4a85dc44075b0162cf60b4f95e38494f8d5bb`).

**Evidence.** `DisplayContentTests.Kneel_CarriesAConcreteRevealAndAnInnocentReading` (the B6 proof, now green) and
`DisplayContentTests.UpskirtDaring_NamesTheUnderwearTheHeldLookAndTheSkirtStayingUp`; `DisplayContentTests` +
`PackValidityTests` **15/15**. `PackValidityTests` also needed the two pre-existing worktree CRLF files
(`EngineSettings/engine.md`, `FactType/commitment-settled.md`) normalised to LF; the pack round-trip is green again.
`drama-seed --check` validates 865 entries; the applied seed upgraded both entries (`upgraded=2`, then `upgraded=1` for the
final kneel wording), `unchanged=863`, `skippedOperatorEdited=1`, `pruned=0`, `pack=drama-core@1.9.38`.

**Open.** A night is the acceptance (does the prose use the concrete view?). The base `display.upskirt` and
`display.upskirt.unaware` were aligned to the panty hint in D-189, and the chain's top `showpussy` rung is D-189
(landed), not an assumption.



## D-190 — the second other man's model: rival or peer? (design, 2026-12-04; **no code**)

**Trigger.** Operator, 2026-12-04: *"Many Other Man - But 'another other man' is not free. The display.* family currently
binds only the one other role. A second man (other2) is supported by the competition/rivalry family, not by the display
acts. So today a second man is not a display target at all; making 'she can do it for the other other man' true would
require extending the display family to other2 - This needs to be re planned and thought through more, my overall
intention is that multiple other man do not nessacarrily behave any differently from when there is only 1, it may open up
new oppurtinuties but limited to competition/rivalry family, this is a design and planning discussion not a request for
change yet"*

**The audit (evidence).**
- The cast model is symmetric (`DramaRoles` pool; `RoleBinder.cs:36–47, 112–143` binds the Nth cast-order other man to the
  Nth slot; one man leaves `other2` unbound), but the **content is not**: every single-man family — `act.*` (120),
  `finish.*`, `display.*` (19), `om.*`, `fling.*`, `affair.*`, `stag.*`, `facilitate.*`, the frames — declares `wife`,
  `other` (+ `husband`), and the second man appears only in `compete.*`, `rival.*`, `collect.*`, `group.*` and the
  competition/collection theme sparks (`content/drama/Storylet/`, roles read from the pack on disk 2026-12-04).
- The Party casts Dean (slot 1) and Sam (slot 2), so `other` is always Dean. Every display binds Dean and requires
  `together(wife, other)`; if Dean is not in her room, no display is eligible even when Sam is with her
  (`DisplayStoryletConverter.cs:465–472, 518–576`).
- The competition family is **not peer-symmetric either**: `compete.courted` is `other`-initiated, and `compete.chooses`
  writes `chose {a: wife, b: other, unchosen: other2}` — the choice can only land on the first man. The designed story is
  "one suitor + one rival", not two peers.
- **Extending display alone is a dead end**: `act.*`, `finish.*` and `om.pursue` bind `other` only, so a display for Sam
  would raise Sam's dims and write Sam's `displayed` fact with no act, finish or pursuit able to follow it.

**The fork.** **M1 — the rival:** formalize today (first man = lover, second = rival; the single-man families are the
lover's); the desired "display for the other other man" is authored as a **competition** beat (new `compete.*` content, no
engine change). **M2 — the peers:** either man can be the lover; a single-man family binds the man the beat is about;
competition/rivalry is the only both-men layer — this needs the whole single-man layer to accept the chosen man (acts,
finishes, `om.*`, frames, `stag.*`), either pool-aware or duplicated. **M2b** binds once per night/arc (variant of M2).

**Options for the immediate beat.** A formalize M1 + a competition display beat; B duplicate the display family per slot
(**rejected as a final state** — cast size in content, two chains, no exit); C pool-aware single-slot binding (one row per
beat; reuses the scene-pair rule at `StoryletSelector.cs:162–187`; both-slot beats keep cast-order slot order); D a
competition display beat (best fit for M1); E C piloted on display + `act.show.him` + the shortest act/finish path (the
honest M2 slice).

**Recommendation.** If the second man may be the lover, rule **M2 + C**, phased, starting with display + the shortest act
path so the display has an exit; keep every new both-men beat in competition/rivalry. If he is meant to stay a rival, rule
**M1 + D** and document the display family as the lover's. Do not do B as a final model.

**Next action.** The operator rules **DQ-A..DQ-F** in `SECOND-OTHER-MAN-DESIGN.md` Â§7 (the M1/M2 fork first), then the
ruled slice with its test and its night. Full analysis: `SECOND-OTHER-MAN-DESIGN.md`.



## D-194 — the night follows the operator's arc (display entry, pursuit, round, slip-away, repair)

**Reported by the operator, 2026-12-07.** Session `efa0d961` (The Party, pack 1.9.44, head 5) with the uninhibited
wife / experienced other man / oblivious husband: beats 3 and 4 were the wife's display, beat 5 the husband's watch,
**0 acts, 0 scene-open, 0 intimacy-step**, wife arousal 24.84. The operator's arc: flash → his flirt → facade grope
over the clothes → brief private blow job → composed return → repeat/escalating → penetration → facial.

**Diagnosis** (full beat-by-beat notes: `artifacts/analysis/efa0d961-beat-by-beat-notes.md`):

1. The pre-scene stand-down (`StoryletSelector`) spared `content:display` and `agenda:watchful` but excluded the
   other man's whole `agenda:pursue` family with `scene-continuity` [journal: step 5 baseline, 435 rows], and
   D-011's rescue re-added a pursuit only when it was absent from the report — so the ineligible report rows suppressed
   their own rescue and the director journaled `blocked: []` [code].
2. `EncounterState.ActAvailable` counted the display as an available act, so with only the display eligible every
   non-act — the other man's pursuit included — was filtered as `phase:not-the-encounter` [code: `AgentDirector`].
3. The scheduler was never given the round set, so every beat was a fresh round and the wife's display (0.995 at
   exhibitionism 98.46) won every beat [code: `DramaStepOrchestrator` / `TurnScheduler`].
4. The verifier's semantic `stopOverrun` was classified as a length violation, so the beat published `pass=false`
   with no repair; the overrun moved the husband to the kitchen and changed the next beat's intent [journal: step 4].
5. The generic `brief.slip-away` required `theme-ignited{public-facade}`, contradicting its own theme
   (`brief-disappearance`) and the design's Â§4.3 "the gate belongs on the facade variant, not the generic move".
6. `discovery.someone-notices` proposed at 0.80 from a husband with attentiveness 13.86 / perceptiveness 7.87.

**Landed 2026-12-07.** `AgentDirector.Decide(displayConsumed:)` drops the display once the wife has displayed since
the last `scene-close`; `ActAvailable` counts `ladder`/`finish` only; `StoryletSelector.IsApproach` spares
`agenda:pursue`/`agenda:opportunity` in the stand-down; `DramaStepOrchestrator.RoundActedAgents` derives the
D-168 round from the committed steps and passes it to the scheduler; `RepairLoop.IsLengthViolation` treats only the
deterministic word-band overrun as length; `brief.slip-away` is ungated; `discovery.someone-notices` gates on
perceptiveness/attentiveness ≥ 45. Pack `drama-core@1.9.45` (874 entries, hash `c2c43b14…`), dev DB
`upgraded=2`.

**Tests:** `PursuitIsNeverExcludedTests` 1/1, `ReactionRoundTests` 3/3, the three new `AgentDirectorTests`
facts, plus the existing `RepairLoopTests` — **7/7 green** on the new facts. The director namespace's 9 reds are
pre-existing in the working tree (staging garments, the intensity envelope, the pin-is-law selector tests, the manager
soft-condition tests) and are not caused by this item.

**Open / acceptance:** a new session on the republished build. Watch: the flash, his flirt (`om.pursue`/`om.flirt`),
then the facade acts; the `brief.slip-away` now playable for the blow-job loop; the composed return; the repeat.

---



## D-218 - the holistic design refactor (operator-authorized review, 2026-12-07)

The operator authorized a holistic validation of the expected outcomes against the design/data/components, including
the data-model refactor: the review is HOLISTIC-DESIGN-REVIEW-2026-12-07.md. The seven refactor items, in priority
order:

1. **The location/cover model** - cover zones/facings/vantages and a partial line of sight, so the facade (the Game
   Room's couch, the heads visible, the hands not) is a property of the room. Data-model + storylets + prose.
2. **The husband knowledge state** - oblivious -> suspects -> knows-and-hides -> knows-and-allows, plus the voyeur's
   physical/camera paths; the wife's knowledge of his knowledge.
3. **The finish outcome space** - the landing from the act + the pull-out decision + the state (intensity, dominance,
   limits); the body/mouth/face families from the non-penetrative acts; the Pull-out penetration-only; the facial's
   special resolves.
4. **No hardcoded cooldowns / state-driven variety** - the theme as a weight; the repetition broken by the actors'
   state and the scene/return progression.
5. **The flow invariant** - finish -> clean-up -> return/duality; the closing by the timeline or an explicit take; the
   discovery/sanctioned closings gated on the husband's knowledge.
6. **The verifier/staging** - the must-include/must-not blocking for the scene; the staging derived from the act.
7. **The dimensions/genesis/formulas** - the arousal seed from the preset/scene; the husband's dims with the knowledge
   state; the intensity routed to the finish; the limits/dominance to the submission moves.

**Evidence:** sessions 9608e39, ed4685f6; the round 1-4 harness runs; the decisions D-204..D-217. **Acceptance:**
per item a test, a new session on the republished build, the docs re-stamped. The first item is the location/cover
model.

---



## D-226 - the act budget is dynamic and it sets the starting rung (quickie vs long encounter)

**Operator, 2026-12-07:** "The actBudget will have an enhancement so that it is dynamic - a 2 budget is meant to be a
'quickie' urgent, so it can start at a higher rung, a 6 or 8 budget may start at lower rung have more slower
progression." And the earlier "it does not have to start at 1, it can start at 5. It can start anywhere."

**Ruled:** the budget and the starting rung are one parameter; a quickie (2) starts high, a long encounter (6/8) starts
low and climbs slowly; the start rung is the budget + the state (arousal/boundary/urgency/place), never a fixed band 1.
**D-213's band gate is retired** (`ladder:jump`, the `OpeningGate` first-act-band-1); Ruling B stands (any act the state
admits, the immediate anti-repeat only). The climb becomes a **preference** (the deeper admitted act, weighted by the
budget), not a gate.

**Evidence:** `c645aadc` - the Brief's budget 2 was a quickie but D-213 started it at band 1 (`act.gaze`); the band rule
denied `act.oral.him` (`band 1 -> 5`) and the spent budget reserved the finish, so the quickie never reached the act its
state admitted (arousal 44.96 vs the oral's 40.5 gate).

**Work:** (a) the gate removal (code: `LadderPolicy`/`OpeningGate` + the D-213 tests updated to the Ruling B shape);
(b) the enhancement - the budget derived from the situation/urgency and the start rung derived from the budget + the
state; the authored ActSituation budget remains the fallback until then. **No act is named anywhere.**

**Status: spec/design** (the gate removal is the prerequisite). **Acceptance: a new session on the republished build - a
2-budget brief starting at the state's rung.**



## D-234 - an open encounter's finish cut back to the party and changed the place (session 1d4bfe43 step 21)

**Observed (operator question, 2026-12-08: "is this a facade encounter?").** No: the plan is PRIVATE. Step 21 is
`finish.her`, `brief.actKind: private`, `sceneLocationId: bunkie-one`, encounter 2 open, scene 2 beat 2, PRESENT =
Becky + Dean only; the SCENE FRAME says "This encounter is already open: this beat is the next part of the same act, not
a cut back to the party and not a restart of the moment. Continue from what just happened" `[journal, 1d4bfe43 step 21
plan + prompt]`. The page instead opened in the GAME ROOM - the card game, Ken going up - i.e. the previous facade scene
replayed - and then moved the act to "his room off the back hall", the GUEST ROOM. The state after 21 has the wife and
the other man in `guest-room` and the husband in `game-room` `[journal, state after 21]`. The husband is not present at
the act, so it is not a facade encounter; it is a private finish staged after an illegal cut back to the party and in
the wrong room.

**Defects.** (a) The frame's "not a cut back to the party and not a restart" and "continue from what just happened" were
violated; the page replayed the step-19 game-room opening ("Deal me in, Marcus...") `[journal, step 21 render]`. (b) The
place drifted from `bunkie-one` (the plan, where step 20's lap act happened) to `guest-room`; the extraction wrote
`moved` to the guest room and the state followed the prose `[journal, step 21 facts]`. (c) The verifier did not catch
either: the frame's "already open" clauses are not in the contract (`brief.mustNotClauses: []`), the `Commitment` class
is soft, and D-229's place check is an opening-clause label match whose window missed the page's "game room"/"guest
room" mentions.

**Remedy options (not yet ruled).** (1) Carry the frame's "already open - do not cut back to the party, do not restart
the moment" into the contract as a must-not, and (2) a place-continuity check that reads the page's staged place against
the plan's place / the state (the whole-page label scan with the scene's own place exempt), or the state's place
agreement; (3) the broader verifier rewind check.

**Status: open, no code/content change.** Reported as the answer to the operator's question; awaiting the ruling on which
remedy to land.

**Follow-up evidence (2026-12-08, answering "did this happen on its own or did another issue corrupt the state?").** The
state was NOT corrupted before step 21. Step 19 gathered all three into the game room (the post-return party), step 20
opened a NEW encounter (2) with `brief.actKind: private` at the bunkie and left the husband in the game room, and the
state after 20 is exactly that: wife + other in `bunkie-one`, husband in `game-room` `[journal, states after 19/20]`.
Step 21's page is what moved them: it cut back to the game room (the step-19 party) and then staged the act in "his room
off the back hall", so the extraction wrote `moved` to `guest-room` and the state followed the page `[journal, step 21
facts/state]`. The verifier DID flag the cut-back: step 21 attempt 1 carries `[Commitment] mustIncludeMissing: Continue
the encounter already open: ... not a cut back to the party and not a restart of the moment`, but `Commitment` is a soft
class, so the step committed with the clause missed `[journal, step 21 VerificationJson]`. The D-229 location check fired
at step 20 attempt 1 (the page opened in the guest room against the bunkie plan) and the retry fixed it; at 21 the page
never labels its place ("his room off the back hall"), so the label check had nothing to match `[journal, step 20/21
VerificationJson; code DeterministicVerifier.CheckScenePlace]`.



## D-240 - wardrobe false-positive audit (open)

The operator reports "lots of wardrobe issues". D-228 (the stale adjusted detail beside [taken off]) and D-239 (the
removal false positive) are two classes fixed; the remaining candidates are the `namedNotWorn` false positive (a garment
mentioned as off/hook), the "Removed shown worn" real regression, and the extraction's garment facts. Open: audit the
last few sessions' `WardrobeContinuity` violations by evidence pattern, classify model false positive vs real regression
vs extraction miss, and fix each class (the filter/prompt/extraction). Evidence: `1d4bfe43` step 21's wardrobe proseAddition,
`deabdb94` step 15, `ad34b608` step 13.



## D-242 - the facade model: cover, approach, reaction, rare finish, brief continuation (open, designed)

**Operator brainstorm, 2026-12-08.** The three scenes (the kitchen counter grope; the game-room couch/blanket handjob
and quick mouth; the bar handjob to the wall) are **examples of expected outcomes, not a script**. The model:
the facade is **spatial** (a room's cover zone or a move to a covered receiver; the cover's capacity is the lever), the
actor **approaches** and **touches** (ass/hip/arm), the receiver **reacts** (allow / reciprocate / escalate /
reject - walk away or make the scene), the escalation climbs only as far as the cover/state/the husband's attention
allow, the **finish is rare but not restricted** (the cover/state/prose may find a way), and when the cover is not
enough the pair slip to the **brief** which **continues the same act state** (the handjob/blow job/finish) and returns
with the residue (the taste) while the wife resumes normalcy with the husband.

**Existing vs missing.** The cover zones (D-239) are read by the brief/verifier but **not** by the selection, the act
eligibility, the `ActSituation` facade's 2-budget/finish or the finish promotion; the `cover` fact is a generic `table`
and does not carry the zone/capacity. The ladder acts are all wife-initiated, so the other man's physical approach has no
act (`om.*` is verbal). The reactions exist as checks/outcomes but no touch act carries the allow/reciprocate/escalate/
reject check. The brief/finish/return pieces exist; the night's brief was taken by the publicfacade display and the
ladder was locked by the watcher/conceal (D-241 addendum). **Plan:** (1) the cover zone/capacity as a data-model input to
the brief/eligibility/facade budget/finish; (2) the other man's touch acts with the reaction check; (3) the cover-specific
facade acts and finish moves; (4) the brief continuation + return residue; (5) the reject/scene; (6) the selection/belief
links. **Not logged = not done; the model, not the example scenes, is the spec.**

**D-242 addendum - the interruption/room-change end and the prose focus (2026-12-08).** `SceneBoundary.InterruptionReason`
already closes on `discovered`/a `near-discovery {how: saw}`, while a heard/hearsay near miss is a risk raiser (S4 path
vii) `[code, SceneBoundary.CloseReason]`. The missing cause is the D-239 `Vantage`/`Sightline`: the bar/the fireplace/
the fridge; a character at a vantage with a clear sightline to the cover should write the sighting/near-discovery and
close the facade (`partial` -> the risk raised/de-escalation; `blocked` -> nothing). The `frame.near.miss`/the
`facade.almost-seen`/`publicfacade.almost-seen` are generic risk texture and do not name the room's vantage. The prose
focus (the thrill, the brazenness, the wife's duality, the desire-increasing beat) lives in the `publicfacade`/`facade`
contracts, the `the.public-facade` tendency, the `brief.return-composed`/`finishresolve.return` duality and the
`STATE IN WORDS`/`private`; the legacy `theme.public-facade.*` stages are retired. Plan item (3) in D-242; not yet
implemented.

**D-242 slice 1 - the cover capacity in selection (landed 2026-12-08).** `StoryletSelector.ApplyFacadeCover`: a facade
contact act is drawable only when the room's cover hides its family from the husband's vantage (`RoomGraph.ReadFacade`);
otherwise **`facade:no-cover`**, and the route is the cover/slip. `FacadeCoverCapacityTests` 3 + the selector/thread/
contract/D142 classes - **124 passed / 1 pre-existing red**. Pack unchanged; a republish is the acceptance. Remaining:
the room-graph interruption, the other man's touch/reaction, the finish under cover, the prose focus, the brief
continuation/return, the reject.

**D-242 slice 2 - the room-graph interruption (landed 2026-12-08).** `SceneBoundaryRequest` carries the `ScenePlace`/
the `AgentRoles`; `SceneBoundary.RoomInterruption` closes as `interruption` when a non-pair move lands in the beat's
place and the approver's authored vantage has a **clear** sightline to the pair's cover (the `cover` fact's zone by
kind, else the best facade zone); `partial` is the risk, `blocked` is nothing; fixtures without a place/roles no-op.
`StateCommitter` passes the place and the roles. `SceneBoundaryTests` clear/partial/blocked + the targeted classes -
**142 passed / 1 pre-existing red**. Pack unchanged; a republish is the acceptance. Remaining: the other man's touch/
reaction, the finish under cover, the prose focus, the brief continuation/return, the reject.

**D-242 slice 4 - the F3 display belief and the acceptance pack (landed 2026-12-08).** The 16 publicfacade/facade
display/touch acts are gated `not hidden(husband)` (in-force concealment): an aimed display cannot target a concealed
watcher; the first `seen`-loc form was invalid CEL (`location` is a path root) and was corrected. The 16 files were
normalized to the canonical entry ending (one newline after the closing fence; the extra newline was the DRAMA-SEED-001
that `pack-manifest` rejected). Pack `drama-core@1.9.69` (`cb9ab3ff...`), manifest valid, seeded. Targeted: **182 passed
/ 8 failed, all pre-existing and unrelated** (the `Synthetic` act, the `FacadeTableau` fixtures, the `PublicFacade`
`FakeCelState` perceptiveness gap/the notice/the tableau). No theme-reservation change needed (the gate makes the display
ineligible in the hidden state). Acceptance: republish the app + a new session on 1.9.69 - the om.touch entry, the
cover, the interruption, the finish under cover and the return are all reachable.

**D-243 - the act's mechanics name the staging position (landed 2026-12-08).** Session `2f921cd8` step 10
(`act.grind.her`) failed 3x: the act said "she is over him, naked"; the staging said "on her back beneath him; trousers
open, underwear aside". `ActStaging.Select` now reads `Mechanics.Body` and stages "over him" acts in the top positions
(`Cowgirl` first); the act's body now says the dress is up and the underwear pulled aside (code `4c` is the bare
exposure). Tests: `ActStagingTests.TheHerGrind_IsStagedOverHim_NotOnHerBack` + the staging/contract/brief classes 95/95 +
the pack/facade set 200/8 pre-existing. Pack `drama-core@1.9.70` (`1e1102eb...`, upgraded=1). Acceptance: a new session
on the republished app; the beat should pass attempt 1 with the conceal clause retained.

**D-244 - the party-end frame is timing based (landed 2026-12-08).** Session `2f921cd8` step 7 played
`frame.window.opens.last-guest` at 20:06 (the party just begun), writing "the last guest leaves". The frame now requires
`world.clock.hour >= 22` and weights its interest by the hour; the interruption frames (phone/approach/lock) remain
opportunity-only. Tests: `FrameWindowTimingTests` + the frame/staging/selector set **234 passed / 10 failed**, all
pre-existing (the 8 facade/pack reds + the 2 superseded `StoryletSelectorTests`). Pack `drama-core@1.9.71`
(`2e03b423...`, upgraded=1). Acceptance: a new session - the last-guest cannot play at 20:06; only at 22:00+.

**D-245 - the act budget counts the pair's acts, not the world/frame beats (landed 2026-12-08).** Session `2f921cd8`:
the step-7 `frame.window.opens.last-guest` (a world beat) spent the second act beat (`PairSceneState.BeatsInScene` counts
every committed beat), so the step-8 brief printed `beatsRemaining 0` and `conceal.watcher.take.reluctant` (the observer
watch, `intentMatch: true` as a non-act) took the beat and separated the pair. `PairSceneState` now carries
`ActBeatsInScene` (the `intimacy-step` count); the brief's `BeatsRemaining` and the selector's escalation/finish cadence
use it; the `BeatNumber` keeps the all-beats. Tests: the `PairSceneState` and `SceneBriefBuilder` act-budget tests + the
scene/selector set **207 passed / 1 pre-existing**; the broad set **243 passed / 10 failed**, all pre-existing. The fix is
code (republish); the pack is `1.9.71` (the D-244 content). Acceptance: a new session - the act after a world frame is
still available and the observer watch is not the beat while it is.

**D-246 - the scene's situation theme is exempt from the slot incompatibility (landed 2026-12-08).** Session
`2f921cd8` never played a facade beat though the scene kind was already `Facade`: the `theme.public-facade.spark` was
blocked `slots-full` (the fling held the dominant; both `scene-transforming`) and its roll missed, so every facade act
failed `fact:theme-ignited`. `ThemeIgnition.Plan` now takes a `situationTheme` (the selector passes `public-facade` for a
facade scene); the situation theme skips the slot refusal, takes the free secondary, and is forced caught. Build 0 errors;
the scene/selector tests unchanged except the 3 pre-existing reds; the theme suite's 9 reds are pre-existing (a
`cover.pair.take` tag attempt was reverted - the cover must come through the theme's focus acts). Pack `1.9.71`.
**Remaining (D-247):** the facade acts' cover/at-table path (`cover.pair.take`/`world.at-the-table`).

**D-248 - the display's husband is background, and its stop is the reaction (landed 2026-12-08).** Session `090d789d`
step 3 `display.kneel` failed 6x: the husband was rendered (`renders: true`) although the mustNot forbids his seeing the
display, so his private claimed the sighting (`knowledgeOutsideView`); and every attempt overran the stop into the party
(`stopOverrun`). All three variants now set the husband `renders: false`, stop on the other man's reaction ("the scene
ends there"), and the mustNot adds "the scene continuing after the display". Pack `drama-core@1.9.72`
(`72012970...`, upgraded=3); the pack/staging/scene set 95/95. Acceptance: a new session - the landing is the last thing
on the page; the husband's private never claims the sighting.

**D-249 - the fling admits the exhibitionism as a companion theme (landed 2026-12-08).** Operator ruling: the wife's
display during a fling is coherent. `CompatiblePairs` gains `("fling", "exhibitionism")`; before it the fling dominant
refused the exhibitionism `slots-full` with the secondary free (the allowlist had only the public-facade/wife-reawakening
pairs). Test `ThemeSecondaryActsTests.AFlingDominant_AdmitsTheExhibitionismIntoTheFreeSlot` (caught, secondary); the theme
suite 19 passed / 9 pre-existing reds (the class table, the exhibitionism formula, the arc/sanctioned gates, the five
secondary-slot tests). Code (republish); no pack change. Acceptance: a new fling night's exhibitionism ignites; the
display family has its theme. The wider composed-contract/selection/repair break is unchanged.

**D-250 - the standing acts are staged standing (landed 2026-12-08).** Session `090d789d` step 10 `act.grind.through-cloth`
(facade): the staging said "on her back ... the fall onto the bed" though the act's body is "her hips pushed into his"; the
facade's shared-space mustNot made the writer relocate to the potting shed (and overrun to 1186 words). `ChooseForAct` now
reads the standing mechanics ("pushed into his") and stages Standing/Against the Wall/Seated Lap; the Clause transition is
position-neutral ("the turn, the step, the push, the drop down"). Test
`ActStagingTests.TheClothedGrind_IsStagedStanding_NotOnTheBed`; the staging/contract/brief/D142 set 111/111. Code
(republish); pack 1.9.72 unchanged. Acceptance: a new facade night stages the through-cloth standing in the shared space.

**D-251 - the page is bound to the plan's place; the shared transition is minimal (landed 2026-12-08).** Session
`090d789d` step 12: `locationDrift` (the page opened in the Kitchen; the plan's place was the Living and Dining Room) and
the staging must-include (the through-cloth's "The cloth stays ... Nothing comes off" vs the prose's bare skin). Root:
D-250's `ActStaging.Clause` transition "the turn, the step, the push, the drop down" was a GLOBAL wording change. Fix:
the transition is "the turn, the step, the push" (the drop down removed); `SceneBrief.PlaceLabel` + the builder's
`place.Label` + `Render` prints "The place: {label}. The page stays in this place: do not open or move the beat
elsewhere." Test `SceneBriefBuilderTests.TheBrief_BindsThePageToThePlansPlace`; the set 196 passed / 1 pre-existing red.
Code (republish); pack 1.9.72. Acceptance: a new session - the page stays in the plan's place; the cloth stays.

**D-252 - the composed regression matrix; the watchful base leaves the wife's page (landed 2026-12-08).** (1)
`ComposedPromptMatrixTests` composes the real payloads across the five failures: the display husband background; the
clothed grind Standing + "The cloth stays" (no bed); the her-grind Cowgirl (no "naked"); the party-end frame late
(`world.clock.hour >= 22`); the watchful check's own instruction. (2) `husband.watchful`'s base `mustInclude` (the
husband's "Keep half an eye on her") applied to every position; the wife's page carried it while the husband's page
carried `falls-flat`. The base is emptied; the check's outcomes carry the instruction. Set 201 passed / 1 pre-existing;
pack `drama-core@1.9.73` (`c94fe466...`, upgraded=1). Acceptance: a new session - the wife's page is the watched side.

**D-254 - the place line is inside the frame's budget (landed 2026-12-08).** D-251's place binding pushed the frame to
1603/1600 (`DRAMA-BUD-001`, `EngineSettings.sectionBudgets.frame`). The line is shortened to "The place: {label}. Stay
here." rather than raising the budget; the location-drift check still enforces the place. Test
`SceneBriefBuilderTests.TheBrief_BindsThePageToThePlansPlace` (the "Stay here"); the matrix/brief/prompt-budget set 66/66.
Code (republish); pack 1.9.74 unchanged.

**D-255 - the step-details word count cannot crash; it counts the close (landed 2026-12-08).** Session `090d789d`
crashed the popup with a NullReferenceException (`DramaTranscriptBuilder.WordsOf`, line 252): `BuildNarrative` returns
null for an empty scene and `WordsOf` called `text.Length`. It also undercounted (scene only, not the summary/close:
8 vs the expected 9). Fix: `WordsOf(string?)` -> 0 for null/empty; `WordCount` counts the scene + `StepProse.Summary`;
the fixture omits `summary` when absent. Tests: `DramaTranscriptWordCountTests` (the empty-scene/no-private = 0; the 9
passes); the word-count/workspace/StepProse set 41/41. Web (republish). Acceptance: clicking a no-prose step's details
opens the popup with the right count.

**D-256 - the situation themes admit the exhibitionism (landed 2026-12-08).** Session `a68df937`: still no display after
the first; its only live theme was `brief-disappearance` (scene-opening dominant), and the exhibitionism was refused
`slots-full` with the second slot free - D-249 had named only the fling. `ThemeIgnition.CompatiblePairs` gains
`("brief-disappearance", "exhibitionism")`. Tests
`ThemeSecondaryActsTests.ABriefDisappearanceDominant_AdmitsTheExhibitionismIntoTheFreeSlot` + the D-249 fling test pass.
Code (republish); pack 1.9.74 unchanged. Acceptance: a night whose dominant is a situation theme ignites the exhibitionism
into the secondary; displays keep coming after the first. The other situation themes can be named the same way.

**D-257 - the wife-reawakening is removed from the pairings (landed 2026-12-08).** Operator ruling: the wife-reawakening
is not a companion. `CompatiblePairs` loses `("public-facade","wife-reawakening")` and
`("exhibitionism","wife-reawakening")`; the table is public-facade/exhibitionism, fling/exhibitionism (D-249),
brief-disappearance/exhibitionism (D-256). The operator-examples test's "deleted" list is corrected (brief-disappearance
is live, not deleted). Theme suite 20 passed / 9 pre-existing reds; the pair tests pass; the compatibility-table test
passes. Code (republish); pack 1.9.74 unchanged.

**D-258 - three verifier/contract defects refused a correctly staged lap act (landed 2026-12-08; session `a68df937`
step 16).** The night's first act of a NEW encounter (`act.penetrative.lap` at Bunkie One) failed `DRAMA-VER-001` after
three attempts with three violations `[journal, a68df937 step:16:1]`. The prose (attempts 2/3) did stage the lap
penetration; the failures were contract/verifier defects, not a missing act:

1. **`[Commitment] mustNotPresent "he comes"` fired on "If he comes back".** The forbidden phrase is the climax, the page
   used the husband's return. The contiguous matcher reduced the clause to "he comes" and the motion particle "back"
   continued it, but `ContainsPhrase` still matched. Fix: a short pronoun+verb clause is a complete predicate; a match
   continued by a motion particle (`back`, `to`, `into`, `in`, `through`, `along`, `around`, `round`, `home`, `forward`,
   `down`, `up`, `past`, `by`, `across`, `off`, `away`, `out`, `near`, `closer`) is a different verb phrase and does not
   fire. The object forms still fire ("he comes on her", "he comes inside her"); noun clauses are untouched ("a kiss on
   the cheek" is still a kiss). `DeterministicVerifier.MustNotFires` / `ContainsStandalonePhrase`; tests
   `MustNotPhraseTests.HeComesBack_IsNotTheClimax`, `HeComesToHer_IsNotTheClimax`, `HeComesAtTheEndOfItsClause_IsStillCaught`,
   `HeComesOnHer_IsStillCaught`, `ANounPhrase_IsNotChangedByThePredicateRule`.

2. **`[Staging] mustIncludeMissing` refused the act although the model's own evidence said "the move is rendered".** The
   whole staging (position + the way into it + control + exposure + body naming + stay) was ONE must-include; the model
   found only the body naming missing (attempt 2: "the prose names his cock but never her pussy") and quoted the
   `Staged:` clause, so `VerifierOutputParser` promoted it to the hard `Staging` class and the act was refused. Fix:
   `ActStaging.Clauses` returns the staging as SEPARATE must-includes (short `Staged: <position>` first), and
   `ContractBuilder` adds each; only the short position clause starts with `Staged:` and is the hard class, the rest are
   ordinary repairable must-includes. Tests `ActStagingTests.TheStagingClauses_SeparateThePositionFromTheOtherInstructions`,
   `VerifierOutputParserTests.ABodyNamingMiss_IsNotPromotedToStaging`, and the adapted
   `SceneFrameContentTests.Contract_AnActBeatCarriesItsStaging_FromThePlaceAndTheActsCode`.

3. **The relocation clause and the new-scene brief fought the page's continuation, and the new encounter carried the
   previous encounter's history.** The clause said "leaves where this beat started" while the beat's own place IS the
   destination (the brief prints Bunkie One), so it read as a no-op; the brief said "not a continuation of the last one"
   while the page must continue from the previous page; and the last-five-beats `INTERACTION HISTORY` on a scene-opening
   act was the PREVIOUS encounter (the phone, the husband at the door), which the writer replayed instead of walking
   from the hall. Fix: `RelocationClause` names "where the previous page left them"; the brief says "not a replay of the
   last encounter. The page still continues from the previous page's last sentence"; and the orchestrator omits
   `INTERACTION HISTORY` on a scene-opening encounter act (`SceneMemory` carries the previous page). Tests
   `SceneFrameContentTests.TheSceneFrame_ReadsOpenOpeningAndNone_FromTheOpenFlagNotTheSceneNumber` (the new sentence);
   the prompt/contract/orchestrator set 136/136.

**Evidence.** Session `a68df937` step 16 plan: `StoryletId act.penetrative.lap`, `SceneLocationId bunkie-one`,
`ArrivedAgentIds [wife, other]`, `Brief.SceneOpens true`; the three attempts' prose and verifier answers are in
`DramaLlmCalls` for `a68df937...:step:16:1`. The act should now COMMIT on the first attempt: the position clause is
present ("she came up onto her knees over his lap"), the body-naming miss is a soft Commitment, the "he comes back"
false positive is gone, and the relocation miss (a true writer miss) is a soft deviation rather than a hard `Staging`
refusal. **Not fixed here:** the page still replayed the previous encounter's dialogue (the writer-level continuity
failure D-237); the history suppression removes its fuel, but only a night proves the writer now walks from the hall.
**Targeted run:** the changed classes green (142/142; the core four 53/53); in the wider verifier set
`CloseRelocationTests.ACommittedCloseThatRelocates_JournalsTheNamedDeviation` and four
`ProseContradictionRepairTests` that count scene requests through `StartsWith(SceneTemplate)` are red - both are
pre-existing test-helper/journal paths none of these edits touch (`DramaLlmDoubles`' own comment says the substituted
scene system does not start with the template, and the must-not repair in the test still made its two attempts). They
are reported separately, not claimed as passes.
**Pack unchanged** at 1.9.74 (code only). **Acceptance:** a new session's first act of a new encounter commits on
attempt 1 and the page shows the walk to the private place.

**D-258 - the facade chain is authored; the blockers are the theme and the arrangement (landed 2026-12-08).** The entry
`publicfacade.slip-aside` writes `facade-stepped-aside`; `publicfacade.composed-return` reads it. Test
`ComposedPromptMatrixTests.TheFacadeChain_SlipAsideWritesTheFact_AndTheComposedReturnReadsIt` passes (7/7). Blockers: (1)
the public-facade theme live (D-246/republish); (2) the wife must NOT be together with the husband when the slip-aside runs -
`world.at-the-table` (the husband beside the wife) contradicts it. The fix is the scene arrangement/selection, not a new
act. Acceptance: a facade night with the theme live and the wife not beside the husband shows the slip-aside then a
composed-return beat.

**D-259 - an untagged scene render is the scene (landed 2026-12-08).** Session `a68df937` step 17 `finish.her` committed
`scene: ""` while the stored render had a 3,563-char scene: the model returned it as plain prose without `<public>` tags;
`RepairLoop` took `SceneText(rendered.Record.Public)` (empty) instead of the raw reply, the verifier saw a null scene, and
the repair rewrote fragments. Fix: `RenderSceneAsync` falls back to `SceneText(rendered.Call.ResponseText)` when the parsed
`Public` is blank. The live step-17 row was corrected too (`RendersJson.scene` = the stored render) so the session can
continue. Code (republish); the data fix is one committed row.

**D-260 - the exhibitionism is a FACILITATOR, not a slot theme (landed 2026-12-08).** The operator's ruling: the display
is the layer that makes the situation likelier, not a competing theme. ThemeIgnition.IsFacilitatorTheme("exhibitionism")
is the one reading; the spark skips the slots-full branch, takes no slot when caught (IgnitedTheme/IgnitedSlot stay
null), its own draw decides (never forced), and the three companion pairs were deleted, so CompatiblePairs is empty.
Evidence: ThemeIgnitionTests.TheCompatibilityTable_MatchesTheOperatorsExamples,
TheSlots_GateTheClass_AndAllowASecondCompatibleTheme, ThemeSecondaryActsTests.AFlingDominant_* and
ABriefDisappearanceDominant_*; theme suite **20 passed / 9 pre-existing reds** (the class table, the exhibitionism
formula, the arc/sanctioned gates, the five secondary-slot tests). It was not in DECISIONS.md; the entry is added now.
Open recorded there: the display repeat and the "no slot" reading below are the next slice.

**D-261 - the display's EASE is state; the repeat is per FAMILY (landed 2026-12-08).** Operator ruling (state-only ease,
family repeat). (1) Every display.* (19) now writes dd(agent(wife).affect.thrill, 5),
dd(agent(other).affect.arousal, 4) and dd(dyad(wife, other).attraction, 2) - the wife half of the
exhibitionism/public-facade/rief-disappearance sparks, his appetite in om.touch's reaction, and the
world.commit.a-private-room gate - so the situation gets likelier and is never forced. (2) D-194's once-per-encounter
display cap is narrowed to the display FAMILY (DisplayFamilies): a displayed fact's what reads the family
(kneel/kneel.daring -> kneel), the selector's reservation and AgentDirector.Decide skip only a consumed family,
so a different display can show again in the same encounter while the per-what fact still stops the same one.
Pack **drama-core@1.9.75** (dd21682c..., 875 entries), drama-seed upgraded=19. Tests: DisplayEaseTests 3/3,
DisplayContentTests 12/12, ReactionRoundTests 5/5, PackValidityTests green, AgentDirectorTests green except the
pre-existing TheDirector_DoesNotProposeAnActTheManagerWouldVeto (reproduced with the old broad gate). Acceptance: a
session on the republished app + 1.9.75. **Open:** the other man's response chain - the display -> om.touch ->
accepted/refused, one answer per display family.

**D-262 - the display is an exchange: his answer is om.touch (landed 2026-12-08).** Operator: item 2 of the facilitator
handoff. New fact type `display-answered` (`a` wife, `b` other, `what` the display, `how` taken|refused);
`om.touch` becomes the answer: its gate is
`count(fact('displayed', {a: wife, b: other})) > count(fact('display-answered', {a: wife, b: other}))`, so the answer
opens only while a display is unanswered and a NEW display (another family) reopens it. `lands` writes
`display-answered {how: taken}` beside the `facade-cover-touch` + the `intimacy-step 1f`; `falls-flat` writes
`{how: refused}` beside the `advance-refused` and ends the encounter. Tests: `DisplayAnswerChainTests` 2/2,
`OmTouchReactionTests` 6/6, the pack/display/ease/round set 34/34. Pack **`drama-core@1.9.76`** (`3763f995...`,
876 entries), `drama-seed` `inserted=1 upgraded=1`. Pre-existing wider reds unchanged (the 2 `StoryletSelectorTests`,
the `AgentDirectorTests` veto fact, the 3 `PublicFacadeCompleteTests` fixture gaps). Acceptance: the republished app +
1.9.76 - the display lands, his answer follows, `display-answered` is journaled.



## D-290 - her peak is not a beat (OPEN: owner ruling)

Session `a3290526` recorded `wife-orgasm` at 11, 33, 34 and `shared-pleasure` at 36 `[journal]`, but every encounter ENDING was `finish.him` (11, 17, 37) - no `finish.her` beat. Her finish is an ordinary candidate; his is the reserved one at the budget-spent beat `[code]`, and the 2-act `brief` leaves no room for hers. Options: (a) the budget-spent finish reserves the best eligible finish (hers when her arousal is high) so her peak can end the encounter; (b) a her-peak beat is promoted before the budget is spent (keeps his finish and adds hers) - recommended; (c) content-only, her peaks stay inside his beats. No code until the ruling.



## D-296 - the time shift/montage to a later appointment never functioned (OPEN, operator report 2026-12-09)

**Evidence.** Session `6dfc7865` `[journal]`: 25 beats, elapsed 7-22 min each, `time.source = Draw`, `montageMinutes = 0`; the clock never jumps. `TIME-SYSTEM-DESIGN.md` §9: Phase A (record) is built; Phases B (cue/midpoint), C (bands), D (rescale) and E (horizon) are open. The only functioning jumps are the `ArenaChooser` montage of a *passed activity* to its close and the `DayCycle` night skip `[code]`. `secret-meeting` has `a`/`b`/`place` and no time, so an appointment cannot name when `[code]`.

**The operator's requirement.** *"the next beat should not be the appointment scene, it should be combined with c and d so 'time passes', it can also have the wife's internal anticipation for the appointment, also new item that was in the original design but never come out as functioning is time shifting - the engine goes in its 10-15 minute time boxed slots."*

**Proposed.** (1) the appointment carries `atMinute` + `place`; (2) the close leaves a 2-4 beat social window (the wife/husband/group beats, Q5(c)/(d)); (3) a declared-skip/montage beat advances to the appointment with `TimeSource.Skip`, journaled (`time-jump` + the cue), the drift applied over the skipped minutes, and the wife's anticipation in the prose; (4) the appointment scene opens at `atMinute`; (5) the skip is clamped by the night's horizon/timetable.

**Open:** the fact shape (`secret-meeting` + time vs a new `appointment` fact), the lead before the appointment, the max skip, whether the skip is a beat or a pure montage, and the D-006 Phase B/C dependency (cue/midpoint + band law) - the appointment skip can be a narrow Phase D slice without the full rescale.



## D-298 - the finish-pending place override moved a world beat off its own place (landed 2026-12-10)

**Evidence:** session `6b17084d-1992-48a1-b919-d2b4b6d2c55f` step 8 failed with `DRAMA-CFG-002`: *"Step '6b17084d…:step:8:1' of storylet 'world.misses-the-couple' has 1 engine position(s) (guest-1), but none of those characters is at the scene location…"* `[journal]`. At head step 7 the wife, the other man and the husband are in **game-room**; `guest-1` is in **living-room** `[journal]` (`drama-state`). The step's debug events show the scene kind **facade**, act budget 2, 2 acts landed, `finishPromoted=false` `[journal]` (`DramaBudgetSpent`), the arena choice `drinks` (living-room), the storylet `world.misses-the-couple` eligible with `bindings {background: guest-1}` and drawn `[journal]` (`DramaStoryletSelected`), and the contract issued for `guest-1` `[journal]` (`DramaContractIssued`).

**Root cause:** `sceneContext.FinishPending` was true (budget spent, no his-finish, finish allowed), so the 2026-11-29 finish-place override moved **every** selected beat's scene to the wife's place (`game-room`). The finish itself could not be promoted — `finish.him`/`finish.her` failed `finish:no-permitted-move` `[journal]` — so the selector drew the world beat that owns the living-room absence, and the override stranded its bound guest. `RepairLoop.ScenePositions` then correctly refused a step whose only engine position is not at the scene.

**Landed (code only):**
1. `DramaStepOrchestrator.FinishBeatSceneLocation` — the place override applies only to a beat tagged `finish`; a world/non-finish beat keeps the place selection resolved for it.
2. The prose-presence-move exemption (`IgnoreProsePresenceMoves || finishPending`) is likewise gated on the finish beat rather than the pending flag.

**Tests:** new `FinishBeatPlaceTests.OnlyAFinishBeat_TakesTheFinishOverridesPlace` (a world beat in the living room returns null; a finish beat returns the wife's game room; no pending returns null); `DramaStepOrchestratorTests` + `FinishReservationTests` + `SceneLoopTests` **21/21**; build 0 errors.

**Acceptance:** republish and retry step 8 / start a new session — `world.misses-the-couple` renders in the living room with `guest-1`, no `DRAMA-CFG-002`; the pending finish stays available for the pair's next beat.

**Open:** the finish was pending but had no permitted move (`finish:no-permitted-move`) — the scene-exit / finish-route behaviour is D-284/D-290 territory; the world beat is a legal interstitial and is not the cause.

**Correction (D-299, same night):** the finish-pending flag itself was **false**. The two acts the budget counted (`act.gaze` 1a, `act.bare-skin` 2a) landed under the **Open** kind; the facade's 2-act budget counted them when the kind changed at step 7. D-299 fixes the count; D-298 remains the defensive rule that a finish-pending **world** beat is never moved to the finish's place.



## D-307 - the verifier can see the previous page, and a rewind is reportable (filed 2026-12-10 - LANDED 2026-12-11; increments 1+2; the severity Q2 is open; a night is the acceptance)

**Evidence.** `VerifierRequest` carries the contract, the render, the perceived context, the checks and the wardrobe - not the previous page or the placement `[code, IDramaVerifierClient.cs; VerifierPromptTemplate.BuildUserPrompt]`. The previous page already exists and is fetched for the writer (`SceneMemory`) `[code, DramaStepOrchestrator.BuildSceneMemory]`. `VerificationClass.Continuity` exists and is `RejectStep`; it is reached only by the act continuation (a parser promotion keyed on `ContinueEncounterClause`) and the facade sightline `[code, VerificationRecord; VerifierOutputParser; DeterministicVerifier]`.

**The ruling.** None yet - this item is the *implementation of a check* and its severity is **Q2, still open**. The design is ready; the policy is the decision.

**What to change (code).**
1. `VerifierRequest` gains `PreviousPage` (the tail) and `Placement` (agent -> place, plus the open act); `DramaVerifierClient` and `VerifierPromptTemplate` render a short "THE PREVIOUS PAGE ENDED HERE" / "WHERE EVERYONE IS" block. The data is already assembled for the writer.
2. A `Continue:` prefix on the continuation clause and a parser promotion by prefix to `Continuity` (the `Staged:` precedent `[code, VerifierOutputParser]`), so the class is reachable without matching a whole sentence. (`RepairLoop.IsMissedNonLandingClause` does not downgrade it: no resolved check resolves to the `Continuity` class, so `sawClass` is false.)
3. **The severity (Q2):** advisory first (`Commitment`/`AcceptWithDeviation`) for one night to measure false positives, then promote to `Continuity`/`RejectStep`; the `locationDrift` kind is promoted from `Presence` to `Continuity` under the same ruling. The repair message already re-sends the original prompt (which carries SCENE MEMORY), so a reported rewind is repairable.

**Tests.** `DramaVerifierClientTests.TheRequestCarriesThePreviousPageAndThePlacement`; `VerifierOutputParserTests.AContinuationPrefix_IsPromotedToContinuity`; `VerifierFeedbackTests.TheRepairMessageCarriesTheOriginalPrompt`; a scripted verifier fixture returning a rewind; `DeterministicVerifierTests` for the `locationDrift` class change if it is promoted.

**Acceptance.** A night with zero rewinds and at least one journaled continuity miss that the writer fixed on repair (proving the check is not a no-op); the policy change then lands on that evidence.

**Open.** Q2 (advisory vs hard; the `locationDrift` promotion). The previous-page tail length and the placement's shape are the implementer's.

**Night evidence (session `10ce57e1` step 15, pack `1.9.106`).** The deterministic `locationDrift` fired on renders 1 and 2 - *"the page opens in 'Kitchen', but the beat is in 'The Den - Other Man's Overnight Room'"* - and the step committed: `Presence` is `AcceptWithDeviation` and `RepairLoop` does not repair it `[journal, step 15 VerificationJson; code, RepairLoop.Repairable]`. The committed page re-opened in the kitchen and replayed the previous page's lead-in. **This night is the evidence for the severity decision**: a caught place drift (and a detected rewind) must at least be repairable; the recommended increment is `Continuity`/`RejectStep`, with the `locationDrift` kind promoted in the same change. The contract defect that triggered the replay is D-312.

**Landed (2026-12-10, the first increment; D-312).** `DeterministicVerifier.CheckScenePlace` now emits `VerificationClass.Continuity` (was `Presence`), so the policy's `RejectStep` applies and `RepairLoop` re-renders the page; `VerificationRecord.LocationDrift`'s comment records the class and the night. `DeterministicVerifierTests.ASceneOpenedInADifferentRoom_IsAContinuityViolation` proves it; `RepairLoopTests` **13/13**. **Still to build:** the previous page and the placement in `VerifierRequest` (increment 2), so the model can judge a rewind the label scan misses. **Acceptance (owed):** a new session - a page that opens in another room is repaired, not shipped.

**Landed (2026-12-11, increment 2).** `VerifierRequest` gains `PreviousPage` (the writer's SCENE MEMORY tail), `Placement` (agent -> recorded place) and `OpenAct`; `RepairLoop.BuildVerifierRequest` fills them from the `ScenePrompt`'s memory section, the `Presence` locations and the open-scene plan - no orchestrator change, the data was already assembled for the writer. `VerifierPromptTemplate.BuildUserPrompt` renders `previousPage`/`placement`/`openAct` in the verifier's JSON. The continuation clause now carries the `Continue:` prefix (`ContractBuilder.ContinueClausePrefix`) and `VerifierOutputParser` promotes a missed clause **by that prefix** to `Continuity` (the `Staged:` precedent), so the class is reachable without the whole sentence. `DramaVerifierClientTests.TheRequestCarriesThePreviousPageAndThePlacement`, `VerifierOutputParserTests.AContinuationPrefixOnly_IsPromotedToContinuity` plus the parser/RepairLoop/scene-frame/prompt batch **72/72** `[code, test run tmp/test29.log]`. **Open:** the severity Q2 (advisory vs hard) and the night acceptance; no pack change.



## D-315 - the watcher husband path: the concealed watcher is left behind, the follow is after the finish, and the response never reaches the page (OPEN - plan `WATCHER-HUSBAND-PATH-PLAN.md`, 2026-12-11)

**Goal (operator, 2026-12-11):** fix the watcher husband watcher path. The concealed watcher (`conceal.watcher.take/follow`) must stay co-located with the pair through their relocation, be rendered as the husband (never a background guest), witness the act, reach the S4 `watch-response`/`watch.*` beats while the ladder continues, and a discovery must be a decided perception, not a closing-only assertion.

**Evidence (session `6b17084d` steps 11-14):** step 11 `conceal.watcher.take.reluctant` bound husband=Ken but the page gave the watch to **Marcus** and moved Ken to the hall; the engine wrote `concealed(Ken)` + `thread-start watch`; step 12 the pair relocated to the garden (`act.penetrative.lap`, `intimacy-step 8f`), Ken stayed in the hallway, so `WatcherPass.Witnesses` (co-location + perception) never saw a witness and **no `watch-response`/`watch.*` ever played**; step 13 her finish; step 14 `conceal.watcher.follow` was selected only after the finish, the page again gave the follow to Marcus and staged a **discovery** the plan's must-not forbids, and the `discovered`/`found-out`/`husband-stance refuses` prose facts applied while the closing was the only explicit statement. The `watch` lane itself worked (D-241: concurrent, ladder not locked); the watcher was simply left behind and never witnessed. The step 5 `husband-stance` is misattributed to **Dean** (`a=a9e0`), not Ken.

**Plan:** `WATCHER-HUSBAND-PATH-PLAN.md` - the five-stage path (take/follow/witness/response/render), the evidence, the root causes, the operator decisions (D1 the follow at the move vs the private relocation; D2 the response cadence; D3 the discovery split; D4 the open stag calibration; D5 the wrong-agent husband-stance), the phases and the acceptance.

**Landed first slice (2026-12-11, code only):**
1. **D-313 verified across the family**: all six `conceal.watcher.*` contracts name the bound husband and forbid the background substitute (`WatcherContractTests`, 6/6).
2. **D1-a - the follow is reserved at the pair's relocation.** `StoryletSelector.ApplyWatcherFollowReservation` runs before the finish reservation; when an eligible `conceal.watcher.follow` exists it takes the beat and the finish waits one beat. The follow's salience is floored to 1 (its envelope/tendency can zero it); the reservation must still reach the draw.
3. **D-241 in both directions.** `SceneThread.IsWatcherLane` + the `ApplyThread` spare keep the watcher's take/follow/response eligible under the pair's live escalation/conflict, not only the ladder under a live watch.
4. **D5 - the wrong-agent husband-stance.** `HusbandStanceBinding.KeepForTheBoundHusband` discards a `husband-stance` whose `a` is not the bound husband; `RunProseGateAsync` applies it to the extraction facts.
5. **D2 - the response reaches the page.** `SelectionRequest.WatchResponsePending` is true only for the step after a `watch-response` fact was committed; `ApplyWatchResponseReservation` reserves the matching `watch.*` beat (salience floored to 1) and excludes the rest with `watcher:response-reserved`. The orchestrator derives the flag from the head facts (`WatcherPass.ResponseFactType` at `journal.StepIndex - 1`). The response is one-shot: the next step is the `watch.*` beat, then the flag is false.
6. **D3 first slice - the discovery must-not by fact family.** `MustNotFactFamilies` maps a clause's subject to the fact family it names (`discovery` -> `discovered`/`found-out`, `confession` -> `confessed`, `touch` -> `forbidden-touch`); `FactReconciler.ViolatedMustNotClause` checks it before the lexical evidence rule. Step 14's `discovered {what: him inside her}` (evidence: the sighting) now writes `mustNotPresent` and is rejected, not committed as an addition.
7. **D3 remainder first slice - the recap cannot carry the forbidden discovery.** `SummaryGuard.Forbidden` checks the close recap for discovery phrases (`walked in on`, `caught them`, `saw them together`, ...) when the beat's must-not names a discovery; the recap is discarded (`summary:forbidden-discovery`) and never fed into the next beat's `SceneMemory`. The exempt beat is `watch.confront`, whose own contract decides the discovery.
8. **D3 scene-text slice - the prose's own discovery vocabulary.** `DiscoveryProse` realizes the UNQUALIFIED clause "a discovery of the affair" on the shared scene/positions (`walked in on`, `caught them`, `stopped cold`, ...); `DeterministicVerifier` writes the `mustNotPresent` violation on those words. The qualified `watch.*` clause (the `watch.confront` exception) and the `watch.confront` scene are untouched.
9. **Phase 2b - the follow is place-agnostic and movement-aware (session `52b3225c` step 17).** The `conceal.watcher.follow*` must-include no longer says "moving through the house to the room they have gone into" (the pair may be on a bench in the garden); the `ContractBuilder.ArrivalClause` says "comes to where the others are" and explicitly allows a doorway, a turn, or a step out into the garden; and `DeterministicVerifyRequest.DepartureLocationIds` (from the plan's `ArrivedAgentIds` + the head state) lets the page open at the movement's departure (the den) without a `locationDrift`. The page in `52b3225c` actually followed him correctly ("He had come out of the utility room … and out through the garden door"); the room-centric contract was the defect.
10. **The watcher-only response's contract ownership and the wardrobe false positive (session `52b3225c` step 24, `watch.pretend`).** Two independent blockers:
    a. The D-161 appointment clause was added to the storylet's shared contract whenever the promiser was merely **bound**; on `watch.pretend` only the watcher renders, so "The appointment is still coming: Dean promised Becky…" landed on the watcher's scene and failed the step. The clause now surfaces only when the promiser is a **rendering role** in the beat (`storylet.Payload.Roles` `Renders` + the binding); a watcher-only beat cannot owe another man's promise.
    b. The model verifier's `wardrobeStateRegression` on the attempt-2 page ("in her lace and nothing else — dress recorded Removed, shown worn") was a **false positive**: the dress is Removed and the page never names it. `WardrobeContinuityFilter.IsUncorroboratedRemovedShownWorn` drops a Removed-shown-worn claim whose quoted prose does not contain the removed garment; a real "her dress smoothed down" keeps it.
    The step-24 `FailureJson` was exactly these two; the page's wardrobe was otherwise correct.

**Tests:** `WatcherContractTests` 6/6, `WatcherFollowReservationTests` 4/4 (including the ordering: the follow before a simultaneously-pending response, the response after the follow), `HusbandStanceBindingTests` 2/2, `WatcherResponseReservationTests` 2/2, `FactReconcilerTests` 23/23, `SummaryGuardTests` 4/4, `DeterministicVerifierTests` (the verifier/reconciler/contract batch **54/54**, including `AMovementBeat_MayOpenAtItsDeparture_WithoutALocationDrift`), `WardrobeContinuityPromptTests` (the uncorroborated Removed-shown-worn drop, 6/6), the commitment/orchestrator batch 34/35 (the 1 red is the known pre-existing `ConcurrentArenasTests` no-private-room); the watcher/finish/S4/orchestrator batch **94/94**; the wider selector batch **130 total / 124 passed / 6 pre-existing reds** (`SceneThreadTests` 3: the known `APreSceneActAvailable` plus 2 `consent:none`; `StoryletSelectorTests` 2; the known 1). Build 0 errors. **Separate reds:** the reconciler/contradiction batch also ran `ProseContradictionRepairTests` and 2 failed on the scene-request count in the verifier-repair path (`Expected: 2, Actual: 0`); that is the repair-harness path, not the fact-family classifier, and is recorded here rather than folded into the D3 claim.

**Open:** Phase 6 (the open stag, D4), and the acceptance night — the `52b3225c` watch-route session reached the follow at steps 14-15 and failed step 17 on the room-centric contract; the step-17 retry **committed** on the republished Phase 2b build (steps 17-23 landed), and step 24 (`watch.pretend`, the watcher's response) then failed on the appointment/wardrobe pair; with item 10 fixed the app needs one more republish and the step-24 retry (or a new session) to see the watcher's response commit.



## D-316 - the watcher's POV is the Covert channel (operator design, 2026-12-11; OPEN - design doc `WATCHER-POV-COVERT-CHANNEL-DESIGN.md`)

**The operator's decision:** the watcher sees the **same act from his own position**; his view of her, the explicit acts, what she says, and what he sees/hears is the **Covert** channel; how it lands is the **Private** channel; the **Public** scene stays the pair's act. "this covert channel was the intended spot for the watcher, there is not covert actions in the game"; "i do want the same scene from his POV, i mean his view of her with the explicit acts what she is saying and how it lands with him".

**The precedent:** `display.knows-she-does-not`/`display.pretends` already declare `covertActions: [{"id":"watch","actorRole":"husband","description":"He watches the display without giving a sign.","noticing":[]}]` and write the husband's watching in the covert, his interior in the private, the wife's display in the scene. The `conceal.watcher.*`/`watch.*` family has `covertActions: []` — the gap that forced the watcher's hidden POV into the public scene and produced the `52b3225c` step-17 room-centric failure.

**The design (doc §4):** an act beat renders the pair's act as the **Public scene** and the concealed husband as a **watcher position** with the `watch` covert (his view: what he sees of her, the acts, what she says as it reaches him, the angle/darkness/stillness) and a **private** (how it lands: arousal, jealousy, shame, the thought). The pair never perceive him (`noticing: []`); the scene's contract is the pair's, the watcher's clauses are on his position; the take/follow carry the movement, the `watch.*` the response/decision.

**Target updates (doc §6):** the content `watch` covert action on the act/watcher beats; the `ContractBuilder` scene-contract-vs-watcher split (the scene's must-include from the pair, not the watcher); the renderer/`<covert id="watch">`/`<private>`; the `DeterministicVerifier` (covert/private per position, the scene's location/must-include on the pair's scene, the leak check); the reader transcript; the tests (the display fixture precedent, the `52b3225c` step-17 regression).

**Open (doc §5):** D-A which acts bind the watcher position; D-B the act watcher position vs the `watch.*` response; D-C the follow's public scene (the Phase 2b clauses move to the covert contract); D-D the perception/facts; D-E the reader/UI; D-F the scene-contract ownership; D-G the watcher's presence. Not implemented; the D-315 Phase 2b is transitional.



## D-319 - the BeatLocationTests prose-move model vs the D-313 Continuity location drift (OPEN - test gap)

`DramaStepHarness.BuildVerifierPolicy`/`DramaVerifyFixtures.Policy` were missing the `Continuity` class the D-313 made `RejectStep`; adding it exposes the three `BeatLocationTests` (`ProseMoveWrittenAsALabel_MovesTheAgent_AndTheNextBeatHappensWhereTheyWent`, `TenBeatJourney_EndsWhereTheProsePutPeople_AndEveryBeatRecordsItsPlace`, and the third) failing on `locationDrift`: the page opens where the **previous** beat's prose move put the cast (the kitchen) while the plan/head is still the living room. The D-313 location rule (the page cannot move the beat) and the rule-3 prose-move model (the prose moves the cast at the end of the beat) need reconciling: either the `moved` takes effect before the next plan (the head), or the location check exempts the destination of a prose move. The three tests are a pre-existing D-313 test gap, not the display.kneel fix.

**Review + implementation handoff (2026-12-11): `D316-WATCHER-POV-HANDOFF.md`.** The design was reviewed against the code and the `52b3225c` journal; no code ran. What the review establishes `[code]`:

1. **The plumbing ships.** The three channels (`ChannelParser`, `EngineSettings.channelFormat`), a position's `Covert`/`Private` in `RenderRecord`/`StepProse`, the position prompt's "your material is `<covert>` + `<private>`" + the allowed-id list, the verifier's `unknownCovertAction`/`covertActionMissing`/`covertInPublic`/private cap/leak checks, and the reader transcript with styled covert/private segments (`DramaTranscriptBuilder.BuildSegments`, `TranscriptEntryView.razor`) are all implemented — **the doc's D-E is done**, and no renderer/transcript work is needed.
2. **The scene-contract split (doc D-F) is not a verifier change.** `DeterministicVerifier.Verify` holds the scene to `Plans[0].Contract` (`:252`) and `BuildScenePrompt` builds it from `Plans[0]` (`:2780`); the `ContractBuilder` appends the watcher position **last** (`:908-915`), so the scene stays the pair's by construction. The verifier work is the **opposite direction**: the scene's staging cast and word band must exclude the watcher (`RepairLoop` `BoundAgentIds` `:340-365`, `SceneWordTarget` `:1020-1048`, `DimensionBandLexicon.Notes` `:2785`), otherwise the pair's scene may name him with no violation.
3. **Content cannot carry the covert action.** The act rows have no husband role (`act.oral.mutual`: wife, other) and `CatalogValidator.ValidateStoryletReferences` (`:762-773`) refuses a covert action for an undeclared role; adding a `renders:false` husband role flips `husbandInTheAct` (`DramaStepOrchestrator.cs:1334-1335`) to `SceneStance.Participates` and puts him in `BoundAgentIds`/bound-present. The POV must be an **engine-appended `PositionPlan`** (`PositionKind.WatcherPov`, new optional field on `PositionPlan`), the open-watcher shape extended, with the covert id `watch` (the `display.*` precedent's id).
4. **The conceal frame is CORRECT and stays.** `ActFrames` `conceal` ("her husband is somewhere else, out of sight, with a wall or a door between them") is what `Unaware` knowledge selects, and it landed on every act of `52b3225c` (steps 16/18/20/23 must-include) `[journal]`. The operator's ruling (2026-12-11) makes it her belief, which the pair are entitled to hold: it is **not** replaced, and no "he is watching" frame is added — that would be the difference the ruling forbids.
5. **The POV was nearly unreachable, and the fix is general.** In `52b3225c` the acts at 16/18/20/23 each declare a `private-room` relocation and carry only the wife+other positions; he is not at the destination, so the next selection finds `conceal.watcher.follow` eligible and `ApplyWatcherFollowReservation` (`StoryletSelector.cs:3487-3535`) reserves it and excludes everything else — the night alternates act/follow/follow/act (`[journal]` the per-step `sceneLocationId` + `positions`). **Ruled: an act inside an open encounter does not move the pair (W6b)** — a general act-chain rule (the continuation contracts already say "not a cut back … not a restart" while the beat relocates), not a watcher-conditional gate. The earlier H1 is superseded.
6. **A concealed watcher reads as an audience — and that is now a blocker, not a separate nicety.** `SceneSituationFacts` uses `AgentPresence.Present` without `Concealed` (`DramaStepOrchestrator.cs:3663-3669`) and `ActSituationDerivation.Derive` returns **facade** on `HusbandPresent` (`:172-176`), so a hidden husband co-located flips the pair's scene kind to facade — a watcher-conditional difference in the pair's plan. Filed as D-317, but the no-difference rule makes it a prerequisite (P2).
7. **The extraction sees his covert.** `BuildExtractionPositions` hands the extraction every position's covert+private (`:4383-4422`) while the must-not families are read from `plan.Positions[0]` (the pair's), so a `discovered`/`found-out` could be written from his covert on an act beat that has no discovery clause. That is the D-D question made concrete.

**Handoff work items:** W1 the pure `WatcherPovAgentId` predicate (concealed + co-located/in-sight + encounter beat + not already a role + engine-controlled; it must never feed the pair's plan); W2 `PositionKind` + the scene-side exclusion (band, dimension notes, `BoundAgentIds` — now the correctness rule); W3 the append (+ the pair-positions-byte-identical test); ~~W4 the `concealed-watch` frame~~ **withdrawn** (a guard test keeps the frame unchanged); W5 the watcher position's must-include must reach its prompt (`RenderPromptRequest.IncludeMustInclude`, D-179 stays for the cast); W6 the orchestrator wiring; **W6b** an act inside an open encounter does not move the pair (replaces the withdrawn H1 gate); W7 the prose-gate ruling; W8 the scene-kind visible-cast fix (prerequisite, P2); W9 content (none in slice 1); W10 the named tests (the no-difference test is the spine); W11 the acceptance night. Each item has its file/line anchor and test in the handoff.

**Rulings (operator, 2026-12-11):** **the act beat is watcher-independent** — "they should not be moving … even the engine … should Not know he is watching … there should be no difference wheather there is a watcher or not (it should not know or try to move them to be private area) as far as they know they are fully private". So: (1) no watcher-conditional branch anywhere on the pair's side — the plan is byte-identical with and without him, and the watcher adds one appended rendering position only; (2) the `conceal` frame stays verbatim (her belief); a `concealed-watch` frame is **withdrawn**; (3) an act inside an open encounter **does not move the pair** (W6b — a general act-chain rule, not the earlier watcher-conditional H1, which is superseded); (4) **D-I = no covert cap in slice 1**; (5) D-F (engine-appended position) adopted; D-J (an operator-controlled husband gets no POV position) a known limit. **The belief model (operator, 2026-12-11: "the actors have a belief of where others are this may not be actually where they are") — already implemented `[code]`.** `BelievedPresenceBuilder` (`Rendering/BelievedPresence.cs`) derives per observer/beat exactly one of **sight** (target at the scene, not concealed from the observer ⇒ believed = actual), **last-known** (the newest committed `seen` fact's location, confidence `100 - 15×beats`, decaying to zero) or **unknown** (no location) — "it can never fall back to the truth". `SightingWriter` never writes a `seen` fact for a concealed target (`SightingWriter.cs:121`), so the wife's belief about him stays her last sighting and fades; every position's view carries the table (`ViewBuilder.cs:413`). It settles three things: (1) the `conceal` frame is her **belief** and stays (W4 withdrawn, confirmed); (2) the engine's own readings must use the **visible** cast (W8/D-317), or the engine reads the truth while they read their belief; (3) the pair may legitimately **name him as elsewhere**, which the renderer template currently forbids ("do not mention them even in dialogue", `DramaPromptBuilder:128`) — **P3**; note the deterministic absent-name check is **OFF** in the pack (`verifier.default`: `"absentNameCheck": false`), so this is a template refinement, not a guard change, and `BoundAgentIds` hygiene is not the leak fix.

**Landed (2026-12-11, implementer session) — the code half of D-316.** `[code]` All items below build clean and the targeted D-316 batch is **233/233** (`WatcherPovTests` 9, `WatcherPovContractTests` 9, `WatcherVisibilityTests` 4, `WatcherPovFactsTests` 3, `ActRelocationTests` 4, `WatcherResponseReservationTests` 3, `WatcherFollowReservationTests` 4, `DramaPromptBuilderTests` 28, `ContractBuilderTests`, `DeterministicVerifierTests`, `D142ActSituationTests`, `S4WatcherArcTests`, `SceneBrief`/`PackValidity`, `HusbandStanceBindingTests`).

1. **W1 — the predicate.** `Director/WatcherPov.cs`: `AgentId(state, sceneLocation, storylet, bindings, concealment)` — the cast's husband who is concealed, in the beat's place, sees at least one bound participant, the beat writes an `intimacy-step`/`finish`, and the beat does not already render him. Its doc states the rule it must never break: the value may only decide whether the POV position is appended, never the pair's plan.
2. **W2 — the scene-side exclusion.** `PositionKind { Scene, Watcher, WatcherPov }` on `PositionPlan` (plan data, old plans read `Scene`); `ContractBuilder.ScenePositionsOf` (everything but `WatcherPov`); `SceneWordTarget`/`SceneWordBand` count only those; `RepairLoop`'s `BoundAgentIds` excludes the POV; the scene prompt's `DimensionBandLexicon.Notes` reads the scene positions only. The open watcher keeps its old band/cast behaviour (`Kind = Watcher`) but now also gets its POV clauses in its prompt.
3. **W8 / D-317 — the visible cast.** `ActSituationDerivation.Facts(...)` and `PairAlone(...)` (new pure seams): a concealed agent is not an audience, so a hidden husband no longer flips the pair's scene kind to `facade` nor their "alone" reading to exposed. `SceneSituationFacts` and the brief's `pairAlone` now call the seams.
4. **W3 — the append.** `ContractRequest.WatcherPovAgentId` (separate from the open path's `WatcherAgentId`); `ContractBuilder.WatcherPovPosition` appends his position **last**, `Kind = WatcherPov`, `CovertActionIds = ["watch"]`, the 80-150 band, the three must-nots ("the pair seeing or hearing him", "him touching/speaking/taking part", "any line in which she or the other man knows he is watching"); the POV append takes precedence over the open-watcher append.
5. **W4b — their frame stays theirs.** While a concealed watcher is on the beat the pair's frame is the `conceal` frame **regardless of his derived knowledge** (`ActFrames.ById("conceal")`), so W12's `hides-knows` cannot flip their scene to the "he is in the room and excluded from it: he watches" frame.
6. **W5 — the instruction reaches him.** `RenderPromptRequest.IncludeMustInclude` (false for every cast position — D-179 unchanged; true for a watcher position), and `BeatContract.PrivateWordTarget` (null = the cast's 20-80; the POV sets 40-160), enforced by `CheckPrivateWordCap` and printed by `ContractBody`.
7. **W6 — wiring.** The orchestrator computes the predicate once (D-J: an operator-controlled husband gets no POV), passes it to the contract, and nulls the open-watcher id when the POV owns him.
8. **W6b — an act never moves the pair.** `StoryletRelocations.IsActThatNeverMoves` (true for a `ladder`-tagged beat; a pure rule that reads no cast, no concealment and no watcher) drives the relocation block: an act refuses its relocation (`allowRelocation: false`, `arrivedAgentIds = []`, `relocationApplied = false`). The commitment move is `world.commit.a-private-room` (a world beat); every act row declares only `private-if-needed`. `ActRelocationTests` 4.
9. **W7 — the POV writes no fact.** `Extraction/WatcherPovFacts.KeepKnowledgeOutOfTheWatch` discards a `discovered`/`found-out` authored from a `WatcherPov` position (the extractor reads his covert, so the claim would otherwise turn an act that decided no discovery into a knowledge state change). The prose stands; the discard is journaled.
10. **W12 — the response re-scope (P5, "no fluff").** `StateCommitter` writes `hides-knows` at the watched act's commit for the `watch`/`pretend` verdicts (it was `watch.pretend`'s monopoly, so his knowledge no longer depends on a beat); `SelectionRequest.WatchResponse` replaces the boolean and `ApplyWatchResponseReservation` reserves only `watch.join`/`watch.confront`; **`watch.watch` retired** (its scene was the act's POV again and its effects duplicated the verdict's) — pack `drama-core@1.9.107`, 876 entries, `7f179210a5d2c24b7b96ea4b00c9a8e2d75bf218eac07239707882c1e03f7464`.

**The acceptance is IN PROGRESS (2026-12-11).** The app was republished (13:10 local) and is running; the pack `1.9.107` is applied (`DramaContentPackState`: 875 unchanged, 1 operator-edited skipped) and the new session `9ca16636-fa9d-430b-992d-2387a95de4d8` (created 18:12Z) plans carry the `kind` field, proving the running binary has D-316. That session is at step 4 (`om.flirt`): the watch route has not started, so the §11 oracle is not yet readable. Pre-existing reds observed and **not** caused by D-316 (reproduced separately; the uncommitted `StoryletSelector`/verifier work in the tree is the difference — HEAD passes the `BeatLocationTests` pair): `SceneThreadTests` 3 (`APreSceneActAvailable…`, `Selector_ThreadBias…`, `Selector_NoThreadState…`), `BeatLocationTests` 3 (`TenBeatJourney…`, `ProseMove…` ×2, all failing on a `Continuity` class the harness's `VerifierPolicy` fixture does not configure).

**Why the response re-scope (the P5 reasoning, kept for the record).** The four `watch.*` beats are not one kind `[content]`: `watch.watch` re-renders his POV (its scene is the act's covert again) and its +2/+1 duplicates the verdict's own effects (`WatcherPass.Decide` already applies +3/+1) → **retire**; `watch.pretend` is the only writer of `hides-knows` (his knowledge → `Secret`) but its scene is the composed return, which is ordinary story → **keep it but move the knowledge fact to the watched act's commit and never reserve it**; `watch.join`/`watch.confront` change the world (end his concealment, write `noticed`/`consensual-contact`/`discovered`/`finish`) → **keep, and only they may reserve the next beat**. Two consequences: (a) writing `hides-knows` flips `SituationKnowledge` to `Secret` → `SituationStance.Watches` → `ActFrames` picks the **`watch` frame** ("he is in the room and excluded from it: he watches…"), so **W4b** must fix the frame: while he is **concealed**, the pair's frame stays `conceal` regardless of his knowledge (their scene is their belief); (b) the POV append must take precedence over the open-watcher append (`frame == watch`), or the fact that he now knows silently downgrades his position to the no-covert open-watcher contract. Also ruled: **P2** W8/D-317 is folded into this slice (no separate item), **P4** the watcher's private target is raised to 40-160 via a per-contract `PrivateWordTarget` (the cast keeps 20-80), **P6** open (does the finish get the POV?) and **P3** open (may the scene name him as believed elsewhere).

**Open:** the D3 remainder (the scene/private statement of the discovery and the closing recap), Phase 6 (the open stag, D4), and the acceptance night.

**Not in this item:** the open stag (`stag.propose`/`accepted` chain; `stag.propose` needs encouragement 55, Ken 52.81, while the modifier is live at compersion 40) is a separate path and a separate decision; the D-314 prose-finish scan, the step-13 null scene and the D-247 tableau stay separate.

**Acceptance (a new session):** the husband takes, follows before the act/finish, is co-located, `WatcherPass` writes a `watch-response`, a `watch.*` beat renders it while the ladder continues, the page shows him (not a guest), and any discovery is a decided Perception with the scene/private stating what he saw.

---



## D-317 - a concealed watcher is not an audience: the scene kind reads the visible cast (filed 2026-12-11; split out of D-316 by the operator's scope ruling)

**The defect.** `SceneSituationFacts` builds the scene-kind's presence from `AgentPresence.Present` without looking at `Concealed` (`DramaStepOrchestrator.cs:3663-3669`), and `ActSituationDerivation.Derive` returns **facade** whenever `HusbandPresent` (`ActSituationDerivation.cs:172-176`) `[code]`. A concealed, co-located husband therefore reads as "her husband is in the room", and the pair's act derives the **facade** kind — its act budget, its finish flag, the shared-space prohibition and the facade display vocabulary (`ContractBuilder`'s `request.Brief is { ActKind: "facade" }` branch) — although the pair do not know he is there and the scene must not show him.

**Who hits it.** Any watched act where the pair are not under a `cover`/`slipped-away` (those derive `brief` first by D-142's precedence). D-316's H1 gate keeps the pair in the place the watcher can see, so a watched act in a private-enough place with nobody else present is exactly the shape that flips.

**Fix.** The scene-kind readings use the **visible** cast (`Present && !Concealed`): a concealed agent is not an audience. Touch points: `SceneSituationFacts`'s `present` list; the `SceneBriefBuilder` inputs that read the same presence — in particular `PairAlone`, which decides the concealment band when no state reading exists (`SceneBriefBuilder.cs:106-110`: alone → `Hidden`, otherwise `Exposed`), so a hidden husband in the room today changes the band, the place limit and the exposure the brief prints; and the facade sightline check's premise. Tests: `SceneSituationTests.AConcealedHusband_DoesNotMakeTheSceneAFacade` + a `PairAlone`/band case + a negative that `brief` still wins over everything.

**Why separate from D-316.** It changes the derivation for every watched scene, not only the POV beats; the operator ruled it out of D-316's slice 1 (2026-12-11).

**Acceptance:** a session where the concealed watcher is co-located with the pair's act, and the scene brief derives `private`/`brief` (never `facade`), with the act's contract free of the facade's retreat prohibition and display vocabulary.

**Status:** filed 2026-12-11, not started.

---



## D-318 - the watcher's catch-up beat: a slip-first night can still put him in the act's room (operator ruling "Do A", 2026-12-11)

**The night.** `9ca16636-fa9d-430b-992d-2387a95de4d8` played the whole encounter with the husband **never watching**, and the seed was not the cause: his voyeurism is **84.01**, attentiveness **77.5** (the take needs 20/25) `[journal step 5 snapshot]`, and at steps 3-6 `conceal.watcher.take.reluctant` failed on **exactly one clause: `fact:intimacy-step`** `[journal EligibilityJson]`. At step 5 `act.gaze` (rung 1a, which writes that fact) was **eligible** with him in the room; the manager picked `om.leading-question` (5) then `brief.slip-away` (6), which moved the pair to the garden **unnoticed** `[journal facts]`. From step 8 the take fails only `together(husband, wife)` and the follow only `hidden(husband)` `[journal]` — a deadlock: the take needs him with her, the follow needs him hidden, and nothing makes him hidden. Step 8 he heard them (`overheard "her laugh, and then a man answering it"`), and no beat could act on it. This is the D-315 plan's §9 precondition-4 counter-example, reproduced.

**The ruling (operator: "Do A recommended").** One new storylet gives the watcher his pre-act move on a slip-first night, plus the one-shot reservation that makes it take the beat:

1. **Content:** `conceal.watcher.trail` — cued by `slipped-away` or his own `overheard` fact; `not together(husband, wife)` + `together(wife, other)` + `voyeurism >= 20` + `attentiveness >= 25` + `not concealed`; effects `concealed(husband, dark)` (Private), `move_to(husband, wife)`, tension +4. The take's pre-act sibling: the ACT then plays with him in the room, and (D-316) his view of it is his covert.
2. **Engine (because A alone loses the draw — proven):** `SelectionRequest.WatcherTrailPending` is true only for the step after a `slipped-away` fact; `ApplyWatcherTrailReservation` floors the trail's salience and excludes the rest with `watcher:trail-reserved`, the same shape as the D1-a follow and D2 response reservations.

**Probe (why B is not optional).** With the trail eligible, `act.gaze` legal and a `party.smalltalk` beat in the pool, the ordinary draw took `party.smalltalk` over the trail `[test WatcherTrailTests]` — the same shape as the night (the pair's beat first, him left behind). With `WatcherTrailPending` the trail takes the beat.

**Landed (2026-12-11).** `content/drama/Storylet/conceal.watcher.trail.md`; `StoryletSelector.ApplyWatcherTrailReservation`/`WatcherTrailId`/`WatcherTrailFailure`; the orchestrator's one-shot flag (the `slipped-away` fact at `journal.StepIndex - 1`); pack **`drama-core@1.9.108`** (877 entries, `c7405f170ecdf7220d313f357b3c1d3f981d4bf8d6264a921b0ff37ff0274c93`), seeded (`inserted=1 upgraded=0 skippedOperatorEdited=1 unchanged=875`). Tests: `WatcherTrailTests` 3/3 + the watcher/pack batch **84/84**.

**Open / acceptance.** A new session on `1.9.108`: the slip at step N, `conceal.watcher.trail` at N+1, the husband `concealed` and co-located, and the next act carrying his `<covert id="watch">` + private. Separately open: whether the manager should prefer the trail *over the slip* (take the watch before they go), which would make the catch-up unnecessary on some nights.

---



## D-321 - the discovery beat fires after he has already watched (OPEN, session `0b4c33f8` step 12)

At step 12 `discovery.someone-notices` committed `noticed {a: husband, b: wife}` and `watched {a: husband, b: wife}` after step 11 had written `hides-knows` and the `watch-response {pretend}` `[journal]`. Its contract is *"Her husband notices a sign and cannot un-notice it … his attention going sharp"*, and it rendered him as a Scene position beside the wife — the page says he *notices* the affair the reader just watched him witness. The precondition has no `not exists(hides-knows)` / `not exists(watch-response)` term `[content]`.

**Ruled and landed (2026-12-13, operator: "Defect 3 is a defect").** Both husband-noticing beats now carry
`not exists(fact('hides-knows', {a: husband, b: wife})) and not exists(fact('watch-response', {a: husband}))` —
content only, pack `drama-core@1.9.110` (877, `c6fb8b94...`), seeded `upgraded=2`; `DiscoveryAfterWatchTests` 2/2.
The wider shape it exposes (a concealed husband still satisfying `together` for selection) is **D-323**.

**Status:** landed 2026-12-13.

---



## D-323 - a concealed agent should not satisfy "together" for the pair's selection (OPEN, filed 2026-12-13)

**The evidence.** `0b4c33f8`: the concealed husband in the garden (same place as the pair, invisible) made `present(husband)`/`together(husband, wife)` true for SELECTION, so `discovery.someone-notices` (step 12) and `discovery.evidence-appears` (step 17) were eligible and took beats — the watcher changed the pair's candidate pool, which the operator's rule forbids ("exactly the same as if there was no watcher"). D-321 gated those two storylets; the general shape remains: any husband-pair beat keyed on his co-presence can be pulled in by a man the pair cannot perceive.

**The proposed rule (needs the operator's ruling).** `together(a, b)` should require mutual perception (`ConcealmentState.Perceives(a,b) && Perceives(b,a)`), so a concealed agent is not "together" with someone who cannot see him. That would make the pair's predicates read exactly as on a night he is elsewhere. It is a broad CEL semantic change (every `together`/`present` read) and needs a full audit of its call sites before implementation.

**Status:** filed 2026-12-13, not started.

---



## D-327 - the scene's explicit-naming and wardrobe clauses are being missed (OPEN, session `064fd41b` beat 9, 2026-12-13)

The same step's scene failed two of its own must-includes: *"Name what is touching what, in the body's own words: his hand and his fingers, her pussy, her clit"* (the prose wrote "his fingers were on her", "the wet of her", "his thumb found her clit" — "pussy" never) and *"Wardrobe this beat: trousers are open; underwear is pulled aside"* (the lace is pushed aside, his trousers never open) `[journal FailureJson]`. Three passes and both kept missing.

**Next check:** (1) is the beat's STYLE/heat register pushing the writer to euphemism against the clause; (2) does the staging actually emit the garment transition for `trousers open` (the wardrobe facts for the beat) or does the clause ask for something the plan never staged; (3) whether the clause should be split into two clauses (the anatomy naming and the garment state are independent must-includes on different channels: the scene and the wardrobe).

**Status:** filed 2026-12-13, not started.

---



## D-329 - the watcher can deliberately end the encounter with a text (OPEN, operator 2026-12-13)

The operator's exception to D-328: if the concealed husband **wants** the encounter to end, a storylet has him send the text, and the next beat (or the same beat) has her receive it — the deliberate version of what the bug did by accident. Needs its own beat, contract and effects, and a ruling on whether it is one beat or two.

**Status: DEFERRED by the operator (2026-12-13) - do NOT implement now. The rules below are unfiled decisions.**

### The rules that are NOT decided

A probe build was written and then withdrawn (a one-beat `conceal.watcher.call-off` + a `texted` fact type; removed,
pack `1.9.118` pruned both). It encoded seven choices that were never ruled on, and they are the item:

1. **What "end" means.** The probe shrank the window (`set(dyad(wife, other).opportunity, 15)` + `opportunity-change
   {to: 'brief'}`) and left the act running; the finish then came from the budget. Does the text instead CLOSE the act and
   skip the finish (`scene-close` + an `aftermath {kind: 'called-off'}`)? Does it run his return (D-322's release+move)?
   Does it precede a confrontation? A text that only squeezes the clock is not "ending it".
2. **One beat or two.** The operator's words allowed "him sending a text AND the next beat of her getting it - or doing
   this in one beat". The probe chose one beat told from her side (the husband `renders: false`, forbidden on the page).
3. **Can she defy him?** The probe could not fail: no check, no outcome, the shrink always applied. If she ignores or
   defies the text, that is arguably the better beat, and it needs a Disclosure check with outcomes (she comes out / she
   ignores it / she panics).
4. **His motive.** The probe read assertiveness and calm (`20 + 20*assertiveness/100 + 10*(1-tension/100)`). Nothing in the
   state says WHY he ends his own show: jealousy reaching a line, a boundary crossed, a `confront` stance, or the night
   going further than he can watch. The motive must be a state reading, not a random interruption.
5. **Whether she learns it is him.** The `texted` fact was Covert and he was forbidden on the page (she never learns where
   he is). The alternative - the text reveals him - is the discovery/confront route, a different story.
6. **Where it sits** relative to `watch.confront` / `watch.join` (his response family after witnessing) - a third response,
   or a variant of confront that pre-empts the finish.
7. **Frequency**: once per encounter, 2-step cooldown in the probe.

**What a correct implementation needs, in one line each:** the motive as a state reading; the mechanical "end" (close the
act, skip the finish, then his return or his entrance); a check with outcomes so she can refuse; and the ruling on one beat
or two.

---



## D-363 - the open encounter owns every beat (landed code; test/contract re-stamp 2026-12-13)

**The defect (session `31fead6b` steps 12-15).** A `facilitate.look-away` took step 12 in the middle of a penetrative
act, moved the pair, and the watcher had to follow. D-334 (display) and D-357 (frame) were per-family patches over the
same hole. `[code: StoryletSelector.cs]`

**The single path.** `StoryletSelector.ApplyLadderOwnsTheOpenAct`: when `OpenActCode` is set and an eligible ladder beat
exists, every non-ladder candidate is excluded with `encounter:the-open-act-owns-the-beat`. The kept exceptions are a
rung act, a finish, and the `watch.*` / `conceal.watcher.*` families (D-363's `IsLadderBeat`). If no eligible ladder beat
exists, the pass does nothing: it never empties the night. `[code]`

**Tests (landed 2026-12-13).** `EscalationIsNeverExcludedTests` now proves the display + ordinary pool exclusion, the
watcher-family exception, the no-open-act case and the no-eligible-ladder case. Targeted invariant set: **52 passed / 0
failed**. The pre-existing `ALiveThemeReservation_NeverExcludesAnEligibleAct` failure in the same class is reported
separately and is not part of this rule. `[code/test]`

**Acceptance.** A new session (the harness is opt-in, `--runs 1`) shows no non-ladder interposer while the open act has an
eligible ladder beat; the watcher response may still take its designed beat. Evidence to record: session id, the open-act
steps and the plan's excluded candidates. **Status: wired + targeted-tested, night owed.**

## D-365 - the open encounter owns the beat for both the selector and the manager (2026-12-14)

**The defect (session `6064da8e-69e9-4ee9-bace-cbdf8b8c4b1a` steps 8-9).** `act.gaze` opened 1a; an eligible
`act.kiss` was rejected `watcher:follow-reserved`; the manager proposed `conceal.watcher.follow` and pinned it, so the
scene's budget never advanced. PlanJson also carried `budget: null`, and the watcher's authored `move_to('husband','wife')`
was journaled while prose `moved` wrote the final state to `hallway`/`garden`. This is the shared encounter lifecycle,
not a watcher-vantage or content failure. `[journal]`

**The landed rule.** `StoryletSelector.ApplyLadderOwnsTheOpenAct` runs once, before the watcher trail/follow/response
reservations, only while `OpenActCode` is set, no terminal resolve/return is pending, and a **real** eligible ladder act
(`ActRungs.CodeOf != null`) is drawable. It keeps the real act drawable; holds watcher beats and a not-yet-promoted
finish at zero salience (still eligible for the journal); marks other candidates ineligible with
`encounter:the-open-act-owns-the-beat`; and returns whether it owns the beat. The watcher reservations run only when
it does not, preserving D-315's follow-before-finish and D-316's response ordering. `AgentDirector` receives only
`Eligible && Salience > 0` candidates, so a suppressed follow cannot be proposed and pinned around the selector.
`[code]`

**Budget and placement.** `DramaStepOrchestrator.WithIgnition` preserves `resolved.Budget ?? baseline.Budget`, so a
manager re-selection no longer commits `budget: null`. `StateCommitter.Absorb` applies authored `MoveUpdate`s to the
working location map before the placement snapshot/presence integrity, so the watcher's planned arrival cannot be
overwritten by contradictory prose movement. `StateCommitter` filters extracted `intimacy-step` on ladder-act and finish
beats; `SceneBoundary.PairState` and `DramaStepOrchestrator.ActsLandedInKind` count distinct act-producing `StepIndex`
values, so an engine rung plus a prose rung on one planned act spends one budget unit. `[code/journal]`

**Tests.** `dotnet build` 0 errors; lifecycle-focused union **83 passed / 1 failed / 1 pre-existing skip**. New/changed:
`WatcherFollowReservationTests.AnEligibleLadderAct_OwnsTheBeat_AndTheFollowDoesNotReplaceIt`,
`AgentDirectorTests.ASuppressedWatcherCatchUp_IsNotAManagerCandidate_WhileTheActIsOpen`,
`DirectedSelectionIgnitionTests.AReSelection_KeepsTheBaselinesBudgetRecord`,
`StateCommitterTests.Commit_AnAuthoredMoveToIsInTheWorkingMap_BeforeProsePlacementIntegrity`,
`SceneActBudgetTests.ABudgetCountsAPlannedActOnce_EvenWhenTheStepCarriesTwoRungs` and the distinct-step brief test.
The sole union red is the documented `ALiveThemeReservation_NeverExcludesAnEligibleAct` baseline; the broad
`AgentDirectorTests.TheDirector_DoesNotProposeAnActTheManagerWouldVeto` and `EncounterPhaseTests` reds are pre-existing
(the old hard-veto expectation and phase mismatch already present in `tmp/test13.log`/`tmp/test14.log`). `[test]`

**Acceptance.** Publish, then a fresh non-harness session from the beginning. It must show `brief.slip-away` (pair
private), `conceal.watcher.trail` at the declared hidden place (husband sees both, unseen), real act beats with no
standalone follow while a real act is eligible, the budget's terminal finish, resolve/cleanup, watcher release only at
scene close, then the wife's return to where the husband is believed to be. The non-watcher path must show the same
act/finish/resolve/return lifecycle without the watcher overlay. **Status: wired + targeted-tested; night owed.**

---

## D-366 - the encounter identity must survive a world beat (2026-12-14)

**The defect (session `020dc906-5aa8-4be5-a722-7e280fb41821` steps 8-19, head 19).** The encounter had five real
acts: step 8 `act.gaze` 1a, step 10 `act.oral.mutual` 6a, step 11 `act.penetrative.lap` 8f, step 12
`act.penetrative.pounding` 8g (scene open at step 8; `ActBeatsInScene` 4). Step 13 was
`world.movement.stays-in-conversation`, bound only to `husband`, and the plan read `sceneNumber:0`, `beatNumber:1`,
`sceneOpen:false`, `beatsRemaining:2`. There is **no `scene-close` fact through step 19**. The budget/finish path then
could not see the open encounter, so no finish/resolve/return followed. `[journal]`

**Root cause.** `BuildSceneBrief` passed the selected storylet's bindings to `SceneBoundary.PairState`. A world beat's
binding set is its cast, not the encounter's identity. With only `husband` present in that set, the pair was
`("", "<husband>")`, so `PairState` returned `IsOpen=false`; the reset was wrong, but deterministic. `[code]`

**Landed.** `DramaStepOrchestrator.EncounterPrincipalsForBrief(state, headStepIndex)` resolves the session's wife and
the other man whose pair is open (then co-located, then the deterministic first other). `BuildSceneBrief` uses that
pair for identity while the selected storylet still supplies its cast. Regression:
`SceneActBudgetTests.AWorldBeat_DoesNotResetThePairsOpenScene_AndBudget` — scene 1 open, four acts, a world beat next,
assert scene still open with the wife/other pair and act count 4. `[code/test]`

**Why the active budget is 8, not 2.** `SceneBudget` uses `OpportunityActBudget(...) ?? situation.ActBudget`.
For this session, `den.opportunity = long`, `party.opportunity = long`, and dyad `opportunity = 50` ->
`FrameBands.Opportunity(50) = Long`; `Narrower(Long, Long)` remains Long, and `FrameBands.ActBudget(Long) = 8`.
The `brief.situation.actBudget:2` is the authored brief row; the top-level `brief.actBudget:8` is the active budget
and drives `FinishPending`. This is configured-source resolution, not a fallback. `[code/journal]`

**Verification.** Build 0 errors; scene identity + lifecycle union **155 passed / 1 failed / 1 pre-existing skip**.
The failure is the documented `ALiveThemeReservation_NeverExcludesAnEligibleAct`; the skip is the pre-existing
`Commit_RecognizesTheBasinButDoesNotScheduleTheSessionClosing`. New world-beat regression 1/1. `[test]`

**Acceptance.** Publish, then a fresh non-harness session: the open scene must remain scene 1 across world beats;
the act count must keep incrementing on act beats; the budget must promote the terminal finish; resolve and return
must follow; the watcher overlay must remain coherent. **Status: wired + targeted-tested; night owed.**

## D-367 - an injected commitment clause cannot veto the act's rung (2026-12-14)

**The defect (session `668beaf9-51ef-47c7-be80-202e06ba02d9` steps 8-15).** D-161 appends open-commitment clauses
to the writer's contract. `RungEarned.Of` received the whole contract, so a missed appointment clause made a staged act
an `intimacy-attempt` with no `scene-open`; the encounter could not start and no finish could be promoted. `[journal]`

**Landed.** `DramaStepOrchestrator.RungOwnedClauses` removes exactly the injected commitment clauses; authored act/frame
clauses still veto. `StoryletSelector.ApplyEscalationShare` now journals a `BudgetPromotion` on every open-scene beat,
with `Spent` only at the configured transition, so the plan does not carry `budget: null` through the acts. Tests:
`RungEarnedTests.AnInjectedCommitmentClause_DoesNotVetoTheActRung_ButARealActClauseStillDoes`,
`D142ActSituationTests.AnUnspentBudget_IsStillRecordedOnThePlan`. Build 0 errors; included in the 162/0/1 union. `[code/test]`

## D-368 - the open encounter's budget/kind is one frame, not the world beat's location (2026-12-14)

**The defect (same session, steps 15-16).** A husband-only world beat in the living-room kept scene 1 (D-366), but
`actBudget` changed `8 → 2` and `beatsRemaining` `7 → 1`. `SceneBudget` read the wife's current location while the brief
resolved its own place/window, and the prompt's `BudgetMax`/`BeatsRemaining` used the world beat's pacing window. `[journal]`

**Landed.** `SceneBudget` resolves the open scene's `loc`, kind, act budget and act count, and passes that one context
to `BuildSceneBrief`; `SceneBriefBuilder` uses the encounter budget/kind for the brief and its remaining count, and
requires both encounter fields together. Tests:
`SceneActBudgetTests.AWorldBeat_UsesTheOpenEncountersBudget_NotItsOwnLocation`,
`SceneBriefBuilderTests.AnInterruptBeat_UsesTheOpenEncountersBudgetAndKind_NotItsOwnPlace`.
Included in the 162/0/1 targeted union. `[code/test]`

**Status:** wired + targeted-tested; the same fresh-night acceptance as D-366 is owed after republish.

## D-369 - an untagged scene render is recovered on the parse-failure path (2026-12-14)

**The defect (session `4237d9ec-8d1f-4fe9-818d-17401fb03372` step 9).** The scene writer returned the complete
`act.hand-brush` prose as plain text. `ChannelParser` reported CH-004 + CH-001, so `RenderCallResult.ParseFailed`
carried the prose, but `RepairLoop.RenderSceneAsync` handled only `Rendered` and returned an empty scene. Every
position then lost the shared page and replayed the earlier wine-glass beat; the verifier correctly reported that no
scene had been rendered. The encounter itself had opened correctly at step 8 with `actKind:brief`, `actBudget:8`,
`actsLanded:1`. `[journal]`

**Landed.** `UntaggedSceneText` accepts only a `ParseFailed` whose errors are exactly CH-001/CH-004 and whose raw
reply contains no `<` — the signature of entirely untagged prose. D-259's existing `Rendered` recovery remains.
Malformed/mixed tag replies still return the existing empty scene. The recovered text is inserted into `sceneSoFar`
before the position calls, so all positions answer the same page. Regression:
`RepairLoopTests.Run_UntaggedSceneProse_IsKeptAndGivenToPositions`,
`Run_SceneWithMalformedTags_StaysEmpty`, and the malformed `Run_SceneRenderDoesNotParse_LeavesThePositionPublicAlone`.
`[code/test]`

**Verification.** Focused rendering/encounter union (`RepairLoopTests`, `SceneContextPromptTests`,
`ScenePromptBuilderTests`, `SceneActBudgetTests`, `D142ActSituationTests`): **65 passed / 0 failed**. `[test]`

**Status:** fixed in source, targeted-tested. **Not republished.** The old `4237d9ec` row is evidence only; acceptance
requires a fresh non-harness session showing the hand-brush page plus the scene retained into position prompts.
Re-check the `knowledgeOutsideView` complaint there only after the page is present. `[journal/code]`

## D-372 - HER in-act climax must not release the encounter, and the open encounter must not fall through (2026-12-14)

**The defect (session `a83efe65-622b-4614-b4b9-a626eb56e5b2` steps 10-11).** Step 10 played
`act.grind.her` (`4c`) and recorded HER `finish {a: Becky, b: Dean, act: grinding, in-act:1}`. The finish is
non-terminal (Ruling A / D-364), but `PostCrossing.Release` accepted it and applied the terminal release. Her arousal
went `47.31 -> 32.96`, his `35.73 -> 7.00`. Step 11 then had no eligible ladder act or finish: every lower rung was
D-361 `ladder:down`, the immediate `4c` was `ladder:repeat`, the higher acts failed their state gates, and `finish.him`
failed its other-arousal intention (`7 < 10`). D-363 then "left the pool alone" and `world.movement.husband-cards` took
the open encounter's beat. Step 12 became `om.flirt`: the night was broken. The earlier `a83efe65` step-11
`budget:null` reading was wrong; the committed budget was 3/8 and intact.

**The fix (code).** `PostCrossing.Release` now skips `FinishTerminal.IsInAct(fact)`: HER in-act climax is a record,
not an encounter-ending release. Only the terminal finish applies D-283's stats. The act's own effects already applied
in the same commit, so preserving them is what keeps the next choices honest. `StoryletSelector` adds
`EnforceOpenEncounterHasAction`: while an act is open, a real ladder act or finish must remain available, or the
designed transition must own the beat. Ordinary world/social candidates can no longer take the beat. The legal
transitions are D-284's spent-scene route reservation (only when that pass reserved it) and the D-315 watcher
follow/join/confront reservation (only when that reservation already owns the whole beat); an arbitrary watcher
candidate does not make a dead ladder legal. An actual empty ladder with no designed transition fails
`DRAMA-SEL-002` with `encounter:no-act-or-finish` and the eligibility report.

**Why this is the dynamic behaviour, not a rigid list.** The regression
`EscalationIsNeverExcludedTests.AfterHerInActFinish_TheRealStateStillHasALadderActOrFinish` loads the real authored
acts and finish vocabularies: after HER in-act finish at the post-`4c` state, `finish.him` is eligible (his 35.73 >=
10), while the old release's 7.00 was the block. `AnOpenAct_WithNoEligibleLadderBeat_OrFinish_FailsExplicitly` proves a
world/social beat cannot take the encounter's beat. `PostCrossingFactsTests` pins no release for an in-act finish and
the unchanged terminal release. D-284's route tests remain green.

**Verification.** Focused D-372 tests **10 / 0 / 0**. The affected lifecycle union (`EscalationIsNeverExcludedTests`,
`EncounterRouteTests`, `PostCrossingFactsTests`, `WatcherFollowReservationTests`,
`WatcherResponseReservationTests`, `NonTerminalFinishTests`, `WatcherReturnTests`,
`FinishReservationTests`, `SceneActBudgetTests`) passed **68 / 1 / 0**; the one red is the known pre-existing
`ALiveThemeReservation_NeverExcludesAnEligibleAct`. The separate stale `watch.watch` fixture is retired content
(D-316/P5 W12), not a runtime fallback. **Source only; no republish, no harness, no new session.** A fresh non-harness
session after republish is the acceptance: HER in-act climax leaves the state intact, the next beat is a real
act/finish (e.g. finish him by hand / oral / penetration as the state allows), no world beat takes the open encounter,
and the terminal finish leads into resolve/return and only then watcher release.


**The defect (session `a83efe65-622b-4614-b4b9-a626eb56e5b2` step 8, `act.gaze`).** The step failed with two
violations. The first is genuine: the act's mechanics say `stopHint: "before either of them speaks"`, and the writer
wrote two lines of dialogue ("You've got a way of listening...", "I'm not going to rush this"). The second is false:
the verifier called the dialogue's doubled quotation mark a `format` violation. The deterministic `ChannelParser` had
already accepted the scene's one `<public>` channel (which is why the model verifier was invoked at all); the model's
`Format` verdict then hit the unrecoverable path and the step died with `DRAMA-FMT-001` **after one attempt**, before
the valid `Commitment` miss could be repaired. `[journal]`

**Landed.** `RepairLoop` calls the model verifier only after `DeterministicVerifier`/`ChannelParser` accepted all
channels. Any model `Format` verdict is discarded before repair/policy processing with a debug event, because a
channel-format error cannot exist at that point; genuine parse failures still take the deterministic `DRAMA-FMT-001`
path. `VerifierPromptTemplate` now scopes `format` to channel structure only and explicitly excludes dialogue
punctuation. Acceptance: `RepairLoopTests.Run_ModelFormatClaimOnParsedRender_IsDiscarded_NotRejected`,
`VerifierPromptTemplateTests.ThePrompt_DoesNotTreatDialoguePunctuationAsChannelFormat`; the true parse path remains
covered by `Run_ChannelFormatRejected_RejectsWithDramaFmt001AndNoRender`. `[code/test]`

**The contradiction.** `act.gaze` (and all three register variants) has `stopHint: "before either of them speaks"`,
composed into the physical clause as `"Stop at: before either of them speaks."` It is an ordinary authored stop,
not a validation bug. But `DramaScenePromptBuilder.SceneTemplate` always required `"who speaks and what is said back"`
and speaker attribution, and the style/contract sections repeated them. `StopClauseForbidsSpeech` now reads the stop
line and switches those three relevant instructions to a silent-scene rule: no dialogue/quotes, silence through
movement and breath, no attribution requirement. The generic interaction/attribution rules still apply to ordinary
beats. Tests: `DramaScenePromptBuilderTests.Build_AStopBeforeSpeech_OverridesTheGenericDialogueRules`,
`Build_RequiresSpeakerAttributionAndAContinuationOpeningClause`. `[code/test]`

**Scope.** No act content was edited (`act.gaze*.md` still owns the stop); no pack/reseed, watcher, gate, threshold,
harness, publish, or session change. A silent beat still gets the scene word target and the rest of the act's
mechanics.

**Status:** fixed in source, targeted-tested. **Not republished.** `a83efe65` is evidence only; acceptance requires a
fresh non-harness session where `act.gaze` commits silently (no dialogue) and the later acts continue without a false
`DRAMA-FMT-001` from prose punctuation.

## D-370 - a supplied hidden vantage is inside the position's view (2026-12-14)

**The defect (session `90ce0319-9a58-48ad-8d78-d7c0510e5678` step 7, `conceal.watcher.trail`).** Ken's position was
explicitly given the den's authored `VoyeurDescription`: "In the utility room, the water-heater access panel comes off
with four turn-latches… a quarter-inch gap under the den's baseboard…". The writer used exactly that route. Node
verifier call `e1e986c5...` received that same text in `positions[0].perceivedContext`, yet returned
`knowledgeOutsideView` saying the access panel and baseboard gap were "not in this position's perceivedContext".
All four attempts failed on that false claim. `[journal]`

The spatial framing caused the contradiction: `Location: den` followed by the bare label `Your hidden vantage:`,
whose prose begins "In the utility room". The model read the latter as another place outside the den rather than
the den's own authored vantage. The D-239 room graph has exactly that route on the den (`den.utility`, position
`the wall cavity`, facing `the gap under the den's baseboard`). `[code/journal]`

**Landed.** `DramaPromptBuilder.LocationBody` now labels it **"Hidden vantage OF THIS ROOM"**, states that reaching
it is part of this beat, and instructs that the route and sightline are what the character can reach/see from here,
not somewhere they already are. `VerifierPromptTemplate.SystemPrompt` states that a supplied hidden-vantage
paragraph in `LOCATION AND PRESENT AGENTS` (access panel, cavity, door seam, sight/sound) is inside the position's
view and must not produce `knowledgeOutsideView`; genuine outside knowledge remains a violation. This changes
the view's routing-independent framing, **not** any watcher movement, scene location, or gate value. `[code]`

**Tests.** `DramaPromptBuilderTests.Build_VoyeurProfileFlag_GetsTheCurrentRoomsHiddenVantage` (spatial framing
still reaches the voyeur and is absent for the non-voyeur); `DramaVerifierClientTests.
ThePrompt_TreatsTheSuppliedHiddenVantageAsInsideThePositionsView`. Focused prompt/verifier/parser/watcher union:
**124 passed / 0 failed**. `[test]`

**Status:** fixed in source, targeted-tested, **not republished**. `90ce0319` is evidence only; a fresh non-harness
session must show the watcher reach the authored den vantage without a perception false positive.

## D-135 regression - an earring extraction cannot remove a dress (2026-12-14)

**The defect (session `31de2d03-b0de-4093-a5ed-080144f408e0`).** The prologue extraction reported
`garment-removed {article: dress}` from "she began to take off her earrings". The dress became Removed; all three
step-2 attempts then failed `WardrobeContinuity` because the prose showed the dress worn with no recorded dressing.
`[journal]`

**Landed.** `GarmentClaimGrounding` deterministically requires the claimed canonical article or descriptive garment in
the evidence before grounding/adjudication, and `AdjudicationPromptTemplate` now sends `article`/`garment` to the
verdict. Test: `DramaExtractionClientTests.Extract_GarmentRemovalClaim_MustNameTheRemovedArticle`: the exact earring
claim is discarded without a verdict call; an actual dress removal is retained. Included in the 162/0/1 union. `[code/test]`

**Status:** fixed in source, targeted-tested; night requires the same republish.

---

## D-325 - the husband's position prompt must carry his situation knowledge (OPEN, filed 2026-12-13)

At `0b4c33f8` step 22 (`brief.return-composed`) the husband's render request contains no `hides-knows` and no knowledge sentence; his private reads "He said leaf, and she laughed, and it was nothing … He'll let it go" — a man who suspects, not a man who watched. Step 23 (`husband.confront`) then reads the same. `SituationKnowledge.Of(facts, husband, wife)` returns Secret (his `hides-knows` fact) and the orchestrator passes it to the contract, but the *view* (`ViewBuilder`) does not carry a knowledge section, so only the frame selection and the D-322 return clause ever see it.

**Recommended:** a `SITUATION KNOWLEDGE` block in the husband's position view (and the scene's) when `Knowledge != Unaware`: his state in words ("you know what she was doing with him, and she does not know you know"), plus the matching absence rule for what he may not say. That is the same text the frame table implies; it must come from `SituationKnowledge`, never from prose inference.

**Landed (2026-12-13, operator: "Yes D-325 now, he should have full memory of what he saw each act").** `ContractRequest.WatchedActs`; `ContractBuilder.HusbandKnowledgeClause(KnowledgeState)` + `HusbandWatchedActsClause(acts)` on his positions only (guard: never the `WatcherPov` position, never the wife's side); `DramaStepOrchestrator.WatchedActsFor` derives the act-by-act list from the journal — every committed step whose plan carried a `WatcherPov` position for him, with the act its own `act-in-progress` `what`, in order, deduped; an unreadable row is skipped, never fabricated. Tests: `WatcherPovContractTests.AHusbandWhoKnows_CarriesTheKnowledgeAndTheActsHeWatched_OnHisPositionOnly`, `WatcherMemoryTests` 2/2, the batch **39/39**.

**Status:** landed 2026-12-13.




## NUMBERING CORRECTION - the watcher-night series vs the earlier D-316..D-321 (2026-12-13)

Five numbers name two items each: `D-316` (the POV design, shared), `D-318` (the deferred skip vs the catch-up beat),
`D-319` (the BeatLocationTests gap vs the covert passage), `D-320` (the concurrent-play crash vs the discarded public),
`D-321` (the display.kneel false positive vs the discovery-after-watch gate). The night series is catalogued, with its
working numbers and statuses, in `WATCHER-NIGHT-ISSUE-REGISTER.md`; cite that register for which one is meant until a
future pass moves the series into a fresh block.

---

## D-364 - the near-catch geometry is checked at verify time (PLANNED 2026-12-13, filed with `DISCOVERY-CLOSURE-PLAN.md`)

The hard page check D-306 deferred ("until the placement input exists") is still unbuilt now that D-307 increment 2 has
landed the placement: `VerifierRequest.Placement`/`OpenAct` exist `[code, IDramaVerifierClient.cs]`, and no
`CheckNearCatchGeometry` symbol exists in any `.cs` `[code, grep]`. The near-catch's room mustNot
("him inside the room with them") is judged only by the generic lexical term check, which misses paraphrase.

**Plan.** `DISCOVERY-CLOSURE-PLAN.md` (2026-12-13) - R1 carries the design (a scene-level deterministic check keyed on
the `discovery.near-catch` storylet id, class `Continuity`, kind `nearCatchGeometry`, the `DiscoveryProse`
curated-vocabulary precedent), its file list, tests, blast radius, and the three decisions the operator must confirm
before implementation (D1 class, D2 severity, D3 vocabulary home). The same plan carries R2 (the severity Q2 packet),
R3 (the proposal registrations: the near-catch magnitudes, the `what` register, the adjacency weight) and R4 (the
cluster's owed one-night acceptance checklist).

**Status:** planned - no code changed. All four gating decisions are **ruled** (2026-12-13, `DECISIONS.md` "The
Discovery-Closure Decisions": class `Continuity`, severity hard-now, vocabulary in code, the three proposals confirmed).
The only remaining gate is the operator's explicit start; then one run implements R1 and the acceptance night (R4)
follows the republish. The D-302 cluster itself (D-303..D-308) is landed and verified against the
working tree on 2026-12-13; the verification table lives in the plan's section 0.

---




## D-373 - the D-135 garment gate drops real pronoun-quoted removals; the state/following beat keeps the garment on (session 2355abfb steps 11-13) - FIXED (2026-12-14, code + content; pack 1.9.127; needs a republish/new session)

Step 13 `act.penetrative.legs-up` failed `WardrobeContinuity` on every attempt: the step 12 page draws the panties down and off, the step 13 page has them on/pulled aside (or off), and the verifier flags either way because the wardrobe list and the previous page disagree. **Root cause (the state, not the prose):** the D-135 `GarmentClaimGrounding` (landed 2026-12-14 for the earring case) requires the article/garment word inside the evidenceSpan. The step 11 dress removal ("she stepped out of the last of it and let it fall to the boards") and the step 12 underwear removal ("She hooked her thumbs in the waistband and drew them down ... and dropped them on the boards") are quoted with **pronouns**, so the gate discards them; the committed facts have no `garment-removed`; the state keeps the dress/underwear **Adjusted**; the following beat sees a stale wardrobe while the verifier's previous page (step 12) shows them off.

**Fixed (do not block the removal):** `GarmentClaimGrounding` now grounds the article or the descriptive garment in the **reader-visible paragraph containing the span** (the earring paragraph still names no dress); the `garment-removed`/`garment-adjusted` FactTypes now declare the optional `garment` (descriptive) argument; the extraction prompt requires the garment word/sentence in the evidence span and the `garment` argument when the prose word differs from the article ("panties" for "underwear"). Tests: `DramaExtractionClientTests` **21/21** (the pronoun dress removal; the pronoun underwear removal with `garment: panties`; the earring negative). Pack `drama-core@1.9.127` (pack-manifest; `drama-seed --check` 878 entries; the seed upgraded the two FactTypes).

**Separate writer findings (not the state fix):** the step 13:2 retry scenes open from the step 11 manual ("Don't stop ... his thumb kept circling while she moved on his fingers") instead of the step 12 lap, though the prompt carried the step 12 scene; and all three step 13:2 sub-attempts replaced the must-include "his cock, her pussy" with "the wet of her"/"the wet sound of her on him" (step 13:1 had the explicit words). Both are writer/repair gaps; the act continuity and the explicit clause are right in the contract.

**Acceptance:** a new session on the republished build/1.9.127: the dress/underwear removals commit; the following beat's state and previous page agree. Session 2355abfb is pinned to 1.9.126 and its committed steps 11-12 lack the removals; it cannot be repaired retrospectively.

## D-374 - the ladder is lateral within a band; the top rung triggers the finish (session 4f7e9d76 step 13) - FIXED in source, targeted-tested; needs republish/new session

`DRAMA-SEL-002` said: **"Open encounter has no eligible ladder act, finish, or route-out (act '8g', scene 1, kind 'brief', budget 6/8)."** The exact-code ladder had dead-ended at `8g`: every lower 8x code was refused as `ladder:down` even though those are lateral positions, and the watcher path's `finish.him` was hidden-blocked. **D-374 is not a rigid beat list.** The same band is lateral (oral him/her; lap/behind/bend/prone), a higher band is legal under D-226, a lower band stays refused (D-361), and an exact repeat stays blocked. The authored top rung `8g` is the end of the ladder: the finish is promoted even with budget units left. **[journal/code/operator]**

**Fixed.** `ActRungs.BandOf`, `TopCode`, `IsTop`; `LadderPolicy.Deny` implements band-based lateral/higher/lower plus `ladder:at-top`; `SceneBudget` sets `FinishPending` when the budget is spent or the open act is the top rung; the existing finish reservation selects the eligible finish. The watcher finish visibility is a separate piece of evidence in the combined D-374/D-375 trail. Tests: `LadderPolicyTests` (lateral oral/penetrative, higher D-226, lower D-361, top rung), `SceneActBudgetTests.ATopRung_PromotesTheFinish_EvenWhenTheBudgetHasUnitsLeft`, `EscalationIsNeverExcludedTests.AtTheTopRung_TheFinishOwnsTheBeat_AndNoWorldBeatDoes`. **[code]**

**Proof.** The combined D-374/D-375 targeted union (**145 passed / 0 failed** excluding the pre-existing ALiveThemeReservation baseline; full union 145/1) covers the dynamic ladder continuation, top-rung finish, watcher finish visibility and the D-375 hidden-vantage boundary. No publish/restart, harness, or fresh session was run. `4f7e9d76` remains evidence only; a fresh non-harness session on the republished build must show lateral act/finish movement, the top rung promoting the finish, and the watcher able to finish without a visible-third-party leak. **[test]**

## D-375 - the watcher's shared scene is continuity, not his sightline (session 930219cc step 7) - FIXED in source, targeted-tested; needs republish/new session

`conceal.watcher.trail` failed `DRAMA-VER-001` after three attempts with `[Perception] knowledgeOutsideView`: Dean's hand finding Becky's sleeve, her throat/profile, her listening, and her arms loosening. **The writer was not inventing those events.** The repair prompt carried the full shared scene (`RepairLoop` appends `SceneOnThePageSection`), and that scene contains the sleeve tug and the loosened arms. But the verifier's `positions[0].perceivedContext` was `ActorView` (the `vantage`): a quarter-inch gap under the den baseboard showing only the sofa edge, feet, movement in the desk-lamp glow, and voices. The same split existed on the first render through `SceneSoFarSection`. **The 180-340 covert rule then pushed the wrong fix** ("write the act as he sees and hears it ... at length"), rewarding close-up detail outside the floor-level sightline. **[journal/code]**

**Fixed (the invariant):** the shared scene is event continuity, never sensory evidence for the watcher. `DramaPromptBuilder.SceneSoFarSection` and `SceneOnThePageSection` take a hidden-vantage mode and now say that the page is continuity only, his vantage is the only source of his sensory detail, and close-up actions/gestures/clothing/bodies/faces/expressions/mouths/words may not be imported unless the vantage supplies them. `RepairLoop` uses that mode whenever the position prompt supplies a hidden vantage (including the Scene-kind `conceal.watcher.*` trail) and strips previous `SCENE SO FAR` / `THE SCENE ON THE PAGE` blocks before appending the current attempt's block, so the ordinary unrestricted block cannot survive above it. `ContractBuilder.WatcherVantageClause` restates the boundary and `DeterministicVerifier`'s covert floor no longer asks for more detail without limiting it to the vantage. Ordinary positions keep their existing continuity prompt. **[code]**

**Proof:** `TheSceneSoFarSection_ForAWatcher_IsNotSensoryEvidence`; `TheSceneSoFarSection_ForAnOrdinaryPosition_ContinuesTheSameScene`; `TheSceneOnThePageSection_ForAWatcher_KeepsTheCloseUpSceneOutOfHisSightline`; `TheSceneOnThePageSection_ForAnOrdinaryPosition_KeepsTheOrdinaryContinuityRule`; `TheWatchersVantage_IsStatedFirst_AndBoundsTheSight`; `AWatcherCovert_UnderItsFloor_IsAStyleDeviation`. Focused build + prompt/verifier/watcher union: **145 passed / 0 failed** excluding the pre-existing ALiveThemeReservation baseline; full union 145/1. No content change, no republish, no harness, no new session. Acceptance is a fresh non-harness session on the republished build: the trail commits, and a watcher POV's sleeve/face detail comes only from the supplied vantage, never from the shared scene's close-up camera. **[test]**

