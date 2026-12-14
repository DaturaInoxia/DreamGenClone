# The Drama Engine — target model

**Status:** draft for review, 2026-12-04. This is the spec the implementation answers to. It is derived from the
product goal and the accepted architecture (`ARCHITECTURE-V2.md`), not from the migrated legacy shape. Where the current
data or code disagrees, **this document is right and the current shape is the gap.**

---

## 0. The product

A **NSFW erotica engine** in the NTR / cheating-wife / cuckold genre. The **erotic encounter is the goal** — the
emotional engine (the marriage, the knowledge, the desire, the guilt, the reclaim) is the fuel and the texture, and it
exists to make the encounter happen and mean something. The personas are causal: the same scenario with different people
must go differently, and drastically different people must go drastically differently.

The engine is not a neutral simulator that *can* produce an encounter. It is a story engine whose **success function is
the encounter**.

---

## 1. The goal, stated as the acceptance

A session succeeds when it produces **the encounter**, end to end:

- **the wife** — uninhibited, or **converted** through the night from cold to participating;
- **the husband** — unaware, aware, or permitting (he does not need to say yes to be cuckolded);
- **the other man** — willing, in his own style;
- the **acts** escalate by state to a **finish** with a finishing move (and a facial where the landing is one), then the
  **resolve** (cleanup/reclamation/composure) and the **return** (the composed act normal).

A session that does not reach the encounter is a **fail** — and the engine must never fail by reporting *"rejected by
X"*, *"not in a private space"* or *"no acts qualify"*. Those are not explanations; they are the bug. The engine's job
is to **route around** the soft obstacles and to keep pushing.

---

## 2. The principles (non-negotiable)

From `ARCHITECTURE-V2.md`:

- **A-01** the engine decides the load-bearing outcomes before generation (seeded checks over computed propensities);
- **A-02** the prose renders under the beat contract; a verifier checks it; a bounded repair; per-class deviations;
- **A-03** every character prompt is that character's view; public/covert/private channels; the reader transcript is
  omniscient and never fed raw to a character;
- **A-04** Layer 2 is the deterministic situation director (authored situations: roles, preconditions, checks, effects);
- **A-05/A-06** one social-state model + CEL; the step journal is the source of truth;
- **A-38** sequences are **recognized** from the facts, never stored as a stage/cursor;
- **A-39** the **characters drive selection** — an intention, an initiator, an agenda; intention strength is the main
  salience term;
