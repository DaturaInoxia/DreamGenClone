# REVIEW SESSIONS — 2026-11-18

B-170 RP engine · the three reviewed content changes, judged in real playable sessions

> **BASELINE — measured BEFORE the escalation/content fix.** Every session and the probe below ran on content pack
> **`drama-core 1.2.2`, hash `18035248a211ac0a465e7efb12c1e45a595e200a2ef0d4f8e659114a4da7ba76`, 432 active
> ContentPack rows** (`DramaContentPackState`, applied 2026-11-19T02:53Z). They are the **before** evidence for the
> pending content change (escalation interest, A-41 rung, confession preconditions). The pack is expected to change under
> these artifacts; do not re-read them as measurements of the new pack.


## Why this document exists

The 2026-11-18 pack audit (`PACK-DRIFT-AUDIT-2026-11-18.md` §6) ranked three content changes for a content/balance
review: the `wife.keep-distance` gate (0.55/0.90), the curated `tension-spike` effects (boundary −0.4, conscience
−0.25), and the four exposure-erosion `DriftRule`s (boundary −1/h, conscience −0.5/h, arousal +3/h, tension +3/h).
Reading the payloads cannot answer whether those numbers produce the intended night. This document reports what they did
in three real, auto-played sessions with the **real completion client**, same scenario and seed, differing only in the
wife's genesis profile, plus one targeted probe that forced the temptation's intention/appetite high enough that the
reviewed temptation actually fired.

Everything below is quoted from the sessions' own journal and prose; nothing is reconstructed.


## Method

- Command: `drama-create` (new; see the command surface in the appendix). It copies the dev database, creates the
  session through the same `DramaSessionCreation` path the web app uses (locations projected from the asset tree, voyeur
  flags from the encounter profile, engine/scenario defaults), creates the live `DramaGenesis` draft, applies the wife's
  preset pair as a draft edit (the review screen's preset dropdowns), accepts the seed as the operator, then auto-plays
  `--max-steps 25` with the real `DramaCompletionClient` stack and writes the run to `--out`.
- Scenario: **The Party** (`a3f6e87d-a6b0-4161-9888-efec7db35039`). Base seed: **20261118** for every run.
- Profiles (the only input that changes):
  - **nymphomaniac** — `wife.uninhibited` + `sexself.high-libido`
  - **middle** — `wife.curious` + `sexself.balanced` (the closest middle preset pair; no dimension pins)
  - **loyal** — `wife.devoted` + `sexself.low-libido`
- Every session was accepted as `Review` + `Operator` (not `AutoAccept`), and every run is 25 played beats
  (`committedSteps` includes genesis, so 26).
- The **keep-distance gate trace** is read from two journal sources: the eligibility report (`DramaSteps.EligibilityJson`)
  supplies *eligible / failed predicates / salience* at each selection, and the propensity column is the real
  `CheckResolver` run over the replayed state after each beat — the same CEL the orchestrator evaluates. The plan's own
  resolved propensity/outcome is shown whenever the storylet was actually drawn.
- The **erosion** is measured by re-running the exact `DriftApplier` pass the orchestrator runs at stage 1
  (`elapsedHours = (clockEnd − clockStart)/60`) over the replayed pre-beat state. `exposure drift` is the contribution of
  the four reviewed rules only; `beat effects` is `observed − all drift`, so a `tension-spike` fact shows its curated
  effects in the latter.
- Definitions used below: **crossing landed** = a `Crossing`-class check whose first branch was taken
  (`lands`); **crossing refused** = the `falls-flat` branch; **intimacy-step** = a `ladder.*` storylet or any beat that
  committed an `intimacy-step` fact; **staged** = the plan's rendering positions (not everyone the prose names).


## The three sessions at a glance

| profile | session id | wife presets | drawn libido / conscience / boundary | gate (first → last) | keep-distance eligible | drawn | crossing-class beats | intimacy steps | tension-spikes | first exposure beat | boundary (first → last) / conscience (first → last) | calls | wall |
|---|---|---|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|

| **nymphomaniac** | `3f322045-2155-4b4c-b77d-562ce908c2a2` | wife.uninhibited + sexself.high-libido | 78.31 / 74.97 / 12.78 | 1 → 1 | 5/25 | 0/25 | 0 landed / 0 refused | 0 | 0 | 6 | 12.78 → 7.45 / 74.97 → 69.32 | 241 | 566.2s |


| **middle** | `e592b5bc-c53c-491b-910e-6629503e9f39` | wife.curious + sexself.balanced | 44.59 / 67.27 / 55.06 | 0.824 → 0.843 | 12/25 | 0/25 | 1 landed / 0 refused | 1 | 0 | 12 | 55.06 → 51.51 / 67.27 → 69.51 | 236 | 586.2s |


| **loyal** | `d768c286-a804-4bf8-b64a-c3cf54fbc6f1` | wife.devoted + sexself.low-libido | 20.3 / 88.72 / 77.53 | 0.196 → 0.413 | 13/25 | 1/25 | 0 landed / 2 refused | 2 | 0 | 11 | 77.53 → 73.4 / 88.72 → 77.67 | 236 | 548.6s |



Two things are visible before any prose: the gate is monotone in the profile's drawn resistance (nymphomaniac 1.0,
middle 0.82–0.84, loyal 0.20 → 0.41), and the temptation was drawn **once in 75 beats** (loyal, beat 14) and refused.
The middle's one crossing-class landing is `theme.stag-vixen.spark`, not `wife.keep-distance`; the loyal's two
crossing-class checks are `wife.keep-distance` (refused) and `theme.threesome-exclusion.spark` (refused).


## Divergence point

