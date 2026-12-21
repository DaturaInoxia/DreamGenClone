# ActSituation derivation and encounter policy — planning and design

**Status:** DRAFT for operator review — **no implementation**
**Date:** 2026-12-21
**Working name:** ActSituation derivation → encounter policy
**Related:** `D142-ACT-IN-PROGRESS-SPEC.md`, `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md`, `D441-ENCOUNTER-NEEDS-ACCEPTANCE-AND-PLAN.md`, `D442-PRE-ENCOUNTER-REFACTOR.md`, `D460` (facade cover), `D379` (encounter frame), `D521`/`D523` (facade-scoped cover), `D524` (touch initiator), `D526` (watch-stance revert)
**Companion implementation plan:** [ENCOUNTER-REFACTOR-MULTI-OTHER-MAN-PLAN.md](ENCOUNTER-REFACTOR-MULTI-OTHER-MAN-PLAN.md)
— persists the refactor roadmap and adds the operator's 1–N other-man requirement (including simultaneous shared
encounters). The participant model there supersedes the pair-only assumptions in §4/§5 of this draft; this draft's
Setting/Exposure/Time/Origin axes remain the input proposal to that plan.

---

## 1. Why this document exists

The session that was meant only to stop **two touch acts in a row** expanded into facade-cover and encounter changes. That path exposed the real issue: the engine's four `ActSituation` kinds (`Brief`, `Private`, `Facade`, `Open`) mix several independent ideas — visibility, audience, company, time, exposure and origin — and then bake the encounter budget and finish into those kinds.

The operator's model separates them. This document records the operator's expected outcomes, the current engine behavior, the parts that are agreed, and the decisions still open. It is the starting point for the derivation table and the dynamic policy table, **not** an implementation plan yet.

---

## 2. Operator expectations (verbatim / near-verbatim)

The operator's statements, 2026-12-21:

- “There should be **Private or Facade** [Public] — the word Facade may be wrong, maybe **Public** is better. **Private** means they are alone (or they think they are alone). **Public** means they can see others and others can see them.”
- “A **Private** may be **brief** meaning they do not have much time, or they have **some time**, or they have **a lot of time**.”
- “An encounter can be **spontaneous** or **planned**. Spontaneous: they happen to already find themselves in the situation for it to happen. Planned: they want it to happen and make it happen, finding a private or concealed spot.”
- “Private may include the husband as **threesome** or **known watcher**. A **threesome** can happen that does not include the husband.”
- “What I am trying to model with the **Facade** is the ‘footsies’ under the table, the touch of the lower behind the counter, while the husband and/or other people can see them … but cannot see what they are doing in the concealed area.”
- “**Public + Exposed** would be true **exhibitionism**, like sex on a public beach. I do not want to restrict the model from doing that; we may create acts for this in the future.”
- “We still need to flow to encounters with a **beat budget**, **allowed acts**, and **finish**. The engine needs to determine the **beat budget** and **finish** dynamically.”

---

## 3. Brief history

