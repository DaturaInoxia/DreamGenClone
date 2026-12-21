# B2 — the husband-noticing divergence baseline (The Party, 2026-12-01)

**The plan step.** `CHARACTER-DRIVEN-OUTCOMES-PLAN.md` §4 Phase B, step **B2** (*"`husband.oblivious` vs
`husband.observer`, same seed, assert *noticing outcomes* diverge. Expected red today; it is F-003's acceptance bar."*).

**The finding it has to show.** `docs/drama-code-analysis/findings/F-003-preset-rendering.md` (Point 2): the husband's
per-beat noticing is decided by a check whose propensity reads `agent(husband).sex.libido` only — a dimension the
printed sessions pin near 20 with `sexself.low-libido` — while the dimensions the presets actually vary
(`disposition.perceptiveness`, `disposition.attentiveness`: 5.81 → 87.08 and 10.05 → 85.10 in the probed sessions) are
never read. The operator approved the fix (2026-11-29): the propensity must read **both** perceptiveness and
attentiveness, `falls-flat` must render the preset's explain-away instead of a flat null, and
`husband.interrupt-unaware` gets D-117's gate.

**What changed.** Tests only — no production code, no content, no pack. `ProfileDrivenDivergenceTests` gained the B2
instruments and its fixture now pins any agent's profile (the wife for the acceptance/B1 tests, the husband for B2).

| Field | Value |
|---|---|
| Pack | `drama-core@1.9.1`, hash `1132ad8df9dffb3b619cb6e192b2fdc93a9c641a83d9427447cc13421fb99325` |
| Commit | `671450d3` (working tree at measurement time) |
| Scenario | The Party (`a3f6e87d-a6b0-4161-9888-efec7db35039`) |
| Seed | `20261118` |
| Husband profiles | `husband.oblivious` + `sexself.low-libido` vs `husband.observer` + `sexself.low-libido`, both pinned through the genesis review path at each preset's own midpoints |
| Wife | drafted (identical on both sides — the same seed draws her once) |
| LLM calls | none — scripted render/verification/extraction; selection, checks, commit and state are real |

## The method, and why the beat is pinned

The noticing storylet `husband.watchful` has authored interest `5` and is not forced. **Measured: it did not play once
in 20 natural beats for either profile** (both runs), so a natural-run comparison has no noticing beat to compare.

The instrument therefore pins `husband.watchful` on the **first ordinary beat** through the operator's steer pick
(`DramaStepRequest.PickedStoryletId`), the same path the create screen's suggestion uses. Both profiles face the same
beat at the same point with the same seeded draw; only the husband's character differs. The beat's own check is still the
engine's real decision, and the remaining 19 beats run naturally.

## Result

| | `husband.oblivious` | `husband.observer` |
|---|---|---|
| perceptiveness (pinned midpoint) | **10** | **85** |
| attentiveness (pinned midpoint) | **10** | **85** |
| libido (held equal for the confound) | 20 | 20 |
| `husband.watchful` propensity over the state at the scene open | **0.2000** | **0.2000** |
| `husband.games` propensity over the same state (sibling check) | 0.2750 | 0.3000 |
| the pinned noticing beat (step 2) | propensity **0.2000**, draw **0.4422**, branch **`falls-flat`** | propensity **0.2000**, draw **0.4422**, branch **`falls-flat`** |

**Verdict: RED, as the plan predicted.** A husband with perceptiveness/attentiveness 10/10 and a husband with 85/85
resolve the *identical* noticing propensity and the *identical* branch on the same seed. The check
(`clamp(agent(husband).sex.libido / 100, 0, 1)`, `content/drama/Storylet/husband.watchful.md`) reads one dimension, and
both runs pin it to 20 — so the character difference the presets carry never reaches the decision. `husband.games`
(the other libido-keyed husband Perception check) moves only because it also reads `impulseControl` (0.275 vs 0.300);
it is blind to awareness in the same way.

## The acceptance bar — GREEN since C2 (2026-12-01)

`HusbandDivergence_NoticingOutcomesDiverge` carries the operator's bar as its body:

1. the noticing propensity must respond to the husband's character (the observer at least 0.10 above the oblivious);
2. on the pinned beat the **oblivious husband must fall flat** and the **observer must not**.

**C2 landed (F-003 routes 1–2) and the quarantine is removed.** With pack `drama-core@1.9.2` the same run measures:

| | oblivious | observer |
|---|---|---|
| `husband.watchful` propensity at the scene open | **0.1000** | **0.8500** |
| the pinned beat (step 2, draw 0.4422) | **`falls-flat`** | **`lands`** |

The propensity now reads `disposition.perceptiveness` AND `disposition.attentiveness` (`clamp((p + a) / 2 / 100 …)`
formally: the mean of the two, clamped), and a miss contracts the explain-away instead of the flat null. The baseline
above (0.2000/0.2000, both `falls-flat`) is kept as the RED that C2 had to flip.

## What this does not prove

- One seed, one pinned beat. C2's own acceptance names the two real regression sessions (`65f7ef4d` with
  perceptiveness 5.81, `9373e52d` with 87.08/85.10); this instrument is the preset-pair control, not those sessions.
- Only `husband.watchful` is asserted. The sibling `husband.games` is *reported* (and is the same defect shape), and
  `affair.near-miss` already reads perceptiveness (0.5 weight) — so "every husband perception beat is blind" would be
  too strong a statement.
- The pinned beat holds the beat constant; it says nothing about whether the profiles would *select* the same beats
  naturally.

## Reproduce

```
dotnet build DreamGenClone.Tests\DreamGenClone.Tests.csproj --no-restore
dotnet test DreamGenClone.Tests\DreamGenClone.Tests.csproj --no-build --no-restore \
  --filter "FullyQualifiedName~HusbandDivergence" --logger "console;verbosity=detailed"
```

Class state at the B2 baseline: **6 tests — 5 passed, 1 skipped (the quarantine above), 0 failed**; detailed log
`logs/b2-final-class.log`. (B3 added two more instruments to the same class; after C2 the class is 7 passed / 1 skipped —
only B3's quarantine remains.)
