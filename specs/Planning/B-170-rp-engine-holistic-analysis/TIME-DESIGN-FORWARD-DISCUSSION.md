# Time design — forward discussion

**Status: FORWARD DESIGN DISCUSSION — the desired direction, not the current time system. D-627 (D16/D17/D18) consumes
this document; mechanics remain open. No code/content/pack/DB/app/session change.**

The operator's direction (2027-01-01): the time design should be the one that **researched what other role-play systems
do** (SillyTavern / Silly Tavern and the wider field), and that research is the **going-forward design discussion**. The
existing [TIME-SYSTEM-DESIGN.md](TIME-SYSTEM-DESIGN.md) describes the **current time system**; it is **not** the target
to keep as the D-627 time design. Its prior-art comparison is the research the operator wants carried forward, and this
document extracts that comparison into a forward design discussion. The current system docs remain as-is reference for
what exists; they are not the desired future design.

## 1. The prior-art comparison

Researched 2026-12-21 after the design was challenged with “what does SillyTavern do?”. External claims are research
evidence from the cited sources; they are not current engine truth.

| system / family | time unit | who decides duration | pattern |
|---|---|---|---|
| [SillyTavern / Marinara](https://docs.sillytavern.app/usage/core-concepts/macros/) | message | nobody — the prose | no story clock; paces content, not time |
| ST RPG extension | action | fixed minutes per action | a visible clock, cheaply |
| [Generative Agents](https://arxiv.org/abs/2304.03442) | simulated minute | a generated plan, split into hour chunks then minute chunks | the clock is the substrate |
| [Versu](https://www.cs.uky.edu/~sgware/reading/papers/evans2014versu.pdf) | simulation tick | the practice being played carries the duration | a “beat” is a practice, not a card |
| [Crusader Kings II](https://ck2.paradoxwikis.com/Event_modding) | game day | mean-time-to-happen (a distribution) | duration as an event rate, never a scene's length |
| Inform 7 | turn | one minute per turn; work durations configurable | the simplest consistent clock |
| [StoryNexus / Fallen London](https://www.failbettergames.com/news/upcoming) | real hours | timers | content delivery separated from fiction time |
| narratology ([Genette](https://refubium.fu-berlin.de/bitstream/handle/fub188/48701/503-DemskeBloom-2025.pdf?sequence=1)) | a relation, not a number | the discourse's speed vs story time | the principled “how long did that take” |

Caveats: the Versu paper could not be read directly (the PDF host refused); that row rests on secondary descriptions.
The SillyTavern and Marinara claims are from their own documentation.

## 2. Desired direction

1. **Story time is a first-class continuous clock.** It is not a message count, a fixed minute-per-action, or a
   one-minute turn. The engine's clock claim must be true: facts are clock-stamped, drift is per elapsed hour, and
   completion reads the clock, so the time is real rather than decorative.
2. **Where a clock exists, it is the substrate or an event rate.** Schedules and scenario events run against the clock;
   CK2-style mean-time-to-happen distributions govern **when an event fires**, never how long a scene took. Event-rate
   distributions belong to event scheduling, not beat/scene elapsed.
3. **The four-speed law is narrative duration.** Scene (story time ≈ discourse time), Summary (compressed), Ellipsis
   (story passes, discourse skips) and Pause (discourse continues, story stops) are Genette's categories and the
   principled version of “how long did that take”. They map to tempo modes: scene / summary / ellipsis / pause.
4. **Two clocks are normal, but separate.** StoryNexus/Fallen London separates a real-time content-delivery timer from
   fictional time. The forward design owns the fiction-time ledger; real-time content timers are a delivery concern and
   must not be conflated with story time.
5. **SillyTavern's no-clock design is not the target.** It has no time bugs because it has no story time — and no time
   consequences. D-627 needs the clock: drift, night shape, schedule windows, quiet/cut, and morning consequences depend
   on it.
6. **Different systems choose different duration policies.** The comparison shows the range: message/action/turn pacing,
   generated plans, practice durations, event rates, timers. The forward design must choose its policy explicitly; it
   must not inherit one by accident from the engine's current draw or from message counting.

## 3. What this means for D-627

- **D16 (scenario-configurable timelines):** a story clock with scene/summary/ellipsis/pause, configurable start/end,
  period/chapter units and recurrence; the Party is a one-day prototype, other scenarios may span days/weeks/months/
  years. The prior art supports the story-clock substrate; D16 still has to define the calendar/period/recurrence layer.
- **D19 (weather/environment):** season/time-of-year and weather transitions are served by this story clock/calendar;
  weather affects venue/attendance opportunities, not the clock model itself. B-062 is legacy reference only.
- **D17 (venues, activities, actor/crowd attendance):** schedule windows and scenario events use story time; event
  rates govern event timing, not actor venue choices or scene duration. D17's principal/named-background/crowd free
  choice, clumping and per-session variation remain D-627 additions; prior art does not settle them.
- **D18 (cut scenes/time shifts/rest states):** the cut is the Ellipsis pattern plus the D-627 roster/rest-state change
  (leave/bed/out, stayers at breakfast, husband pretend-sleep). The prior art supports the time shape, not the roster
  semantics.
- **D14 correction:** the overnight is quiet because people leave/go to bed; the night-to-morning transition is a cut,
  not a message skip or a special couple flow. The prior art supports the story-time/ellipsis model.
- **D13:** background counts are a presence/attendance concern; the time model does not turn them into individual
  story agents.

## 4. Relationship to the current system and implementation research

- **The current [TIME-SYSTEM-DESIGN.md](TIME-SYSTEM-DESIGN.md) is as-is, not the target.** It remains useful for what
  exists and for the prior-art comparison (which this document carries forward). Its clock mechanics are not to be
  kept as the D-627 forward design by default.
- **B-173** is the implementation research for a continuous clock/duration step/clock-native timeline end and
  schedules/events; **TIME-TEMPO-GRANULARITY** is the later design of record for tempo/story-time (scene Duration +
  Gap)/granularity. They are implementation foundations, not the desired-direction comparison. See
  [master design §1.1–1.2](WORLD-SCENARIO-BEATS-ACTIVITIES-TIMETABLE-DESIGN.md).
- **Not a second story director.** The time research does not author scenes, moves or relationships; it defines how
  time passes and how the schedule/events/actors attach to it.
- **No code is implied.** This is a design discussion; B-173/TIME-TEMPO amendments, D16's period model, D17's attendance
  and D18's rest/cut states are still open.

## 5. Questions to settle next

1. Which story-time model/calendar and period units (week/month/year) does the forward design adopt, and how are
   period/chapter boundaries and recurrence represented?
2. Who chooses duration, and by what rule? How do scene Duration + Gap (TIME-TEMPO) and event rates coexist?
3. How do schedules, events and venue windows attach to the story clock, and how are event rates bounded/configured?
4. What exactly does a cut/ellipsis do to the roster, locations and rest states, and what is rendered vs engine-only?
5. How does auto-play/horizon scale and stop across day/week/month/year scenarios?
6. How are the two clocks kept separate: story-time ledger vs real-time content delivery?
7. What vocabulary crosswalk maps B-173's step/moment/beat to the Drama step/page/beat, and what is the authority order?

---

Sources: the prior-art comparison in [TIME-SYSTEM-DESIGN.md](TIME-SYSTEM-DESIGN.md) §“Prior art — how other systems
handle story time”; D-627 master design §1.1–1.2; B-173 and TIME-TEMPO as implementation research.
