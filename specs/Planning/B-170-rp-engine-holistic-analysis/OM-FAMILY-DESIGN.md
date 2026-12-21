# THE OTHER-MAN FAMILY — REDESIGN

**Why this document exists.** The `om.*` acts are how the other man drives the night, and in session
`4b579265` they produced the vaguest beat of the run: *"choose one thing that isn't on anybody's schedule…
push him at something"*. A reader cannot say what he asked her to do. This note fixes the family's
vocabulary so that every `om.*` beat has a concrete object, a concrete move, and a state change.

Backlog items: **D-055** (`om.claim` has no object) and **D-056** (no acts for flirting, a suggestive line, a
leading question, or a proposition).

---

## 1. What is wrong today

Nine `om.*` storylets, and they mix three different kinds of beat:

| act | clause today | kind | problem |
|---|---|---|---|
| `om.pursue` | *"Get her attention and keep it."* | move | a goal, not a move — no line, no gesture |
| `om.opportunity` | *"Cross the house and join her where she is…"* | strategy | fine |
| `om.claim` | *"Ask her to choose, and push the husband while he is at it."* | strategy | no object, no consequence, no decision |
| `om.more-time` | *"Suggest they see each other again."* | future ask | fine |
| `om.socialize` | *"Let the room come to him."* | strategy | fine |
| `om.brag` | *"Say a little too much to the wrong person."* | move | fine |
| `om.befriend` | *"Talk to the husband like a person he likes."* | strategy | fine |
| `om.back-off` | *"Take the refusal seriously and keep his distance."* | reaction | fine |

The gap: **the family has strategy and reaction, and almost no moves.** There is nothing for a flirt, a
suggestive remark, a leading question, or a direct proposition. `om.pursue` is where the flirt belongs, and it
only says "get her attention". `om.claim` is where the decision belongs, and it only says "choose something".

---

## 2. The principles every `om.*` act must satisfy

1. **Concrete object.** A reader must be able to say what he said or did. "Something", "a thing", "it" are
   failures of the act, not of the writer.
2. **Register from the character.** The same move reads differently for a dominant man, a charmer, an awkward
   man, a vulnerable one. The register is resolved at plan time from the preset and dimensions, not left to
   the model.
3. **Deniability where the act is deniable.** A flirt can be taken as a joke; a proposition cannot. The act
   states which it is, in the clause.
4. **A fact for the outcome**, so the chain knows what happened — and the *decision* facts are read by later
   beats, not just logged.
5. **A `falls-flat` branch that is as concrete as the success branch.** The refusal/awkward outcome is where
   the drama is; it must be authored, not implied.

---

## 3. The redesigned family

Each act keeps the engine's existing shape: `initiator.role`, `checks` with `lands` / `falls-flat`, effects,
`contract.mustInclude` / `mustNot`, and a `content:om` tag.

