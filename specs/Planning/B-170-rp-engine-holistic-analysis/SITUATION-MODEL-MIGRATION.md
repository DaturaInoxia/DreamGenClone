# THE SITUATION MODEL — migration / removal plan

**Companion to `SITUATION-MODEL.md` (D-271). Operator ruling 2026-12-09: existing session data does not need migration;
only new sessions are used going forward.** So there is no replay/back-compat obligation: retire what is wrong, re-point
what must keep working, rebuild the tests around the new model, and prove it with one night on a new session.

## The rule

- **No session migration.** Old journals may hold `theme-ignited` facts and pinned entries; they are history and are not
  replayed. The engine does not keep compatibility shims for them.
- **The pack is the source.** Content is edited under `content/drama` only (never the migration converters).
- **Retire, don't delete rows in the DB.** The catalog is versioned; a retired entry stops being active for new sessions.
- **One pass per layer, no half-migrations.** An act gated on a retired theme is a silently dead beat; the gate re-point
  and the retirement must land together.

## 1. Content — keep / retire / re-point

### Storylets (`content/drama/Storylet/theme.*`, 30 entries)

| entry | action |
|---|---|
| `theme.fling.spark` | **retire** (the fling is the *long* shape; "first time" is a history gate) |
| `theme.public-facade.spark` | **retire as a spark** — replaced by the *quick* shape state |
| `theme.brief-disappearance.spark` | **retire as a spark** — replaced by the *brief* shape state |
| `theme.affair.spark` | **retire as a spark** — replaced by the *extended* shape state |
| `theme.exhibitionism.spark` | **retire as a theme** — the display set becomes a modifier flag |
| `theme.wife-reawakening.spark` (+ its acts) | **retire as a theme** — becomes the per-session mode; the acts stay as the mode's beats if needed |
| `theme.stag-vixen.spark` | **retire as a theme** — the compersion gate becomes the consent modifier condition |
| `theme.threesome-exclusion.spark` | **retire as a theme** — the humiliation gate becomes the consent modifier condition |
| `theme.competition.spark`, `theme.collection.spark` | **retire** — multiplicity is cast state |
| the 20 `theme.*.{pattern,risk,peak,after}` | **retire** (already chain-retired in code) |

### Acts that must be re-pointed (content gates)

| acts | current gate | new gate |
|---|---|---|
| `fling.approach`, `fling.first-time`, `fling.aftermath`, `fling.not-telling` | `exists(fact('theme-ignited', {theme:'fling'}))` | the **first-time history** + the *long* shape state (no `theme-ignited`) |
| `publicfacade.*`, `facade.*` | `theme-ignited(public-facade)` | the **quick** shape state |
| `brief.*` | `theme-ignited(brief-disappearance)` | the **brief** shape state |
| `om.touch` (public-facade) | theme tag / gate | the quick shape state + the answer rule |
| display acts (`display.*`) | exhibitionism theme | the **exhibitionism modifier flag** |
| `humiliate.*` | threesome-exclusion theme | the **cuckold modifier flag** (consensual branch) |
| `facilitate.*`, `stag.*`, `group.*` | stag theme + `offer-answered` | the **stag modifier flag** + `offer-answered` + the cast gate |
| `compete.*`, `rival.*`, `collect.*` | competition/collection themes | the **cast state** (two men / two dyads) |

### Tendency bundles (10)

| bundle | action |
|---|---|
| `tendency.public-facade`, `tendency.brief-disappearance`, `tendency.fling`, `tendency.affair` | **re-author** as the four shapes' weights |
| `tendency.exhibitionism` | **re-author** as the display modifier's weight |
| `tendency.stag-vixen`, `tendency.threesome-exclusion` | **re-author** as the consent modifiers' weights |
| `tendency.wife-reawakening` | **re-author** as the mode's configuration (or retire the bundle and keep the mode's conditions in rules) |
| `tendency.competition`, `tendency.collection` | **retire** — the cast carries multiplicity |

## 2. Code

| file | change |
|---|---|
| `ThemeIgnition` | the slot/ignition model is replaced by **shape state + modifier flags + mode**; delete `IsFacilitatorTheme`/`CompatiblePairs`/`IsSituationTheme` and the reservation, or reduce them to the shape state |
| `SparkFormulas` | re-authored: the four shapes' state gates, the modifiers' conditions, no per-theme formula table |
| `ThemeArc` | the family → arc rule table is reduced to **affair / sanctioned**; no per-family milestone rules for retired families |
| `StoryletSelector` | no theme reservation; the shape state and the flags are the reads |
| `DramaStepCatalog`/`SceneBrief` | the brief prints the shape and the live flags instead of the theme slots |

## 3. DB

1. `pack-manifest --dir content/drama --version <new>`.
2. `drama-seed` — it prunes pack-owned entries no longer in the pack; confirm `pruned` equals the retired entries.
3. Confirm no active row remains for a retired family (`DramaCatalogEntries` status), and old sessions' pins are ignored.

## 4. Tests

- **Replace, don't patch** the old theme suite (`ThemeIgnitionTests`, `ThemeSecondaryActsTests`, `ThemeLivenessTests`,
  `SparkEmergenceTests`): they test the retired slot model. Keep `PackValidityTests`.
- New tests, one per layer:
  - the four shapes select and **replace mid-encounter**;
  - a modifier flag enables its beats and never forces them;
  - the wife-reawakening mode flips once and persists for the session;
  - the threesome: offer → two-sided accept → `group.*` eligible; decline → nothing;
  - the contested boundary: held / overridden by her state;
  - the cuckold branches: consensual (his `humiliate.*`) vs non-consenting (her exclusion + his reaction);
  - the first-time history flag (a first time at any tier).

## 5. Order of work

1. **Inventory** (done above; re-check against the pack before starting).
2. **Shapes first**: the four as state, replaceable; retire the sparks; re-point the shape-gated acts.
3. **Modifiers**: exhibitionism, stag, cuckold — flags + beat sets; re-point the display/stag/humiliate/group gates.
4. **Mode**: wife-reawakening per-session switch + its global effect.
5. **Cast/threesome**: the offer candidate, two-sided accept, the group gate; the two-man fling.
6. **Arcs**: affair/sanctioned only.
7. **Tests replaced**, pack bumped, seeded.
8. **One harness night** (opt-in) on a new session, then the operator's app session is the acceptance.

## Risks to name before starting

- **Dead acts**: any gate re-pointed late = beats that can never play.
- **Two selection systems**: the offer-as-candidate must not become a second spark system.
- **The mode's conditions**: a switch with vague conditions is a fallback; the conditions must be named and testable.
- **The boundary check**: `held` must be a real stop, not a cosmetic fact, or “she may not care” becomes “she never cares”.
