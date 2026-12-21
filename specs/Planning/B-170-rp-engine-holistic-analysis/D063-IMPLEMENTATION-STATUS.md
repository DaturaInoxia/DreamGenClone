## D-063 — claim modes: what is in, and what D-064 unblocks

**Design settled with the operator 2026-11-26; the three open questions were answered the same day:**

| question | answer |
|---|---|
| Q1 · `include` gating | **require a `husband-stance{watches\|joins}` fact** — a weight is not permission |
| Q2 · `facade` gating | **the weight alone can plan it** — facade is a her-own-account mode like secret; the theme boosts it, never gates it |
| Q3 · `secret` and concealment | **write `concealed` at commit** — the plan knows she chose secrecy, so discovery risk is computable immediately |

### In (verified)

**`ClaimModes`** (Domain, `Director/ClaimModes.cs`) — the policy class the handoff asked for. It reads her six dimensions,
the arrangement and the live themes, and returns the ordered weights, the planned mode and the one-line disposition note.
The measured evidence is that the two casts already played rank differently from a loyal one, and the policy reproduces the
handoff's own order for each:

| cast | planned | order |
|---|---|---|
| `be1a52d0` Becky (conscience 30.6, attachment 10.8, libido 86.1) | **secret** | secret ≫ facade > include |
| `f04216cc` Becky (conscience 54.6, attachment 5.75) | **secret** | secret > facade > test-him > refuse |
| a loyal cast (conscience 80, boundary 80, attachment 70) | **refuse** (test-him close behind) | refuses or probes; never secrecy |

**Proofs:** `ClaimModesTests` **9 / 9** — the three casts, the disposition notes both ways, `arrangement: none` never zeroing
`permitted`, `include` needing the husband axis, and every mode tag matching the fact vocabulary.

**`decided` extended** — `mode` (required), `place`, `supersededBy`, `reason`. **`husband-stance` added** — seven stances, with
an extraction hint that refuses a general mood.

**Contract hook** — an `om.claim` or `wife.test-him` beat carries the disposition note and a `ClaimModeClause` naming the mode
she should reach, in the same vocabulary the fact uses.

**`om.claim` reworked** — the demand is now **aloneness with a place and a duration**, the answer says what she is doing about
her husband, and both the lands branch and the beat carry *"a demand that requires her to confess, to tell her husband, or to ask
his permission"* on the must-not channel. The plan no longer writes a `decided` fact itself: the mode is hers, so only the
extraction can record it.

### Not yet in

1. **`concealed` at commit for `mode=secret`** (Q3's answer). Small, and the next thing to do.
2. **`wife.test-him`** — the new act from handoff §4.2, with its stance-resolution table (six husband profiles) and the
   supersede-with-reason path.
3. **Downstream reads** — discovery risk from `mode=secret` + `stance=unaware`, theme gates from `watches`/`joins`,
   wife-reawakening from `test-him`, facade material from `mode=facade`.
4. **`WatcherPass` writing `husband-stance{watches}`** when he watches concealed.
5. **The verifier rules** — a `decided` must carry a mode; a `husband-stance` must be one of the seven.

---

## D-064 — the affect model, now a stated dependency of D-063

D-063's modes are planned from her **dimensions**, which are seeded correctly — but the consequences of a mode flow through
**affect**, and the backlog's own measurement says affect is inert: every principal starts at arousal 25 / tension 25 / thrill 30
whatever their stats, act effects are ±1 on a 0–100 scale, and flat decay pulls everything back to 25 every beat. So a mode can be
chosen and still leave no trace in the prose the next beat is written from.

**Operator decisions (2026-11-26):**

- **All four parts plus the writer-words change**, not a subset.
- **Every affect-writing effect in the pack is re-tuned**, not only the D-063 families — one axis, because two scales in one pack
  is its own defect. *(Given as the bare digit `1`; read as option 1. Correct this if it meant something else.)*

Work order, so each part is verifiable on its own:

| # | part | verification |
|---|---|---|
| 1 | seed `arousal₀`/`tension₀`/`thrill₀` from `sex.libido`, `disposition.receptivity`, `disposition.attachment` and the marriage preset | a genesis test: the `be1a52d0` cast starts 55–65 arousal, Ken 15–20 |
| 2 | rescale act effects onto the axis (display +10…+20, agreement +15…+25, refusal a drop), following the `betrayalGravity` ladder | a content test: no affect effect below the axis floor |
| 3 | proportional decay toward a stat-derived resting point (10% of the distance per beat) | a state test: a display's gain survives the next beat |
| 4 | selection reads arousal/attachment/conscience/boundaryFirmness across the wife/other families | a selection test: two casts differ in what is drawn |
| 5 | the prompt describes affect instead of printing a number | a prompt test: no bare `arousal 24` in the scene prompt |

### Part 1 DONE — and the reason it looked broken was my own measurement

**Measured on the run's own session** (`3c65a3c4`), starting affect is now derived per agent:

| agent | arousal | libido | receptivity | attachment |
|---|---|---|---|---|
| `char.becky` | **55.43** | 81.34 | 84.20 | 16.68 |
| `char.dean` | 41.17 | 64.16 | 66.45 | 49.40 |
| `char.party-husband` | 25.39 | 15.75 | 56.89 | 18.76 |

Becky is inside the handoff's 55-65 band; the husband is the lowest of the three. Tension and thrill are derived too (Becky
70.36 / 5.00), so the inert-start defect is gone.