| Date | Item | Relevance |
|---|---|---|
| 2026-11-29 | **D-142 ActSituation v2** | Introduced the four kinds and per-beat derivation: Brief (cover/slip), Private (private place + pair alone), Facade (husband present), Open (everything else). Authored fixed budget/finish rows. `[code: ActSituationDerivation.cs]` |
| 2026-12-03/13 | **D-316/D-317 visible cast** | A concealed husband is not an audience and does not flip the pair's scene kind. Hidden observers are known to the engine, not the pair. `[code: ActSituationDerivation.Facts]` |
| 2026-12-13 | **D-360/D-362 slip/brief** | Slip-away became Brief; the private-room precedence was contested and partially withdrawn. `[spec: D-360/D-362]` |
| 2026-12-14 | **D-379 encounter frame** | The selected budget/finish is frozen in an `encounter-frame` on the opening beat. `[spec: ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md]` |
| 2026-12-18 | **D-440/D-441** | Pre-encounter acts and the missing encounter-start gate: “The encounter must not start because a ladder act was picked. It needs a slip away or conceal, or an offer and acceptance then a plan to meet.” **OPEN — no implementation.** |
| 2026-12-18 | **D-442 pre-encounter refactor** | Separates flirt/display, offer/answer, plan/route, true encounter. Full refactor paused/discovery. Partial slices landed: 1a gaze/1b hand-brush no longer open; pre-encounter content; D-508 contact/advance gate. The offer/plan/route gate is **not** implemented. |
| 2026-12-18 | **D-460 facade cover** | A facade cover hides the act from the whole room; a kiss in plain sight is not a facade act. `[spec: D-460]` |
| 2026-12-21 | **D-521/D-523 facade-scoped cover** | The facade contact act writes a `cover`/`cover-change` with `scope: 'facade'`, so the open encounter stays Facade instead of collapsing to Brief. This is an in-encounter patch; it is not an encounter trigger. |
| 2026-12-21 | **D-524 touch initiator** | Other-initiated touch variants made initiator-authoritative (his hands on her); wife-initiated variants her hand on him. Content/test fix. |
| 2026-12-21 | **D-525/D-526 watch-stance attempt** | An unrequested watch-stance change was attempted and then **reverted** at the operator's direction. The watch entry was misnumbered D-525 (D-525 is the husband-reference speech axis); **D-526 records the revert**. The current code is back to the baseline watch behavior. |

**Current tree state at this document.** D-521/D-523 (facade-scoped cover bridge/scope) and D-524 (touch initiator) remain in the tree; the D-525/D-526 watch-stance change is reverted. No code, content or pack change has been made for this design.

**Recent sessions that exposed the problem**

- Session `1077f996-82f0-49e9-ac07-cab203457b37`: the pair are in the living-room; step 5 other-initiated touch opens the scene; `cover {kind: sofa, scope: facade}`; step 6 wife's oral; `publicfacade.pretends` fails `together(wife, husband)` (the `hides-knows` fact was present from the step-3 display). `[journal]`
- Session `4eec4d96-a1f8-47dd-ad76-d41a03889c2b`: the display witness response was `thrills` (voyeurism), saw/knew, but wrote no `hides-knows`/`watched`/`noticed`; `SituationKnowledge` therefore read Unaware; the acts opened with no watcher, and `publicfacade.pretends` failed both `together` and `hides-knows` `[journal]`. The `thrills` knowledge gap is a separate open issue.
- The original goal — **two touches in a row** — is partly the D-442 granularity issue: the 1c–1g acts are still separate one-act storylets; the target is one combined making-out beat, not five stopped gestures `[spec: D-442 §6/§7/§9]`.

---

## 4. Current engine: the mismatch

### 4.1 Current precedence

`ActSituationDerivation` returns four kinds in this order `[code: ActSituationDerivation.cs]`:

1. **Brief** — a `cover` is in force, or she has `slipped-away`;
2. **Private** — the place is at/above the private row's floor and **nobody else is present** (the pair only);
3. **Facade** — her **husband is present**;
4. **Open** — everything else.

The derivation inputs are `CoverInForce`, `SlippedAway`, `LocationPrivacy`, `NobodyElsePresent`, `HusbandPresent` `[code: ActSituationDerivation.Facts]`.

### 4.2 Current authored cells

The four rows carry fixed policy `[code: content/drama/ActSituation/]` and `[spec: ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md]`:

| Kind | Act budget | Finish | Current meaning |
|---|---:|---|---|
| Brief | 2 | allowed | cover in force or slipped-away / short window |
| Private | 3 | allowed | private place, pair alone |
| Facade | 2 | allowed | husband present, covert in company |
| Open | **0** | **not allowed** | public, no cover, no husband; **contact only, cannot carry an act record or finish** `[code: content/drama/ActSituation/actsituation.open.md]` |

### 4.3 What that gets wrong against the operator's outcomes

