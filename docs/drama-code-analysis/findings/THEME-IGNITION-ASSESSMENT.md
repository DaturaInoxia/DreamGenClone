# Theme ignition — assessment against the G1 night evidence (2026-12-01)

**Status:** assessment, not a fix. The operator's judgement was: *"the whole theme and ignites and storylets is either not
designed properly or not implemented properly."* This document records what the code and the nights actually show, so a
ruling can be made on evidence rather than on the frustration.

## What was measured (not inferred)

All from the harness reports in `artifacts/nights/` (real pack `drama-core@1.9.9`, live model, seed
`3607989132087759282`, 16 beats):

1. **Every beat carries a theme-ignition record** with one row per theme, scored
   `probability = wifeScore × husbandScore` (or similar), plus a `roll`, `caught`, and a `blocked` reason. The two scores
   are functions of the wife's and husband's dimensions — so the character *does* enter the theme lottery.
2. **The blocking reasons are dominated by availability, not by the characters:** across the runs the same spark rows
   show `blocked: "slots-full"` (many themes), `"already-live"`, `"cooldown"`, `"arc-gate:…:past"`. In the first beats of
   most nights **8 of 9 themes were blocked**, 1–2 eligible.
3. **A reservation holds the floor:** records carry `reservation: "fulfilled" | "honoured" | "open"` and a
   `reservationTheme`. Once a theme is reserved/ignited, the following beats are `reservation: "honoured"` with the same
   theme — the night is then *that family's* beats.
4. **The family that wins owns the page.** In the control night the ignited/reserved themes were
   `threesome-exclusion` and `wife-reawakening`, and the `humiliate.*` (cuckold/stag) family took 4 of 16 beats. In the
   operator's app base, the same `humiliate.*` family took 3 of 16. **Opposite wife presets (`uninhibited` vs `devoted`)
   produced the same family.**
5. **The character flip was invisible where it should have been loudest.** With the wife flipped from `devoted` to
   `uninhibited` (control vs W), the sequence changed — but the *kind* of night did not: both were cuckold-themed
   (`humiliate.*`), and neither night showed her personality in her own beats.

## What that says about the design and the implementation

**Genuinely a design problem (not just code):**

- **One live theme slot, long reservation.** A night can effectively carry one theme; everything else is `slots-full`.
  With one winner per night, a character flip can only change the night by *changing the winner* — there is no route by
  which her personality shapes beats *within* a family. That is the observed behaviour, and it follows from the policy.
- **Score = wife × husband.** The product means a theme ignites when *both* read high; a woman whose personality is
  strongly one way is diluted by a husband who is not, and vice versa. `wifeScore=0.672` vs `0.625` (W vs control) is a
  small movement for a full personality flip.
- **Theme families are curated scripts.** Once `threesome-exclusion` is live, its beats are the family's beats; the
  per-beat selection then chooses *within* a small authored set, where the character has little to say.

**Possibly an implementation problem (needs a code read before claiming):**

- The `wifeScore`/`husbandScore` formulas should be inspected for whether they actually use the *dims the preset moves*;
  a flip that lands in `0.625 → 0.672` is suspiciously flat.
- `blocked: "slots-full"` firing at beat 1 for 7 of 9 themes suggests the slot budget is effectively 1, which may not be
  the intended design (the theme docs describe categories/stages, not a single slot).
- The reservation length and the cooldown interplay are worth reading: a night where `reservation: "honoured"` repeats for
  many beats is structurally a scripted theme night.

## What this means for the program

The G1 night is **not** evidence that character-driven variety works; it is evidence that the theme layer currently
dominates it. The deterministic divergence suite (propensity/selection) still shows preset sensitivity, but the night
shows the theme slot overriding it. So the program's completion criterion cannot be met by more flips until this is ruled
on.

## Options for the operator (outcome language)

**A. Diagnose first, then rule (recommended).** A focused read of the ignition/reservation/slot policy and the two score
formulas, written up with the night evidence above, ending in a one-page "what changes" proposal — no content or test
changes until you rule. Cost: one session. Uncertainty: low. It answers your question directly ("design or
implementation?").

**B. Open the night up first.** Change the policy so several themes can be live at once (or cap a reservation at N beats),
then re-run the same flip pair. If the flip then shows in her beats, the design was the problem. Cost: policy change +
regression risk on the funnel tests (theme liveness, reservation, D-142). Uncertainty: medium.

**C. Character-first beats.** Keep the theme layer as is, but make the per-beat selection price each candidate on the
*acting* character's dims (the C5 direction), so her personality decides *which beat within the family* plays. Cost: the
C5 work extended per family; test surface grows. Uncertainty: medium-high, but it matches what the plan originally wanted.

**D. Stop the character-variety program here** and treat the theme layer as the product's variety mechanism (the nights
are varied by theme, not by character). Cost: none; but the plan's premise is abandoned and should be re-scoped explicitly.

