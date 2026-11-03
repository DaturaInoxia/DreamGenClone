# B-174 - Character Actor Model: Option A vs Option B (Research Brief)

| Field | Value |
|---|---|
| Backlog | B-174 |
| State | `designed` (research item; deliverable = this folder's design spec) |
| Parent epic | B-170 (`specs/Planning/B-170-rp-engine-holistic-analysis/README.md`) |
| Operator decision | 2026-11-02: make the Actor Model A-vs-B decision its own research item before W7 |
| Gate | RP-engine change gate applies: no code until plan + operator confirmation |
| Relation | Parallel-friendly with B-173/B-175; W7 (interrogation + actor memory) and W8 (perception/epistemic model) consume its spec |

Deliverable: `DESIGN-SPEC.md` (2026-11-03).

## 1. Why this item exists

B-170 Part 1b requirement 2 asks for a **Character Actor Model + interrogation surface**: each
character is an Actor backed by LLM + RAG, and the operator can CHAT with any character (in or
after a session). The design doc (section C) poses two architecture options and a recommendation,
but the decision is load-bearing: W7 (interrogation surface + actor memory, including a greenfield
RAG stack) and W8 (perception + epistemic model) both build on it. This brief exists so the
A-vs-B decision has criteria and a bounded outcome instead of a preference.

The core argument from design doc C.2: **knowledge asymmetry is the engine of this product's
themes** (the husband's ignorance, the wife's private knowledge), and it is today only
prose-enforced (theme contract lines) — which the LLM routinely leaks. A structural per-actor
perception model makes ignorance a data property. Second argument: the operator wants to
**interview** characters, which requires a per-character memory store, not the shared transcript.

## 2. Decision criteria (what "done" means)

The research concludes with ONE of:

1. **Option B adopted (hybrid: actor-as-data + RAG + chat), with a design spec.** The spec
   defines the Actor Model (perception model + per-actor memory + interrogation surface), remaps
   every item in section 4, and answers every section-5 question. Acceptance: the spec passes a
   design review against the no-fallback, replayability, and knowledge-asymmetry requirements.
2. **Option A adopted (persistent LLM agents).** Only if the analysis shows Option B cannot meet
   the knowledge-asymmetry or interrogation requirements at acceptable cost. The spec must then
   name the specific B failure (cost, coherence, or fidelity), not a preference.

## 3. The options under analysis (design doc C.3)

- **A - Full actor agents.** Each character is a persistent LLM agent with its own RAG index,
  own emotion state, possibly autonomous loops. Deepest fidelity, natural chat; but N actors x
  LLM calls per turn (cost explosion), memory divergence/contradiction between actors, hardest
  to keep deterministic/replayable.
- **B - Hybrid: actor as data + RAG + chat (recommended).** Keep the batch-turn scene generation
  (one prompt per actor response). Add: (1) a PerceptionModel (per-character knowledge state
  updated from events + line-of-sight), (2) ActorMemory (RAG index over interactions filtered by
  perception + existing per-actor summaries), (3) a CharacterChatService (interview prompt that
  retrieves that actor's evidence). Actors are CHARACTERS; the scene generator is the WORLD.
- **C - Status quo + chat over transcript.** Chat answers from the shared transcript with a
  persona header. Zero infra, but leaks knowledge across characters and violates the premise.
  Rejected as a candidate on the merits.

## 4. Analysis scope (what the spec must cover)

- **Cost/latency budgets per turn** (scene generation) and **per chat message**, for A vs B.
  Current baseline ~7 auxiliary LLM calls/turn + N actor responses + narrative close (design doc
  E6); the spec must state how each option changes this.
- **Knowledge-asymmetry guarantees.** How ignorance becomes structural (perception rows +
  knowledge-scoped rendering per Layer 3 / round-3 A1) vs prose-enforced.
- **Interrogation-surface quality.** The omniscient type is the default (character answers
  freely, in character, with full-session knowledge); the perception-scoped and FACADE modes are
  alternates (design doc C.6). Snapshot isolation (last completed turn, never mid-turn state) and
  read-only canon + explicit "inject as steer" (round-3 B6) are hard rules.
- **Cross-actor consistency.** The batch-turn scene generator stays (one prompt per actor
  response + narrative close); the spec must state how per-actor memory stays consistent without
  the divergence risk of independent agents.
- **Replayability.** Seeded RNG (E16); what is deterministic (perception, memory indexing, sim)
  vs sampled (prose).
- **Per-character dynamic reactions** (Q3 core). What "reactions are per-character and dynamic"
  (computed from perception + disposition + stats, never scripted) requires of each option.
- **RAG infrastructure is greenfield** (round-2 B2): embedding provider selection (UI-backed),
  vector storage, indexing jobs, retrieval tuning — the repo has none today.
- **Boundary with W8.** B-174 decides the architecture and defines the event/perception-row
  semantics that W8 extends into the epistemic model (levels, pretence, branch outcomes) and that
  B-175's milestone evaluator consumes as evidence.

## 5. Design questions the spec must answer

1. What is the Actor Model decision (A vs B), and what is the concrete evidence for it?
2. Per-turn and per-chat cost/latency budget for the chosen option — quantified, with ceilings.
3. What is a "perception row" and an "event" (schema), and how are they produced (line-of-sight
   B-169 + events + told-information + evidence objects)?
4. How does the actor memory (RAG index) compose with the existing per-actor `SessionMemorySlot`
   summaries, and what gets indexed vs summarized?
5. What does the interrogation surface need per answer mode (omniscient / perception / facade):
   retrieval, prompt, and snapshot semantics?
6. Where does emotion continuity live between turns (director state vs agent state), and what
   breaks if actors are stateless between turns?
7. How is replayability preserved given LLM sub-decisions and a RAG index?
8. What is the RAG build-out scope (provider, vector store, indexing, retrieval tuning), and how
   is it sized under the E14 config-surface contract?
9. What interface contract does this spec EXPORT for W8 (event/perception semantics) and for
   B-175 (evidence bundles)? What does it ASSUME from B-173 (clock/time) and B-169 (spatial)?

## 6. Dependencies and budget

- Inputs from other research: B-169 (spatial line-of-sight feeds the perception model); B-173
  (clock time — the snapshot of "the last completed turn" and event timestamps); B-175 (event/
  perception semantics are consumed by its evaluator).
- No code. Output: this folder's design spec (architecture + schemas + budgets + failure-mode
  walkthrough) + decision record.
- Timebox: 2 research sessions; the current transcript-only status quo (Option C) is the
  comparison point for "is this better".