| act | purpose | the move | writes (lands) | writes (falls-flat) |
|---|---|---|---|---|
| **`om.pursue`** | the opening | a **named move** to get her attention: a drink brought to her, a joke across the room, a seat taken beside her, a compliment with a second meaning | `courted` | `advance-refused` |
| **`om.flirt`** *(new)* | the line | one **deniable remark** aimed at her — a compliment she can laugh off, a double meaning, a guess about her | `courted`, +`aroused`? (small) | `advance-refused` |
| **`om.leading-question`** *(new)* | the invitation to confess | a **question that invites her to say it first** — *"Does he know what you're like when you're bored?"* | `desire-spoken` (hers) | `advance-refused` |
| **`om.proposition`** *(new)* | the ask | **"Do you want this — with me, tonight?"** in his register (see §4) | `asked`, `desire-spoken` | `advance-refused` / her `refused` |
| **`om.claim`** *(redefined)* | the decision | a **demand** from a fixed set, with its consequence (see §5) | `decided{agreed/deferred}` | `refused` |
| `om.more-time` | the future | suggest they see each other again — with a **when** | `planned` | `advance-refused` |
| `om.opportunity` | remove the obstacle | cross the house / get her alone / get the husband occupied | `stepped-out`, `concealed`? | `advance-refused` |
| `om.socialize` | hold the room | let the room come to him — a specific social action | `gathered` | — |
| `om.brag` | overshoot | say too much to the wrong person — the wrong person named | `overheard` (hers or husband's) | — |
| `om.befriend` | the husband | talk to the husband like a person he likes — about what | `befriended`, `trusted` | `advance-refused` |
| `om.back-off` | the reaction | take the refusal seriously — and do something concrete with it | `backed-off` | — |

New fact types needed: `decided` (with `answer: agreed|refused|deferred` and `until`), `planned`, `befriended`,
`backed-off`, `overheard`. `courted`, `asked`, `desire-spoken`, `advance-refused` already exist.

---

## 4. The register table (`om.proposition`, and the moves too)

Resolved from the preset and dimensions at plan time; written into the clause as an instruction.

| his preset / state | how he asks |
|---|---|
| `om.dominant`, assertiveness high | declarative — he says it, then waits; no hedging |
| `om.charmer` | oblique but unmistakable — a question she can answer without admitting anything |
| `om.eager`, low self-regard | too fast, too much, then a pull-back and a second try |
| `om.awkward` | fumbled, half-said, corrected twice, rescued by her or not at all |
| `om.vulnerable` | honest and exposed; the offer costs him something |
| `om.old-flame` | assumes the answer; references what they did before |
| `om.experienced` | unhurried, matter-of-fact, gives her room to say no |
| any, `intoxication` high | looser and louder than he means to be |

---

## 5. `om.claim` — the strategy beat, in full

Four parts, all required:

1. **A demand**, from a fixed set:
   - **commit** — *"Give me tonight. Tell him or don't, but decide now."*
   - **bring him in** — *"Go and get Ken. I want him to know."*
   - **set terms** — *"One hour. Then we go back out there as if nothing happened."*
   - **test her** — *"Say it out loud. To me. Now."*
2. **A consequence** stated in the demand: what changes when she answers — where they go, whether the husband
   is told, how long it lasts.
3. **Her answer on the page**, in her words.
4. **A decision fact**: `decided{a, b, demand: commit|bring-in|terms|test, answer: agreed|refused|deferred,
   until?}`.

The sexual ask is *not* here — it is `om.proposition`. `om.claim` assumes the attraction and asks for the
**decision**.

---

## 6. The chain (what the family is for)

```
om.socialize / om.befriend          hold the room, keep the husband comfortable
        ↓
om.opportunity                      remove the obstacle (get her alone)
        ↓
om.pursue → om.flirt → om.leading-question     attention → the line → the invitation
        ↓
om.proposition                      "do you want this, with me, tonight"   (register)
        ↓
om.claim                            the demand + her decision             (strategy)
        ↓
om.more-time / escalation / theme acts        the future, or the night itself
```

`om.back-off` is the branch off any of them when she refuses; `om.brag` is the accident that lets the husband
overhear.

---

## 7. What each act must not be

- **Not a goal.** "Get her attention" is not a move; "brings her a drink and sits down beside her" is.
- **Not a mood.** "The tension rises" is not a beat; a line or a gesture is.
- **Not a summary.** "He makes his interest clear" is the thing the act must *show*, not state.
- **Not the same move twice.** Two consecutive `om.*` beats must use different moves (this is the reset the
  loop needed, now at the content level).

---

## 8. Acceptance

For any night:

1. A reader can quote the line or name the gesture from every `om.*` beat.
2. `om.proposition` asks a question with a yes/no answer, in a register a reader can identify as *that man*.
3. `om.claim` produces a demand, a consequence, her answer and a `decided` fact, and the next beat is visibly
   affected by the answer.
4. A different cast produces different moves and a different register for the same acts.
5. No `om.*` clause can be satisfied by the word "something".