- **A-40** counters/thresholds are never causes;
- **A-41** escalation and intensity come from the situation (the pair's history, the privacy, the arousal, the affect);
- **A-42** several endings (the terminal states, recognized);
- **A-43** contracts describe only the moment; no arc-direction language;
- **A-44** prove it headless.

Operator rulings on top:

- **the gates are not vetoes.** A low drive, a reluctance, an unaware husband, a non-private place, a missing act are
  **registers to write and obstacles to route**, never reasons the encounter cannot happen.
- **the ladder is a guideline.** The typical full encounter, end to end, is the *coverage reference* for the content
  and the pacing — not a gate, not a mandatory order.
- **a low-drive wife is not restricted from a hand job; she is just unenthusiastic about it.** The act is available; the
  register carries the reluctance.
- **the persona is causal**, and the divergence is measured.
- **the engine always pushes toward the encounter** — a bias, never a script.

---

## 3. The actors (the people are the engine)

Every principal is an **actor** with:

- a **persona** — the personality preset, the sexual self, the circumstance, the five base stats (desire, restraint,
  dominance, loyalty, self-respect), the desires/fantasies/limits, the kinks, and the rest of the authored persona;
- a **state** — the affect (arousal, guilt, thrill, tension, jealousy, intoxication, …), the needs, and the current wants;
- a **knowledge** — what this actor knows, believes, suspects, and conceals (the coupling below);
- **relationships** — the marriage/dyad states, the attraction, and the history;
- a **wardrobe** — the recorded clothing state;
- **intentions** — what they want this beat (A-39), derived from the persona + the state, in the moment.

**The persona is the causal input.** The same scenario, the same seed, a different persona/stats → a different night;
a drastic persona difference → a drastic outcome difference. The measure is the acceptance's divergence test (§11).

---

## 4. The knowledge and the stance (the genre's emotional engine)

The kink is *who knows what*. The coupling for the proposition *"she is having sex with another man"*:

| state | he | she | the scene is about |
|---|---|---|---|
| **unaware** | doesn't know | knows | the discovery risk (the cheating) |
| **secret** | knows | doesn't know he knows | dramatic irony (her freedom, his private torment) |
| **mutual** | knows | knows he knows; both pretend | **the performance** (every ordinary line is a move) |
| **open** | knows | knows he knows; acknowledged | what it means (compersion/humiliation) |

The **display** is separate from the knowledge: each principal shows a face (he shows ignorance; she shows not-noticing
that he is showing ignorance). The double performance is the point.

The husband's **stance** (unaware / suspicious / watching / told / serving / excluded / reclaiming) is a first-class
state; the wife's **desire** and the marriage's **state** are the other half; the other man's **style** is the third.

---

## 5. The situations (the content)

The content is a **library of situations**, not themes or arcs:

- **the acts** — what physically happens (the hand job, the oral, the manual, the penetrative, and their variations), each with its
  roles, its preconditions, its checks, its effects, its the;
- **the displays** — the exposure/show acts (the flash, the bend, the kneel, and the like);
- **the social/conversational beats** — the flirt, the approach, the cover, and the invitation;
- **the confrontation/discovery beats** — the notice, the question, the evidence, and the challenge;
- **the finishes** — the finish with the move and the facial;
- **the aftermath** — the cleanup, the reclaim, the composed return, the act normal.

Each situation declares: the roles, the preconditions (the state), the checks, the effects, and the **frame** it is
written in (what it means, who sees, who knows). No situation belongs to a theme/arc container.

**The ladder** is a *guideline* over the act library: the typical full encounter's range and order (the hand job → the
oral → the penetrative → the finish). It is consulted for coverage and pacing; it never decides eligibility or order.

---

## 6. The escalation (the state, not the ladder)

- the acts available are a function of the **state** — the pair's prior intimacy history (A-41), the arousal, the
  privacy, the place, the affect, the permissions (the knowledge/frames);
- an encounter may stop at any point, skip, revisit; the rungs are the guide, not the gate;
- the **soft conditions** (the drive, the reluctance, the place, the cover) shape the **register/pace**, never the
  occurrence;
- the **hard no** is only the genuine boundary/limit/consent — the consent/limits, never the denial.

---

## 7. The encounter (the success function)

The encounter's spine:

```
entry (the situation that gets them together: the approach / the display / the slip)
  -> the acts (the library, escalated by the state)
  -> the finish (who + the move + the facial)
  -> the resolve (the cleanup / the reclamation / the composure)
  -> the return (the composed act normal / the reclaim)
```

- **the gates**: the wife (uninhibited or converted), the husband (unaware/aware/permitting), the other man (willing).
  The engine's push works all three in the same night.
- **the conversion**: a cold wife's state can move (desire, curiosity, and the willingness) through the night — the other man's
  pursuit, the displays, and the attention — until the encounter is reachable. The conversion is a **state path**,
  not a script.
- **the finish**: the `finish.him`/`finish.her` — the finisher, the finishing move (the location/the tier/the control),
  the facial type; planned, never prose-minted; one finish per act family.
- **the resolve**: the body/place cleanup, the reclamation (hers/the his), the composure.
- **the return**: the `publicfacade.composed-return`/the `finishresolve.return` — the composed facade, the residue
  named, the party resumed; the knowledge state decides the register (unaware/secret/mutual/open).

---

## 8. The manager's intent (the encounter's authority, not a beat list)

`EncounterIntent` — the declarative frame the encounter wants:

