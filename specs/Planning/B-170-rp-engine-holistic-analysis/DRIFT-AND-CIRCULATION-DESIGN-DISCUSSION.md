# Drift and social circulation — a design discussion

**Status: two rulings taken and landed (D-293); the rest is still discussion only.** The operator ruled the drift's
direction fix and the touched-person fact effects on 2026-12-09 (see §0); nothing else in this document is decided. It
records the operator's observation on
session `6dfc7865-a455-45a4-b839-76ccaefa0c35`, the evidence for it, the systems that already exist, and the options and
questions that need a ruling. The operator's words (2026-12-09): *"Are there systems in place to drift Wife — Becky
stats from where they are? Do we need to consider adding more storylets or other systems, this is boring, and
repetitive, also she has spent the whole time with other man, this is not realistic, what are your thoughts."*

**Anchors.** Intent: `DRAMA-ENGINE-INTENT.md` (the encounter is the goal; the state decides; no scripts).
Budget: D-226 (short 2 / medium 4 / long 8, a promotion, not a gate). Scene kind: D-142, D-291. Crossing: D-283 and
`POST-CROSSING-PLAN.md`. Decisions log: `DECISIONS.md` (append-only).

---

## 0. Rulings taken (2026-12-09, D-293) — landed, pack `drama-core@1.9.101`

- **The drift reads the pair, not the slot.** An agent drift rule now binds `other` (the primary other man; `self` when
  none is cast), and the `forbidden-touch` / `desire-spoken` terms read **both** slot orders. This closes the direction
  defect: step 2's `{a: Dean, b: Becky}` warmed him and not her, and the decay's off-switch missed it too. `[journal,
  code]`
- **A touch moves both people.** `forbidden-touch` now applies `conscience -3` / `boundaryFirmness -1` to **both** slots
  (the actor keeps `libido +1` / `impulseControl -1`). The wife's line now moves whichever slot a producer writes her in
  — symmetric, because the producers do not agree on the order (see §10). Pack `drama-core@1.9.101` (876, hash
  `93a27471…`), `drama-seed upgraded=6 skippedOperatorEdited=1`. `[code, journal]`
- **Q1 ruled and landed (D-294).** A serving escalation act outranks a non-act proposal while it is eligible; the
  other man's pursuit stays the legal fallback. `AgentDirector.ServingAct`; step 7's act 0.5165 vs the flirt 0.645830 is
  the new test `AServingAct_OutranksTheOtherMansPursuit_WhenBothAreEligible`. Pack unchanged `1.9.101`. `[code, journal]`
- **Tests.** `DriftReachesStateTests` (the wife as `b` now drifts; the husband does not; her boundary/conscience move;
  the both-order predicate), `ForbiddenTouchExtractionTests` (the six-effect set with both-slot assertions),
  `PackValidityTests` — green. Pre-existing reds reported separately in D-293.