| Current behavior | Operator expectation |
|---|---|
| Brief is a kind from cover/slip | Brief is **Time**; a private may be brief, some time, or long. |
| Facade is a kind from the husband's presence | Facade is **Public + Covered**; the husband may be one of the audience, a known watcher, or absent. Public/Covered is decided by the setting and the act's concealment, not by him. |
| Private means “only the pair” | Private is a **closed circle**; the husband may be a participant, a known watcher, or a third participant without the husband may be inside. |
| Open is the fallback, contact-only, 0/no finish | **Public + Exposed** is exhibitionism; the model must be able to give it a budget, allowed acts and finish when those acts exist. It is not a contact-only definition. |
| The Open row says it cannot carry an act record or finish | The model still needs to **flow** to encounters with a budget, allowed acts and finish; the engine should determine those dynamically. |
| Hidden observers are a visibility input | The pair think they are alone/Private; a hidden observer is known to the engine but does not flip the setting. A **known** watcher is inside the circle. |

The current engine also **opens on the first `intimacy-step`** (`ActRungs.OpensEncounter` excludes only 1a/1b; `SceneBoundary` opens on the first such step). D-441's acceptance/plan/slip gate is not implemented `[code: ActRungs.cs; SceneBoundary.cs; spec: D-441]`. The touch opening an encounter is therefore a separate but adjacent open problem, not solved by renaming the kinds.

---

## 5. Target model

### 5.1 Axes

| Axis | Values | Meaning |
|---|---|---|
| **Setting** | **Private / Public** | Private = no outsider can see them / they believe they are alone; the inner circle is closed. Public = outsiders are present and mutually visible. |
| **Exposure** | **Covered / Exposed** (Public only) | Covered = the audience can see the pair but not the act in the concealed area (Facade). Exposed = the act itself is visible (exhibitionism). |
| **Company** | pair; husband participant; known watcher; third participant; hidden observer (separate) | Who is inside the circle (participants/known watchers). A hidden observer is unknown to the pair and is tracked separately; it is not a public/private switch. A threesome without the husband is a Company, not a different public/private setting. |
| **Time / Opportunity** | Brief / Some / Long | How much time is available. Drives the budget. Not a setting. |
| **Origin** | Spontaneous / Planned | Spontaneous = the setting already exists. Planned = they arrange/seek a private or concealed spot. Separate from Setting/Time. |

### 5.2 Definitions that must stay stable

- **Private is a closed circle, not a count of two.** The pair, the husband as participant, a known watcher, or a third participant can be inside; no outsider can see them. The pair may believe they are alone; an undetected hidden observer does not change the pair's Private setting, but the engine may know and use it for risk/watchers.
- **Public means the pair are mutually visible with outsiders.** The act can still be Covered: the audience sees them at the table/counter, not what happens in the concealed area. If the act is visible, the exposure is Exposed.
- **The husband is Company, not the definition of Public.** His presence as a known watcher or participant does not make a closed circle Public. He can also be an outsider/public audience member.
- **Time is not a setting.** A Private encounter can be Brief, Some or Long; Public+Covered can be Brief, Some or Long. Cover/slip no longer decide Brief.
- **Spontaneous/Planned does not decide Setting/Exposure.** It describes how the encounter came to be; the trigger gate (D-441) is a separate design.

### 5.3 Old-to-new mapping

| Old kind | Target treatment |
|---|---|
| **Brief** | Not a setting. Brief is a **Time/Opportunity** band. |
| **Private** | Remains **Setting = Private**, but Company may include the husband participant, known watcher, or a third participant. |
| **Facade** | **Public + Covered**. Facade becomes an exposure/setting combination, not a separate visibility kind. |
| **Open** | **Public + Exposed** (exhibitionism) in the model. The old `Open` 0/no-finish/contact-only policy must not define Public; it was a policy fallback, not a visibility definition. |

### 5.4 Conceptual derivation

Inputs should describe the pair's **visible/known circle**, the setting, the exposure, the available time and the origin — not the husband as a visibility switch.

