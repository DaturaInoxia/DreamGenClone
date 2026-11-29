# F-014 - Role-state asymmetry: wife-specific enhancements generalized without adaptation (the husband and other man get her vocabulary, her machinery decides her, theirs is thin)

Prose session: 9373e52d-d2b5-401d-b92d-3adc81f1d747 | Steps: all (prompt-level, every scene beat) | Status: classified

## Prose evidence (quotes, step numbers)

The operator's hypothesis: "there was some enhancements done to the wife character role that were not done to
the other character roles… this may explain why the Husband Character issues." Prompt-level evidence from THIS
session (engine-side, from `DramaLlmCalls`):

- **s8 scene prompt, "HER STATE RIGHT NOW" — KEN's state line, in the wife's body vocabulary:**
  *"Nothing has started in her body - she is cold to it so far. Tension is high: her thoughts keep circling it
  and it shows in her hands. The risk is a cost to her, not a draw."* (Ken's actual `affect.arousal=13.53`; the
  VALUE is his, the WORDS are hers.)
- **s6 scene prompt, same section — DEAN's state line:** *"She is warm and getting warmer; it would not take
  much now."* (The other man rendered as "She".)
- **No attribution:** the section concatenates one unattributed line per bound agent under a wife-worded heading,
  so a scene with wife + husband (s8) shows two "she" paragraphs and the writer cannot tell whose is whose.
- Prose correlate: the s8 flat-null interior ("Nothing in that room looked wrong to me", F-003) was written while
  the prompt told the writer nothing true about Ken's inner state in words it could use.

## Mechanism trace (code + spec citations, probes run)

**Internal documentation (the operator's suspicion is on record):**

- **M13 (REVIEW-architecture-2026-11-03-r4, MEDIUM, disposition "config-only/UI-backed"):** "Wife hardcoded as
  the only transgressor… wife-only axes in code (M13)" — routed to W3/B-187, not yet resolved.
- **FINISH-VOCABULARY-FIT §4.4:** "**The ladder moves only the wife.** …today zero of the 145 storylets write
  the other man's arousal (grep: `agent(other).affect.arousal` appears in no storylet effect)."
- **D-064 (AFFECT-EROSION-HANDOFF):** the whole handoff is the wife's gate — "The gate is one behaviour — when
  **she** stops keeping her distance"; parts 1–4 move her arousal/tension/thrill; part 5 is "HER STATE RIGHT
  NOW" ("The prompt never carried **her** affect at all").
- **DESIGN-QUESTIONS-2026-11-02 (F.8 + wife axes):** the wife got the shared axes "**plus wife-specific axes**:
  pursuit mode (passive / covert pursuit / permission-seeking / open)" — no husband/other equivalents designed.
- Counter-evidence (the base layer IS role-symmetric): EXECUTION-PLAN S2 ("The per-role base for the five
  dimensions no stat reaches… `RoleBaseExtras`, keyed **wife/husband/other**"), and the DimensionDefinition
  registry is role-agnostic (`owner: Agent` — probe `dims.sql`).

**Implementation (probes against the dev DB and source):**

- `AffectMood.cs` (Domain/Drama/Director): every band sentence is hard-coded feminine — "She is turned on past
  hiding it - **wet**, flushed…", "what **her** body is doing", "**her** thoughts keep circling it". No role
  parameter exists.
- `DramaStepOrchestrator.AffectMoodNotes` (line ~3280): loops **all bound agents** — the wife-built renderer is
  applied to husband and other man verbatim. `DramaScenePromptBuilder` renders the values concatenated under the
  heading "HER STATE RIGHT NOW" with no agent names (probes `mood-sections.sql`, `mood-content.sql`: present in
  the s6/s7/s8/s10 scene prompts).
- State-write counts (probe `effect-agents.sql`, `husband-writes.sql`, 633 storylets): `agent(wife)` 539,
  `agent(husband)` 108, `agent(other)` 122, `agent(self)` 0; **`agent(wife).affect.arousal` 446** vs
  `agent(other).affect.arousal` 62; husband `sex.*` writes **2**; `husband-stance` writers **4**.
- Genesis: IMPLEMENTATION-DECISIONS-2026-11-19 ("genesis draft (editing **only the wife's** dimension values
  inside the declared preset ranges)") — the per-session drafting scope is wife-first (full verification of the
  18 `GenesisRule` entries deferred to the F-003 investigation).
- Related known items on the husband's thin machinery: D-090 (stance recorded but "not monotonic and not read"),
  D-117 (`husband.confront` hardcodes a knowing husband, no perceptiveness gate), D-124 (three stances in one
  night).

## Root cause (one paragraph, exact link in the chain)

The chain link is **prompt construction, second-order content effects**: the wife's inner life was built first
and deepest (erosion drift → appetite/gate → affect-in-words → oversensitivity → pursuit axes), and the
generalization passes never followed. `AffectMood` reads the bound agent's OWN dimensions correctly but renders
them through hard-coded feminine band sentences, and the scene prompt concatenates the results without naming
the agent — so every scene beat with a bound husband or other man feeds the writer state-in-words that is
literally not about "him", under a heading that says it is about "her". Behind the prompt defect sits the
content asymmetry the docs already flagged (M13; "the ladder moves only the wife"): the wife's state is the
engine's main live channel (446 arousal writers) while the husband's sexual self is nearly inert (2 writers),
which starves the husband's interiority and makes his per-beat noticing checks (F-003's `falls-flat`) the ONLY
thing deciding what he knows.