- **Still open:** A (pre-act content), C (the gate's route from her pressure), D (circulation), E (storylet kinds),
  F (the discovery false positive), the `a`/`b` convention (§10), and Q5/time (D-296/D-295). **Q3 is landed (D-297)** —
  the advance now reads the couple's satisfaction, the husband-dyad's resentment and the attention deficit (§11).

---

---

## 1. The session in one paragraph

`6dfc7865` is The Party, head **25**, running, pack `drama-core@1.9.99` `[journal]`. The pair slipped to the den at 6,
the husband noticed/overheard/was let down the discovery chain (4, 5, 10, 11, 12, 19, 20, 21), the pair flirted and
dodged him (7–8, 14–17, 23–25), and **no act ever played** — no `intimacy-step`, no `crossed`, no `sexual-contact`
`[journal]`. The wife and Dean were together for most of the night; Ken oscillated between watching/searching and
withdrawing to the game room.

## 2. The state at head 25

**Wife, Becky** (`4a3e7417…`, hallway) `[journal, state]`: arousal **21.79**, tension **53.79**, thrill **62**, guilt
7.25, conscience 73.49, boundary firmness 72.98, receptivity 21.27, **need.attentionDeficit 100**, need.climax 61.06,
libido 64.83, self-regard 84.13.

**Other man, Dean** (`a9e0782a…`, hallway): arousal 35.63, receptivity 65.33, boundary 39.74, conscience 32.79,
exhibitionism 80.75, impulse control 30.51. Wife–other dyad: attraction **84.10**, familiarity 75.01, access 70.36,
stakes 88.93, closeness 8.30, trust 0, commitment 0 `[journal, dyads]`.

**Husband, Ken** (`e5043e83…`, game room): arousal 13.89, tension 13.89, attentiveness 56.97, perceptiveness 92.84,
acceptance 100, compersion 74.99, encouragement 66.89, jealousy 16.08, humiliation 13.28, voyeurism 20.70, sexual
confidence 22, endowment length 36 / girth 32, stamina 20, recovery 5 `[journal, state]`.

**The couple:** `deadBedroom`, frequency 21.31, variety 21.28, initiative balance 31.17, satisfaction **wife 23.55 /
husband 9.85** `[journal, couple]`. Wife–husband dyad: attraction 41.89, closeness 21.44, commitment 60.11, trust
20.57, resentment 41.48, love 45.67 `[journal, dyads]`.

## 3. What exists today

**3.1 The per-hour drift rules** (`content/drama/DriftRule`) `[code]`:

| rule | predicate | rate |
|---|---|---|
| `drift.affect.arousal` | no `intimacy-step` and no `forbidden-touch` in 60 min, arousal > 5 | **−2/hour** |
| `drift.affect.arousal-proximity` | `desire-spoken` or `forbidden-touch` or `tension-spike` or an `advance-refused` keep-distance within 240 min | **+3/hour** |
| `drift.affect.tension` | always | −2/hour |
| `drift.affect.tension-proximity` | the same four facts within 240 min | +3/hour |
| `drift.disposition.boundaryFirmness`, `.conscience`, `drift.dyad.attraction`, `.closeness`, `drift.couple.satisfaction`, `drift.need.attention`, `.intimacy` | per rule | per rule |

**3.2 `BeatBookkeeping`** `[code]`: refusal wear (+6 per refusal, ×0.85 a beat), the refusal bump decay, the neglect
crack (`need.attentionDeficit` +5 and tension +1.5 on every unattended beat).

**3.3 `AwakeningDrift`** `[code]`: the three sexual-self dimensions (standards/climax/toGive), permanent, nightly-capped.

**3.4 Storylet effects** `[content]`: the acts are the big movers (`act.manual.her` adds arousal +12, boundary −0.5);
the displays add arousal +1, thrill +5; **`om.flirt`, `om.leading-question`, `om.proposition` have no effects at all**;
`om.pursue` only moves him to her and writes `stepped-out`.

**3.5 The act gate** `[code, content preconditions]`: an act needs `present` + `together` + an arousal threshold scaled
by her own boundary+conscience — `act.bare-skin` ≈ **34.6**, `act.manual.her` ≈ **39.0** at her 72.98/73.49 — plus,
for manual, a cover/slip/privacy. Her `need.attentionDeficit`, resentment, dead-bedroom satisfaction and thrill are
**not** inputs to the gate.

## 4. What the night shows

**4.1 The drift ran against the story** `[journal, DeltasJson]`:

| | step 3 | step 16 | step 25 |
|---|---|---|---|
| arousal | 23.96 | 19.83 | 21.79 |
| tension | 26.96 | 37.80 | 53.79 |
| thrill | 30 | 52 | 62 |

The arousal fell because the −2/hour decay ran almost unopposed; the tension rose because the tension-proximity facts
fired often; the thrill rose on the displays. The night built **frustration**, not arousal.

**4.2 The act chain went dead** `[journal, DramaActChain]`: steps 3–8 had 4 eligible acts; from step 9 onward
`actEligible = 0` and `actDrawable = 0`, all 120 blocked by `preconditions`. The only act path was the lowest-gate
acts, and the falling arousal closed them.

**4.3 The pursuit does not touch the state** `[content]`: the `om` beats have no effects. The "sustained exposure to
the other man" drift is **fact-triggered, not presence-triggered** — the pair can be together for twenty beats and the
drift does not know, unless a `desire-spoken`/`forbidden-touch`/`tension-spike`/`advance-refused` fact happens to be
written. The `forbidden-touch` at step 23 is the first one, and her arousal then ticked up 21.29 → 21.79 `[journal]`.

**4.4 The wife's own agenda loses the round** `[journal, direction]`: at step 23 her `reawaken.attention-lands` proposed
at 0.489 and Dean's `om.flirt` at 0.6458; he won. The pattern repeats.

**4.5 The party has no social fabric** `[content counts; journal, direction]`: the pool has `om` 19, `wife` 17,
`husband` 19, `display` 19, `group` 14, `publicfacade` 13, `world` 22, `ambient` 5 — but the selected beats are the
om pursuit and the husband's discovery chain. The wife is not moved between the husband, the guests and Dean; the
engine has no circulation.

**4.6 A related state defect** `[journal]`: step 11 recorded `discovered` (Provenance Prose) and `husband-stance
{confronts, knownToWife: true}` from a render where Ken opened the den door on them — but no act had happened. The
discovery chain is running ahead of the affair. This is not the drift question, but it corrupts the knowledge state the
drift and the husband's beats read.

## 5. Findings

- **F1 — the pre-act beats are state-inert.** The `om` family writes nothing; the only arousal-positive non-act beats
  are the displays (+1). The per-hour decay is the dominant input, so the night trends down.
- **F2 — the act gate has no route from her pressure.** The gate is arousal vs boundary+conscience. Her deficit 100,
  dead-bedroom satisfaction, resentment 41.48 and thrill 62 are not inputs; the reawaken spark that does read the
  deficit loses the round. The character's pressure cannot open the act.
- **F3 — "proximity" is not proximity.** The proximity drift reads four facts, not the pair's exposure; the exposure
  beats do not write them, so "she spent the night with the other man" is not a drift input.
- **F4 — no circulation, weak wife agency.** The pursuit wins the director's round; the wife's beats lose; the party's
  social beats are unused; the pair stays pinned together.
- **F5 — the discovery chain is ahead of the affair, and it is not one-way.** The concrete case (session `6dfc7865`
  steps 11–12): step 11 `husband.look-for-wife` renders Ken opening the den door on her and the extraction writes
  `discovered` + `husband-stance {confronts}` `[journal]`; step 12 then selects `discovery.near-catch`, whose contract
  requires *"nothing seen"* and *"the door not opening"*, and renders Ken's voice through the door (*"You in there?"*)
  while they ignore him `[journal]`. The near-catch's precondition did not exclude `discovered`, so the chain replayed a
  pre-discovery beat after the discovery. **Interim gate (D-292, pack `drama-core@1.9.100`); superseded by the continuity
  ruling D-302/B and its items D-303–D-308 (2026-12-11):** the near-catch now needs an act in the scene (D-304),
  `discovered` requires `what` and the find writes `found-out`/`watched` (D-305), and `husband.look-for-wife`'s contract
  names the find and forbids the affair confrontation (D-305). `DiscoveryChainTests` **7/7** pins it. The
  discovery-without-an-act knowledge state is answered by the same items: the find is a `found-out`/`watched` record, and
  `discovered` names the specific hidden fact.

## 6. Options and the questions they need ruled

**A. Make the pre-act beats move the state (content).** The `om.flirt`/`om.leading-question`/`om.proposition` should
write the facts the drift reads (`desire-spoken`, `tension-spike`, `forbidden-touch`) and/or add arousal, as the
displays do. Cheap; restores the drift's counterweight; makes "she spent the night with him" mean something. Question:
*what should the pursuit write, and how much?*

**B. Make the proximity drift presence-based (code/content).** The rule says "sustained exposure to the other man"; it
should read the pair's presence/exposure (together + the place's privacy/window), not only the four facts. Question:
*is "proximity" the pair's `together` state, or the exposure facts?*

