# D-514 — belief evidence at creation (making BELIEFS meaningful)

**Status:** designed/planned; **no code implemented.** Implementation requires the operator's approval of the option and
the content/converter scope below.
**Date:** 2026-12-20
**Evidence:** session `cfaf5d9f-081b-4fb3-b008-37871be93daf` step `9:2`; D-506 (`D506-PROMPT-CONTRACT-CORRECTIVE-HANDOFF.md`).
**ID note:** D-513 is already used in the current tree (advance-response floors); D-514 is the next free ID.

---

## 1. Why this exists

D-506 made `discovered` beliefs safe by suppressing them from the writer prompt (`BeliefWriter.SuppressedFactTypes`)
because the generic sentence `You believe that you learned what Becky was hiding.` carried no usable knowledge
`[code: BeliefWriter.cs; D-506]`. That was the correct bounded fallback, but it is **not the root fix**.

The root cause is at belief creation: the fact type `discovered` requires a concrete `what` argument
`[code: content/drama/FactType/discovered.md]`, but its belief influence writes
`believe(perceiver, fact('discovered', {a: a, b: b}), ...)` and drops `what`
`[code: content/drama/FactType/discovered.md]`. `StateCommitter.WithEvidence` stamps the source fact id, confidence,
level and about-agent onto the belief, but not the source fact's arguments
`[code: StateCommitter.cs:1684-1724]`. `BeliefView` carries only the proposition key/value/confidence/level/about/
pretence/source, and `BeliefWriter` has no concrete `what` to render `[code: ViewBuilder.cs:356-373; BeliefWriter.cs]`.

Classification: **IMPLEMENTATION GAP/BUG** in the belief-creation/projection path (the concrete evidence exists on the
source fact and is discarded), with a **DESIGN GAP** for where evidence belongs in the belief model, how it is
rendered, and which creation paths can supply it. Do not solve this by inventing writer-side specificity or by reading
facts the holder did not perceive.

---

## 2. Verified call graph and creation paths `[code]`

| stage | owner | verified fact |
|---|---|---|
| Source fact | `content/drama/FactType/discovered.md` | `args` require `a`, `b` and `what` (`what` is the concrete hidden fact in plain words). The influence effect believes `discovered(a,b)` without `what`. |
| Direct storylet fact effects | `content/drama/Storylet/watch.confront.md`; `S4StoryletConverter.cs` | `watch.confront` writes `fact('discovered', {a: husband, b: wife}, channel: 'Public')` with **no `what`**; the converter emits the same shape. This is a concrete content gap to audit. |
| `believe(...)` effect | `CelEffects.ApplyBelieve` | Builds the proposition key from the `fact('type', {...})` pattern's arguments. A direct `believe()` would carry only the arguments the effect wrote. No storylet currently writes a direct `believe(` effect; the belief-creating paths found are the FactType influence and the watcher watch-belief below. |
| Perception influence | `StateCommitter.WithEvidence` | Has the source fact in hand and stamps confidence/level/about/source; it does **not** copy any concrete argument from the fact. |
| Watcher watch-belief | `StateCommitter.cs:825-839` | With a `Pretence`, it creates `new BeliefUpdate(watcherId, $"discovered(a={watcher},b={watched})", ..., SourceFactId: responseFactId)` directly. The source is a Backstory `watch-response` fact with `response`/`drive`/`reading`, not a concrete `what`; the concrete thing he saw is the watched act/finish in the step's new facts. |
| State | `SocialModels.cs:55-63`, `StateDelta.cs:13-21` | `Belief` stores `HolderId`, `PropositionKey`, `BelievedValue`, `Confidence`, `Level`, `AboutAgentId`, `Pretence`, `SourceFactId`. `BeliefUpdate` is the journal delta for the same. `DramaJson.Options` has no null-omission setting; `StateHasher` hashes the canonical state JSON. |
| View | `ViewBuilder.cs:356-373` | Maps each held `Belief` to `BeliefView` with the fields above and no evidence/source arguments. |
| Writer | `BeliefWriter.cs` | Parses the proposition key, suppresses `seen`, `present` and `discovered`, renders fixed templates for the other belief types. `RawBeliefsBody` keeps the complete raw verifier belief view (proposition key/value/confidence/level/about/pretence/source); it is separate from the writer. |

