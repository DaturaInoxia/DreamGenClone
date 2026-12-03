# B1 — the cast-divergence dose–response baseline (The Party, 2026-12-01)

**The plan step.** `CHARACTER-DRIVEN-OUTCOMES-PLAN.md` §4 Phase B, step **B1** (*"W dose–response test — extend
`ProfileDrivenDivergenceTests`: three profiles ordered by stat distance assert monotonically growing divergence, plus a
mid-scene variant (the funnels' territory, which no test currently covers). Acceptance: red/green baseline recorded."*).

**The question.** The operator's goal (§1) is that *"the more the variation in the character, the more the story
session will be different"*. The plan's §3 records the gap: *"Divergence is carried by check branches, not selection; no
test measures that bigger stat deltas produce bigger story deltas"*. This instrument measures it: three shipped wife
profiles, one seed, one scenario, the real pack through the real `DramaStepOrchestrator`.

**What changed.** Tests only — no production code, no content, no pack. `ProfileDrivenDivergenceTests` gained the two B1
tests below; its two existing tests were repaired for the D-134 projection (see *Reproduce*).

| Field | Value |
|---|---|
| Pack | `drama-core@1.9.1`, hash `1132ad8df9dffb3b619cb6e192b2fdc93a9c641a83d9427447cc13421fb99325`, 704 entries |
| Commit | `671450d3` (working tree at measurement time) |
| Scenario | The Party (`a3f6e87d-a6b0-4161-9888-efec7db35039`) |
| Seed | `20261118` (the same seed the class's acceptance test uses) |
| LLM calls | none — scripted render/extraction/verifier clients; the engine's own selection, checks, commit and state are real |
| Profiles | shipped `CharacterPreset` midpoints, pinned through the genesis review path (`GEN-007` keeps a pin inside the selected preset's own ranges, so the reachable character space is the shipped presets) |
| Measure | `ProfileDrivenDivergenceTests` (drama group) |

## The two instruments

1. **`DoseResponse_ThreeProfiles_MoreStatDistanceChangesMoreOfTheNight`** — the **opening beats**: 6 ordinary beats after
   the prologue. Base = asexual wife (`wife.reserved` + `sexself.low-libido`), middle = curious wife (`wife.curious` +
   `sexself.balanced`), far = nymphomaniac (`wife.uninhibited` + `sexself.high-libido`). These are the two acceptance
   profiles of the class's existing test plus one shipped profile between them.
2. **`DoseResponse_MidScene_MoreStatDistanceChangesMoreOfTheScene`** — the **mid-scene beats**: a 24-beat ordinary run,
   and only the beats where EVERY profile is inside an open encounter past its opening beat (`SceneNumber > 0`,
   `BeatNumber >= 3`) are compared. This is the state the scene funnels act on (the escalation reservation every third
   scene beat, the ladder's next code, the theme act reservation, thread pricing, the D-142 act budget). Base =
   conflicted wife (`wife.conflicted` + `sexself.balanced`), middle = curious, far = nymphomaniac. The base is the
   conflicted wife, not the asexual one, because the asexual wife's encounters last one or two beats (measured: a
   same-beat mid-scene window against her has ONE comparable beat at a 12- and at a 20-beat horizon) — there is no
   mid-scene to compare.

### The measures

- **Stat distance** — L1 between the two runs' ACCEPTED genesis starting dimension vectors, over every dimension the wife
  starts with (including the affect seeds genesis re-derives from the pinned dimensions). Measured, not assumed from the
  preset's authored ranges.
- **Changed beats** — of the compared beat window, how many beat EVENTS differ, where an event is
  `(storyletId, check class, outcomeId)`. The draw and the propensity are not part of the event: a different propensity
  that lands the same branch is the same beat.
- **End-state distance** — L1 between the two runs' head states, over every principal and every dimension. This is the
  graded outcome measure: the changed-beat count saturates as soon as two runs play different beats (every later beat
  then differs), so it can only say *whether* the night differed, never *how much*; the end state can.

## Result — opening beats

| rung | stat distance | changed beats | end-state distance |
|---|---|---|---|
| asexual (`wife.reserved` + `sexself.low-libido`), base | 0 | 0 / 6 | 0 |
| curious (`wife.curious` + `sexself.balanced`) | 509.5 | **5 / 6** | **616.90** |
| nymphomaniac (`wife.uninhibited` + `sexself.high-libido`) | 1099.5 | **5 / 6** | **1188.46** |

Beat sequence (base | middle | far):

```
1: world.join-the-party            | world.join-the-party                 | world.join-the-party
2: wife.seek-attention:falls-flat  | wife.seek-attention:lands            | wife.keep-distance.witnessed:lands
3: wife.couple-time:lands          | facilitate.stay-the-night            | om.more-time:lands
4: om.brag:falls-flat              | facilitate.give-the-room             | act.neck
5: om.flirt:lands                  | act.kiss                             | facilitate.give-the-room
6: om.proposition:falls-flat       | act.neck                             | facilitate.retire-early
```

**Verdict: changed beats MONOTONE and SATURATED (5 then 5 of 6); end-state distance strictly growing (616.90 →
1188.46).**

## Result — mid-scene beats

Window: beats **14, 15, 16, 17** (four beats at a 24-beat horizon). At beat 14 the base is at its second encounter's
third beat (`s2b3`) while the middle and far profiles are at the tenth and eleventh beat of their first encounter
(`s1b10`, `s1b11`); those four nightly positions are the ones where all three are past an encounter's opening at once.

| rung | stat distance | changed beats | end-state distance |
|---|---|---|---|
| conflicted (`wife.conflicted` + `sexself.balanced`), base | 0 | 0 / 4 | 0 |
| curious (`wife.curious` + `sexself.balanced`) | 297.5 | **4 / 4** | **458.6** |
| nymphomaniac (`wife.uninhibited` + `sexself.high-libido`) | 847.5 | **4 / 4** | **993.42** |

Window content (base | middle | far):

```
14: act.grind.clothed@s2b3  | cover.pair.take@s1b10   | ladder.4a@s1b11
15: act.grind.naked@s2b4    | finish.him@s1b11        | ladder.4b@s1b12
16: cover.pair.take@s2b5    | om.flirt:lands@s1b12    | ladder.4c@s1b13
17: cover.pair.slip@s2b6    | om.proposition:lands@s1b13 | cover.pair.take@s1b14
```

**Verdict: changed beats MONOTONE and SATURATED (4 then 4 of 4); end-state distance strictly growing (458.6 →
993.42).**

## Reading (reported, not decided)

1. **The operator's claim holds in the graded outcome.** On both windows the nights end further apart as the character
   moves further from the base: end-state distance grows from 0 to roughly 2× the middle rung in both tests (616.9 →
   1172.5 opening; 492.3 → 995.7 mid-scene), tracking the stat-distance steps (509.5 → 1099.5; 297.5 → 847.5).
2. **The changed-beat count is a ceiling, not a dose.** It goes 0 → 5/6 → 5/6 because two runs that diverge at beat 2
   differ on every later beat; there is no room left in the measure for "more different". The B1 tests therefore assert
   the non-decreasing form on the count and the STRICT form on the end-state distance. A future session that wants to
   rank two already-diverged nights must use the graded measure (or a richer one), not the count.
3. **The mid-scene beats are not flatter than the opening ones on this seed.** The funnel hypothesis the step was
   written to test — that the scene funnels could erase the character difference once an encounter is open — is NOT
   visible here: every compared mid-scene beat differs across all three profiles (4/4), and the end-state gap is
   slightly larger mid-scene (2.02×) than over the whole opening (1.91×). That is a green baseline for Phase F: no
   funnel has yet shown it flattens profile-driven divergence.
4. **The mid-scene window is thin (4 of 24 beats), and why.** The window is defined by "inside an open encounter past
   its opening in all three runs at the same night beat"; the profiles open their encounters at different beats (the
   base's first encounter is at beat 10, the middle's and far's around beats 4–6) and close them at different beats. The
   thinness is itself the character difference, not a defect of the instrument — but it limits what one seed can say,
   and the base had to be raised from the asexual wife to the conflicted one (whose encounters last long enough) to
   have a usable window at all.

## What this does not prove

- **One seed, deterministic.** These are single-run measurements on `20261118`, with scripted prose. They say nothing
  about other seeds and nothing about prose variety (the prose short-circuits the question entirely).
- **Not a matched in-scene depth.** The mid-scene window compares the same NIGHT beat, not the same beat number within
  an encounter (the base is at its encounter's 3rd–6th beat where the others are at their 10th–14th). It asks "do the
  mid-scene beats differ", not "does the same dramatic position differ".
- **The changed-beat count cannot rank divergent nights** (see Reading 2). Only the end-state distance is graded.
- **No funnel was varied.** This is a baseline, not a Phase F experiment: nothing was softened or removed, so it cannot
  show whether a specific funnel is load-bearing.

## Reproduce

```
dotnet build DreamGenClone.Tests\DreamGenClone.Tests.csproj --no-restore
dotnet test DreamGenClone.Tests\DreamGenClone.Tests.csproj --no-build --no-restore \
  --filter "FullyQualifiedName~ProfileDrivenDivergenceTests" --logger "console;verbosity=detailed"
```

The class was green 4/4 at the B1 baseline (the two existing acceptance tests + the two B1 instruments); the detailed
logger prints the two measurement tables above. (B2 and B3 later added their own instruments to the same class; the
four tests named here are unchanged.) The running log from the baseline pass: `logs/b1-final-class.log`.

**D-134 note.** The class's runs now go through the session-creation location projection the app runs
(`DramaPartyAssets.Link` + `DramaPartyAssets.ProjectedSetupJsonAsync` + `resolvedSetupJson`), because the pack's
`ScenarioSetup.locations[]` is drama-only only since operator ruling B. Before this pass both existing tests failed with
`DRAMA-CFG-002: Prologue: field 'locations': the prologue opens at 'hallway' … and the setup declares no such location`
— the shape D-134 records for ~35 content tests. This file is now on the projected pattern; the rest of the migration
is unchanged and still open.