**C. Give the act gate a route from her pressure (design).** Either the deficit/resentment/dead-bedroom/thrill lower
the effective threshold, or the reawaken spark wins more rounds, or the tension/thrill converts to arousal. This is the
"she breaks" question: is the neglect a route into the act, or does the gate stay purely boundary+conscience? The
intent page says the state decides; the character's pressure is state. Question: *which pressure, and how much?*

**D. Add social circulation / wife agency (selection + content).** The wife's own beats and the party's social beats
need enough utility to take some rounds; the other man's access should be limited by the party; the husband should be
something other than the discovery chain. Question: *a circulation rule (the wife's time split), or more content with
utility, or both?*

**E. More storylets (content).** Only after A–D: the pool is not tiny (om 19, wife 17, husband 19, group 14,
publicfacade 13, world 22); the problem is the effects and the selection, not the volume. Variety is still needed
(the same `om.flirt`/`om.leading-question` twice; the husband's chain repeated), but adding names without state
effects would repeat the loop.

**F. Pin the discovery false positive (state).** A `discovered` (the affair) and a `confronts` stance without an act
is a knowledge-state defect; it should be investigated separately from the drift question.

## 7. What does not change

D-226's budget (2/4/8, a promotion), D-142/D-291's scene kind, D-283's crossing and `POST-CROSSING-PLAN.md`, D-219's
finish, the migration/pack discipline, the "no scripts / no default for a gate" rules. The drift rules themselves are
not the problem; their inputs and the content's effects are.

## 8. Acceptance (what a night must show)

- **A:** a night where the flirt/lead/proposition beats raise the arousal and the act chain stays alive past the
  mid-night (acts drawable, not all blocked).
- **B:** the pair together for several beats triggers the proximity drift without a special fact.
- **C:** her accumulated neglect/resentment can produce a crossing (or the spark wins its share of rounds) while the
  boundary/conscience still read as firm; the crossing is not forced, it is reachable.
- **D:** the wife spends some beats with the husband and the party, not only with the other man.
- **F:** no `discovered` (the affair) without an act behind it.

## 9. References

- `6dfc7865-a455-45a4-b839-76ccaefa0c35` — the session (head 25, pack `drama-core@1.9.99`).
- `DRAMA-ENGINE-INTENT.md`, `ENCOUNTER-MODEL-ONE-PAGE.md`, `DECISIONS.md` D-226, D-142/D-291, `POST-CROSSING-PLAN.md`.
- `content/drama/DriftRule/*`, `BeatBookkeeping.cs`, `AwakeningDrift.cs`, the `act.*` preconditions, the `om.*` entries.
- `HOLISTIC-STATE-2026-11-29.md` §2/§4/§5.

---

## 10. Evidence corrections (2026-12-09)

The discussion's shape holds; three numbers/claims in it are wrong and were checked against the pack and the session.
Recorded here rather than rewritten in §3–§5 so the original reasoning stays legible.

- **§3.5 / F2 — the act gate is higher than stated.** `act.bare-skin` is **49.29** and `act.manual.her` **55.46** at her
  72.98/73.49 (`45 * (0.5 + ((b/100 + c/100)/2))`), not 34.6/39.0: the document halved the average a second time
  (34.647/38.978 are exactly the double-halved values). F2 is stronger than written, not weaker. `[code]`
- **§3.4 / F1 — the `om` family is not state-inert.** `om.flirt`'s landing branch writes `courted` and thrill +4;
  `om.leading-question` writes `desire-spoken` and thrill +6; `om.proposition` writes `asked`, `desire-spoken` and
  arousal +6. The real gap is narrower: only the proposition moves *arousal*, and it fell flat at step 17. `[code,
  journal]`
- **§4.1 / F3 — "the `forbidden-touch` at step 23 is the first".** There is one at step 2 (`world.join-the-party`),
  written `{a: other, b: wife}`; the proximity rule's `{a: self}` could not see it. The first fact that matched her was
  `desire-spoken {a: wife}` at step 16 — after which her proximity suite fired. That is the defect D-293 fixed.
  `[journal]`
- **§4.1's table, minor.** The "step 3" column is step 2's state; the trend is unchanged. `[journal]`
- **The missing causal beat (new).** The act *was* eligible at steps 3–8, and the wife proposed it at 5/6/7/8. At step 6
  she won (utility **0.7378**) and the manager routed the unmet `alone` via `brief.slip-away`; at step 7 the act's
  utility fell to **0.5165** (the intent's urgency floor 1.0 → 0.7 once `alone` was met) below Dean's **0.645830**, and
  the om took every beat after. The night missed the ladder by one selection (0.13 utility), then by 0.09 arousal at
  step 9. That is Q1 in the discussion and remains open. `[journal, code: AgentPolicy]`

---

## 11. Q3 and Q5 — the outcomes (ruled 2026-12-09, D-295); the mechanisms are open

**Q3 — frustration moves her toward the advance.** The operator: *"the sexual frustration is supposed to make her closer
to willing to cheat, if she was fully satisfied with husband sex life she would be less likely to fall for the advances.
This is my expected outcomes, not telling how it should be implemented."* The outcome: her willingness to accept the
other man's advance is a function of her sexual frustration — low couple satisfaction, the husband-dyad's resentment,
the unmet need — and a fully satisfied wife is **less** likely to fall. **Landed (D-297): mechanism 1.** The acceptance
ramp in `DesireAcceptance.Cel` now adds `0.20 × (1 − satisfaction) + 0.10 × resentment + 0.10 × attentionDeficit`, read
through `spouse(wife)`; `om.proposition` and `om.leading-question` carry it; the term is zero at satisfaction 100, so
the satisfied wife keeps the old odds and the session's wife gains ~+0.29. Mechanism 2 (her initiative) and 3 (the slow
drift) remain open. Proposed mechanisms, for the record:
1. The wife-side propensity of the explicit advance (`om.proposition`, and her own `awaken.asks-for-it`) reads
   `1 - couple.satisfaction` + the husband-dyad resentment + the attention deficit. Direct, content-level, and it is
   where "falls for the advances" actually happens.
2. Her own initiative utility rises with the same terms (she seeks him), not only her answer.
3. The `drift.disposition.boundaryFirmness` / `.conscience` rate scales with it — the slow erosion. Needs a
   `couple(self, spouse)` drift binding (the same class of change as D-293's `other`).

**Q5 — the party pulls them apart; a failed advance or a later appointment ends the scene.** The operator: *"The
scenario should pull them apart, she is at a party with her husband there should be interactions between them, a failed
pursuit or proposition or maybe later appointment should end the scene not just continue on to the next minute."*
Proposed:
- **(a) A failed explicit advance closes the scene.** A non-landing `om.proposition` (the ask) or `om.pursue` (the
  approach) closes it with a `refused` reason; the pair separate and the party's couple/group/world beats become
  eligible. The deniable `om.flirt` / `om.leading-question` do **not** close it — that would chop the night into
  one-beat scenes. **Landed (D-299):** the commit writes an `advance-refused` with the approach beat tag; the selector
  derives `EncounterPhase.Rebuffed`; the party/husband beats serve for two beats while the act/pursuit are denied (the
  director path blocks them). Open: the two-beat hold is a chosen value. **D-300** closed the selector-path gap: the
  approach-over law now fails the pursuit/act/display in `Rebuffed` in the selector too.
- **(b) A later appointment closes it and schedules the next — not the next beat.** The pair agree to meet later; the
  scene closes `appointed`, a time and place are written. The beats between are (c) + (d) — the party and the
  wife–husband interactions — so time passes on the page, and the wife's anticipation for the appointment is part of
  that passage. The appointment scene opens only after a **declared time shift/montage** (D-296): the engine cannot
  reach a later appointment by ticking 10–15 minute slots; the skip is `TimeSource.Skip`, journaled (`time-jump`), and
  the drift runs over the skipped minutes. The session's step-17 `secret-meeting` is the fact to extend with `atMinute`.
  **Landed (D-298):** the `atMinute` (default +60), `EncounterPhase.Deferred`, the inverted selection filter, and the
  **declared skip** are in — after three social beats the advance jumps to the appointment minute (`TimeSource.Skip`,
  recorded, the drift over the whole passage), and the appointment scene opens there. **Forced proof (2026-12-10):**
  `DeferredAppointmentHarnessTests` seeds `secret-meeting {atMinute: 600}` into the head and asserts the snapshot
  round-trip derives `Deferred`, the skip lands on 600, and the next beat starts there — no night randomness. **D-300**
  closed the selector-path gap: the approach-over law (`EncounterPhasePolicy.ServesInApproachOver`) now fails an
  act/display/approach/route/finish candidate in `Deferred`/`Rebuffed` in the selector too. **D-301** landed the
  anticipation pass: the skip raises `need.climax`/`tension` and holds arousal instead of cooling her. **D-309** landed
  the `time-jump` fact (a declared skip/montage/clamp or an over-band draw commits the jump). Open: the anticipation
  weights (1/1/2 per hour) and the rebuff hold (2 beats) are proposals.
- **(c) A short post-close social window.** For N beats after a `refused`/`appointed` close, the om's pursuit cannot
  outrank the wife/couple/group beats — the party reclaims them. A selection window, not a new scheduler.
- **(d) The wife–husband beats use the window** (`husband.check-in`, `wife.couple-time`, `husband.encourage`), so
  "interactions between them" are the beats that play, not just the absence of the om.

**Risk.** (a) is the strongest and matches the observation; it also makes the night a rhythm of approach → refusal →
party → appointment instead of one long stalled courtship. The risk is choppiness if it fires on every approach; (b)
and (c) are what keep it from ending in the same minute.

**The time dependency (D-296).** The engine's clock is a uniform draw inside the played storylet's `duration` band —
in `6dfc7865` every beat advanced 7–22 minutes with `source: Draw` and `montageMinutes: 0` `[journal]`. It cannot reach
a later appointment by ticking those slots. `TIME-SYSTEM-DESIGN.md` §9 says Phase A (record) is built and B–E are open;
the only jumps today are the `ArenaChooser` montage of a *passed activity* and the `DayCycle` night skip `[code]`. The
appointment needs a declared skip (a montage beat, `TimeSource.Skip`, journaled, drift over the minutes) — a narrow
Phase D slice that does not require the full B/C band rescale. `secret-meeting` has `a`, `b`, `place` and no time, so it
must gain `atMinute` (or the appointment becomes its own fact) `[code]`. The proposed beats between `appointed` and the
appointment are the party/husband window, with her anticipation rendered in the skip beat.

**Two defects the refinement exposes.** (1) `secret-meeting` is written by `SecretMeeting.Fold` from a
`decided {mode: secret}` — at step 17 it fired on a **refused** proposition (`advance-refused` and `secret-meeting` in
the same step) and carries no time `[code, journal]`. So "the appointment" is currently a secrecy flag, not a scheduled
event; the fold must not mint it on a refusal, and the arrangement needs a time. (2) The default drift over a two-hour
skip would *cool* her (arousal −2/hour), which is the opposite of anticipation `[code, drift.affect.arousal]`. A pending
meeting needs its own passage rule — `need.climax`/`tension` rising, arousal held — or the skip's prose says she waits
and the state says she cools, which is a contract the writer cannot honour.
