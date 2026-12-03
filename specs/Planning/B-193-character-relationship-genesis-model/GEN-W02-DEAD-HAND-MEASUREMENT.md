# GEN-W02 dead-hand measurement — The Party

**Question (FIX 2).** How often does genesis deal The Party a hand where no pair clicks, and what is the highest dyad
attraction each seed gets? This is a measurement and a report; **no genesis distribution, compatibility rule, preset, or
engine setting was changed in this task.**

- **Pack:** `drama-core@1.2.2`, hash `b1bbb61c798ba4d716e1189e9ef41f4e75a917ba5d9402149eeea5801751dd57`, 431 entries
  (the stable pack in the working tree at measurement time; measured after the erosion worker's 16:47 rewrite).
- **Scenario:** The Party (`a3f6e87d-a6b0-4161-9888-efec7db35039`), shipped presets, 7 cast members,
  2 open pairs (wife → other, husband → other), one marriage.
- **Seeds:** `1..200` (200 sessions; the session seed is the only input that varies).
- **Measured by:** `GenesisDeadHandMeasurementTests.TheParty_200Seeds_ReportsDeadHandRateAndBestAttractionDistribution`
  (drama group). It seeds `content/drama` into a temp DB, loads the real pinned catalog through
  `GenesisCatalogBuilder`, then for each seed runs the same two calls `DramaGenesisService.CreateGenesisDraftAsync`
  makes: `GenesisDraftBuilder.Build(input)` and `GenesisSeedAssembler.Apply(input, draft, proposal, [])`. The proposal is
  the existing scripted Party proposal (`PackSeedingTests.RealGenesisProposal`); the proposal's origin choice does not
  affect attraction because the attraction compatibility rules read agent stats only and the click spread is a separate
  `genesis.click` draw.
- **"Click" / lowest band:** `GenesisClickBands.MidFloor = 35`. Low = `< 35` (the warning's "lowest band"), Mid = `35..69`,
  High = `>= 70`. `GenesisValidator.Warnings` computes GEN-W02 from the **scenario's declared pair directions** only.
- **"Highest dyad attraction":** the highest `attraction` over the seed's directed dyads. Reported two ways, because they
  are not the same thing:
  - **checked-pair best** — the maximum over `Setup.Pairs` directions (exactly the number GEN-W02 reads);
  - **all-dyad best** — the maximum over every directed dyad in the seed, including the reverse directions.

## Result

200 / 200 seeds produced a complete draft; **0 blocked** (no other GEN code fired).

| Measure | Value |
|---|---|
| GEN-W02 fires (checked-pair best `< 35`) | **127 / 200 = 63.5 %** |
| All-dyad best `< 35` ("nobody any attraction" in the broad sense) | **81 / 200 = 40.5 %** |
| Seeds where GEN-W02 fires but a reverse dyad is Mid+ | **46** |
| Checked-pair best, min / median / mean / max | 5.25 / 32.18 / 30.31 / **44.62** |
| All-dyad best, min / median / mean / max | 5.88 / 35.90 / 35.17 / **48.54** |
| Checked-pair bands | Low 127, Mid 73, **High 0** |
| All-dyad bands | Low 81, Mid 119, **High 0** |

Distribution of the **highest checked-pair attraction** per seed (the value GEN-W02 reads):

| Best checked attraction | Seeds |
|---|---|
| 0–9 | 4 |
| 10–19 | 19 |
| 20–29 | 43 |
| 30–39 | 71 |
| 40–49 | 33 |
| 50–59 | 0 |
| 60–69 | 0 |
| 70–79 | 0 |
| 80–89 | 0 |
| 90–100 | 0 |

Distribution of the **highest attraction over all directed dyads** per seed:

| Best all-dyad attraction | Seeds |
|---|---|
| 0–9 | 2 |
| 10–19 | 5 |
| 20–29 | 26 |
| 30–39 | 93 |
| 40–49 | 55 |
| 50–59 | 0 |
| 60–69 | 0 |
| 70–79 | 0 |
| 80–89 | 0 |
| 90–100 | 0 |

## Reading (reported, not decided)

1. **Yes, the scenario is routinely dealt a dead hand by GEN-W02's own definition: 63.5 % of seeds** (127/200) have
   every declared setup-pair attraction in the lowest band. The best checked-pair attraction never exceeds 44.62, so the
   High click band (`>= 70`) is unreachable for these pairs in 200 seeds; Mid is the ceiling.
2. **The 63.5 % is partly a scope artifact.** The review screen's click matrix shows every directed dyad; GEN-W02
   inspects only the scenario's declared `A -> B` pair directions. Using the highest attraction over all directed dyads,
   **40.5 % of seeds (81/200)** have no dyad above the lowest band — so **46 of the 127 GEN-W02 seeds already hold a
   Mid-band dyad in the reverse direction** and still warn. "A story where nothing happens" is not the same statement
   as "GEN-W02 fired".
3. All-dyad peak is 48.54. Even under the broad definition the distribution is compressed: every one of 200 seeds is
   below the High band, and the median all-dyad best is only 35.90. The baseline attraction is low relative to the
   `>= 70` High threshold, independent of the click variance (`genesisClickSpread = 20`).

## What a constraint would cost (options; operator decides)

- **Do nothing (status quo).** GEN-W02 stays a non-blocking warning. In Review the operator sees it and can re-roll the
  Cast section (redraws the agent stats the compatibility rules read) or the Relationships section (redraws the click
  variance), or pin a seed they like. In AutoAccept mode nobody sees the warning and a no-click seed is accepted
  silently. Cost: zero distribution change; the dead-hand basin remains.
- **Fix the warning's scope (no distribution change).** Compute GEN-W02 over the same directed dyads the click matrix
  shows, or report the all-dyad best alongside it. The flagged rate would move from 63.5 % to 40.5 % with no genesis draw
  changing. Cost: it hides asymmetric dead hands (e.g. the wife is attracted to nobody while the other man is), so the
  warning would no longer mean "the wife has no click"; it becomes a decision about what "nothing happens" means.
- **Guarantee at least one checked dyad above the lowest band.** Add a genesis repair: if both checked pairs fall below
  35, re-draw the click variance (or bump the best pair) until one reaches Mid. Cost: a new repair draw and a
  determinism/provenance rule (which pair, tie-break, attempt count), more genesis work on ~64 % of seeds, and the
  "nothing happens" basin becomes unreachable for checked pairs. The ceiling stays Mid: the base attraction is too low
  to reach High without also raising the distribution.
- **Raise the attraction distribution (content change).** Add a base attraction or increase the compatibility-rule
  amounts; raising `genesisClickSpread` alone widens both tails and creates more low seeds too. Cost: a pack version
  bump/regeneration, re-baselining every content test that samples genesis, and a global change to every scenario, not
  just The Party. This is the only option that makes High (`>= 70`) reachable.

The measurement and its assumptions are reproducible by running the test above; the table is the test's captured output.

## Update 2026-12-01 — D1 acceptance re-run (pack `drama-core@1.9.4`): the dead-hand basin is GONE, no calibration needed

The ruling (O-CD-6, D1) was "raise the attraction distribution; High band reachable, weak-hand rate collapsed", with a
pack bump and genesis-test re-baselining in the same pass. The 200-seed measurement was re-run on the shipped pack at
HEAD (`GenesisDeadHandMeasurementTests.TheParty_200Seeds_…`, log `logs/d1-measure-0.log`):

| measure | 1.2.2 (original) | **1.9.4 (today)** |
|---|---|---|
| GEN-W02 fires (checked-pair best < 35) | 127/200 = 63.5 % | **0/200 = 0.0 %** |
| all-dyad dead hand (< 35) | 81/200 = 40.5 % | **0/200 = 0.0 %** |
| checked-pair best min / median / max | 5.25 / 32.18 / 44.62 | **39.31 / 70.04 / 100** |
| checked-pair best bands (low/mid/high) | 127 / 73 / **0** | **0 / 100 / 100** |
| seeds whose best reaches High (>= 70) | 0 | **100/200 = 50 %** |
| all-dyad best min / median / max | 5.88 / 35.90 / 48.54 | **49.43 / 79.46 / 100** |
| checked pair values (400) low/mid/high | — | 23 / 267 / 110 |

So **both acceptance halves are met on the current content**: the High band is reachable (half the seeds now deal a High
checked pair; the best possible is 100) and the weak-hand rate is zero, because the accumulated preset/appeal and
compatibility-rule changes since 1.2.2 already raised the distribution. **No attraction formula or preset was changed in
this pass.** The attempted shortcut — a flat `+30` base added after the appetite gate — was measured and REVERTED: it
overshot to 99.5 % High (checked-pair median 90.8, min 52.96), i.e. it destroyed the gradient AND lifted the reserved
wife out of the Low band (her→him 32.5 → 62.5), which the two-wives appetite invariant forbids. The gradient is the
product; a flat base is the wrong dial.

**What this means for D1:** the item's *outcome* is landed (measured), not a code change. The two dials stay separate and
readable: on the two-wives fixture the uninhibited wife's her→him is 88.45 (High) against the reserved wife's 32.52
(Low) — a 56-point appetite gap at the same man.