### 2.1 The content gap must be explicit

Even with an evidence field, a `discovered` fact created without `what` cannot produce a concrete writer sentence. The
current `watch.confront`/`S4StoryletConverter` shape omits the required `what` `[code]`, so the audit must cover every
`fact('discovered', ...)` effect in the content/converter source. Do not hand-edit a generated pack-only file; the
authoritative content source and the converter decision need the operator's scope approval (AGENTS.md working
agreement).

---

## 3. Options

### Option A (recommended) — creation-side evidence on the belief

Add an optional, writer-safe evidence value to the belief at creation and carry it through the delta/view:

- `BeliefUpdate` and `Belief` gain an optional `Evidence` string; `BeliefView` gains the same.
- `StateCommitter.WithEvidence` stamps evidence from the source fact; the watcher watch-belief path stamps its own
  concrete evidence where available.
- `BeliefWriter` renders a concrete sentence when evidence is present; `discovered` remains suppressed when no
  concrete evidence exists.
- The belief proposition key is **not** changed for this design.
- Mark the optional property `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]` on the persisted state/delta
  records so existing states and deltas without the field serialize byte-identically (old replay/state hashes unchanged).
  New beliefs with evidence change the state hash only for new commits.

Why recommended: the evidence survives the history window, is part of the holder's own belief record, needs no
database lookup or cross-actor access, and lets the verifier reference show the same evidence.

### Option B — resolve evidence from the source fact in the actor's view

Keep `Belief`/`BeliefUpdate` unchanged; extend `BeliefView` (or `BeliefWriter`) to find the belief's `SourceFactId`
among the actor's perceived facts in the current view and render its `what`. No state-schema change.

Limitation: once the source fact falls out of `historyWindow`/`PerceivedHistory`, the evidence disappears; it also only
works where the source fact is present in the view. It does not fix the durable belief record.

### Option C — put `what` into the believed proposition key

Change the belief influence/effect to `fact('discovered', {a:a, b:b, what:what})` (content/converter change). Not
recommended: proposition keys are parsed with `,`/`=` delimiters (`BeliefWriter.ParseProposition`), while `what` is free
text that may contain commas/equals/parentheses; it would also change the belief key, state and any proposition-key
matching. Keep free text out of proposition keys.

---

## 4. Recommended implementation shape (Option A)

### 4.1 Evidence extraction — one projection, no writer guessing

Add one pure domain helper, e.g. `BeliefEvidence` (Domain/Director or Domain/Rendering), that takes the source fact
(and the fact-type catalog where needed) and returns a concrete writer-safe evidence string or null.

Rules:

- Use only **writer-safe plain-language arguments** from the source fact; never copy `gravity`, `band`, confidence,
  level, agent ids, source ids or engine bookkeeping. Do not copy `pretence`.
- Start with the concrete `what` argument for `discovered` and the optional `what` for `evidence-found`/`confessed`.
  The helper is an explicit, tested projection, not "first string argument".
- Preserve source-fact ownership: only facts the holder actually perceived (the perception path already has the fact;
  the watcher path uses the watched act/finish facts the watcher perceived) may supply evidence.
- If no concrete argument exists, return null. The writer then suppresses the type where its template would be
  generic; it never prints `learned what X was hiding` as a fallback and never fabricates specificity.
- New fact types with concrete arguments are added to the allowlist deliberately with a test.

### 4.2 Creation sites to cover

1. **Perception beliefs** (`StateCommitter.WithEvidence`): set `Evidence` from the source fact via `BeliefEvidence`.
   Keep the existing confidence/level/about/source stamping.
2. **Watcher watch-belief** (`StateCommitter.cs:825-839`): when it creates the `discovered` belief for the pretence,
   derive evidence from the concrete watched act/finish facts of that step (or keep it null and suppressed if no
   concrete evidence is available). `watch-response` itself is Backstory bookkeeping and is not evidence.
3. **Direct storylet `believe()` effects** (`CelEffects.ApplyBelieve`): if a direct belief carries concrete evidence in
   its pattern arguments, the helper may use it; otherwise `Evidence` stays null. No content currently uses a direct
   `believe(` effect, so this is a parity hook, not a current source.
4. **Presence beliefs** (`seen`/`present` from sighting) stay suppressed from BELIEFS; LOCATION owns them.

### 4.3 Writer behaviour