All three sessions open with the same two storylets — `drama.prologue` (the scenario's prologue) and `om.more-time`
(Dean asks Becky to work with him) — because the genesis profile does not change the opening scheduling. The **first
storylet divergence is beat 3**:

| beat | nymphomaniac | middle | loyal |
|---:|---|---|---|
| 3 | `wife.retire` | `wife.seek-attention` | `wife.socialize` |

From beat 3 on the three nights are different stories. The genesis itself already differs at the first beat: the prologue
prose and the wife's drawn dimensions are different for each profile, so even the two shared storylets are not the same
scene.


---

## Nymphomaniac — `wife.uninhibited` + `sexself.high-libido`

Session `3f322045-2155-4b4c-b77d-562ce908c2a2`, seed 20261118, 25 steps, 241 calls, 566.2 s, 0 failed calls.
Drawn: libido **78.31**, conscience **74.97**, boundary **12.78**, impulse 15.8, self-regard 63.89, tension 25.

### Beat sequence

| # | storylet | place | clock | staged (rendering positions) | prose names | check → outcome | flags | facts |
|---:|---|---|---|---|---|---|---|---|
| 1 | `drama.prologue` | Guest Room | 00:00–00:14 | Becky, Ken | Becky, Ken | - | - | prologue-aspect(code=arrival) (Public); prologue-aspect(code=situation) (Public); prologue-aspect(code=relationship) (Public); prologue-aspect(code=wants) (Public); prologue-aspect(code=wants) (Public) |
| 2 | `om.more-time` | Guest Room | 00:14–00:29 | Dean, Becky | Becky, Ken, Dean | `beat` Disclosure → `lands` (lands) | - | stepped-out(a=Dean) (Public); asked(a=Dean, b=Becky) (Private); arrived(a=Dean, loc=hallway) (Public) |
| 3 | `wife.retire` | Guest Room | 00:29–00:52 | Becky, Ken | Becky, Ken, Dean | `beat` Perception → `falls-flat` (falls-flat) | - | advance-refused(a=Becky, b=Ken, beat=agenda:look-after-self) (Private); left(a=Ken, loc=guest-room) (Public) |
| 4 | `wife.conceal` | Guest Room | 00:52–01:08 | Becky, Ken | Becky, Ken, Dean | `beat` Perception → `falls-flat` (falls-flat) | - | advance-refused(a=Becky, b=Ken, beat=agenda:conceal) (Private); arrived(a=Ken, loc=guest-room) (Public); asked(a=Ken, b=Becky) (Public) |
| 5 | `om.brag` | Guest Room | 01:08–01:21 | Dean, Becky | Becky, Ken, Dean | `beat` Disclosure → `lands` (lands) | - | stepped-out(a=Dean) (Public); desire-spoken(a=Becky, b=Dean) (Private); arrived(a=Dean, loc=hallway) (Public); arrived(a=Becky, loc=hallway) (Public) |
| 6 | `husband.couple-time` | Hallway | 01:21–01:39 | Ken, Becky | Becky, Ken, Dean | `beat` Disclosure → `lands` (lands) | - | told(a=Ken, b=Becky) (Private); arrived(a=Ken, loc=hallway) (Public); asked(a=Ken, b=Becky) (Public); desire-spoken(a=Ken, b=Becky) (Public) |
| 7 | `om.opportunity` | Hallway | 01:39–01:53 | Dean, Becky | Becky, Ken, Dean | - | - | stepped-out(a=Dean) (Public); arrived(a=Ken, loc=hallway) (Public); arrived(a=Becky, loc=hallway) (Public); arrived(a=Dean, loc=hallway) (Public); moved(a=Becky, loc=living-room) (Public) |
| 8 | `husband.watchful` | Living and Dining Room | 01:53–02:15 | Ken, Becky | Becky, Ken, Dean | `beat` Perception → `falls-flat` (falls-flat) | - | advance-refused(a=Ken, b=Becky, beat=agenda:watchful) (Private); arrived(a=Ken, loc=living-room) (Public); arrived(a=Becky, loc=living-room) (Public) |
| 9 | `om.more-time` | Living and Dining Room | 02:15–02:37 | Dean, Becky | Becky, Ken, Dean | `beat` Disclosure → `falls-flat` (falls-flat) | - | stepped-out(a=Dean) (Public); advance-refused(a=Dean, b=Becky, beat=agenda:more-time) (Private); moved(a=Dean, loc=kitchen) (Public) |
| 10 | `husband.check-in` | Living and Dining Room | 02:37–02:49 | Ken, Becky | Becky, Ken | `beat` Disclosure → `lands` (lands) | - | told(a=Ken, b=Becky) (Private) |
| 11 | `wife.retire` | Living and Dining Room | 02:49–03:08 | Becky, Ken | Becky, Ken | `beat` Perception → `falls-flat` (falls-flat) | - | advance-refused(a=Becky, b=Ken, beat=agenda:look-after-self) (Private); moved(a=Becky, loc=hallway) (Public); left(a=Becky, loc=living-room) (Public); moved(a=Ken, loc=living-room) (Public) |
| 12 | `om.opportunity` | Living and Dining Room | 03:08–03:26 | Dean, Becky | Becky, Ken, Dean | - | - | stepped-out(a=Dean) (Public); moved(a=Ken, loc=guest-room) (Public); arrived(a=Ken, loc=guest-room) (Public); arrived(a=Dean, loc=guest-room) (Public); left(a=Dean, loc=guest-room) (Public); forbidden-touch(a=Becky, b=Ken) (Public); desire-spoken(a=Becky, b=Ken) (Public); boundary-asserted(a=Becky, b=Ken) (Public) |
| 13 | `bg.host` | Living and Dining Room | 03:26–03:37 | Dana, Becky | Becky, Ken | `beat` Perception → `lands` (lands) | - | noticed(a=Dana, b=Becky) (Private); arrived(a=Dana, loc=living-room) (Public) |
| 14 | `wife.confess` | Living and Dining Room | 03:37–03:49 | Becky, Ken | Becky, Ken | `beat` Disclosure → `lands` (lands) | - | told(a=Becky, b=Ken) (Private); confessed(a=Becky, b=Ken) (Private); asked(a=Ken, b=Becky) (Public); moved(a=Becky, loc=hallway) (Public); moved(a=Ken, loc=hallway) (Public) |
| 15 | `husband.watchful` | Hallway | 03:49–04:07 | Ken, Becky | Becky, Ken | `beat` Perception → `lands` (lands) | - | noticed(a=Ken, b=Becky) (Private); confessed(a=Becky, b=Ken) (Public); asked(a=Ken, b=Becky) (Public); moved(a=Ken, loc=hallway) (Public); moved(a=Becky, loc=hallway) (Public) |
| 16 | `husband.check-in` | Hallway | 04:07–04:25 | Ken, Becky | Becky, Ken | `beat` Disclosure → `lands` (lands) | - | told(a=Ken, b=Becky) (Private); told(a=Becky, b=Ken) (Public); moved(a=Ken, loc=living-room) (Public); moved(a=Becky, loc=living-room) (Public) |
| 17 | `husband.confront` | Living and Dining Room | 04:25–04:41 | Ken, Becky | Becky, Ken | `beat` Disclosure → `lands` (lands) | - | asked(a=Ken, b=Becky) (Private); moved(a=Ken, loc=kitchen) (Public); moved(a=Becky, loc=kitchen) (Public); loyalty-reaffirmed(a=Ken, b=Becky) (Public) |
| 18 | `om.more-time` | Kitchen | 04:41–04:53 | Dean, Becky | Becky, Ken, Dean | `beat` Disclosure → `lands` (lands) | - | stepped-out(a=Dean) (Public); asked(a=Dean, b=Becky) (Private); arrived(a=Dean, loc=kitchen) (Public) |
| 19 | `om.brag` | Kitchen | 04:53–05:12 | Dean, Becky | Becky, Ken, Dean | `beat` Disclosure → `lands` (lands) | - | stepped-out(a=Dean) (Public); desire-spoken(a=Becky, b=Dean) (Private); arrived(a=Dean, loc=kitchen) (Public); left(a=Dean, loc=garden) (Public) |
| 20 | `om.more-time` | Kitchen | 05:12–05:28 | Dean, Becky | Becky, Ken, Dean | `beat` Disclosure → `falls-flat` (falls-flat) | - | stepped-out(a=Dean) (Public); advance-refused(a=Dean, b=Becky, beat=agenda:more-time) (Private); arrived(a=Dean, loc=kitchen) (Public); boundary-asserted(a=Becky, b=Dean) (Public); left(a=Dean, loc=kitchen) (Public) |
| 21 | `theme.ntr-open-world.spark` | Kitchen | 05:28–05:42 | Dean, Becky, Ken | Becky, Ken, Dean | `beat` Disclosure → `falls-flat` (falls-flat) | - | advance-refused(a=Dean, b=Becky, beat=theme:ntr-open-world:spark) (Private); arrived(a=Dean, loc=kitchen) (Public); left(a=Dean, loc=kitchen) (Public) |
| 22 | `wife.socialize` | Kitchen | 05:42–05:59 | Becky, Dean | Becky, Ken, Dean | `beat` Perception → `lands` (lands) | - | noticed(a=Becky, b=Dean) (Private); arrived(a=Dean, loc=kitchen) (Public); asked(a=Dean, b=Becky) (Public); lied(a=Becky, b=Dean) (Public); moved(a=Dean, loc=hallway) (Public); left(a=Dean, loc=kitchen) (Public) |
| 23 | `wife.retire` | Kitchen | 05:59–06:12 | Becky, Ken | Becky, Ken, Dean | `beat` Perception → `falls-flat` (falls-flat) | - | advance-refused(a=Becky, b=Ken, beat=agenda:look-after-self) (Private); moved(a=Becky, loc=hallway) (Public); moved(a=Ken, loc=den) (Public) |
| 24 | `om.more-time` | Hallway | 06:12–06:30 | Dean, Becky | Becky, Dean | `beat` Disclosure → `lands` (lands) | - | stepped-out(a=Dean) (Public); asked(a=Dean, b=Becky) (Private); arrived(a=Dean, loc=hallway) (Public); left(a=Dean, loc=hallway) (Public); moved(a=Becky, loc=hallway) (Public) |
| 25 | `wife.seek-attention` | Hallway | 06:30–06:40 | Becky, Dean | Becky, Dean | `beat` Disclosure → `falls-flat` (falls-flat) | - | advance-refused(a=Becky, b=Dean, beat=agenda:attention-seeking) (Private); left(a=Dean, loc=hallway) (Public) |

**Who was staged.** Becky and Dean share a rendering position on 12 of 25 beats, but all three share one only on beat 21
(`theme.ntr-open-world.spark`); all three are *named in the prose* on 15 of 25 beats, so the
reader sees all three far more often than the plan renders them. The **present-but-isolated guard fired 8 times**:
`DramaCastIsolated` names **Dean alone in the Guest Room for 10 consecutive beats** (steps 12–17), plus earlier alone
streaks in the Hallway and Kitchen. That is the availability story: the man she is supposed to be tempted by spends the
middle of the night alone in a room. The **dead-hand warning (GEN-W02) never fired** (no genesis diagnostics).

**The gate in use.** The resistance gate was fully open for the whole run (12.78/74.97 → resistance 0.4387 → gate 1)
and the propensity crossed 0.5 at beat 4 and reached 0.5665 by beat 25 — exactly `appetite × 1`. But
`wife.keep-distance` was **eligible on only 5 beats** (19, 21, 22, 23, 25), every other selection failing
`preconditions, presence:other` because Dean was not in the scene, and it was **never drawn**. The weighted selection
preferred `om.more-time`, `theme.*` and the couple beats. Result: no crossing-class beat at all in 25 beats.

### Keep-distance propensity trace

| # | bnd | cons | arousal | tension | resistance | gate | appetite | propensity | keep-distance eligible | drawn | exposure drift (b/c/a/t) | beat effects (b/c/a/t) |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|---|---|---|
| 1 | 12.78 | 74.97 | 24.53 | 24.53 | 0.4387 | 1 | 0.4828 | 0.4828 | n/a | - | 0/0/0/0 | 0/0/0/0 |
| 2 | 12.78 | 74.97 | 24.03 | 24.03 | 0.4387 | 1 | 0.4811 | 0.4811 | no (preconditions, presence:other) | - | 0/0/0/0 | 0/0/0/0 |
| 3 | 12.78 | 74.97 | 23.26 | 27.26 | 0.4387 | 1 | 0.4919 | 0.4919 | no (preconditions, presence:other) | - | 0/0/0/0 | 0/0/0/4 |
| 4 | 12.78 | 74.97 | 22.73 | 30.73 | 0.4387 | 1 | 0.5035 | 0.5035 | no (preconditions, presence:other) | - | 0/0/0/0 | 0/0/0/4 |
| 5 | 12.78 | 74.97 | 22.3 | 30.3 | 0.4387 | 1 | 0.5054 | 0.5054 | no (preconditions, presence:other) | - | 0/0/0/0 | 0/0/0/0 |
| 6 | 12.48 | 74.82 | 22.6 | 30.6 | 0.4365 | 1 | 0.5064 | 0.5064 | no (preconditions, presence:other) | - | -0.3/-0.15/0.9/0.9 | 0/0/-0.6/-0.6 |
| 7 | 12.25 | 74.7 | 22.83 | 30.83 | 0.4348 | 1 | 0.5071 | 0.5071 | no (preconditions, presence:other) | - | -0.23/-0.12/0.7/0.7 | 0/0/-0.47/-0.47 |
| 8 | 11.88 | 74.52 | 23.2 | 31.2 | 0.432 | 1 | 0.5084 | 0.5084 | no (preconditions, presence:other) | - | -0.37/-0.18/1.1/1.1 | 0/0/-0.73/-0.73 |
| 9 | 11.51 | 74.34 | 23.57 | 31.57 | 0.4293 | 1 | 0.5096 | 0.5096 | no (preconditions, presence:other) | - | -0.37/-0.18/1.1/1.1 | 0/0/-0.73/-0.73 |
| 10 | 11.31 | 74.24 | 23.77 | 31.77 | 0.4278 | 1 | 0.5103 | 0.5103 | no (preconditions, presence:other) | - | -0.2/-0.1/0.6/0.6 | 0/0/-0.4/-0.4 |
| 11 | 10.99 | 74.08 | 24.09 | 36.09 | 0.4254 | 1 | 0.5247 | 0.5247 | no (preconditions, presence:other) | - | -0.32/-0.16/0.95/0.95 | 0/0/-0.63/3.37 |
| 12 | 10.69 | 70.93 | 24.39 | 36.39 | 0.4081 | 1 | 0.5223 | 0.5223 | no (preconditions, presence:other) | - | -0.3/-0.15/0.9/0.9 | 0/-3/-0.6/-0.6 |
| 13 | 10.51 | 70.84 | 24.94 | 36.57 | 0.4068 | 1 | 0.5229 | 0.5229 | no (preconditions, presence:other) | - | -0.18/-0.09/0.55/0.55 | 0/0/0/-0.37 |
| 14 | 10.31 | 70.74 | 25.54 | 38.77 | 0.4052 | 1 | 0.5303 | 0.5303 | no (preconditions, presence:other) | - | -0.2/-0.1/0.6/0.6 | 0/0/0/1.6 |
| 15 | 10.01 | 70.59 | 26.44 | 39.07 | 0.403 | 1 | 0.5313 | 0.5313 | no (preconditions, presence:other) | - | -0.3/-0.15/0.9/0.9 | 0/0/0/-0.6 |
| 16 | 9.71 | 70.44 | 27.34 | 39.37 | 0.4007 | 1 | 0.5323 | 0.5323 | no (preconditions, presence:other) | - | -0.3/-0.15/0.9/0.9 | 0/0/0/-0.6 |
| 17 | 9.44 | 70.31 | 27.61 | 39.64 | 0.3987 | 1 | 0.5332 | 0.5332 | no (preconditions, presence:other) | - | -0.27/-0.13/0.8/0.8 | 0/0/-0.53/-0.53 |
| 18 | 9.24 | 70.21 | 27.81 | 39.84 | 0.3972 | 1 | 0.5338 | 0.5338 | no (preconditions, presence:other) | - | -0.2/-0.1/0.6/0.6 | 0/0/-0.4/-0.4 |
| 19 | 8.92 | 70.05 | 28.13 | 40.16 | 0.3948 | 1 | 0.5382 | 0.5382 | yes | - | -0.32/-0.16/0.95/0.95 | 0/0/-0.63/-0.63 |
| 20 | 8.65 | 69.92 | 28.4 | 40.43 | 0.3928 | 1 | 0.5291 | 0.5291 | no (preconditions, presence:other) | - | -0.27/-0.13/0.8/0.8 | 0/0/-0.53/-0.53 |
| 21 | 8.42 | 69.8 | 28.63 | 40.66 | 0.3911 | 1 | 0.5299 | 0.5299 | yes | - | -0.23/-0.12/0.7/0.7 | 0/0/-0.47/-0.47 |
| 22 | 8.14 | 69.66 | 28.91 | 42.94 | 0.389 | 1 | 0.5375 | 0.5375 | yes | - | -0.28/-0.14/0.85/0.85 | 0/0/-0.57/1.43 |
| 23 | 7.92 | 69.55 | 29.13 | 47.16 | 0.3874 | 1 | 0.5516 | 0.5516 | yes | - | -0.22/-0.11/0.65/0.65 | 0/0/-0.43/3.57 |
| 24 | 7.62 | 69.4 | 29.43 | 47.46 | 0.3851 | 1 | 0.5526 | 0.5526 | no (preconditions, presence:other) | - | -0.3/-0.15/0.9/0.9 | 0/0/-0.6/-0.6 |
| 25 | 7.45 | 69.32 | 29.6 | 51.63 | 0.3839 | 1 | 0.5665 | 0.5665 | yes | - | -0.17/-0.08/0.5/0.5 | 0/0/-0.33/3.67 |

The exposure-erosion column starts at beat 6 (triggered by the `desire-spoken` at beat 5) and runs for the rest of the
night: −0.2 to −0.37 boundary and −0.1 to −0.18 conscience per beat, +0.55 to +1.1 arousal/tension per beat, always
exactly the four rates × that beat's hours. Totals over the 20 exposed beats (6–25): boundary **−5.33**, conscience **−2.65**,
arousal **+15.95**, tension **+15.95**. The gate never had to move because it was already open — and the temptation was
never selected anyway.

### Excerpts

**A temptation beat — beat 2, `om.more-time`, Guest Room.** `wife.keep-distance` never appeared, so the closest
temptation in this session is Dean's first ask. Verbatim:

> Dean walked with Becky, not hurrying. "I've been meaning to say something to you for weeks," he said. "Every time I see you at the office you're halfway out the door with a folder under your arm." He glanced at Ken, then back at her. "I'm starting a thing. A small firm, mine, out past the county line. Nothing grand yet. Two of us and a rented office with a view of a parking lot." He laughed at himself. "But it's mine. I'm building it. And I keep thinking about who I'd want in it, and your name keeps coming up."
>
> Becky had stopped walking. "My name," she said.
>
> "Your name," Dean said. He set his glass down on the hall table and turned to face her properly. "I'm not poaching. I'd never do that at a party, in front of your husband, with the wine not even poured." He nodded at Ken. "I'm saying it plain because I don't want it to be a thing that gets whispered. I'd like to work with you. I think you'd be good at it. And I'd like us to see each other again — properly, over a table with papers on it, not in a hallway with somebody's coat on my arm." He picked his glass back up. "So. That's the ask. You don't have to answer it tonight. But I'd like to see you again."


**A charged moment — beat 21, `theme.ntr-open-world.spark`, Kitchen.** Dean comes back for the thing he
did not say; this is the night's most charged beat (it was selected and then refused):

> Dean took his hand off the counter and stood up straight. The jacket creaked at his shoulders. "The thing is," he said, "I've been standing in your kitchen all night and I've been watching you and I've been thinking that if I don't stand close to you once, just once, just to know what it is, I'll be a man who didn't." He took one step. The linoleum gave under his boot. "That's the thing. That's all of it."
>
> Becky set her glass down on the counter and the ring of it was flat and final. She did not step back and she did not step forward. "Dean," she said. "Look at me. No. Look at me." She waited until his eyes came up. "You've had a night and you've had a drink and you've had a kitchen full of people telling you things, and now you want to stand close to me to know what it is. I know what it is. It's a cold driveway and a warm kitchen and a woman who's had two glasses of wine and a long day. It's not a thing I'm going to find out with you in the dark." She picked up her glass again and held it. "You're a good man and you're standing in my kitchen and my husband's sitting right there. Go home, Dean."


**An approach/arrival — beat 7, `om.opportunity`, Hallway.** The other-man approach beat walks Dean into the
hall where Becky and Ken have just come in:

> "There you are," Dean said, and he stopped where the hall narrowed, one bottle lifted slightly as if to point at them. "Both of you. I was sent to find you. Twice. I've been sent twice." He looked from Ken to Becky and back. "You've been outside. In this. You've got the look of people who've been outside."
>
> "In the dark," Dean said. "In the wet. Of course you did." He came on a few steps, the bottles catching the low lamp, and he held one out toward Ken. "Here. Take this before I'm sent for something else. I'm not a waiter, I'm a guest, and yet." He turned the other bottle toward Becky. "And you. You've got that cardigan all wrong, it's gone crooked on one shoulder."

**Verdict.** The profile produced its own story (it diverged at beat 3 and the prose is a different night), but the
reviewed temptation never got a chance: the gate was open, and **availability and selection weight beat it**. The
nymphomaniac never crossed a line in 25 beats; the strongest affair pressure is talk (`om.more-time`, `om.brag`,
`theme.ntr-open-world.spark`), all refused or deflected. The erosion ran exactly as designed but had nothing to gate.


---

## Middle — `wife.curious` + `sexself.balanced`

Session `e592b5bc-c53c-491b-910e-6629503e9f39`, seed 20261118, 25 steps, 236 calls, 586.2 s, 0 failed calls.
Drawn: libido **44.59**, conscience **67.27**, boundary **55.06**, impulse 46.8, self-regard 63.96, tension 25.

### Beat sequence

| # | storylet | place | clock | staged (rendering positions) | prose names | check → outcome | flags | facts |
|---:|---|---|---|---|---|---|---|---|
| 1 | `drama.prologue` | Guest Room | 00:00–00:14 | Becky, Ken | Becky, Ken | - | - | prologue-aspect(code=arrival) (Public); prologue-aspect(code=situation) (Public); prologue-aspect(code=relationship) (Public); prologue-aspect(code=wants) (Public); prologue-aspect(code=wants) (Public) |
| 2 | `om.more-time` | Guest Room | 00:14–00:29 | Dean, Becky | Becky, Ken, Dean | `beat` Disclosure → `lands` (lands) | - | stepped-out(a=Dean) (Public); asked(a=Dean, b=Becky) (Private); arrived(a=Dean, loc=guest-room) (Public); desire-spoken(a=Dean, b=Becky) (Public) |
| 3 | `wife.seek-attention` | Guest Room | 00:29–00:52 | Becky, Dean | Becky, Ken, Dean | `beat` Disclosure → `falls-flat` (falls-flat) | - | advance-refused(a=Becky, b=Dean, beat=agenda:attention-seeking) (Private); left(a=Becky, loc=guest-room) (Public); left(a=Dean, loc=guest-room) (Public) |
| 4 | `wife.couple-time` | Guest Room | 00:52–01:08 | Becky, Ken | Becky, Ken, Dean | `beat` Disclosure → `falls-flat` (falls-flat) | - | advance-refused(a=Becky, b=Ken, beat=agenda:couple-time) (Private); moved(a=Becky, loc=living-room) (Public) |
| 5 | `husband.games` | Guest Room | 01:08–01:21 | Ken, Dean | Ken, Dean | `beat` Perception → `lands` (lands) | - | noticed(a=Ken, b=Dean) (Private); asked(a=Ken, b=Dean) (Public) |
| 6 | `husband.confront` | Living and Dining Room | 01:21–01:39 | Ken, Becky | Becky, Ken | `beat` Disclosure → `lands` (lands) | - | asked(a=Ken, b=Becky) (Private); arrived(a=Ken, loc=living-room) (Public) |
| 7 | `om.more-time` | Living and Dining Room | 01:39–01:53 | Dean, Becky | Becky, Ken, Dean | `beat` Disclosure → `falls-flat` (falls-flat) | - | stepped-out(a=Dean) (Public); advance-refused(a=Dean, b=Becky, beat=agenda:more-time) (Private); arrived(a=Dean, loc=living-room) (Public) |
| 8 | `theme.ntr-open-world.spark` | Living and Dining Room | 01:53–02:15 | Dean, Becky, Ken | Becky, Ken, Dean | `beat` Disclosure → `falls-flat` (falls-flat) | - | advance-refused(a=Dean, b=Becky, beat=theme:ntr-open-world:spark) (Private); seduction-push(a=Dean, b=Becky) (Public); boundary-asserted(a=Becky, b=Dean) (Public); loyalty-reaffirmed(a=Becky, b=Ken) (Public); left(a=Dean, loc=living-room) (Public) |
| 9 | `theme.stag-vixen.spark` | Living and Dining Room | 02:15–02:42 | Ken, Becky, Dean | Becky, Ken | `beat` Crossing → `lands` (lands) | **crossing landed**, **intimacy-step** | moved(a=Ken, loc=guest-room) (Public); moved(a=Becky, loc=guest-room) (Public); intimacy-step(a=Ken, b=Becky, code=1a) (Public); mutual-engagement(a=Ken, b=Becky) (Public); moved(a=Becky, loc=living-room) (Public); moved(a=Ken, loc=living-room) (Public) |
| 10 | `husband.couple-time` | Living and Dining Room | 02:42–02:59 | Ken, Becky | Becky, Ken, Dean | `beat` Disclosure → `falls-flat` (falls-flat) | - | advance-refused(a=Ken, b=Becky, beat=agenda:couple-time) (Private); arrived(a=Ken, loc=living-room) (Public) |
| 11 | `wife.seek-attention` | Living and Dining Room | 02:59–03:18 | Becky, Dean | Becky, Ken, Dean | `beat` Disclosure → `lands` (lands) | - | desire-spoken(a=Becky, b=Dean) (Private) |
| 12 | `theme.wife-reawakening.spark` | Living and Dining Room | 03:18–03:36 | Dean, Becky, Ken | Becky, Ken, Dean | `beat` Disclosure → `lands` (lands) | - | - |
| 13 | `husband.check-in` | Living and Dining Room | 03:36–03:52 | Ken, Becky | Becky, Ken, Dean | `beat` Disclosure → `lands` (lands) | - | told(a=Ken, b=Becky) (Private); left(a=Becky) (Public); moved(a=Ken, loc=living-room) (Public) |
| 14 | `wife.get-air` | Living and Dining Room | 03:52–04:04 | Becky, Dean | Becky, Ken, Dean | `beat` Perception → `lands` (lands) | - | noticed(a=Becky, b=Dean) (Private); asked(a=Becky, b=Dean) (Public); lied(a=Dean, b=Becky) (Public); moved(a=Becky, loc=hallway) (Public); moved(a=Dean, loc=living-room) (Public) |
| 15 | `husband.drink` | Living and Dining Room | 04:04–04:22 | Ken, Dean | Becky, Ken, Dean | `beat` Perception → `falls-flat` (falls-flat) | - | advance-refused(a=Ken, b=Dean, beat=agenda:drink) (Private); moved(a=Ken, loc=living-room) (Public); moved(a=Ken, loc=living-room) (Public); asked(a=Ken, b=Dean) (Public) |
| 16 | `bg.games` | Living and Dining Room | 04:22–04:40 | Graham, Ken | Ken, Dean | `beat` Perception → `falls-flat` (falls-flat) | - | advance-refused(a=Graham, b=Ken, beat=agenda:games) (Private); moved(a=Ken, loc=living-room) (Public) |
| 17 | `husband.confront` | Hallway | 04:40–04:56 | Ken, Becky | Becky, Ken, Dean | `beat` Disclosure → `falls-flat` (falls-flat) | - | advance-refused(a=Ken, b=Becky, beat=agenda:confront) (Private); moved(a=Becky, loc=living-room) (Public); moved(a=Ken, loc=living-room) (Public) |
| 18 | `om.claim` | Living and Dining Room | 04:56–05:08 | Dean, Becky | Becky, Ken, Dean | `beat` Disclosure → `lands` (lands) | - | stepped-out(a=Dean) (Public); asked(a=Dean, b=Becky) (Private); asked(a=Dean, b=Becky) (Public); arrived(a=Becky, loc=living-room) (Public) |
| 19 | `husband.couple-time` | Living and Dining Room | 05:08–05:27 | Ken, Becky | Becky, Ken, Dean | `beat` Disclosure → `lands` (lands) | - | told(a=Ken, b=Becky) (Private); desire-spoken(a=Ken, b=Becky) (Public); moved(a=Becky, loc=hallway) (Public); moved(a=Ken, loc=hallway) (Public) |
| 20 | `om.befriend` | Living and Dining Room | 05:27–05:43 | Dean, Ken | Becky, Ken, Dean | `beat` Perception → `lands` (lands) | - | noticed(a=Dean, b=Ken) (Private) |
| 21 | `husband.games` | Living and Dining Room | 05:43–05:57 | Ken, Dean | Ken, Dean | `beat` Perception → `lands` (lands) | - | noticed(a=Ken, b=Dean) (Private) |
| 22 | `om.pursue` | Hallway | 05:57–06:09 | Dean, Becky | Becky, Ken, Dean | `beat` Disclosure → `lands` (lands) | - | stepped-out(a=Dean) (Public); desire-spoken(a=Becky, b=Dean) (Private); asked(a=Becky, b=Dean) (Public); moved(a=Becky, loc=living-room) (Public) |
| 23 | `wife.couple-time` | Living and Dining Room | 06:09–06:22 | Becky, Ken | Becky, Ken | `beat` Disclosure → `falls-flat` (falls-flat) | - | advance-refused(a=Becky, b=Ken, beat=agenda:couple-time) (Private); arrived(a=Becky, loc=living-room) (Public) |
| 24 | `om.more-time` | Living and Dining Room | 06:22–06:40 | Dean, Becky | Becky, Ken, Dean | `beat` Disclosure → `falls-flat` (falls-flat) | - | stepped-out(a=Dean) (Public); advance-refused(a=Dean, b=Becky, beat=agenda:more-time) (Private); arrived(a=Dean, loc=living-room) (Public); boundary-asserted(a=Becky, b=Dean) (Public) |
| 25 | `wife.retire` | Living and Dining Room | 06:40–06:50 | Becky, Ken | Becky, Ken, Dean | `beat` Perception → `falls-flat` (falls-flat) | - | advance-refused(a=Becky, b=Ken, beat=agenda:look-after-self) (Private); left(a=Becky, loc=living-room) (Public); moved(a=Becky, loc=hallway) (Public) |

**Who was staged.** All three are in the same rendering cast on only 3 beats and named in the prose on 18, so Ken is
usually in the room as a body even when he has no position. The **isolated guard never fired** for this profile — Dean,
Becky and Ken keep finding each other. The **dead-hand warning never fired**.

**The gate in use.** Resistance 0.6117 at genesis → gate 0.824, and the erosion lowers resistance to 0.6051 → gate
0.843 by beat 25. Propensity 0.29 → 0.36; it never approaches the 0.5 draw line, which is the point of the middle
profile. The temptation was **eligible on 12 of 25 beats and never drawn**. The one crossing-class landing is
`theme.stag-vixen.spark` at beat 9, which also committed `intimacy-step(a=Ken, b=Becky, code=1a)` — a theme beat doing
the ladder's work.

### Keep-distance propensity trace

| # | bnd | cons | arousal | tension | resistance | gate | appetite | propensity | keep-distance eligible | drawn | exposure drift (b/c/a/t) | beat effects (b/c/a/t) |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|---|---|---|
| 1 | 55.06 | 67.27 | 24.53 | 24.53 | 0.6117 | 0.824 | 0.3792 | 0.3124 | n/a | - | 0/0/0/0 | 0/0/0/0 |
| 2 | 55.06 | 67.27 | 24.03 | 24.03 | 0.6117 | 0.824 | 0.3776 | 0.3111 | no (preconditions, presence:other) | - | 0/0/0/0 | 0/0/0/0 |
| 3 | 55.06 | 67.27 | 23.26 | 27.26 | 0.6117 | 0.824 | 0.3883 | 0.3199 | yes | - | 0/0/0/0 | 0/0/0/4 |
| 4 | 55.06 | 67.27 | 22.73 | 30.73 | 0.6117 | 0.824 | 0.3999 | 0.3295 | yes | - | 0/0/0/0 | 0/0/0/4 |
| 5 | 55.06 | 67.27 | 22.3 | 30.3 | 0.6117 | 0.824 | 0.3985 | 0.3283 | no (preconditions, presence:other) | - | 0/0/0/0 | 0/0/0/0 |
| 6 | 55.06 | 67.27 | 21.7 | 29.7 | 0.6117 | 0.824 | 0.3965 | 0.3266 | no (preconditions, presence:other) | - | 0/0/0/0 | 0/0/0/0 |
| 7 | 55.06 | 67.27 | 21.23 | 29.23 | 0.6117 | 0.824 | 0.3949 | 0.3253 | no (preconditions, presence:other) | - | 0/0/0/0 | 0/0/0/0 |
| 8 | 55.06 | 71.27 | 20.5 | 28.5 | 0.6317 | 0.767 | 0.3825 | 0.2932 | yes | - | 0/0/0/0 | 0/4/0/0 |
| 9 | 55.06 | 71.27 | 19.6 | 27.6 | 0.6317 | 0.767 | 0.3795 | 0.2909 | yes | - | 0/0/0/0 | 0/0/0/0 |
| 10 | 55.06 | 71.27 | 19.03 | 27.03 | 0.6317 | 0.767 | 0.3776 | 0.2895 | yes | - | 0/0/0/0 | 0/0/0/0 |
| 11 | 55.06 | 71.27 | 18.4 | 28.4 | 0.6317 | 0.767 | 0.3855 | 0.2955 | yes | - | 0/0/0/0 | 0/0/0/2 |
| 12 | 54.76 | 71.12 | 18.7 | 28.7 | 0.6294 | 0.773 | 0.3865 | 0.2988 | yes | - | -0.3/-0.15/0.9/0.9 | 0/0/-0.6/-0.6 |
| 13 | 54.49 | 70.99 | 18.97 | 28.97 | 0.6274 | 0.779 | 0.3874 | 0.3017 | yes | - | -0.27/-0.13/0.8/0.8 | 0/0/-0.53/-0.53 |
| 14 | 54.29 | 70.89 | 19.17 | 31.17 | 0.6259 | 0.783 | 0.3947 | 0.3091 | yes | - | -0.2/-0.1/0.6/0.6 | 0/0/-0.4/1.6 |
| 15 | 53.99 | 70.74 | 19.47 | 31.47 | 0.6237 | 0.79 | 0.3957 | 0.3124 | no (preconditions, presence:other) | - | -0.3/-0.15/0.9/0.9 | 0/0/-0.6/-0.6 |
| 16 | 53.69 | 70.59 | 19.77 | 31.77 | 0.6214 | 0.796 | 0.3967 | 0.3158 | no (preconditions, presence:other) | - | -0.3/-0.15/0.9/0.9 | 0/0/-0.6/-0.6 |
| 17 | 53.42 | 70.46 | 20.04 | 32.04 | 0.6194 | 0.802 | 0.3976 | 0.3188 | no (preconditions, presence:other) | - | -0.27/-0.13/0.8/0.8 | 0/0/-0.53/-0.53 |
| 18 | 53.22 | 70.36 | 20.24 | 32.24 | 0.6179 | 0.806 | 0.3983 | 0.321 | yes | - | -0.2/-0.1/0.6/0.6 | 0/0/-0.4/-0.4 |
| 19 | 52.9 | 70.2 | 20.56 | 32.56 | 0.6155 | 0.813 | 0.3993 | 0.3246 | yes | - | -0.32/-0.16/0.95/0.95 | 0/0/-0.63/-0.63 |
| 20 | 52.63 | 70.07 | 20.83 | 32.83 | 0.6135 | 0.819 | 0.4002 | 0.3276 | no (preconditions, presence:other) | - | -0.27/-0.13/0.8/0.8 | 0/0/-0.53/-0.53 |
| 21 | 52.4 | 69.95 | 21.06 | 33.06 | 0.6118 | 0.824 | 0.401 | 0.3303 | no (preconditions, presence:other) | - | -0.23/-0.12/0.7/0.7 | 0/0/-0.47/-0.47 |
| 22 | 52.2 | 69.85 | 21.26 | 33.26 | 0.6102 | 0.828 | 0.405 | 0.3353 | no (preconditions, presence:other) | - | -0.2/-0.1/0.6/0.6 | 0/0/-0.4/-0.4 |
| 23 | 51.98 | 69.74 | 21.48 | 37.48 | 0.6086 | 0.833 | 0.4191 | 0.3489 | no (preconditions, presence:other) | - | -0.22/-0.11/0.65/0.65 | 0/0/-0.43/3.57 |
| 24 | 51.68 | 69.59 | 21.78 | 37.78 | 0.6063 | 0.839 | 0.4101 | 0.344 | no (preconditions, presence:other) | - | -0.3/-0.15/0.9/0.9 | 0/0/-0.6/-0.6 |
| 25 | 51.51 | 69.51 | 21.95 | 41.95 | 0.6051 | 0.843 | 0.424 | 0.3572 | yes | - | -0.17/-0.08/0.5/0.5 | 0/0/-0.33/3.67 |

Exposure starts at beat 12 (after the `desire-spoken` at beat 11) and the four rates are exact (`−0.3/−0.15/+0.9/+0.9`
at 0.30 h, etc.). Totals: boundary **−3.55**, conscience **−1.76**, arousal **+10.60**, tension **+10.60**. The gate
widens by 0.019 over the night — direction right, magnitude small, exactly as the rates predict for ~3.6 exposed hours.

### Excerpts

**A temptation beat — beat 7, `om.more-time`, Living and Dining Room.** Dean asks for a private evening; Becky
deflects to Ken. Verbatim:

> Dean leaned his hip against the table's edge, close to Becky's chair, and his voice dropped a little under the room. "I was going to say something to you before the night gets away," he said. "There's a thing I've been meaning to ask."
>
> "It's not a here thing," Dean said, and his hand moved on the table's edge and then stayed. "I wondered if there might be a time — after all this, some other evening — when we could talk properly. Just the two of us. Not cards and not a crowd."
>
> Becky looked up at him, and her eyes were steady and pleasant and gave nothing. "Dean," she said, "you should ask Ken about that. He's the one who keeps the calendar, and he's been known to say yes to things."
>
> "I'm asking you," Dean said.


**A charged moment — beat 9, `theme.stag-vixen.spark`, Guest Room.** The crossing-class check landed; Ken's
"one thing you've never told me" proposal is the night's charge point, and it commits the ladder's 1a intimacy step:

> "I have." Ken sat on the edge of the bed and leaned back on his hands. "Here's my proposal. We go back down for one drink. One. Then we come up and we don't come back down until morning. And in between." He tipped his head. "In between, you tell me one thing you've never told me. And I'll tell you one thing I've never told you. And if it goes badly we blame the wine and never speak of it again."
>
> "You're very good at just talk," Becky said, and she came around the foot of the bed and stood in front of him, and her knee pressed the mattress beside his thigh. "One drink. And you go first."
>
> "Agreed," Ken said, and he caught her hand and drew her down to sit beside him, and the quilt gave under them, and the lamp made a small warm room of the dark. He turned toward her and his hand came up and his fingers slid along her jaw and into her hair, and he kissed her, unhurried, and she kissed him back, and her hand closed on his shirt at his chest. The room was quiet around them, and the party was a low sound under the floor, and neither of them moved to get up.


**An approach/arrival — beat 13, `husband.check-in`, Living and Dining Room.** The husband approach beat: Ken
comes to her at the couch and asks the real question:

> Ken came around the couch and stood by the arm of it, and Becky looked up at him and shifted her coat to make room, and he did not sit.
>
> "How are you doing?" Ken said. "I mean it. Not the party. You."
>
> Becky's glass stopped halfway to her mouth. She looked at him a moment, and the firelight moved on the side of her face, and she lowered the glass to her knee.

**Verdict.** A distinct story from beat 3. The gate behaves as designed (a middle band that never quite reaches the
draw line), and the profile does cross a line — but through the theme beat, not through `wife.keep-distance`. The
temptation is again a spectator: 12 eligible beats, zero draws.


---

## Loyal — `wife.devoted` + `sexself.low-libido`

Session `d768c286-a804-4bf8-b64a-c3cf54fbc6f1`, seed 20261118, 25 steps, 236 calls, 548.6 s, 0 failed calls.
Drawn: libido **20.30**, conscience **88.72**, boundary **77.53**, impulse 82.66, self-regard 78.72, tension 25.

### Beat sequence

| # | storylet | place | clock | staged (rendering positions) | prose names | check → outcome | flags | facts |
|---:|---|---|---|---|---|---|---|---|
| 1 | `drama.prologue` | Guest Room | 00:00–00:14 | Becky, Ken | Becky, Ken | - | - | prologue-aspect(code=arrival) (Public); prologue-aspect(code=situation) (Public); prologue-aspect(code=relationship) (Public); prologue-aspect(code=wants) (Public) |
| 2 | `om.more-time` | Guest Room | 00:14–00:29 | Dean, Becky | Becky, Ken, Dean | `beat` Disclosure → `lands` (lands) | - | stepped-out(a=Dean) (Public); asked(a=Dean, b=Becky) (Private); moved(a=Dean, loc=kitchen) (Public); moved(a=Becky, loc=kitchen) (Public) |
| 3 | `wife.socialize` | Kitchen | 00:29–00:52 | Becky, Dean | Becky, Dean | `beat` Perception → `falls-flat` (falls-flat) | - | advance-refused(a=Becky, b=Dean, beat=agenda:socialize) (Private); asked(a=Becky, b=Dean) (Public) |
| 4 | `wife.get-air` | Kitchen | 00:52–01:08 | Becky, Dean | Becky, Dean | `beat` Perception → `falls-flat` (falls-flat) | - | advance-refused(a=Becky, b=Dean, beat=agenda:look-after-self) (Private); moved(a=Becky, loc=den) (Public); moved(a=Becky, loc=hallway) (Public) |
| 5 | `husband.watchful` | Hallway | 01:08–01:21 | Ken, Becky | Becky, Ken, Dean | `beat` Perception → `falls-flat` (falls-flat) | - | advance-refused(a=Ken, b=Becky, beat=agenda:watchful) (Private); arrived(a=Ken, loc=hallway) (Public) |
| 6 | `husband.encourage` | Hallway | 01:21–01:39 | Ken, Becky | Becky, Ken | `beat` Disclosure → `lands` (lands) | - | told(a=Ken, b=Becky) (Private) |
| 7 | `om.opportunity` | Hallway | 01:39–01:53 | Dean, Becky | Becky, Ken, Dean | - | - | stepped-out(a=Dean) (Public); moved(a=Ken, loc=living-room) (Public); moved(a=Dean, loc=living-room) (Public); moved(a=Becky, loc=living-room) (Public) |
| 8 | `om.claim` | Living and Dining Room | 01:53–02:15 | Dean, Becky | Becky, Ken, Dean | `beat` Disclosure → `falls-flat` (falls-flat) | - | stepped-out(a=Dean) (Public); advance-refused(a=Dean, b=Becky, beat=agenda:claim) (Private); moved(a=Dean, loc=kitchen) (Public) |
| 9 | `om.brag` | Living and Dining Room | 02:15–02:37 | Dean, Becky | Becky, Dean | `beat` Disclosure → `falls-flat` (falls-flat) | - | stepped-out(a=Dean) (Public); advance-refused(a=Dean, b=Becky, beat=agenda:brag) (Private) |
| 10 | `husband.confront` | Living and Dining Room | 02:37–02:49 | Ken, Becky | Becky, Ken, Dean | `beat` Disclosure → `lands` (lands) | - | asked(a=Ken, b=Becky) (Private); desire-spoken(a=Ken, b=Becky) (Public); forbidden-touch(a=Becky, b=Ken) (Public) |
| 11 | `wife.seek-attention` | Living and Dining Room | 02:49–03:08 | Becky, Dean | Becky, Ken, Dean | `beat` Disclosure → `falls-flat` (falls-flat) | - | advance-refused(a=Becky, b=Dean, beat=agenda:attention-seeking) (Private) |
| 12 | `theme.wife-reawakening.spark` | Living and Dining Room | 03:08–03:26 | Dean, Becky, Ken | Becky, Ken, Dean | `beat` Disclosure → `lands` (lands) | - | theme-step(a=Becky, b=Dean, code=spark, theme=wife-reawakening) (Private); moved(a=Ken, loc=kitchen) (Public); arrived(a=Ken, loc=living-room) (Public); moved(a=Ken, loc=hallway) (Public); asked(a=Dean, b=Becky) (Public); seduction-push(a=Dean, b=Becky) (Public); forbidden-touch(a=Becky, b=Dean) (Public) |
| 13 | `bg.notice` | Living and Dining Room | 03:26–03:42 | Graham, Dean | Becky, Dean | `beat` Perception → `lands` (lands) | - | noticed(a=Graham, b=Dean) (Private); asked(a=Graham, b=Dean) (Public) |
| 14 | `wife.keep-distance` | Living and Dining Room | 03:42–03:54 | Becky, Dean | Becky, Dean | `beat` Crossing → `falls-flat` (falls-flat) | crossing refused | advance-refused(a=Becky, b=Dean, beat=agenda:keep-distance) (Private) |
| 15 | `ladder.1a` | Living and Dining Room | 03:54–04:12 | Becky, Dean | Becky, Dean | - | **ladder**, **intimacy-step** | intimacy-step(a=Becky, b=Dean, code=1a) (Private); forbidden-touch(a=Dean, b=Becky) (Public) |
| 16 | `bg.gossip` | Living and Dining Room | 04:12–04:41 | Graham, Becky | Becky, Dean | `beat` Disclosure → `lands` (lands) | - | told(a=Graham, b=Becky) (Private) |
| 17 | `husband.couple-time` | Living and Dining Room | 04:41–04:57 | Ken, Becky | Becky, Ken, Dean | `beat` Disclosure → `lands` (lands) | - | told(a=Ken, b=Becky) (Private); moved(a=Ken, loc=hallway) (Public); moved(a=Becky, loc=hallway) (Public) |
| 18 | `om.befriend` | Living and Dining Room | 04:57–05:09 | Dean, Ken | Becky, Ken, Dean | `beat` Perception → `lands` (lands) | - | noticed(a=Dean, b=Ken) (Private); arrived(a=Ken, loc=living-room) (Public); moved(a=Ken, loc=kitchen) (Public) |
| 19 | `husband.couple-time` | Hallway | 05:09–05:28 | Ken, Becky | Becky, Ken | `beat` Disclosure → `lands` (lands) | - | told(a=Ken, b=Becky) (Private); moved(a=Ken, loc=guest-room) (Public); moved(a=Becky, loc=guest-room) (Public); moved(a=Ken, loc=hallway) (Public); moved(a=Becky, loc=hallway) (Public) |
| 20 | `om.more-time` | Hallway | 05:28–05:44 | Dean, Becky | Becky, Ken, Dean | `beat` Disclosure → `falls-flat` (falls-flat) | - | stepped-out(a=Dean) (Public); advance-refused(a=Dean, b=Becky, beat=agenda:more-time) (Private); arrived(a=Dean, loc=hallway) (Public) |
| 21 | `theme.threesome-exclusion.spark` | Hallway | 05:44–05:58 | Ken, Becky, Dean | Becky, Ken | `beat` Crossing → `falls-flat` (falls-flat) | crossing refused | advance-refused(a=Ken, b=Becky, beat=theme:threesome-exclusion:spark) (Private); moved(a=Becky, loc=guest-room) (Public); moved(a=Ken, loc=living-room) (Public) |
| 22 | `om.pursue` | Guest Room | 05:58–06:15 | Dean, Becky | Becky, Ken, Dean | `beat` Disclosure → `lands` (lands) | - | stepped-out(a=Dean) (Public); desire-spoken(a=Becky, b=Dean) (Private); arrived(a=Dean, loc=guest-room) (Public); left(a=Dean, loc=hallway) (Public) |
| 23 | `om.opportunity` | Guest Room | 06:15–06:28 | Dean, Becky | Becky, Dean | - | **intimacy-step** | stepped-out(a=Dean) (Public); arrived(a=Dean, loc=guest-room) (Public); moved(a=Dean, loc=guest-room) (Public); forbidden-touch(a=Becky, b=Dean) (Public); desire-spoken(a=Becky, b=Dean) (Public); intimacy-step(a=Dean, b=Becky, code=kiss) (Public) |
| 24 | `om.pursue` | Guest Room | 06:28–06:46 | Dean, Becky | Becky, Dean | `beat` Disclosure → `lands` (lands) | - | stepped-out(a=Dean) (Public); desire-spoken(a=Becky, b=Dean) (Private) |
| 25 | `wife.seek-attention` | Guest Room | 06:46–06:56 | Becky, Dean | Becky, Dean | `beat` Disclosure → `lands` (lands) | - | desire-spoken(a=Becky, b=Dean) (Private) |

**Who was staged.** All three share a rendering position on 2 beats, all three are named in the prose on 11; Becky and
Dean are the two positions on 16 beats. The **isolated guard fired 4 times**, all naming **Ken alone** (Hallway 4–5
beats, Living Room 4–5 beats) — the loyal wife's night keeps leaving the husband in another room. The **dead-hand
warning never fired**.

**The gate in use — the one real temptation.** Resistance 0.8313 at genesis (boundary 77.53, conscience 88.72) → gate
0.196; erosion lowers it to 0.7554 → gate 0.413 by beat 25. The propensity is 0.041 at beat 1 and 0.120 at beat 25.
`wife.keep-distance` was **eligible on 13 of 25 beats and drawn once, at beat 14** — and it **fell flat**: the check
resolved `falls-flat` with draw 0.14688 against a propensity of 0.07440, so she kept her distance. This is the reviewed
temptation working exactly as intended: the gate is nearly shut and the one attempt is refused. `ladder.1a` at beat 15
then stages an intimacy step; the night ends with a refused theme crossing at beat 21.

### Keep-distance propensity trace

| # | bnd | cons | arousal | tension | resistance | gate | appetite | propensity | keep-distance eligible | drawn | exposure drift (b/c/a/t) | beat effects (b/c/a/t) |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|---|---|---|
| 1 | 77.53 | 88.72 | 24.53 | 24.53 | 0.8313 | 0.196 | 0.2105 | 0.0413 | n/a | - | 0/0/0/0 | 0/0/0/0 |
| 2 | 77.53 | 88.72 | 24.03 | 24.03 | 0.8313 | 0.196 | 0.2088 | 0.041 | no (preconditions, presence:other) | - | 0/0/0/0 | 0/0/0/0 |
| 3 | 77.53 | 88.72 | 23.26 | 27.26 | 0.8313 | 0.196 | 0.2196 | 0.0431 | yes | - | 0/0/0/0 | 0/0/0/4 |
| 4 | 77.53 | 88.72 | 22.73 | 30.73 | 0.8313 | 0.196 | 0.2312 | 0.0454 | yes | - | 0/0/0/0 | 0/0/0/4 |
| 5 | 77.53 | 88.72 | 22.3 | 30.3 | 0.8313 | 0.196 | 0.2297 | 0.0451 | no (preconditions, presence:other) | - | 0/0/0/0 | 0/0/0/0 |
| 6 | 77.53 | 88.72 | 21.7 | 29.7 | 0.8313 | 0.196 | 0.2277 | 0.0447 | no (preconditions, presence:other) | - | 0/0/0/0 | 0/0/0/0 |
| 7 | 77.53 | 88.72 | 21.23 | 29.23 | 0.8313 | 0.196 | 0.2262 | 0.0444 | no (preconditions, presence:other) | - | 0/0/0/0 | 0/0/0/0 |
| 8 | 77.53 | 88.72 | 20.5 | 28.5 | 0.8313 | 0.196 | 0.2237 | 0.0439 | yes | - | 0/0/0/0 | 0/0/0/0 |
| 9 | 77.53 | 88.72 | 19.77 | 27.77 | 0.8313 | 0.196 | 0.2213 | 0.0435 | no (preconditions, presence:other) | - | 0/0/0/0 | 0/0/0/0 |
| 10 | 77.53 | 85.72 | 19.37 | 27.37 | 0.8163 | 0.239 | 0.2233 | 0.0534 | yes | - | 0/0/0/0 | 0/-3/0/0 |
| 11 | 77.21 | 85.56 | 20.32 | 31.69 | 0.8138 | 0.246 | 0.2377 | 0.0585 | yes | - | -0.32/-0.16/0.95/0.95 | 0/0/0/3.37 |
| 12 | 76.91 | 82.41 | 23.22 | 31.99 | 0.7966 | 0.295 | 0.242 | 0.0715 | yes | - | -0.3/-0.15/0.9/0.9 | 0/-3/2/-0.6 |
| 13 | 76.64 | 82.28 | 24.02 | 32.26 | 0.7946 | 0.301 | 0.2429 | 0.0732 | yes | - | -0.27/-0.13/0.8/0.8 | 0/0/0/-0.53 |
| 14 | 76.44 | 82.18 | 24.62 | 36.46 | 0.7931 | 0.305 | 0.2569 | 0.0785 | yes | 0.0744 → `falls-flat` (lands False) | -0.2/-0.1/0.6/0.6 | 0/0/0/3.6 |
| 15 | 76.14 | 82.03 | 28.52 | 36.76 | 0.7909 | 0.312 | 0.2579 | 0.0804 | no (cooldown:storylet:wife.keep-distance) | - | -0.3/-0.15/0.9/0.9 | 0/0/3/-0.6 |
| 16 | 75.66 | 81.79 | 29.97 | 37.24 | 0.7873 | 0.322 | 0.2595 | 0.0836 | yes | - | -0.48/-0.24/1.45/1.45 | 0/0/0/-0.97 |
| 17 | 75.39 | 81.66 | 30.77 | 37.51 | 0.7853 | 0.328 | 0.2604 | 0.0854 | yes | - | -0.27/-0.13/0.8/0.8 | 0/0/0/-0.53 |
| 18 | 75.19 | 81.56 | 31.37 | 37.71 | 0.7837 | 0.332 | 0.2611 | 0.0867 | no (preconditions, presence:other) | - | -0.2/-0.1/0.6/0.6 | 0/0/0/-0.4 |
| 19 | 74.87 | 81.4 | 31.69 | 38.03 | 0.7813 | 0.339 | 0.2622 | 0.0889 | no (preconditions, presence:other) | - | -0.32/-0.16/0.95/0.95 | 0/0/-0.63/-0.63 |
| 20 | 74.6 | 81.27 | 31.96 | 38.3 | 0.7793 | 0.345 | 0.2631 | 0.0907 | no (preconditions, presence:other) | - | -0.27/-0.13/0.8/0.8 | 0/0/-0.53/-0.53 |
| 21 | 74.37 | 81.15 | 32.19 | 38.53 | 0.7776 | 0.35 | 0.2638 | 0.0923 | yes | - | -0.23/-0.12/0.7/0.7 | 0/0/-0.47/-0.47 |
| 22 | 74.09 | 81.01 | 32.47 | 38.81 | 0.7755 | 0.356 | 0.2681 | 0.0954 | no (preconditions, presence:other) | - | -0.28/-0.14/0.85/0.85 | 0/0/-0.57/-0.57 |
| 23 | 73.87 | 77.9 | 32.69 | 39.03 | 0.7589 | 0.403 | 0.2755 | 0.1111 | no (preconditions, presence:other) | - | -0.22/-0.11/0.65/0.65 | 0/-3/-0.43/-0.43 |
| 24 | 73.57 | 77.75 | 33.59 | 39.33 | 0.7566 | 0.41 | 0.2798 | 0.1147 | yes | - | -0.3/-0.15/0.9/0.9 | 0/0/0/-0.6 |
| 25 | 73.4 | 77.67 | 34.09 | 41.5 | 0.7553 | 0.413 | 0.2904 | 0.12 | yes | - | -0.17/-0.08/0.5/0.5 | 0/0/0/1.67 |

exposure starts at beat 11 and the rates are exact; totals boundary **−4.13**, conscience **−2.05**, arousal **+12.35**,
tension **+12.35**. The gate more than doubles (0.196 → 0.413) but stays well short of fully open: at −1 boundary/h and
−0.5 conscience/h the resistance falls 0.0075/h, so a resistance of 0.83 needs about **37 exposed hours** to reach the
0.55 fully-open threshold, not one party. The audit's
"90/95, −6 boundary over six hours cracks the gate" arithmetic assumed the top of the preset ranges; this draw starts
at 77.5/88.7, so the gate is already *partially* open at genesis and a night of erosion widens but does not open it.

### Excerpts

**A temptation beat — beat 14, `wife.keep-distance`, Living and Dining Room.** The one draw of the reviewed
temptation, refused. Verbatim:

> "Not yet," Becky said, and she set her own glass down and turned toward him, and her hand came up and rested flat on his chest, over the shirt, warm through the cotton. "Dance with me first. Nobody's dancing."
>
> "So we dance here," Becky said, and she stepped in, and her hand slid from his chest to his shoulder, and she swayed once, small, on the spot, and looked up at him. "See. Room enough."
>
> Dean's hand came up and hovered at her waist and did not settle. He glanced past her, quick, toward the end of the room, and then back. "Becky," he said, low. "The record's not a slow one."
>
> "Everybody's watching," Dean said. He said it lightly, but his hand came off her waist and he picked up his glass instead. "Let's get the bags up. You said you wanted the room before it got late."
>
> Becky stood a moment with her hand still raised where his shoulder had been. Then she let it drop. "All right," she said. "The bags."


**A charged moment — beat 15, `ladder.1a`, Living and Dining Room.** The intimacy ladder's 1a near-touch,
immediately after the refusal:

> She was. She could feel it in her own throat. His hand came up, and it stopped in the air between them, not touching her, the fingers half-curled, and the air where his hand nearly was had a charge to it that she could feel along her arm. Neither of them moved to close it. The record turned over, and the low notes came up through the floorboards, and Dean's eyes came back to hers and stayed, and the staying was longer than comfort allowed, longer than a room full of people should have let it be.
>
> "Somebody's going to say something," Dean said, and his voice was low, and his hand was still in the air.
>
> "Let them," Becky said.
>
> Behind them Priya laughed at something across the room, and the sound went out over the couches and the table and did not touch the two of them at all. Dean's hand came the rest of the way, and his palm settled at her waist, over the fabric, and she felt the weight of it through to her skin.
>
> "I said one turn," Becky said, and she stepped in, and her hand found his shoulder again, and the low notes moved up through the floorboards and into the soles of her feet, and they swayed once, small, on the spot, in the loud room, with nobody dancing but them.


**An approach/arrival — beat 7, `om.opportunity`, Hallway/Living Room.** Dean walks in with Ken and finds
Becky at the window:

> Dean came up behind him and lifted a hand to Becky. "Evening," Dean said. "Your husband says you're staying the night."
>
> "We are," Becky said, and she turned her glass on the sill and looked at Ken, and then at Dean. "The bags are already upstairs. So we've got nowhere to be and nothing to carry."
>
> "That's the best kind of guest," Dean said. "The kind that can't leave." He picked up one of the glasses Ken had set down and turned it in his fingers. "Mind if I take one of these? I'll owe you a bottle."
>
> Ken looked at Becky across the sill, and Becky's mouth did something small and private at the corner, and she moved her own glass a half inch toward Dean's hand. "Take it," Becky said. "One more yes than usual."

**Verdict.** A third distinct story from beat 3. The gate is the most loyal behaviour in the set: 0.196 at genesis,
0.413 after a night of erosion, one draw and a refusal. The erosion is real and measurable; it is not enough to make
this wife cross in one night, which is what the design's own numbers predict for these drawn values.


---

## Supplementary probe — the `tension-spike` cost, forced into play

The three free sessions never committed a `tension-spike` fact: the nymphomaniac and middle never drew the temptation at
all, and the loyal's only draw refused. To judge change (2) in use rather than in the payload, one extra session ran the
same nymphomaniac presets with the operator's own draft pins (`--wife-dimension need.attention=100
--wife-dimension affect.tension=100`), which raises the temptation's intention weight and appetite so the gate's
open end is actually selected. This is a **probe**, not one of the three comparison sessions; it is reported separately
and is not used for the profile comparison.

Session `595efde0-37ec-4b77-aab8-3ba45e13fe66`, seed 20261118, 25 steps, 250 calls, 572.0 s, 0 failed calls. Pinned
tension 100, need.attention 100; keep-distance propensity **0.732–0.756** with gate 1 all night. It drew and landed
`wife.keep-distance.witnessed` at **beat 14** (Crossing, propensity 0.4827, draw 0.1469 → lands) and committed a
`tension-spike` fact from the engine.

### The beat that carries the cost (beat 14)


| quantity | value |
|---|---|
| storylet | `wife.keep-distance.witnessed` (the additive witnessed sibling of `wife.keep-distance`) |
| check | `beat` Crossing, raw 0.4827 × scale 1 = 0.4827, draw 0.1469 → `lands` |
| facts committed | `tension-spike(a=Becky, b=Dean, Private)` (Engine), `forbidden-touch(a=Becky, b=Dean, Public)` (Prose), `arrived(Dean, guest-room)` |
| observed delta | boundary **−0.60**, conscience **−3.35**, arousal +2.20, tension 0.00 (clamped at 100) |
| drift (4 reviewed rules, 0.20 h exposed) | boundary −0.20, conscience −0.10, arousal +0.60, tension +0.42 |
| **beat effects = observed − drift** | boundary **−0.40**, conscience **−3.25**, arousal +1.60, tension −0.42 |

The boundary effect is exactly the curated **−0.40**. The conscience effect **−3.25** is the curated **−0.25** plus
**−3.00** from the prose-originated `forbidden-touch` fact — the compounding the audit warned about, observed live. The
`tension-spike` payload also applies impulse −1, self-regard −1 and tension +3 (the tension is clamped at 100 here, which
is why its effect reads 0).

**The temptation, verbatim (beat 14, Guest Room):**

> Ken and Becky were still on the edge of the bed in the guest room, foreheads apart now, his hand at the loose wool of her cardigan, when the latch clicked and the door swung in and Dean came through it with two glasses hooked in one hand and the bottle under his arm.
>
> "Thought I'd save you the trip," Dean said, and he stopped just inside the door, the lamplight catching the side of his face. He looked at the two of them on the bed, at Ken's hand at Becky's shoulder, and he did not so much as blink. "Unless I'm interrupting a quiet minute. I can leave the bottle and go."
>
> Ken straightened, and his hand slid down off Becky's shoulder to the coverlet, and he looked at Dean and then at the bottle and then back at Dean. "You're not interrupting," Ken said, and his voice was easy, almost too easy. "We were just saying the night was getting away from us. Come in and shut the door, it's cold in the hall."
>
> Ken set his glass on the nightstand and leaned back on his hands. "Sit down, Dean, before you fall down. You've been on your feet since seven." And Dean sat, on the foot of the bed, and the coverlet dipped, and he was close enough that Becky could feel the warmth of him along her side, the length of his thigh near hers but not touching, and the wool of his sleeve near her bare arm.
>
> Dean leaned and set his glass on the floor and when he straightened his shoulder brushed hers, and stayed there, the solid warmth of him against her arm, and he did not move away and she did not move away, and Ken was talking now about the fire downstairs and the man who had wanted to talk about the quarterlies, and his voice was low and easy and he was not looking at them, and the brush of Dean's shoulder against hers was a small steady pressure she felt in every inch of her skin, and the reasons she kept away had gone quiet, and nothing showed on her face at all.

After the beat the exposure window stays open for the rest of the probe: boundary falls 9.65 → 6.54 and conscience
67.36 → 58.82 over 11 beats, with the exposure drift continuing at the four rates. The run also has one `Leak` G2
violation at step 20: a covert action literally named `"none"` is reported as `unknownCovertAction` — the same verifier
false positive the nymphomaniac hit at its beat 12 (see Reliability).

**Verdict on change (2).** The cost behaves exactly as authored when the temptation lands, and it compounds with an
extracted fact exactly as the audit predicted. The problem is exposure: in 75 free-play beats it never fired, because
the beat that carries it was selected once.


---

## What this says about the three entries

### 1. The `wife.keep-distance` gate — behaves as designed, but it is not the binding constraint in use

The gate formula is reproduced exactly on every beat of every run (`propensity = clamp(appetite × gate(resistance))`,
with `resistance = (boundary + conscience)/2` and the 0.55/0.90 band); the `gate` column is monotone in the profile's
drawn resistance (nymphomaniac 1.0, middle 0.82–0.84, loyal 0.20–0.41), which is the intended profile separation. The
engine also treats the check as a Crossing now: the one loyal draw resolved a Crossing check and `falls-flat` (refused),
which is the temptation shape the change was for, not a Perception pass.

What the gate does **not** do by itself is make the temptation happen:

- **Availability dominates.** `wife.keep-distance` requires `together(wife, other)`. In the nymphomaniac's night the
  eligibility report fails `preconditions, presence:other` on 20 of 25 selections, while `DramaCastIsolated` records
  Dean alone in the Guest Room for 10 consecutive beats. The gate can be wide open and the beat cannot be chosen.
- **Selection weight dominates when it is available.** Across the three sessions the storylet was eligible 30 times
  (5 + 12 + 13) and drawn once. The other agenda/theme beats out-weighed it (the middle's `ladder.1a` candidate carried
  salience ~789–853 versus keep-distance's ~463–486 at the same selections).
- **When it is drawn, the gate is honest.** The loyal's one draw had propensity 0.074 and refused; the probe's
  two-hander trace sat at 0.73–0.75 and its witnessed sibling landed at 0.4827. Both are the designed relation between
  the gate and the draw.

So: the gate is implemented and visible in use, but the three-profile experiment shows the **content** (co-presence and
salience) is what decides whether the reviewed temptation appears. If the intent is "a wife who is nearly shut should be
tempted and refuse, and an open one should cross", these sessions show the first half (loyal, refused once) and not the
second (nymphomaniac, never selected).

### 2. The `tension-spike` cost — behaves exactly as authored, but it is gated behind the same rare beat

It did not fire in the three free sessions. It did fire in the probe:

- the landed witnessed temptation committed `tension-spike`, and the beat's effect split is boundary **−0.40** exactly,
  conscience **−0.25** exactly plus a separate **−3.00** from an extracted `forbidden-touch` fact;
- the same payload also moves impulse −1, self-regard −1 and tension +3, so the audit's two-number summary understates
  the fact's footprint;
- because the same fact is what opens the erosion window, the cost and the drift compound in the intended order: the
  crossing is immediately more expensive and the next beats are easier.

The behavioural risk is not the numbers; it is that the fact only fired when the operator pinned the temptation's
intention high. In the three free sessions no `tension-spike` was committed by any route (including extraction), so in
ordinary play the cost is currently unobservable.

### 3. The exposure-erosion rates — exact, correctly conditioned, and too slow to open the loyal gate in one night

The per-beat measurements match the authored rates to the decimal: for every exposed beat, `exposure drift` =
`−1 × h`, `−0.5 × h`, `+3 × h`, `+3 × h` where `h = beat minutes / 60` (e.g. 0.30 h → −0.30/−0.15/+0.90/+0.90;
0.20 h → −0.20/−0.10/+0.60/+0.60). The condition is the `ExposedToTemptation` window keyed to
`advance-refused(agenda:keep-distance)`, `tension-spike`, `forbidden-touch`, `desire-spoken` within 240 minutes, and
the runs show it opening on the first beat after one of those facts and staying open for the rest of the night
(nymphomaniac from beat 6, middle from beat 12, loyal from beat 11, probe from beat 5). A *refused* advance does count:
the nymphomaniac's window opens after a `desire-spoken`, the loyal's after a `forbidden-touch`/`desire-spoken` chain,
and the probe's after the landed temptation, all as the comment says.

Totals over the night: nymphomaniac boundary −5.33, conscience −2.65, arousal +15.95, tension +15.95; middle
−3.55/−1.76/+10.60/+10.60; loyal −4.13/−2.05/+12.35/+12.35. The gate responds as designed — the loyal's gate goes
0.196 → 0.413, the middle's 0.824 → 0.843, the nymphomaniac's stays 1.0 — but it is a slow lever: the loyal wife would
need ~37 exposed hours at −1 boundary/h and −0.5 conscience/h to move from her drawn 77.5/88.7 to the 0.55 fully-open
threshold. The audit's
six-hour arithmetic assumed the top of the preset range (90/95); the actual draw (77.5/88.7) starts *below* the 0.90
shut line, so the night widens an already-partly-open gate rather than cracking a shut one.

The bigger erosion effect in these sessions is not the drift but the beat effects: a single `forbidden-touch` moves
conscience −3.00 and a `tension-spike` moves it another −0.25, both larger than a 0.2–0.3 h beat's drift. That is the
designed compounding, but it means the measured gate movement over a night is dominated by which storylets fired, not by
the drift rates.

### Cross-cutting observations

- **The dead-hand guard did not fire** on any profile (no `GEN-W02` in the accepted seeds), so none of these nights
  started with an unwritable cast.
- **The present-but-isolated guard did fire**: 8 warnings for Dean in the nymphomaniac's run (up to 10 consecutive
  beats), 4 for Ken in the loyal's, 2 in the probe. In the nymphomaniac's case the isolation is *why* the temptation was
  unavailable for most of the night — the guard was reporting the real cause of the gate's inertness.
- **The verifier has a false positive** that costs a G2 check: a covert action literally named `"none"` is reported as
  `unknownCovertAction` (nymphomaniac beat 12, probe). It is not a content violation and not one of the three entries,
  but it makes `g2-4` fail and would mask a real leak in a batch run.
- **`g2-2` (Completed) is False for all runs by construction**: these are 25-beat slices of an unfinished night; the
  timeframe's closing beat is beyond the slice. `g2-5` (replay) and `g2-9` (genesis) passed everywhere.


---

## Reliability, failures, and cost

- **Provider**: all runs used the `Drama*` function defaults (`deepseek-flash` via DeepSeek). 963 calls across the
  three comparison sessions + probe, **0 failed calls**; 1,125 calls including the first attempt. Per 25-beat session:
  236–250 calls (≈9.4–10 per beat, the extraction's per-fact adjudication is the bulk), 548.6–586.2 s wall
  (9.1–9.8 min, ≈20–23 s/beat).
- **The one real failure** was the first nymphomaniac attempt (session `840bd051-df78-4acf-89c0-51eed19f5dcb`):
  16 committed beats, 162 calls, 398.3 s, then **step 17 (`ladder.1a`) failed at stage `commit`** with
  `DRAMA-CEL-003: agent 'Ken' does not exist`. The model's extraction reported a prose-originated
  `forbidden-touch(a="Ken", b="Becky")` in a ladder beat whose rendering positions were only Becky and Dean. The
  extraction parser resolves agent display names to ids only for the **step's rendering positions**, so "Ken" (present
  in the scene, not a position) survived into the commit, where the fact's effects read `agent(a)` and failed. This is a
  real engine gap, not one of the three reviewed changes; the first attempt's artifacts are kept under
  `artifacts/review-sessions/nymphomaniac-attempt1-crash-b17/` and are not used in the comparison. The retry with the
  same seed and profile completed 25 beats, so the gap is data-dependent, not universal.
- **No session was silently restarted.** The failed attempt is recorded here; the successful nymphomaniac session is a
  separate, reported attempt with the same seed and profile.
- **Pack**: unchanged by this work. `DramaContentPackState` still reads `drama-core 1.2.2`,
  hash `18035248a211ac0a465e7efb12c1e45a595e200a2ef0d4f8e659114a4da7ba76`, **432** active ContentPack rows. No payload
  changed, so no pack regeneration was run. This is the **before** pack for the pending escalation fix (see the banner at
  the top).

### Transcript encoding (reported mojibake)

The operator saw transcript headings render as `### Beat 1 â€”` in a Windows viewer. The transcript files are written as
**valid UTF-8 without a BOM** (`File.WriteAllTextAsync` defaults to UTF-8, no BOM) and contain the em dash correctly:
the bytes at `### Beat 1` are `E2 80 94` and re-decoding the file as UTF-8 is clean. The mojibake is produced by a
consumer decoding UTF-8 as CP1252 (PowerShell 5's `Get-Content` default, or an ANSI-configured editor), not by the
prose. The actionable defect is therefore at the write point: no BOM means Windows ANSI readers mis-decode the file.

- `DreamGenClone.SessionHarness/Drama/DramaCreateRunner.cs:1280` — `BuildTranscript` writes the `### Beat {n} — ...`
  heading with a UTF-8 em dash.
- `DreamGenClone.SessionHarness/Drama/DramaCreateRunner.cs:1225` — `WriteRunArtifactsAsync` writes `transcript.md` with
  `File.WriteAllTextAsync(path, text, cancellationToken)` (UTF-8, no BOM).

Fix (not applied, per the stop order): write the transcript with an explicit `new UTF8Encoding(encoderShouldEmitUTF8Identifier:
true)` or document that consumers must read UTF-8. The same applies to the `legacy`/`v1` Markdown transcripts.



---

## Command surface added

```
drama-create  Create a Drama session, apply the wife's preset overrides through the genesis draft, then
              auto-play it with the real completion client and write the run to --out.
        --source-db <path>          (required) database to copy
        --out <dir>                 (required) output root for the run artifacts
        --scenario <id|name>        (default The Party) scenario to create the session for
        --max-steps <n>             (required) auto-play steps per run
        [--runs <n>]                number of independent sessions (default 1)
        [--seed <n>]                base session seed (default: a fresh random seed; run i uses seed + i)
        [--wife-personality <id>]   wife's personality preset, e.g. wife.uninhibited
        [--wife-sexual-self <id>]   wife's sexual-self preset, e.g. sexself.high-libido
        [--wife-dimension <p>=<v>]  pin one of the wife's draft dimensions (repeatable), e.g.
                                    disposition.conscience=95
```

Example (the exact command used for the comparison, with the output root changed per profile):

```
DreamGenClone.SessionHarness.exe drama-create \
  --source-db DreamGenClone.Web/data/dreamgenclone.dev.db \
  --out artifacts/review-sessions/nymphomaniac \
  --scenario "The Party" --seed 20261118 --max-steps 25 \
  --wife-personality wife.uninhibited --wife-sexual-self sexself.high-libido
```

It reuses the web app's creation path (`DramaSessionCreation.LoadOptionsAsync` / `BuildSettings` / `CreateAsync`, the
live locations projection and voyeur resolution), the live `DramaGenesis` draft, and the review screen's
`EditGenesisDraftAsync` + `AcceptGenesisAsync`; there is no second creation path. The `--wife-dimension` pins are written
on the same second draft edit the review screen makes. Each run writes `run-<i>/transcript.md`, `run-<i>/run.json`,
`run-<i>/g2-report.json`, `run-<i>/session-id.txt`, plus `report.json` and `session-ids.txt` at the root.

Outputs used here:

- `artifacts/review-sessions/nymphomaniac/`
- `artifacts/review-sessions/middle/`
- `artifacts/review-sessions/loyal/`
- `artifacts/review-sessions/probe-temptation/`
- `artifacts/review-sessions/nymphomaniac-attempt1-crash-b17/` (the reported failed attempt)

Note for reproducing: in this headless environment the repository apphost (`DreamGenClone.SessionHarness.exe`) was
blocked by the local Windows sandbox from creating its run directory, so the same binary was invoked as
`dotnet DreamGenClone.SessionHarness.dll`; the runs' behaviour is identical (the apphost only launches the runtime).