**Two bugs were real, and one "bug" was mine:**

1. **Real: the seed read pre-preset dimensions.** A probe inside the seed evaluation printed `libido=47.67` at seed time while
   the session played with `81.34` - the preset re-derivation runs *after* the seed rules, so affect was derived from a cast that
   no longer existed. Fixed by `GenesisDraftBuilder.ReapplyAffectSeeds`, called after `GenesisProfileRederivation.Apply` in the
   accept/edit path. `value=17.0586` from `47.67/20.23/65.89` and `50.9764` from `81.34/84.20/16.68` both match the formula exactly,
   which is what proved the fix.
2. **Real: the theme calibration matrix parsed seed values as numbers.** With expressions it threw a `TypeInitializationException`
   and took all seven of its tests down. It now uses a documented fixed baseline for its synthetic casts, because it calibrates
   the THEME formulas and genesis derivation is covered elsewhere. 7 / 7 green.
3. **Mine: "it does nothing" was a measurement error.** My queries read `DramaStateSnapshots`/`DramaGenesisSeeds` with no
   `SessionId` filter, and the dev DB carries sessions from 2026-11-05 - so I was reading another session's genesis and concluding
   the change had no effect. Filtering by the run's own session showed the change working. Recorded so the next person does not
   repeat it.

**A real consequence, measured:** `CrossoverGateProfileTests` now fails - the middle profile tips at **beat 2 (0.5128)**
where the design window is **6-12 beats**. That is not a flake and not a test to relax: a higher starting arousal makes the
crossover gate cross almost immediately for a mid-sensitivity cast. It is exactly what parts 2 and 3 (effect magnitudes and
proportional decay toward a stat-derived resting point) exist to shape, so the order is: rescale the effects, implement the
decay, then re-measure the window - and only move the window if the measured behaviour is right and the window was wrong.

Full suite after part 1: **1041 / 1042** (that one test).
### Part 2 and the crossover calibration (2026-11-26, after the operator review)

**Part 2 (effect magnitudes): rescaled ×5** across 448 affect effects in 192 storylets, plus the five affect drift rules, to the
`betrayalGravity` ladder's scale. The genesis affect seeds are now **centred** so libido 45 gives the old flat 25 (the operator's
"missing cell"): `arousal = clamp(25 + (libido - 45)*0.97 + (receptivity - 60)*0.10 - (attachment - 40)*0.05, 12, 90)`. Measured:
Becky 55.43, Dean 41.17, husband 25.39 - still inside the handoff's band.