- `BeliefWriter` keeps the named `SuppressedFactTypes` behaviour as the safe fallback:
  `seen`/`present` always suppressed; `discovered` suppressed when `Evidence` is null.
- With evidence, `discovered` renders one concrete sentence naming the cast/place and the learned fact, for example:
  `You believe that Becky was hiding something from you: <what>.` (exact wording is an operator-visible prompt decision;
  the test must forbid the old generic sentence and require the concrete `what`.)
- Other templates keep their current names/meaning. Where evidence is available for `evidence-found`/`confessed`, append
  or replace the generic tail with the concrete fact; do not change the proposition/verifier fields.
- `RawBeliefsBody` (verifier reference) keeps the complete raw belief and additionally carries the evidence when
  present, so the verifier can compare a render against everything the holder knows. The writer still never receives
  proposition syntax, raw ids, confidence, level, pretence or source ids.
- No new prose template is added for a type without evidence unless the operator approves it; the D-506 audit remains
  the baseline.

### 4.4 Persistence and replay

- `Belief`/`BeliefUpdate` get `Evidence` as the last optional parameter (default null) with
  `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]`.
- Existing session snapshots and journal deltas without the field deserialize with null and serialize without the field,
  so existing state hashes and replay are unchanged. Add a test for both an old snapshot/delta shape and a new belief with
  evidence.
- New state hashes change only where a new belief carries evidence (expected). Do not claim old hashes changed.
- No new journal table; belief evidence lives in the belief state and the belief delta.

### 4.5 Content/converter precondition

Audit every `fact('discovered', ...)` creation in the authoritative content and converter source, at minimum:

- `content/drama/Storylet/watch.confront.md` and its `S4StoryletConverter` entry — currently missing the required
  `what` `[code]`.
- Any other storylet effect that creates `discovered` without `what` (search both `'` and JSON-escaped `\u0027` forms).

For each, author the concrete `what` (plain words, the act/fixture that justifies it) through the authoritative
source/converter path; never hand-edit generated pack output. This is a content/converter edit and therefore needs the
operator's explicit content scope approval. If a discovered fact still cannot have concrete `what`, the writer keeps the
D-506 suppression; it does not print a generic sentence.

---

## 5. Likely touch map

### Domain / state / journal

- `DreamGenClone.Domain/RolePlay/Drama/State/SocialModels.cs` — `Belief` optional evidence.
- `DreamGenClone.Domain/RolePlay/Drama/State/StateDelta.cs` — `BeliefUpdate` optional evidence.
- `DreamGenClone.Domain/RolePlay/Drama/Journal/StateCommitter.cs` — stamp evidence in `WithEvidence` and the watcher
  watch-belief path.
- `DreamGenClone.Domain/RolePlay/Drama/Journal/SightingWriter.cs` — only if a sighting belief carries evidence (presence
  beliefs stay suppressed).
- `DreamGenClone.Domain/RolePlay/Drama/Cel/CelEffects.cs` — only the parity hook for direct `believe()` evidence, if
  approved.
- `DreamGenClone.Domain/RolePlay/Drama/Rendering/ViewBuilder.cs` — `BeliefView` evidence mapping.
- `DreamGenClone.Domain/RolePlay/Drama/Rendering/…` — new pure `BeliefEvidence` helper (or Director) and its tests.

### Prompt

- `DreamGenClone.Web/Application/RolePlay/Drama/Prompts/BeliefWriter.cs` — concrete `discovered` rendering from
  evidence; keep suppression fallback and other templates.
- `DreamGenClone.Web/Application/RolePlay/Drama/Prompts/DramaPromptBuilder.cs` — `RawBeliefsBody` includes evidence; no
  raw ids/confidence/level/pretence/source on the writer path.

### Content / converter (only if the operator approves the content scope)

- `content/drama/FactType/discovered.md` — no proposition-key change under Option A; audit the influence only if the
  operator wants the fact pattern to carry evidence directly.
- `content/drama/Storylet/watch.confront.md` and `DreamGenClone.Infrastructure/RolePlay/Drama/Migration/S4StoryletConverter.cs`
  — add the missing `what` for the direct `discovered` fact (authoritative source; regenerate, do not hand-edit generated
  pack files). Pack version/hash/seed only through the normal pack path.

### Tests

