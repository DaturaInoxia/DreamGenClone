# ARC CONTENT SORT — act / exposure / bracket / frame / connective

**Generated 2026-12-03 from the pack on disk** (425 storylets: 120 acts, 305 classified here). This is the
mechanical first step of the arc redesign (`ARC-MODEL-V2.md`): every storylet placed in a layer, so the gaps
and the duplicates become visible. Heuristics are stated below and can be contested per row.

**Rules.** `act` = writes an `intimacy-step` in the `act.*` family. `ACT-VIOLATION` = writes an act code but is
not an act (a plot beat minting or borrowing one). `exposure act` = the `display.*` family (the second library).
`bracket` = moves/relocates, or its name is an approach-resolve verb. `frame` = writes or reads a relational
state fact. `connective` = none of the above.

## 1. The families by layer

| family | rows | dominant layer | layers found |
|---|---|---|---|
| `act` | 120 | act | act 120 |
| `theme` | 29 | connective | connective 29 |
| `world` | 21 | connective | connective 16, bracket 5 |
| `frame` | 19 | frame | frame 13, connective 5, bracket 1 |
| `display` | 18 | exposure act | exposure act 18 |
| `humiliate` | 16 | frame | frame 15, bracket 1 |
| `group` | 14 | ACT-VIOLATION | ACT-VIOLATION 10, bracket 3, connective 1 |
| `om` | 13 | bracket | bracket 7, connective 6 |
| `publicfacade` | 13 | frame | frame 10, bracket 3 |
| `campground` | 12 | connective | connective 12 |
| `closing` | 11 | bracket | bracket 11 |
| `facilitate` | 11 | connective | connective 9, bracket 2 |
| `collect` | 10 | connective | connective 7, ACT-VIOLATION 2, bracket 1 |
| `compete` | 10 | connective | connective 10 |
| `affair` | 9 | connective | connective 7, frame 1, ACT-VIOLATION 1 |
| `awaken` | 9 | bracket | bracket 5, connective 4 |
| `husband` | 9 | bracket | bracket 5, connective 4 |
| `rival` | 9 | connective | connective 9 |
| `wife` | 9 | connective | connective 7, bracket 2 |
| `brief` | 8 | bracket | bracket 8 |
| `discovery` | 8 | frame | frame 7, connective 1 |
| `stag` | 7 | bracket | bracket 5, connective 2 |
| `conceal` | 6 | bracket | bracket 3, frame 3 |
| `bg` | 5 | connective | connective 5 |
| `facade` | 5 | frame | frame 5 |
| `after` | 4 | connective | connective 4 |
| `ambient` | 4 | connective | connective 4 |
| `fling` | 4 | bracket | bracket 2, ACT-VIOLATION 1, frame 1 |
| `watch` | 4 | frame | frame 3, bracket 1 |
| `reawaken` | 3 | connective | connective 3 |
| `cover` | 2 | frame | frame 2 |
| `finish` | 2 | connective | connective 2 |
| `claim` | 1 | connective | connective 1 |

## 2. Every storylet that is not its family's dominant layer

These are the interesting rows: a bracket hiding in a frame family, a frame in a connective family, an act
where no act belongs.