```text
Inner circle = participants + known watchers, from the pair's knowledge
Outsiders     = people the pair can see / who can see the pair, outside the inner circle
Hidden observers = engine-known observers the pair does not know about (separate)

Setting  = Private if no visible outsider; Public if there are visible outsiders
Exposure = Covered or Exposed (for Public; from the cover/sightline and act's visibility)
Company  = pair / +husband participant / +known watcher / +third participant (and the hidden observer separate)
Time     = Brief / Some / Long from the available time/opportunity
Origin   = Spontaneous / Planned from the plan/opportunity facts
```

This is a **proposal**; the exact facts and examples are still to be confirmed. `HusbandPresent` and “nobody else present” are the wrong setting inputs; `CoverInForce` and `SlippedAway` are not setting/time definitions. Hidden observers remain a separate risk/watcher input.

### 5.5 Expected outcomes

| Situation | Setting | Company | Exposure | Time | Origin |
|---|---|---|---|---|---|
| Hotel room, wife + other | Private | Pair | — | Brief/Some/Long | Spontaneous/Planned |
| Same, husband joins | Private | + Husband participant | — | any | any |
| Same, husband knows and watches | Private | + Known watcher | — | any | any |
| Private room + third participant, no husband | Private | + Third participant | — | any | any |
| Private room + hidden observer they don't know | Private (their belief) | Hidden observer | — | any | any |
| Public table/counter, act hidden | Public | Pair/known company | **Covered** | any | any |
| Public table/counter, act visible | Public | Pair/known company | **Exposed** | any | any |
| Public + third participant, no husband | Public | + Third participant | Covered/Exposed | any | any |
| Public beach, sex visible | Public | Pair/known company | **Exposed** | any | any |

The husband can be an audience member in any Public row; he is not a separate setting. A known watcher/participant in a Private row is inside the closed circle.

---

## 6. Encounter flow and dynamic policy

The operator's requirement is still an encounter with a **budget**, **allowed acts**, and **finish**. Removing the four kinds as the policy definition must not remove that flow.

### 6.1 Flow

```text
derive the axes (Setting / Exposure / Company / Time / Origin)
        ↓
resolve the encounter policy
  • budget
  • allowed acts
  • allowed finish family/families
  • start rung / intensity ceiling
        ↓
act beats → finish (if the policy/state allows) → close
```

The derivation should output the **axes**; a separate policy resolution should compute the budget, allowed acts, finish and start rung from the axes plus state (consent/willingness, arousal, boundaries, available acts, cover capacity). The act's own content still owns its requirements (roles, exposure, cover parts, consent).

### 6.2 Budget

- **Driven by Time/Opportunity**, not cover/husband and not a fixed Brief/Private/Facade kind.
- Proposed: Time bands map to a budget, with Company/Exposure/risk as possible modifiers.
- **Open question:** does “beat budget” count **intimacy acts** (the current act budget, with non-act beats free), or **all scene beats**? This must be settled before the formula.
- **Open question:** should the budget be a pure engine formula over the axes/state, or authored time-band policy bands selected by the engine?

### 6.3 Allowed acts

Allowed acts should be the intersection of:

1. **Setting/Exposure** — Private: acts not blocked by outsiders; Public+Covered: only acts the cover can hide; Public+Exposed: acts allowed to be seen (future exhibition content; do not define Public as “no acts”). Current room-cover capacity (`HidingPartsOf`/sightline/`facadeSightline`) is the **Covered** gate, not a `Facade` kind.
2. **Company** — who is available and what roles the act declares (pair, husband participant, known watcher, third participant; hidden observer does not become a participant).
3. **State and act requirements** — consent/willingness, boundaries, arousal, exposure/public-contact, cover parts, cooldowns, the act's own preconditions.

Public+Exposed must be permitted by the model even if no exhibition acts are authored now. The current `Open` row's 0/no-finish/contact-only policy is not the Public+Exposed definition.

### 6.4 Finish