- New `BeliefEvidenceTests` / `BeliefWriterTests`:
  - `discovered` with evidence renders the concrete value and never the old generic sentence;
  - `discovered` without evidence stays suppressed;
  - `evidence-found`/`confessed` with concrete `what` render the value; without it keep the existing template;
  - no proposition key, agent id, source id, confidence, level or pretence leaks;
  - unknown belief type still fails `DRAMA-CFG-002`.
- `StateCommitterTests` / new belief-creation tests:
  - a perceived `discovered` fact with `what` stamps `Evidence`; missing `what` leaves it null;
  - watcher watch-belief gets evidence from the watched act/finish or stays suppressed when none exists;
  - confidence/level/about/source remain unchanged.
- `ViewBuilderTests` / `D500WriterPromptTests`:
  - `BeliefView` carries evidence; writer prompt is concrete; `ViewReference`/`RawBeliefsBody` is complete and includes
    the evidence;
  - a non-perceived source fact cannot supply writer evidence.
- Replay/hash tests:
  - old snapshot/delta JSON without evidence deserializes and re-serializes byte-identically (same hash);
  - new belief with evidence round-trips deterministically;
  - journal replay of a committed belief with evidence matches the same state.
- Content/validation tests if the content scope is approved:
  - every `discovered` effect carries `what` (`watch.confront` etc.); pack validation/round-trip; pack version is
    regenerated through the authoritative source.
- Existing D-506 tests remain green; `BeliefWriter.SuppressedFactTypes` keeps its documented meaning and `discovered`
  is now suppressed only when evidence is absent.

### Docs (same pass)

- `CONTEXT-AND-MEMORY.md` — beliefs carry concrete evidence at creation; writer vs verifier projections; old journals.
- `PROMPT-SECTIONS.md` — BELIEFS evidence changelog and suppression rule.
- `D500-PER-CHARACTER-MEMORY-HANDOFF.md` — addendum: evidence on `Belief`/`BeliefView`, concrete `discovered`.
- `DATA-MODEL.md` — `Belief`/`BeliefUpdate` evidence field, delta shape, replay compatibility.
- `ARCHITECTURE-V2.md` §12.2/§13 — evidence stamping and verifier completeness.
- `DRAMA-BACKLOG.md` — D-514 status/evidence; `ISSUES.md` — new classification row for the creation-side gap.
- `DECISIONS.md` — append-only D-514 operator decision/implementation entry.
- `VERIFICATION-LOG.md` — targeted runs and pre-existing reds.
- `HOLISTIC-STATE-2026-11-29.md` §2/§4 re-stamp when it lands.
- `ENCOUNTER-ENGINE-REFERENCE.md` only if its belief/visibility section names the belief evidence path.

---

## 6. Open operator decisions before implementation

1. **Approval unit:** approve Option A (creation-side evidence, recommended) or Option B (view-only), or reject.
2. **Content/converter scope:** approve authoring the missing `what` on direct `discovered` facts (`watch.confront` /
   `S4StoryletConverter`) as an authoritative content/converter edit, or explicitly exclude content changes and keep
   those cases suppressed.
3. **Belief-type scope for slice 1:** recommend `discovered` plus any existing belief with a concrete `what`
   (`evidence-found`, `confessed`); the other templates retain their current meaningful relation. If the operator wants
   `asked`/`told`/`lied`/`suspected`/`noticed` to name more than the relation, those fact types currently lack a
   concrete `what` argument and need a separate fact/content decision.
4. **Watcher watch-belief evidence source:** derive from the watched act/finish facts in that step (recommended) or
   leave suppressed until an authored `what` exists for `watch-response`.

Do not implement without an explicit approval of the option and the content/converter scope. No app publish/restart,
no DB migration/reseed, no harness/night run is part of this plan.

---

## 7. Acceptance

A new operator session after rebuild shows a concrete, usable BELIEFS line for a discovery sourced from a
`discovered {what}` fact (not `You believe that you learned what X was hiding.`), the evidence is the holder's own
perceived fact, the verifier reference remains complete, old journal replay and state hashes are unchanged, and a
`discovered` belief with no concrete evidence is absent rather than generic. D-514 is not `done done` on unit tests
alone. If content/converter edits were approved, include the relevant pack/reseed path in the acceptance; otherwise
state the remaining content gap explicitly.