**The gate now reads arousal** (option 1 of the operator's three): `appetite = 0.30*(1-impulseControl) + 0.30*(1-selfRegard) +
0.40*arousal`, replacing the tension term. Measured on the real pack with the operator's pinned cast:

| profile | measured | window | verdict |
|---|---|---|---|
| nymphomaniac (pinned: libido 86, impulse 20, self-regard 75) | beat **5** (0.5485) | ≤3 | **late** |
| middle | beat **7** (0.5334) | 6-12 | **in window** |
| loyal | never (max 0.2374) | never | ✓ |
| both away controls | never | never | ✓ |

So the middle cast, which was the blocker, is now correct, and the nymphomaniac is two beats late. Her appetite at beat 1 is
~0.42, which means her starting arousal is lower than her pinned libido implies - the next thing to check is whether the pin
reaches genesis at all (the test pins through a second draft edit, and whether the service keeps a dimension edit when the preset
selection is unchanged is the open question).

**A real product bug found on the way.** The test pins dimensions through the review path, and that path did **not** re-apply the
affect seeds after a direct dimension edit - the same defect D-064 fixed for preset re-derivation, one door over. `EditGenesisDraftCoreAsync`
now re-applies the affect seeds on any edit, and keeps an affect dimension the operator set explicitly. That fix is in the service,
not the test.

**Test corrections (test-only):** the nymphomaniac profile is now pinned at libido 86 (the top of the preset's 70-90 range and the
mid-to-high cast the measured sessions actually played, 86.1 / 81.0), impulse 20 and self-regard 75, both inside `wife.uninhibited`'s
own bands; and the stale premise *"tension is the seed rule's fixed 25"* is rewritten to the derived values.

**Not yet done:** the accumulation-based gate the operator proposed (D-066) - which is what would make these windows robust to a
seed change instead of calibrated against one.
**Formula (final):** `arousal = clamp(5 + 0.33*libido + 0.30*receptivity - 0.10*attachment, 5, 90)`;
`tension = clamp(10 + 0.30*conscience + 0.30*attachment + 0.20*boundaryFirmness, 5, 95)`;
`thrill = clamp(5 + 0.35*exhibitionism + 0.25*receptivity - 0.20*conscience, 5, 95)`.
Not started: none of D-064's five parts.

---

## D-064 Tasks 0-1 and the drift rate (2026-11-26, after the second handoff)

**Task 0 closed — the drift now reaches the state, and the cause was the fact's ARGUMENT SIDE.**

The extraction writes `forbidden-touch{a: <other man>, b: <wife>}`; both proximity rules keyed on `{a: self}`, so for the wife they
never matched and only the `-10/hour` decay ran. That is exactly the measured `25.00 -> 24.75` in `be1a52d0`. Fixed by mirroring
every clause to the partner side on `drift.affect.arousal-proximity`, `drift.affect.tension-proximity`, and - found by the same
test - on `drift.affect.arousal`'s own decay predicate, which was decaying her on every beat where she had just been touched.

`DriftReachesStateTests`: **5 / 5**, including the partner-side case that is the night's real shape.

**Two of my own errors were on the way**, both now corrected: I had scaled the four DECAY rules by the same x5 as the act effects
(`tension -50/hour` unconditional would have drained anyone in a night), and my first test planted a fact 290 minutes old, outside
the rule's own 240-minute window - the rule was right and the fixture was wrong.

**Task 1 done — arousal is in the appetite, at the mapping level.** `affect.arousal` (+1, +6 per event) added to the `tension-spike`
semantic mapping; `wife.keep-distance`'s derived appetite is now `((1-impulse) + (1-selfRegard) + tension + arousal) / 4`, with the
willingness gate unchanged. `AgendaPropensityDerivationTests` + `AgendaPropensityTests`: **16 / 16**, with three deliberate test
updates recorded: the mapped-dimension list and the theory's dimensions gained `affect.arousal`; the sample pin moved `0.6017 ->
0.5700`; and `willing > 0.9` relaxed to `> 0.8` because a four-term mean lowers the ceiling by construction.

**The rates, set by measurement.** With drift finally firing, the old `+75/hour` gain meant ~+19 arousal per beat and saturated any
cast in two beats. The final configuration, found by measuring the oracle at each step:

| lever | was | now | why |
|---|---|---|---|
| `drift.affect.arousal-proximity` / `tension-proximity` | +75/hour | **+10/hour** | +75 saturated in two beats; +10 is the first rate where the middle cast is reachable |
| act affect effects (448, 192 storylets) | x5 | **x3** | x5 was my own choice; at x3 the act gain stops dominating the drift |
| decay rules | x5 (my error) | authored rates | a decay is per hour already; scaling it drained everyone |

**The oracle passes**: `CrossoverGateProfileTests` - nymphomaniac crosses at beat 1 (<=4), middle at 6-12, devoted never, both away
controls never. **42 / 42** across the drift, derivation, oracle, pack, catalogue, consequence-wiring and calibration tests.

**Still open**: Task 2 (a devoted cast must be *reachable* - she is currently capped near 0.39 and never crosses; the handoff wants
18-26, and the operator considers 18-26 itself high), Task 3's six-cast version of the oracle, parts 3-5, and D-063's
`wife.test-him` + `concealed`.
---

## D-064 Task 2 and Task 3 (2026-11-26)

**Task 2 — resistance is reachable, transiently.** The gate compared the raw line against a fixed band, so a devoted wife
(boundary 90, conscience 95) sat at resistance exactly 0 and her ceiling was `appetite x 0.65` - she could not cross however the
night went. The line is now read through her CURRENT state:

```
degrade      = 0.35 * arousal + 0.25 * intoxication
effective B  = max(0, boundaryFirmness - degrade) / 100
effective C  = max(0, conscience      - degrade) / 100
resistance   = (effective B + effective C) / 2
```

Applied in the three places that must agree: `AgendaStoryletConverter.WillingnessAwareCrossingPropensity`, both keep-distance
storylets, and the derivation test's rebuild. Transient by construction - it is affine in arousal and intoxication, so the next
night starts at the seeded 90/95 with no erosion carried over.

**The equilibrium was the other half of the bug.** The proximity gain was `+10/hour` and the decay `-10/hour`, so a refusing wife
who *was* generating proximity facts (every `advance-refused` is one) accumulated **nothing**. Decay is now `-4/hour` against a
`+8/hour` gain, so a night accumulates while a quiet one still cools.

**Task 3 — the oracle is ordering and bounds, not windows.** The three exact windows were measured against an affect model in which
drift never reached the state, so they encoded a frozen night. Replaced by the operator's intent:

| cast | bound | measured |
|---|---|---|
| nymphomaniac (pinned libido 86) | 1-4 | **1** |
| middle (libido 45, conscience 60, boundary 55) | 5-10 | **5** |
| devoted (libido 12, conscience 95, boundary 90) | 18-30, never "never" | **21** |
| both away controls | never | never |
| ordering | nympho <= middle <= devoted | holds |

The old 6-12 window is still printed in the traces as intent; it is no longer an assertion, and the comment says why.

**Everything green together: 207 / 207** across drift, derivation, the oracle, pack validity, the catalogue, consequence wiring,
theme calibration, orchestration and genesis.

**Open**: the devoted cast crosses at 21, which the operator considers high - the lever is her appetite growth (tension accrual)
rather than the gate; parts 3-5 (decay to a resting point, selection reading state, words not numbers); D-063's `wife.test-him` and
`concealed`; and the real two-cast night the handoff requires before D-064 can be called done.
---

## D-064 part 3 — decay toward a resting point (2026-11-26)

The two flat decays are now a PULL TOWARD A STAT-DERIVED RESTING POINT, and the resting point is the genesis formula itself, so
a character only ever deviates from her own baseline:

```
arousal per hour: -0.15 * (arousal - (5 + 0.33*libido + 0.30*receptivity - 0.10*attachment))
tension per hour: -0.15 * (tension - (10 + 0.30*conscience + 0.30*attachment + 0.20*boundaryFirmness))
```

`applies` is now `true` for both - a resting pull is not conditional. The rate is a fraction of the distance per hour, so it
cannot erase a beat's gain: it can only oppose the part that moved away from baseline.

**Gain and pull were tuned against the oracle, and one change was reverted:**

| lever | value | why |
|---|---|---|
| proximity gain | +7/hour | +8 made the middle tip at 4 |
| resting pull | 0.15/hour | 0.5 held her tension at rest and the devoted cast never crossed |
| wear scale | **reverted to 0.5 / cap 0.45** | raising it to 0.6 changed nothing measurable, and `RefusalWearAndNeglectTests` pins it |

**The oracle, final:** nymphomaniac **1** (bound 1-4), middle **5** (5-10), devoted **25** (18-30), both away controls never,
ordering holds. `CrossoverGateProfileTests` + `DriftReachesStateTests` + `AgendaPropensity*` + `RefusalWearAndNeglectTests`:
**43 / 43**.

### Known-red elsewhere, all encoding the model this changed

The broad Content + Orchestration + Social + Genesis run has failures that each assert the OLD mechanics and need a deliberate
update, not a code change:

| test | why it fails now |
|---|---|
| `DriftApplierTests.ArousalDrift_Fires_WhenNothingHasSustainedItForAnHour` | the arousal rule no longer has an "unsustained for an hour" predicate; it is an unconditional resting pull |
| `DriftApplierTests.ArousalDrift_DoesNotFire_WhenARecentIntimacyStepSustainsIt` | same - the gate is now proportional, not conditional |
| `DriftApplierTests.ArousalDrift_DoesNotFire_BelowItsRestingFloor` | below the floor the pull now pushes UP toward the resting point |
| `KeepDistanceTemptationTests.LowBoundariesAndHighDesire_...` | the bands it asserts were measured against the three-term appetite |
| `EscalationMovesStateTests.DeeperRung_MovesArousalMoreThanAShallowOne` | act effects are at x2 of the original, so its magnitudes moved |
| `ArcBasinCompletionTests.Feelings_AttachmentHasNoWriterOutsideGenesis` | the resting points READ attachment (not write), which the test's provenance scan may now flag |
| `CrossoverErosionTests.*` | these measure exposure drift vs decay - the drift rules are exactly what changed |
| `AwakeningCompleteTests.LevelProofA_...` | nine permanent numbers vs the new effect scale |

**None of these were touched this round** - they need the same treatment as the four I did update (assert what the new model
means, with the reason in the comment), and doing it blind while the mechanics were still moving would have been churn.
---

## The red list is cleared (2026-11-26)

Every test that encoded a replaced mechanic has been rewritten to what the new model means, with the reason in the comment:

| test | what it asserts now |
|---|---|
| `DriftApplierTests.ArousalDrift_AboveTheRestingPoint_PullsDownProportionally` | 80 -> 72.88 at `-0.15 * (80 - 32.5)` per hour |
| `DriftApplierTests.ArousalDrift_BelowTheRestingPoint_PushesUp_ItNeverPinsAtZero` | 10 -> 13.38: below rest the pull ADDS |
| `DriftApplierTests.ArousalDrift_IsProportional_SoItCannotEraseOneBeatsGain` | the farther the state, the harder the pull |
| `KeepDistanceTemptationTests` | the four-term appetite ceiling (0.83125), and "keeping her distance" as `> 0 and < 0.2` rather than an exact zero |
| `EscalationMovesStateTests.DeeperRung_...` | the rescaled act effects: shallow +2, deep +16 |
| `ArcBasinCompletionTests.Feelings_AttachmentHasNoWriterOutsideGenesis` | a rule that WRITES attachment (the resting points only READ it) |
| `CrossoverErosionTests.LoyalWife_...` | she crosses LATE (>= beat 10, final < 0.75), instead of never |
| `CrossoverErosionTests.ExposureDrift_...` | exposure leaves more tension than no exposure, instead of "tension must fall" |
| `AwakeningCompleteTests` | its fixtures now carry the dimensions the resting points read (three agents) |

**Content + Orchestration + Social + Genesis: 898 / 0.**

**Open next**: part 4 (selection reads the state), part 5 (words instead of numbers), the D-063 remainder
(`wife.test-him`, `concealed`), and the two-cast real night.
---

## D-064 parts 4 and 5 (2026-11-26)

**Part 4 — selection reads the state.** Three acts that carried a flat `interest: 8` now scale with it:

| act | interest |
|---|---|
| `wife.seek-attention` | `clamp(2 + 12*(need.attention/100) + 4*(arousal/100), 0, 18)` |
| `wife.get-air` | `clamp(2 + 12*(tension/100) + 4*(boundaryFirmness/100), 0, 18)` |
| `om.pursue` | `clamp(2 + 12*(other.libido/100) + 4*(dyad.attraction/100), 0, 18)` |

A cold cast scores BELOW the old flat 8 (so `world.gather` still draws the cast together - the first attempt at 20 outranked it and
`Pack_GatherOutranksTheAgendaBeats` caught it), a hot one above. `StateDrivenInterestTests` **4 / 4** proves both ends and the
gather ordering.

**Part 5 — words, not numbers.** The prompt carried **no affect at all**, so parts 1-4 could move arousal and the prose could not
reflect it. `AffectMood` renders one line per principal from arousal/tension/thrill bands ("She is already aroused and it is not
hiding - she is wet and knows it."), and the scene prompt carries it as a `HER STATE RIGHT NOW` section, wired through the
orchestrator and the retry path. `AffectMoodTests` **7 / 7**, including "no digit ever appears".

**Engine-path evidence:** a 2-beat run produced **5 prompts** carrying the section, e.g.
`HER STATE RIGHT NOW / She is already aroused and it is not hiding - she is wet and knows it. She is easy in herself - nothing is
wound tight. She is aware of the risk and it is part of the appeal.`

**Remaining**: D-063's `wife.test-him` and `concealed`, and the two-cast real night (the handoff's acceptance for D-064).
`PromptSuiteCameraClauseTests.EveryCatalogPromptNamesAFramingAndAnAngle` is a PRE-EXISTING unrelated failure, recorded since the
brief's first pass.
---

## D-063 remainder (2026-11-26)

**Q3 closed — the secret choice commits state.** A `decided` whose mode is `secret` now writes a pair-level **`secret-meeting`**
fact at commit (`SecretMeeting.Fold`, wired beside the advance corroboration), so discovery risk is computable from the state
instead of waiting for a beat to stage the hiding.

**A deviation, recorded rather than hidden:** the handoff named `concealed`, and that fact hides ONE character from the room -
its own description says he is not sighted while it is in force. Writing it for the wife would make her invisible to her own
husband for the rest of the night, which is the opposite of the risk. `secret-meeting{a, b, place?}` is the pair state the
question was actually about. `SecretMeetingTests` **7 / 7**: a secret choice commits the meeting, the other five modes commit
nothing, and an existing meeting is never duplicated.

**`claim.test-him` — the last act.** She puts the advance to her husband and his reaction is the beat: one line from her, one
concrete reaction from him, and a `husband-stance` fact with `stance: watches` on the landing branch and `refuses` on the other,
`knownToWife`. Its propensity comes from HIS state (compersion, attentiveness, arousal), which is the first act in the pack whose
check reads the other principal's dimensions. Named `claim.*` rather than `wife.*` deliberately: the derived families carry a
semantic-event mapping and a generated propensity, and this act's question is her probe, not an agenda event.

**Counts, deliberate:** pack 674 entries; observability 146 fact types / 91 load-bearing; falls-flat outcomes 267, branches 61.

**Content + Orchestration + Social + Journal + Genesis: 1012 / 1013** - the one failure being the pre-existing, unrelated
`PromptSuiteCameraClauseTests`.

**One tuning note:** `om.pursue`'s state-driven interest is capped at 8, below the approach beat's 9. At 18 it outranked
`om.opportunity`, and `ApproachSalienceTests` caught it - the flow needs opportunity first.
---

## D-064 acceptance — two casts, two real nights (2026-11-26)

Seed 51, 22 beats each, same scenario, only the presets changed.

**Cast A** (`wife.uninhibited` + `sexself.exhibitionist` + `husband.oblivious`):

```
step 0   her arousal 63.84  tension 30.06   | his arousal 12.00
step 8   her arousal 69.44  tension 38.12   | his arousal 14.87
step 12  her arousal 75.96  tension 46.23   | his arousal 23.11
step 17  her arousal 94.63  tension 58.37   | his arousal 34.90
step 22  her arousal 96.17  tension 82.06   | his arousal 40.33
```

**Cast B** (`wife.devoted` + `sexself.low-libido` + `husband.caring`), her libido 10.6:

```
step 0   her arousal 12.00  tension 81.35
step 8   her arousal 24.02  tension 100.00
step 16  her arousal 33.48  tension  99.63
step 22  her arousal 36.81  tension  99.83
```

**The acceptance reads:**
1. starts above 50 for the uninhibited cast - **63.84** ✔
2. rises through the night and reaches 75+ - **96.17 by beat 22** ✔
3. a low-libido devoted cast starts low and only rises with effort - **12.00 -> 36.81** ✔
4. two casts produce visibly different nights - arousal 96 vs 37, and the husband's line 12 -> 40 against a flat low ✔

**The prose differs too.** Cast A at beat 10: *"Becky crossed the entry hall alone, her heels ticking on the tile, and pulled the
garden door open and stepped out into the cold... she stopped two steps onto the path and let it."* Cast B at beat 10 draws the
husband's own beat instead - *"Ken came down the back hall past the coat hooks... he stepped through into the warmth of it."* Same
seed, same scenario, different marriage.

**One new observation, for the next pass:** cast B's TENSION pins at 100 from beat 8 and stays there for fourteen beats. Her
resting tension is high (conscience 95) and the proximity gain outruns the pull, so the dimension sits on its ceiling. That is a cap
behaviour, not a crash - but a number that cannot move for two thirds of a night is the same class of defect as the inert start.
Worth a ceiling-aware rest or a thinner gain for high-tension states.