| storylet | family | layer | evidence |
|---|---|---|---|
| `affair.familiarity` | affair | frame | writes noticed; reads noticed |
| `affair.meets-again` | affair | ACT-VIOLATION | writes act 2b |
| `awaken.directs-him.commanding` | awaken | connective | — |
| `awaken.directs-him` | awaken | connective | — |
| `awaken.directs-him.tender` | awaken | connective | — |
| `awaken.seeks-a-stranger` | awaken | connective | — |
| `collect.favourite` | collect | ACT-VIOLATION | writes act collect-favourite |
| `collect.near-meet` | collect | bracket | — |
| `collect.sees-one-then-the-other` | collect | ACT-VIOLATION | writes act collect-one |
| `conceal.watcher.take` | conceal | frame | writes concealed; reads concealed |
| `conceal.watcher.take.predatory` | conceal | frame | writes concealed; reads concealed |
| `conceal.watcher.take.reluctant` | conceal | frame | writes concealed; reads concealed |
| `discovery.the-question` | discovery | connective | reads encouragement-known,evidence-found,noticed |
| `facilitate.arrange-to-watch` | facilitate | bracket | reads accepted |
| `facilitate.ask-for-it` | facilitate | bracket | writes encouragement-known; reads encouragement-known |
| `fling.first-time` | fling | ACT-VIOLATION | writes act 2b |
| `fling.not-telling` | fling | frame | writes lying-to-husband; reads lying-to-husband |
| `frame.noise.louder` | frame | connective | — |
| `frame.noise.quieter` | frame | connective | — |
| `frame.window.ends.lock` | frame | connective | — |
| `frame.window.opens.last-guest` | frame | connective | — |
| `frame.window.shrinks.approach` | frame | bracket | — |
| `frame.window.shrinks.phone` | frame | connective | — |
| `group.after` | group | connective | — |
| `group.gathers-them.hesitant` | group | bracket | moves |
| `group.gathers-them.hungry` | group | bracket | moves |
| `group.gathers-them` | group | bracket | moves |
| `humiliate.admit-it` | humiliate | bracket | writes encouragement-known; reads encouragement-known |
| `husband.drink` | husband | connective | — |
| `husband.encourage` | husband | connective | — |
| `husband.games` | husband | connective | — |
| `husband.socialize` | husband | connective | — |
| `om.back-off` | om | connective | reads noticed |
| `om.befriend` | om | connective | — |
| `om.flirt` | om | connective | — |
| `om.leading-question` | om | connective | — |
| `om.proposition` | om | connective | — |
| `om.socialize` | om | connective | reads noticed |
| `publicfacade.composed-return` | publicfacade | bracket | reads discovered,evidence-found,hides-knows,knows-she-does-not,noticed |
| `publicfacade.composed-return.practised` | publicfacade | bracket | reads discovered,evidence-found,hides-knows,knows-she-does-not,noticed |
| `publicfacade.composed-return.shaken` | publicfacade | bracket | reads discovered,evidence-found,hides-knows,knows-she-does-not,noticed |
| `stag.after` | stag | connective | reads accepted,encouragement-known |
| `stag.watches` | stag | connective | reads accepted,encouragement-known |
| `watch.join` | watch | bracket | writes concealed,noticed; reads concealed |
| `wife.keep-distance` | wife | bracket | moves |
| `wife.keep-distance.witnessed` | wife | bracket | moves |
| `world.commit.a-private-room` | world | bracket | moves |
| `world.gather-back` | world | bracket | — |
| `world.gather` | world | bracket | moves |
| `world.join-the-party` | world | bracket | — |
| `world.someone-leaves-the-room` | world | bracket | — |

## 3. Act violations (a plot beat minting or borrowing an act)

- `affair.meets-again` writes `intimacy-step` code(s) **2b**
- `collect.favourite` writes `intimacy-step` code(s) **collect-favourite**
- `collect.sees-one-then-the-other` writes `intimacy-step` code(s) **collect-one**
- `fling.first-time` writes `intimacy-step` code(s) **2b**
- `group.between-them` writes `intimacy-step` code(s) **group-between-a, group-between-b**
- `group.directs-them.dominant` writes `intimacy-step` code(s) **group-direct-a, group-direct-b**
- `group.directs-them` writes `intimacy-step` code(s) **group-direct-a, group-direct-b**
- `group.directs-them.yielding` writes `intimacy-step` code(s) **group-direct-a, group-direct-b**
- `group.husband-joins` writes `intimacy-step` code(s) **group-join-other, group-join-husband**
- `group.husband-waits` writes `intimacy-step` code(s) **group-wait-a, group-wait-b**
- `group.takes-two.bold` writes `intimacy-step` code(s) **group-2a, group-2b**
- `group.takes-two` writes `intimacy-step` code(s) **group-2a, group-2b**
- `group.takes-two.swept` writes `intimacy-step` code(s) **group-2a, group-2b**
- `group.watches-them` writes `intimacy-step` code(s) **group-watch**

## 4. Duplicate signals (the same state written by more than one family)

| state written | families | storylets |
|---|---|---|
| `cover, cover-change` | cover, frame | `cover.pair.slip`, `cover.pair.take`, `frame.cover.fail.giddy`, `frame.cover.fail`, `frame.cover.fail.mortified`, `frame.cover.take` |
| `displayed` | display, facade | `display.bend.daring`, `display.bend`, `display.bend.unaware`, `display.down-blouse`, `display.flash.ass`, `display.flash.pussy` … |
| `encouragement-known, facilitated` | facilitate, humiliate | `facilitate.ask-for-it`, `humiliate.admit-it` |
| `evidence-found` | discovery, frame | `discovery.evidence-appears.certain`, `discovery.evidence-appears`, `discovery.evidence-appears.unbelieving`, `frame.camera.found.glad`, `frame.camera.found.humiliated`, `frame.camera.found` |
| `lying-to-husband` | brief, fling | `brief.lie-where`, `fling.not-telling` |
| `noticed` | affair, discovery | `affair.familiarity`, `discovery.someone-notices`, `discovery.someone-notices.suspicious`, `discovery.someone-notices.wounded` |