- Finish should be an **allowed finish family under the same policy**, not a permanent per-kind `finishAllowed` boolean: setting/exposure/company/cover/consent/state and the allowed act family determine whether a finish is legal.
- A Public+Covered encounter may have a hidden finish if the finish can be covered; Public+Exposed may have a public finish when such acts exist; Private may have its finishes.
- The engine still promotes/reserves a legal finish at the budget/state boundary; this is the **dynamic finish** the operator is asking for.
- **Open question:** exact finish rule and whether Public+Exposed finish is in the first model or only when the acts are authored.

### 6.5 Freeze or recompute

The current engine freezes the encounter frame at open `[spec: D-379]`. The axes are re-derived per beat. Recommendation for discussion:

- **Resolve the policy at encounter open and freeze it** for continuity; and
- **re-resolve the remaining budget/finish/allowed acts when the situation materially changes** (Setting/Exposure/Company/Time), with the committed act count preserved.

Alternative: recompute every beat; that needs a clear remaining-budget rule. This is open.

---

## 7. Decisions confirmed by the operator

1. The two settings are **Private** and **Public** (Facade is not the second setting; the old word may be wrong).
2. **Private** = they are alone or think they are alone; a closed circle. **Public** = they can see others and others can see them.
3. **Private may include the husband** as a threesome participant or a known watcher.
4. A **threesome can happen without the husband**.
5. **Public + Covered** is the “footsies under the table / lower touch behind the counter” case: the audience can see the pair but not the act in the concealed area.
6. **Public + Exposed** is true exhibitionism (e.g. a public beach). The model must not prohibit it; acts may be authored later.
7. A Private encounter may be **Brief, Some time or Long**.
8. Encounters may be **Spontaneous or Planned**.
9. Encounters still need a **budget**, **allowed acts** and **finish**; the engine should determine the budget and finish **dynamically**.

## 8. Open decisions

1. **Budget unit:** intimacy acts (current) or all scene beats?
2. **Budget inputs/formula:** Time/Opportunity only, or also Company/Exposure/risk/state? Pure engine formula or authored time-band policy selected by the engine?
3. **Freeze/recompute:** freeze the policy at open, re-resolve on material change, or recompute every beat?
4. **Finish:** finish as an allowed-family check under the policy; exact gates; whether Public+Exposed finish is in the model now.
5. **Company/cast scope:** first model supports pair, husband participant, known watcher, third participant without husband — multiple known watchers/multiple participants now or later? The current pair+husband cast model needs extension for a third participant.
6. **ActSituation content rows:** retire the four fixed cells (Brief/Private/Facade/Open), or keep them only as authored policy bands/inputs? If kept, what fields remain (budget, finish, privacy floor)?
7. **Trigger/opening:** D-441's “an encounter needs a slip/conceal or offer/acceptance/plan” gate remains open and is not solved by this derivation. Does the policy-to-encounter flow start only after that gate? (Separate design.)
8. **Naming:** do we keep the name `ActSituation`, rename it to `EncounterSetting`/`Setting`, and how do we avoid “open scene” vs `Public+Exposed` confusion?

## 9. Out of scope for this document

- The D-441/D-442 offer/acceptance/plan/route gate and the pre-encounter content merge (still open/paused).
- The combined making-out beat and 1c–1g granularity (D-442 §6/§7/§9).
- The `displayWitness` `thrills` knowledge gap and the cover/`together` contradiction (separate open issues).
- The watch-stance behavior (D-526 revert; baseline currently restored).
- Any code, content, pack or session change. This is design only.

## 10. Next step

1. Confirm the open decisions above (at minimum: budget unit, freeze/recompute, budget inputs, finish rule, company/cast scope).
2. Write the **derivation table** — exact inputs and expected values for Setting, Exposure, Company, Time and Origin — with the examples in §5.5.
3. Write the **policy table** — how the axes and state resolve to budget, allowed acts, finish and start rung.
4. Only then implement in slices, with targeted tests and a new operator session as acceptance.
