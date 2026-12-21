# D-123 — HANDOFF (bodies, stop point, then the 28 acts)

**Item:** D-123 in `DRAMA-BACKLOG.md`. **Status:** part 2 (the `mechanics` field) is done; parts 1 and 3 are not.
**Operator has given the go.** This document is the whole job, in three parts, in order. Do not merge the parts:
each ends with a gate (tests + one real night) before the next starts.

---

## Part A — finish the builder (code)

### A1. The identity line (fix first — it is currently broken)

`ContractBuilder.MechanicsClause` composes:

> *"The act is **{betrayalWhat}**. Its mechanics: …"*

`betrayalWhat` **does not exist on any `act.*`** — it is missing on all 29, and `act.manual.him` writes no
`betrayal-act`. The field exists only on the retired `ladder.*` rungs. So the composed clause currently reads
*"The act is ."*

**Fix:** take the identity from the act's own `title` / description line (or author `betrayalWhat` on the acts). Then
**print a composed clause end to end** for `act.manual.him` and read it — the tests do not catch an empty first
sentence.

### A2. `BODIES IN THIS SCENE`

A new prompt section emitted **after `LOCATION AND PRESENT AGENTS`, before `CONTRACT`** (see
`DramaPromptBuilder` section list L157 and headings L113–120).

**Data flow (one source):**

```
CharacterDefinition.identity.ref  (LegacyCharacterTemplate)
  → Templates.PayloadJson         (endowmentLength "Long", endowmentGirth "Thick", stamina, recovery,
                                   ejaculationIntensity, vaginalTightness, lubrication, sensitivity)
  → BODIES IN THIS SCENE          (one line per present agent, in words)
```

**Rules:**
1. **One line per present agent** — the partner included, not only the POV. Background agents present in the scene get
   lines too.
2. **The profile's own string first** (`"Long"`, `"Thick"`); a fixed band translation of `agent.sex.endowment*` only
   when the profile field is empty; **nothing** when both are absent.
3. **No raw numbers** in the block (no `=72`, no `girth=76`).
4. **Silence, not a placeholder.** An agent with no `CharacterDefinition`, no legacy ref, or a template that does not
   resolve gets **no line** — not "unknown", not "a man".
5. The numeric dimension, if kept, is **seeded from the profile** (band table), not drawn independently.

### A3. The stop point

- **Plan field:** each position records `stopPoint: "stop-at-act" | "finish-in-act"` (default `stop-at-act`).
- **`finish-in-act`** writes `fact('finish', …)` and sets the same `endsEncounter` flag the `finish.*` acts set, so
  D-121's one-finish-per-scene rule applies unchanged.
- **Verifier** (`DeterministicVerifier` L419; rung check at `DramaStepOrchestrator` L3789): `stopOverrun` and
  `ladderRungOutrun` are suppressed **only** when the plan asked for `finish-in-act` **and** the prose ends in the
  orgasm. Anything past it — a next act, a second finish — still fails.

### A4. Tests owed (three)

1. **Prompt block** — a render contains `BODIES IN THIS SCENE` with a line per present agent; no raw `endowment` number
   in the block; a character with no profile data produces no line; the partner has a line.
2. **Verifier** — a `finish-in-act` beat passes with the orgasm on the page; a `stop-at-act` beat fails if it orgasms;
   a second finish in the scene fails (D-121).
3. **Backwards compatibility** — an act with no `mechanics` still composes a clause from its `mustInclude`, with no
   empty identity line and no empty mechanics list.

### A5. Gate

`drama-seed --check`, seed, **one real night**: a handjob beat that uses the profile's words ("long", "thick"), and a
`finish-in-act` beat accepted with the orgasm on the page. Report the night id and the two prompt excerpts.

---

## Part B — the content pass (28 acts, content only, no code)

Only after A5 passes. **Mechanics only.**

### B1. The mechanics field

```
mechanics: {
  hands:    what the hands do,
  body:     which body detail to use ("as the bodies block states"; never name a body),
  sound:    the wet, the breath, the noise,
  response: the partner's reaction,
  pacing:   the rhythm and where it changes,
  stopHint: this act's stop point
}
```

The clause is composed from these + the bodies block + the stop line. The act's existing identity line
(`mustInclude`) stays.

### B2. Bands — one band per commit, `drama-seed --check` + seed + **one real night** after each

| band | acts |
|---|---|
| **1. warm-up** | `act.gaze`, `act.hand-brush`, `act.hold`, `act.kiss`, `act.neck` |
| **2. clothed / skin** | `act.touch.clothed`, `act.grind.clothed`, `act.bare-skin`, `act.breast`, `act.undress` |
| **3. manual / oral** | `act.manual.her`, `act.manual.mutual`, `act.oral.her`, `act.oral.him`, `act.oral.mutual` (the exemplar is `act.manual.him`) |
| **4. penetrative** | the nine `act.penetrative.*` |

The band's night must show the band's acts on the page at the level of the exemplar: the body as the profile states
it, the mechanics in detail, and the stop the beat asked for.

### B3. Rules for this pass

- **Do not touch preconditions.** That is D-080/D-118 territory; this pass is text only.
- **Do not name a body** in the clause — the block does.
- **Do not change the identity line.**
- **Do not add `relocation`,** do not change rungs, do not change effects.
- One band per commit; a failed band's night stops the pass until it is fixed.

---

## Part C — the finishes (12 acts, audit only)

They are already detailed (349–1,057 chars). **Audit only:**

1. the clause refers to the bodies block (no hardcoded body);
2. the stop line matches `stopPoint` (a finish act always finishes — `stopHint` should say so, not "stop at the act");
3. the destination wording matches the act (where it ends).

No rewrite unless an audit item fails.

---

## Acceptance for the whole handoff

1. Every `act.*` has mechanics; no composed clause is missing its identity line.
2. Every render carries `BODIES IN THIS SCENE`, one line per present agent, in profile words, no numbers.
3. `finish-in-act` works and does not break the one-finish rule.
4. A four-band night sequence reads as detailed act prose, with the body from the profile and the stop the beat chose.
5. Report, per part: the tests, the seed output, the night id, and the two prompt excerpts (mechanics clause, bodies
   block).