## 5. Frame usage (which families use which frame)

| frame fact | families that use it |
|---|---|
| `displayed` | act, display, facade |
| `noticed` | affair, discovery, watch |
| `encouragement-known` | facilitate, humiliate, stag |
| `lying-to-husband` | brief, fling |
| `concealed` | conceal, watch |
| `cover` | cover, frame |
| `evidence-found` | discovery, frame |
| `near-discovery` | discovery, frame |
| `watched` | display, publicfacade |
| `excluded` | group, humiliate |
| `mark-hidden` | brief |
| `returned-composed` | brief |
| `slipped-away` | brief |
| `recorded` | frame |
| `humiliation` | humiliate |
| `accepted` | stag |
| `discovered` | watch |
| `hides-knows` | watch |

## 6. Gaps this sort exposes

- **No multi-partner act anywhere in the act library.** `group.*` is the only place two men are staged, and
  it does it by minting `group-*` codes that `ActRungs.CodeOf` cannot read. There is no act for a threesome.
- **No aftercare / reclamation anywhere.** No family writes a reconnection fact; `after.*` is aftermath
  narration, not a resolved couple.
- **No shared frame vocabulary.** Each family writes its own relational fact and every frame is re-implemented per
  family: `watched` is written by `display` and `publicfacade`; `concealed` by `conceal` and `watch`; `cover` by `cover`
  and `frame`; `lying-to-husband` by `brief` and `fling`; `noticed` by `affair` and `discovery`. There is no frame row
  two arcs can both use.
- **No denial, chastity, cleanup, or size-comparison frame** — the research vocabulary of cuckold, absent.
- **The cheating arc's composure beat is a bracket with no act inside its segment** (see D-162).
- **The bracket families only exist for a few arcs**: brief, affair, fling, stag, awaken, facilitate. There is no
  approach/resolve bracket for cuckold's tell/compare/reclaim, or for collection.

## 7. What is missing per layer

| layer | present | missing |
|---|---|---|
| act library | 120 two-person acts | multi-partner acts; no exposure acts in the same library |
| exposure | 18 `display.*` | treated as theme beats, no `show`/`conceal` frame split |
| frames | watch, listen, wait, serve, tell, compare, conceal, show (scattered) | shared frame rows; denial, chastity, reclaim, size-comparison |
| brackets | slip-away/return/lie/hide-mark, meet-again, first-time, ask/answer, admit | cuckold brackets (tell/compare/thank are frames, not brackets); collection; aftercare |
| connective | ~150 rows | nothing structural — it is the rest of the night |

## 8. Debatable rows (the heuristic's weak spots)

- `om.back-off`, `om.socialize`, `bg.notice`, `affair.familiarity` read `noticed` but write no frame — they are
  **callbacks**, and are classified connective here. They could be frames if "reads the state and reacts" counts.
- `wife.keep-distance*` moves but is a **connective** agenda beat, not a segment bracket; `world.gather*`,
  `world.join-the-party`, `world.someone-leaves-the-room` and `closing.*` move for staging, not to open a segment.
  All four are classified bracket by the "moves" rule and could be connective.
- `watch.join` writes `concealed`/`noticed` and moves — it is the watcher's **frame** with a movement clause.
- `group.after`, `group.gathers-them*`, `group.watches-them` are group *frames* (gather/watch), not violations; only
  the rows that mint `group-*` act codes are.
- `discovery.*` and `frame.camera.found` are **connective witness events**, not frames, by the "writes a frame" rule;
  they write `evidence-found`/`noticed`, so the heuristic calls them frames.

## 9. What the sort says

| layer | rows | share |
|---|---|---|
| connective | 148 | 35% |
| act | 120 | 28% |
| bracket | 65 | 15% |
| frame | 60 | 14% |
| exposure act | 18 | 4% |
| act violation | 14 | 3% |

The pack is **one third connective tissue, one quarter acts, and a thin, duplicated frame layer**; the brackets exist
for only a handful of arcs; and 14 rows write an act record outside the act family. That is the shape the redesign has
to change: the frames and brackets are the arc content, and they are the smallest and most scattered part of the pack.