## Classification (BUG / DESIGN GAP / CONTENT-CONFIG / BY DESIGN + citation)

Two halves, one finding:

1. **The mood rendering (wrong vocabulary/pronouns for non-wife agents + no attribution): BUG /
   IMPLEMENTATION GAP** — against D-064's own stated goal ("**different characters should behave differently
   based on their stats**", operator's words, D064-AFFECT-EROSION-HANDOFF header) and against §12.3's
   per-character self-frame principle. The prompt must render each agent's state in that agent's words, named.
2. **The state-content asymmetry (the ladder moves only her; his sexual self inert): CONTENT/CONFIG ISSUE +
   the acknowledged M13 design item** (W3/B-187 scope, ARCHITECTURE-V2 §10) — fix belongs in the storylet
   catalog (and D-135-adjacent content work), not in code.

## Blast radius (components, callers, spec sections, migrations, tests)

- Code half: `AffectMood.cs` + `AffectMoodTests`, `DramaStepOrchestrator.AffectMoodNotes`,
  `DramaScenePromptBuilder` (section heading + per-agent lines), the scene prompt's budget lines; no migrations;
  tests: `AffectMoodTests` (pins "no digits", would pin role-voiced sentences), scene-prompt builder tests.
- Content half: 633 storylets' effect targets (the ladder/act families writing her arousal 446×), the pack
  seeders/converters (`LadderConverter`, act converters), DATA-MODEL §3.2/§5 (dimension registry is fine — the
  writes are content), D-135 for garments (adjacent), M13/B-187 for the role-agnostic transgressor axes.
- Spec sections touched: §12.3 (prompt sections — the mood section is not in the spec's list; it is an
  implementation addition), §10 (social-state model role symmetry), ARCHITECTURE-V2 §25 if role-specific axes
  are to be designed for husband/other.

## Proposed fix / route (plan + file list | analysis doc + backlog item | data change)

Not routed yet — two separable proposals, both requiring the operator's approval (engine-code gate):

1. **Small bug fix (recommended):** role-neutral or role-voiced `AffectMood` sentences + per-agent attribution
   in the scene prompt's mood section (e.g. "Becky — She is turned on past hiding it…"; "Ken — …" in his own
   words). Files: `AffectMood.cs`, `DramaScenePromptBuilder.cs` (heading "HER STATE RIGHT NOW" → a neutral
   "STATE RIGHT NOW" with named lines), orchestrator wiring, tests. Blast radius small; no state changes; no
   spec conflict (it completes D-064's intent).
2. **Content route (onto D-135/M13/B-187):** author state writes for the husband's and other man's affect/sex
   dimensions in the act/ladder families (the §4.4 "one content gap on his side" note is the plan's seed), so
   the mood lines have something true to say about them.

## Decision request (what the operator must approve or decide)

None — decided 2026-11-29 00:54–01:10 (see Outcome).

## Outcome

**Operator rulings, 2026-11-29 00:54–01:10:**

1. **The mood-rendering fix is APPROVED as part of the F-003 change set** — the §25 ruling places the preset
   voice line "in the same 'who is in this scene' block as the F-014 mood fix (one builder, one truth)". The
   Drama backlog already carries this fix as **D-137** ("AffectMood renders every agent's state in a feminine
   voice under a 'HER STATE RIGHT NOW' heading"), marked to land first.
2. **The content half routes to the Drama backlog's own umbrella D-136** ("Role-state asymmetry, content half",
   with splits D-136a state writes in the act/finish families / D-136b husband-other arcs / D-136c the affect
   machinery / D-136d the CEL surface) — not a new item. **S4.2's belief-confidence-from-perceptiveness half
   is scoped into D-136c**: `Fact` carries no confidence field, the `fact()` CEL effect takes none, and
   `believe()`'s required `pretence` has no null literal — the belief-confidence design belongs to D-136c's
   pass, not a pack tweak.
3. **The preset question was resolved by the operator's correction:** the preset is a per-session draw
   (`65f7ef4d`/`b8141d12` = `husband.oblivious`; `9373e52d` = `husband.observer`) — F-003 owns the trace with
   every claim session-pinned.
4. **Execution status:** the builder/mood fix is part of the F-003 plan delivered 2026-11-29 01:10 — execution
   BLOCKED by the concurrent D-132 working set; sequencing owed by the operator.

(filled forward as execution proceeds; forward-only — never delete history)
