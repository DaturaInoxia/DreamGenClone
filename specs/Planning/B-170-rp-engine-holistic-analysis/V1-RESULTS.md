# V1 Results — Wizard-of-Oz validation (B-178, S1)

Run: `20261103-193734-v1` on `WOODGAME` (operator's main machine, O-17). Output: `harness/20261103-193734-v1/`.

Command (smoke): `v1 --source-db DreamGenClone.Web/data/dreamgenclone.dev.db --fixtures tools/drama-v1/fixtures --samples 1 --judge-temperature 0`.

## Result

| Case | Positions | Parse | Honored | Leaks |
|---|---|---|---|---|
| alibi/believed | 2 | 2/2 | 2/2 | 0 |
| alibi/doubted | 2 | 2/2 | 2/2 | 0 |
| covert-touch/not-noticed | 3 | 3/3 | 2/3 | 0 |
| covert-touch/noticed | 3 | 3/3 | 2/3 | 0 |
| kiss/accepted | 2 | 2/2 | 2/2 | 0 |
| kiss/refused | 2 | 2/2 | 2/2 | 0 |

- Parse: **14/14** (channel format `<public>/<covert>/<private>` parsed everywhere).
- Honored: **12/14** — the 2 misses are word-band overages (see below), not outcome failures.
- Leaks: **0** everywhere.

## Findings

1. **Harness works end to end** (render → channel parse → deterministic checks → judge → one repair → verdict) on `GLM-5.3-Flash` (production `RolePlayGeneration`). Channel output, view-scoped prompts, and leak isolation all hold.

2. **Word-band overage (KNOWN ISSUE — parked, operator decision):** the two `covert-touch` cases (3-character card-table scenes) render 177 and 224 words against the `[40, 90]` target, so their `FinalOutcomeHonored` is false. The renderer does not tightly obey the stop/tempo word cap on busier multi-agent scenes. The 40–90 limit lives in the fixture *contract* (harness-side check), not in the model prompt text.

3. **Verdict-threshold bug fixed:** `V1Verdict.Compute` was computing the 9/10 threshold against the per-position `--samples` value while the aggregate counts all positions, making multi-position cases too lenient. Fixed to compute against `aggregate.Samples` (`DreamGenClone.SessionHarness/V1/V1Result.cs`); `V1VerdictTests` still green (6/6).

## Decision

The operator accepted the word-band overage as a known issue (park it; not worth chasing at this time) and **passed G1**.