| field | meaning |
|---|---|
| the goal | what the encounter is for (the encounter / the discovery / the display / the joining) |
| with | the role (the other, the husband, the audience) |
| the outcome | the recognized end state (the finish, the joining, and the terminal ending) |
| the secrecy | what the world may see (the unaware/secret/open) |
| by when | the urgency (the theme window/the segment's the/the night) |
| the conditions | the hard boundaries (the consent/limits) + the soft conditions to route (the privacy/the cover/the cast/the alone) |

- the intent is **derived** from the live state (the live arc, the theme, the place, the state), not authored per scenario; one finite mapping;
- the manager **checks** the proposals against the intent; it **vetoes only the hard conditions** (the genuine
  boundaries/limits); the mismatches are **notes/weights**, never vetoes;
- the manager **recognizes the end** from the facts (the finish / the resolve / the return / the terminal state); it
  never advances a stage/cursor;
- it never emits a beat list.

## 9. The selector (the resolver)

- the characters' **intentions** propose (A-39); the **policy** produces each agent's beat; the **director** schedules one
  reaction;
- the **manager** applies the intent's conditions/end;
- the **selector resolves** the situation: the candidates (the library), the place, the staging;
- the **engine's checks** decide the outcomes (A-01);
- the **prose** renders (A-02/A-03); the **verifier** checks; the **journal** records.

---

## 10. The concepts — judged against the goal

| current concept | does for the goal | the target |
|---|---|---|
| the **theme** | the register (the tone/heat) and the frame (who knows, what it means) | the register/frame — **not** the content's taxonomy |
| the **arc** | the night's shape and the ending, recognized from the facts (A-38) | the recognized shape/the terminal states — **not** the owner of beats |
| the **act ladder** | the typical encounter's coverage/pacing (the guideline) | the coverage guideline — **not** a gate/order/taxonomy |
| the **storylet** | the authored situation | the **situation** (the roles/the conditions/the checks/the effects/the frame) |
| the **fact** | the state's record | the state — the one truth the journal writes |
| the **pinned session** | reproducibility | retired with the legacy; **new sessions only** (the ARC-MODEL-V2 policy) |

---

## 11. The acceptance (the definition of done)

The acceptance is the **new session + the divergence**, not a unit test and not a claim.

1. **The encounter happens**: the uninhibited wife + the oblivious husband + the willing other man → the acts → the
   finish → the resolve → the return, no `DRAMA-VER-001`, no prose-minted finish.
2. **The conversion**: a low-drive wife reaches a participating encounter (the hand job is available; the register is
   hers); the session does not fail.
3. **No veto excuses**: the engine never reports *"rejected by"*, *"not private"* or *"no acts qualify"*; it routes
   (the cover/the slip/the act).
4. **The persona is causal**: the same scenario/seed, the different persona → a materially different night; the drastic
   persona → a drastic difference.
5. **The knowledge/stance drives the emotional engine**: the four coupling states produce the different beats and the
   different registers.
6. **The headless** (A-44) + the night (A-02).

---

## 12. The gap (the current shape vs the target)

| area | current | the target |
|---|---|---|
| the content | the theme-keyed/duplicated storylets; the closed library | the situation library |
| the escalation | the ladder gates/the act codes | the state; the ladder a guideline |
| the gates | the cast/place/preconditions **veto** | the soft conditions route; only the boundaries veto |
| the persona | the decoration (the same night regardless) | the causal input (the divergence) |
| the knowledge | the asymmetric facts; the `mutual` missing | the coupling state + the display |
| the manager | a veto checker (the two conditions) | the intent's conditions/end, the encounter's authority |
| the session | the pinned legacy/pack | the new session only |

---

## 13. The method (so it does not fall apart again)

1. **The target model** (this document) stands.
2. **The acceptance tests** are written from §11 — they are the gate.
3. **The implementation** answers to the tests; a rule without a test is not implemented.
4. **The traceability**: the design rule → the test → the code site.
5. **Done** = the acceptance, a new session, the divergence — never a code change and never a green unit suite alone.
