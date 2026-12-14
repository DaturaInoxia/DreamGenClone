# The Drama Engine — the reconciliation (docs vs code vs backlog)

**Status: reconciliation, 2026-12-05.** This is the real picture: for each capability, **what a doc claims**, **what
the code does**, **what the backlog says**, and **the truth**. Built by reading the docs (`HOLISTIC-STATE`,
`ARCHITECTURE-V2`, `DRAMA-BACKLOG`, `ACT-STAGING`, `THEME-MODEL`, `TARGET-MODEL`, `REASSESS`) and the code.

---

## 1. Who decides the beat

| source | claim |
|---|---|
| `ARCHITECTURE-V2` A-39 | **characters drive selection** — every storylet names an initiator role, eligibility is the initiator's intention, intention strength is the main salience term |
| D-168 / `TARGET-MODEL` §8 | the **manager's intent** is the encounter's authority; it checks proposals against the goal/conditions/outcome |
| `TARGET-MODEL` §9 | the policies propose, the director schedules, **the manager applies the intent's conditions**, the selector resolves |
| `DRAMA-BACKLOG` D-186 | the manager's verdict is **outside selection** — the layers disagree about what is playable |
| `DRAMA-BACKLOG` D-180 | the manager's verdict covers only the **proposal**; the fallback paths return a beat it never checked |
| the code | the `AgentDirectedSelection` builds the intent, the `AgentDirector` proposes and checks, the `StoryletSelector` then re-selects (the pin) |
| `DRAMA-ENGINE-INTENT` (new) | the **manager decides; the pick is the law** |

**The truth:** the code has both layers, and they **disagree** (D-186/D-180). The new intent says the pick is the law;
the code still lets the selector's eligibility/salience/coherence override it (the envelope/the passes). The fix is the
intent's model: the pick is the authority, the selector resolves the beats **without a pick**.

---

## 2. The act ladder / the warm-up

| source | claim |
|---|---|
| `ACT-STAGING` | the acts are the kinds (the ladder code's family), the depth (the rung), the position, the exposure; the warm-up rungs (1a-1f, 2a-2d) belong to no family |
| `ACT-STAGING` §2 | the staging layer is **landed** (pack 1.9.21) |
| `ARCHITECTURE-V2` A-41 | the escalation is a **per-pair causal partial order**; rung = f(band, privacy, arousal, intimacy history, affect); an encounter can stop at any rung |
| the acts' content | the `act.manual.her`/`act.oral.mutual` gate on `agent(wife).affect.arousal >= min(...)`; the effects add the arousal |
| `DRAMA-ENGINE-INTENT` (new) | the **warm-up ladder is the design** — each act raises her desire, opening the next |
| the code | the acts' preconditions are the arousal gate; the `IntensityExecutor.EnvelopeFit` **zeroes** an act outside the intensity window |

**The truth:** the ladder's **mechanism** (the arousal gate + the effects) is implemented and correct. The **broken**
part is the envelope: an act outside the window gets salience 0, so it can never be drawn — the warm-up can't climb past
the envelope. The doc's own claim ("a salience term, never an eligibility") is false in effect. **The fix:** the envelope
floors, not zeroes; the pin bypasses it.

---

## 3. The situations / the themes / the arcs

| source | claim |
|---|---|
| `THEME-MODEL` | replaces the eight legacy themes with a coherent set |
| `ARC-MODEL-V2` | an arc is a **situation**, not a beat family; the four layers (the content library/the frames/the segments/the connective) |
| `ARCHITECTURE-V2` A-38 | arcs **observe, never steer** |
| D-163 | the arc model v2 **designed, not implemented** |
| D-175 | the **theme layer is dead** by beat 15 on this cast |
| the code | the 9 theme families; the `ThemeArc`/the `ThemeIgnition`; the `SituationTerms`/the `SituationResolver` (my new model, not the engine's input) |
| `DRAMA-ENGINE-INTENT` (new) | the situation is the unit; the theme/arc are the label/the ending |

**The truth:** the design says situations, the code has themes + a stub situation model; the theme layer is measured
dead (D-175). The situation model is the direction, not the implementation.

---

## 4. The completion / the ending

| source | claim |
|---|---|
| `ARCHITECTURE-V2` A-42 | several endings — the terminal basins |
| `CompletionCheck` | the ending is offered from a terminal basin, or forced at the span end, or taken by the operator |
| the code | the **terminal-basin offer was removed** (the `ArcRecognizer`/the `DramaState.Arcs` gone) |
| `DRAMA-ENGINE-INTENT` (new) | the ending is the span end / the operator's take |

**The truth:** the completion is now the timeline end/the take only; the basin-driven offer is dead. The design doc
still describes the basins. The intent page says the span end/the take — so the doc is stale, the code matches the
intent.

---

## 5. The cast / the persona

| source | claim |
|---|---|
| `CHARACTER-DRIVEN-OUTCOMES-PLAN` | the cast parity/variety; the personas must diverge; the divergence baselines |
| B1/B2/B3 baselines | the divergence measured |
| `DRAMA-ENGINE-INTENT` (new) | the persona is causal; drastically different → drastically different |
| the code | the `AgentPolicy`'s goal weights are **code constants**; the pack weights are planned |
| the truth | the divergence works partially (the baselines exist); the persona→outcome causality is not fully proven |

---

## 6. The prompt / the prose

| source | claim |
|---|---|
| `PROMPT-SECTIONS` | the section registry/layout |
| D-171/D-173/D-174 | the appearance/the decision-first/the interaction history |
| the code | the scene/position prompts; the intent block added |
| the truth | the prompts work; the position half of D-174 is pending; the intent is now in every call |

---

## 7. The backlog's open items that contradict the intent

| item | the issue | the intent violation |
|---|---|---|
| **D-175** | the theme layer is dead by beat 15 | the situation/theme must not gate the night |
| **D-180** | the manager's verdict covers only the proposal | the pick must be the law |
| **D-181** | a display never answers: the other man has no reaction | the situation must progress |
| **D-182** | the wife never proposed her own display | the characters drive (A-39) |
| **D-186** | the manager's verdict is outside selection | the pick must be the law |
| **D-190** | the second other man's model | the cast/divergence |
| **D-172** | the perceived appearance | the view/the knowledge |

**The truth:** the backlog **already records** the pick/the selection contradiction (D-180/D-186) and the theme death
(D-175). The intent page and the reconciliation agree with the backlog; the code lags.

---

## 8. The consolidated truth

1. **The intent is the manager's pick is the law** — the code lags (D-180/D-186, the envelope, the coherence passes).
2. **The warm-up ladder's mechanism exists** (the arousal gate + the effects), but the **envelope zeroes** the acts
   (the fix: the floor).
3. **The situations are the design; the themes are the implementation** — the situation model is a stub.
4. **The ending is the span end/the take** — the basins are dead (the code matches the new intent; the old doc is stale).
5. **The personas diverge partially** — the causality is not fully proven.
6. **The prompts carry the intent now** — the prose layer is the most complete.

**The order to close the gaps:** the envelope floor (the warm-up) → the pick is the law (D-180/D-186) → the intent
journal → the situations input → the theme retirement → the cast causality.
