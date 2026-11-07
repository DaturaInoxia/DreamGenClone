# TIME, TEMPO AND GRANULARITY

**Status:** approved design, not yet implemented.
**Supersedes:** the clock-advance behaviour of `TempoBounds` as built in S2.

## 1. The problem this fixes

Three separate concepts were collapsed into one field. `TempoBounds` carried both a **word target** and a **dwell in minutes**, and `WorldAdvancer` advanced the story clock by drawing a value inside that band on every step. The consequences, all observed in live play:

- Six beats consumed a sixteen-hour night (`ClockEnd` reached 957 of a 960-minute span). Every storylet uses `tempo.steady`, whose band was 15-360 minutes.
- The intensity envelope, keyed to absolute minutes 480-780, was never reached, so the story ended at intensity rung 2 with nothing having happened.
- A scenario spanning months could not be expressed at all, because dwell is per-beat and scenario-independent.
- The operator had no control over how much prose a moment received.

A tempo is not a stopwatch. In narrative terms tempo is **speed**: how a passage relates to story time. The clock is a separate quantity, and how finely a moment is played is a third.

## 2. The three dials

| dial | answers | set by | touches the clock |
| --- | --- | --- | --- |
| **Tempo** | how the prose is written | the storylet, per beat | no |
| **Story time** | how much time passes | the storylet's duration + the beat's gap | yes |
| **Granularity** | how finely the current scene is cut | the operator, before any turn | indirectly (divides the scene) |

## 3. Tempo

`TempoBounds` loses `MinMinutes`, `MaxMinutes` and `JitterPercent` and keeps only its `WordRange`. It gains a **mode**:

- `scene` - plays the moment out in full; story time roughly equals reading time.
- `summary` - compresses a longer stretch into a passage; story time exceeds text.
- `ellipsis` - skips the stretch; the beat opens after the gap.
- `pause` - the clock does not move (reflection, description, a held look).

The mode is what tells the renderer how to treat time in its prose. `tempo.linger`, `tempo.steady` and `tempo.push` become modes with word targets and no minutes:

| entry | mode | word target |
| --- | --- | --- |
| `tempo.linger` | `scene` | 120-250 |
| `tempo.steady` | `scene` | 200-400 |
| `tempo.pause` | `pause` | 120-250 |
| `tempo.summary` | `summary` | 150-350 |

Word targets are content and can be tuned; the mode is what the engine acts on.

## 4. Story time

**A scene has an absolute duration.** `Storylet` gains `Duration` (a minute range): a card game 40-60, a question across a kitchen 5-10, an arrival 10-20. Absolute because a confrontation takes twenty minutes whether the story spans one night or three months - scenes are the substance in both, and a longer story is not made of longer scenes.

**A beat may declare a gap before it.** The gap is story time that passed between beats, expressed coarsely: none, a few minutes, an hour, overnight, a few days, weeks. It is where *"the next morning"* and *"three days later"* live, and it is the mechanism by which a three-month story spans three months.

```
advance = gap + scene duration
```

Both are journalled on the step (`ClockStart`, `ClockEnd` already exist), so the clock stays derivable and replayable.

**The timeframe is the box.** `TimeframeProfile.spanMinutes` bounds the session: a night is 960, a season is ~130000. Reaching the end closes the story. Nothing else keys to absolute minutes.

**The intensity envelope becomes a fraction of the span.** Today `intensityEnvelope` is `[{0-120 rung 2}, {120-480 rung 4}, {480-780 rung 5}, {780-960 rung 2}]`. Those minute boundaries only mean anything for a 960-minute scenario. They become fractions - 0-12.5%, 12.5-50%, 50-81%, 81-100% - so rung 5 at the peak lands correctly for a night and for a season alike.

**Display stays coarse.** The workspace shows `Day 1, 21:58` for a night and `Day 12, morning` for a long story. Precision is internal.

## 5. Granularity

**A per-turn operator control, available before any beat, for any beat.** It applies to a card game, an argument or an intimate scene alike - not only to intimate beats.

It decides **how many beats the current scene occupies**:

| | turns | words | story time |
| --- | --- | --- | --- |
| collapsed | 1 | ~400 | 30 min |
| played out | 10 | ~3000 | 30 min total |

Granularity changes turns and prose, never story time. The scene's `Duration` is divided across its beats.

**Where sub-steps come from:**

- Where the scene has an **escalation ladder**, one ladder code (`1a`...`8g`) is one fine beat. This is what the ladder is for; today it is barely used.
- Where it has none, the director **narrows the beat's contract**: a smaller must-include, a lower word target, a tighter stop condition. The scene is sliced, not repeated.

**Persistence:** the setting is stored on the session, changeable in the workspace before each turn, and journalled with the step so a replay shows what granularity produced it. It must be an explicit operator action, for the same reason A-29 exists: the engine does not decide what the operator wants to see.

### 5.1 The operator control (UI)

The control belongs on the Drama workspace, immediately above **Play step** and **Auto-play** - the only place a turn can start, so it is visible exactly when it can be used and impossible to miss.

- **Shape:** a three-way segmented control, not a free-number field: `Collapse · Normal · Play out`. Three levels are enough to express the intent, and a segmented control cannot be left in an invalid state (the arrangement field, by contrast, was free text with no default and blocked every session with `DRAMA-CFG-002`).
- **Meaning, shown in a one-line hint under it:**
  - `Collapse` - the next scene resolves in one beat, however much happens in it.
  - `Normal` - the scene plays at the storylet's own stepping.
  - `Play out` - the scene is cut into its smallest steps, one turning point per beat.
- **Scope:** applies to the **next beat only**, then reverts to `Normal`. Granularity is a momentary intent ("slow down here"), not a permanent mode, and a sticky setting would silently make every later beat expensive.
- **Disabled while a step is running**, like Play itself, so the setting cannot change mid-flight.
- **Journalled:** the step records the granularity it ran at, and the transcript entry shows it as a small marker (`Closure`, `Normal`, `Played out`) so the operator can see what produced the prose.
- **Session default:** `Normal`, set at creation alongside the intensity ceiling, so a session that never touches the control behaves as it does today.

The setting is server-side on the session record, not browser state: it must survive a reload, and a replay must be able to reconstruct which granularity produced a step.

## 6. What does not change

The beat contract, the verifier, the repair loop, extraction and reconciliation, the journal, the projection, and the guarantee that the engine decides load-bearing outcomes. This separates concerns inside the existing pipeline; it is not a new engine.

## 7. Open question

How a **non-ladder** scene obtains its sub-steps. Two options: the storylet declares them, or the director slices the contract automatically.

**Recommendation:** automatic slicing. It needs no content authoring, works for every beat, and degrades to one beat when granularity is coarse. The risk is that an automatic slice produces a thin beat ("describe only the deal of the cards") where a content-authored sub-beat would be richer. If that shows up in play, storylets can opt in to declaring sub-beats later without changing the model.

## 8. Implementation order

Each step keeps the build and the Drama suite green.

1. `TempoBounds`: remove the minutes, add the mode; update the three tempo entries and their descriptors.
2. `Storylet.Duration`: add the field, author durations in the agenda, world, ladder and closing converters.
3. `Gap` on the beat plan: the director declares it, the orchestrator journals it.
4. `WorldAdvancer`: advance by `gap + duration` instead of drawing from tempo; delete the jitter draw.
5. `TimeframeProfile.intensityEnvelope`: minutes become fractions; update the render/clock display.
6. Granularity: session setting, workspace control, director slicing, ladder mapping.
7. Tests: an extreme-span test (a 960-minute night and a multi-month span both play 100 beats without exhausting or under-running the clock), and a granularity test (one scene as 1 beat and as N beats lands the same `ClockEnd`).

## 9. Acceptance

- A one-night scenario and a three-month scenario both play 100 beats and end at their own span.
- No beat's advance is drawn from a fixed per-turn band.
- `TempoBounds` contains no minutes.
- The operator can change granularity before any turn and see the difference in turn count, not in elapsed time.
- The full Drama suite is green, including a test that a collapsed and an expanded scene advance the clock identically.
