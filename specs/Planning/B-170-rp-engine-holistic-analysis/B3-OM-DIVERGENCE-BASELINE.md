# B3 — the other-man divergence baseline (The Party, 2026-12-01)

**The plan step.** `CHARACTER-DRIVEN-OUTCOMES-PLAN.md` §4 Phase B, step **B3** (*"`om.nice-guy` vs `om.dominant`, same
seed, assert the beats **he initiates** diverge. Partial-green today; the reds name his wiring gaps."*).

**What changed.** Tests only — `ProfileDrivenDivergenceTests` gained the B3 instruments and a generic per-storylet probe
(the same harness B1/B2 use). No production code, no content, no pack.

| Field | Value |
|---|---|
| Pack | `drama-core@1.9.1`, hash `1132ad8df9dffb3b619cb6e192b2fdc93a9c641a83d9427447cc13421fb99325` |
| Commit | `671450d3` |
| Scenario / seed | The Party, `20261118` |
| Profiles | `om.nice-guy` + `sexself.balanced` vs `om.dominant` + `sexself.balanced`, pinned through the genesis review path at each preset's own midpoints; libido 50 on both (the confound held) |
| Horizon | 20 ordinary beats per run |

## Result

| | `om.nice-guy` | `om.dominant` |
|---|---|---|
| assertiveness / selfRegard | 30 / 60 | **87.5 / 92.5** |
| conscience / impulseControl | 75 / 75 | 22.5 / 27.5 |
| discretion / pursuit / persistence | 75 / 35 / 10 | 17.5 / **80** / **80** |
| libido (held) | 50 | 50 |
| his checks at the scene open | `om.flirt` 0.4818, `om.pursue` 0.4818, `om.claim` 0.6000 | `om.flirt` **0.2901**, `om.pursue` **0.2901**, `om.claim` **0.9250** |
| beats HE initiates (by the pack's initiator role) | `om.brag:falls-flat` (5), `om.flirt:lands` (6), `om.pursue:lands` (7), `om.proposition:falls-flat` (18) | **identical** — same four beats, same steps, same branches |

**Verdict at the baseline (2026-12-01, pack 1.9.2): the mechanism was green, the behaviour RED — C5 has since made both green.**

- **Green:** his own checks move with his own character (four of them read assertiveness, conscience, impulseControl,
  selfRegard, libido). A nice guy and a dominant man do *ask* differently.
- **Red:** the night he initiates is identical. Two causes, both measured:
  1. **The draw gate.** A check is binary: a propensity gap only flips the branch when the seeded draw falls between
     the two values. Here every draw sat outside both gaps (the branches landed/falls-flat the same way).
  2. **Selection does not read his dims.** His `om.*` interests are authored constants (5–9) and his preset declares no
     `need.*`, so his intention strength is the same; the beats offered were the same, in the same order. The dimensions
     that *are* read for him (pursuit in `compete.*`/`theme.*`, persistence in `rival.*`) never came up in this run's
     window.

So the plan's "partial-green" is exactly this: **his character moves the odds of his own beats, not what he does.** The
wiring audit (B4) shows which dimensions could change that, and C5 is where they get readers.

## The acceptance bar — GREEN since C5 (2026-12-01)

`OtherManDivergence_HisOwnBeatsDiverge` carries the bar — the two men must not initiate the same sequence. **The `Skip`
is removed and the body passes**: on the same seed the nice-guy and the dominant man initiate different sets —

- nice-guy: `om.claim:falls-flat` (5), `om.flirt:lands` (6), `om.pursue:lands` (7), `om.befriend:falls-flat` (12),
  `om.proposition:falls-flat` (18);
- dominant: `om.claim:lands` (5), `om.flirt:lands` (6), `om.pursue:lands` (7), `om.brag:lands` (12).

B3's bar was the plan's acceptance for C5, which landed the wiring: the `om.*` interests read his own dimensions (not
constants), his discretion reaches `om.brag`, and the origin's dyad seeds reach his approach beats.

## What this does not prove

- One seed, 20 beats. The identical sequence is one draw; on a seed whose draw falls inside a propensity gap the branch
  *would* flip. The measured statement is "at this seed the story did not move", not "it never can".
- It says nothing about the fields B4 audits (origin, entanglement, discretion, persistence beyond `rival.withdraws`):
  those have no reader at all, so no seed can move them.
- The beats he initiates are identified by the pack's own `initiator.role == other`; world beats and beats another
  agent initiates are excluded.

## Reproduce

```
dotnet build DreamGenClone.Tests\DreamGenClone.Tests.csproj --no-restore
dotnet test DreamGenClone.Tests\DreamGenClone.Tests.csproj --no-build --no-restore \
  --filter "FullyQualifiedName~OtherManDivergence" --logger "console;verbosity=detailed"
```

Class state after B1–B3: **8 tests — 8 passed, 0 skipped, 0 failed**; log `logs/b345-class.log`. After C2 (2026-12-01) B2's quarantine was removed, and after C5 this bar was too — the class has **no skips**.