---

# Correction after the code read (2026-12-01) — the implementation matches the design

Read: `Director/SparkFormula.cs`, `Director/ThemeIgnition.cs` (policy constants, `ThemeSlot`, `ThemeReservation`,
`ThemeActRecord`), `Director/StoryletSelector.cs` (interest pricing).

**Three claims in the section above were wrong and are corrected here:**

1. **There are TWO live slots, not one.** `ThemeSlot { Dominant, Secondary }`; `ThemeIgnitionReport` documents
   "concurrency-limited to two live at once, not to two a night". So `slots-full` on 7 of 9 themes is the design working:
   2 slots filled, 7 themes legitimately blocked. It is not a bug.
2. **The product is deliberate.** `SparkFormula` records that the spark is `W × H` **because the operator asked for
   neither side alone to produce a theme** (`EMERGENT-SELECTION`, principle 3), and the tendency is a ±15% nudge, "never
   an enabler". The flat `0.625 → 0.672` movement is what a product of two bounded halves produces for a personality
   flip in one half — by construction, not by defect.
3. **The family is the script, by design.** `ThemeReservation` (window opens..ends, dominant first refusal, dud release
   after `ExhaustedIdleBeats`) is the "one beat reserved for the live theme" policy; while a theme is live its family's
   acts take the reserved beat. The night therefore reads as that family.

**So the answer to "designed or implemented wrongly?" is: implemented as designed, and the design is what limits the
program.** The theme layer is a two-family lottery whose purpose is to make themes emerge; it was never designed to make a
*character preset* decide what happens inside a night.

**What does carry character today:** each storylet's `Interest` is CEL that reads the acting agent's dims (e.g. `om.*`
reads his assertiveness/pursuit; `wife.*` reads hers), so *within* a family the candidate beats are priced by character.
The weakness is that the family's beat set is small and curated, so a personality flip has only a handful of alternative
beats to move between — and the theme lottery usually overrides the family anyway.

# What changes — proposal (one page, for the ruling)

**Goal:** a character flip must change what happens *inside* a night whose theme is unchanged. Four levers, cheapest
first:

**L1 — make the personality half matter more in the spark (1 line of formula weights + rerun).**
The wife half's weights (e.g. exhibitionism 0.40 / thrill 0.35 / self-regard 0.25) make the wife term a blend that moves
little between presets. Raising the dominant personality term's weight (or adding a spread term) turns a full flip into a
material `p` change. *Effect:* flips change *which* theme ignites more often. *Cheap, honest, still theme-not-character.*

**L2 — a third live slot (dominant + two secondary).** With 9 themes and 2 slots the night is a two-family script; a third
slot lets a character-driven family coexist with the emergent one, so the flip shows as *which families share the night*.
*Effect:* more variety per night, still not character-within-family. *Cost:* funnel/theme-liveness tests must be
re-baselined; the reservation must decide the third slot's order.

**L3 — character-first beats inside the family (the real fix, matches the plan's premise).** Two parts: (a) strengthen each
family's storylet `Interest` terms so the acting agent's dims dominate the choice among the family's beats; (b) give each
family at least two beats that are *personality-opposed* (e.g. a bold move and a hesitant one), so a flip has somewhere to
land. *Effect:* the flip is visible with the theme held — the exact test that failed tonight becomes passable.
*Cost:* content per family + the C5-style per-agent interests; the largest work item.

**L4 — re-scope the program (no code).** Declare themes the variety mechanism; character presets shape *which* themes
ignite and how the beats read, and stop claiming night-level character variety. *Cost:* none. *Consequence:* the plan's
G1 criterion is rewritten and the character-driven programme closes as "theme-mediated".

**Recommendation:** L1 + L3(a) in one pass (cheap + the honest part of the real fix), then measure with the held-theme
pair; L2 and L3(b) only if that measurement shows the family set is the limit; L4 as the fallback if you would rather not
invest in content.
