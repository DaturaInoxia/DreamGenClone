# S4 acceptance — the watcher's arc, the suspicion/discovery split, the covert presence, the recording, and paths (vi)/(vii)

**D-565 supersession (2026-12-25):** the historical camera proof in §(e) below was the old flow, where
`frame.camera.plant` wrote `recorded` immediately and `frame.camera.found` could follow with no intervening act. That
flow was wrong and is replaced: **D-565** makes the plant an armed device with no recording, the engine's commit-time
camera pass writes footage only after an actual intimate act at the device's place, and the view is a separate beat that
requires the holder at the camera and real footage. See [CAMERA-BEATS-DESIGN.md](CAMERA-BEATS-DESIGN.md). The old
recording acceptance evidence remains as history, not as the current design.

**Pack:** `drama-core@1.5.1`, 510 entries, hash `e4fc7e338f2e58cc88d54daaa3f791a89e47cb5172bb227c1fb600680a028268`.
**Previous pack:** `drama-core@1.5.0`, 509 entries, hash `9aa5d5a586dddd97cacd8b41b23926a352845d5e82867aa0647001080d934942` (the
S4 sessions below ran on it; the 1.5.1 sessions supersede their evidence).
**Stage:** S4 of the scene-framing plan (`SCENE-FRAMING-DESIGN` §F.4), decisions `S4-1`…`S4-16` and `S4b-1`…`S4b-8` in
`IMPLEMENTATION-DECISIONS-2026-11-19.md`.
**What this file is:** the five rendered proofs of S4, each with the session id, the artifact path, the facts and the
prompts. **All five are now produced in play.** A passing unit test is never offered as a substitute for a render here.

All sessions are real `drama-create` runs against a database copy reseeded from the 1.5.1 pack. The S4b runs report
`Drama content seed complete: inserted=13 upgraded=40 skippedOperatorEdited=0 unchanged=457 pack=drama-core@1.5.1
hash=e4fc7e338f2e58cc88d54daaa3f791a89e47cb5172bb227c1fb600680a028268` (the dev copy was at 1.4.1, so 12 inserts + 4
upgrades are S4's entries; S4b contributes the 13th insert and 36 of the 40 upgrades).

---

## The sessions

| id | dir | beats | what it is |
|---|---|---|---|
| `5a974d0f-a051-4b12-81d2-8c85430d699a` | `artifacts/validation/s4b-follow/` | 11 | **the (b)+(d) run**: seed 33, The Party, wife `wife.uninhibited` + `sexself.high-libido`; husband draft pins `disposition.jealousy=80`, `affect.tension=60`, `disposition.discretion=45`; storylet pins `4=ladder.1a 5=world.gather 6=conceal.watcher.take 7=ladder.1b 8=conceal.watcher.follow 9=world.gather 10=ladder.1c 11=watch.confront`, **without** `--ignore-prose-moves` (the prose move from the living room to the hall is what puts `1b` in a public place) |
| `9e9a9936-c2b2-4e32-9ec3-8708ac5b94b3` | `artifacts/validation/s4b-k3/` | 9 | **the (a)+(c)+(e) re-confirmation on 1.5.1**, and the suppressed-relocation proof in play: seed 33, same wife profile, `--ignore-prose-moves`, pins `4=ladder.1a 5=conceal.watcher.take 6=ladder.1b 7=frame.near.miss 8=frame.camera.plant 9=frame.camera.found` |
| `26f8e705-b7e5-44ab-ba59-6acb08c595eb` | `artifacts/validation/s4b-k2/` | 8 | a corroborating 1.5.1 run of (a)/(c)/(e) with `frame.near.miss` one beat earlier; its beat 6 watch-response (`pretend`) is a second, in-place witness of a ladder rung |
| `ec2dae45-bfec-4006-b97e-6e257a40a713` | `artifacts/validation/s4b-cover2/` | 7 | the cover-change visibility proof on 1.5.1: seed 33, same wife profile, `--ignore-prose-moves`, pins `4=ladder.1a 5=cover.pair.take 6=conceal.watcher.take 7=frame.camera.plant` |
| `80be7803-aae8-4189-b49d-149ca7985b3e` | `artifacts/validation/s4-watch-k/` | 14 | the historical 1.5.0 S4 acceptance run (pins 5 `frame.near.miss`, 6 `frame.camera.plant`, 7 `frame.camera.found`, 8 `conceal.watcher.take`, `--ignore-prose-moves`) |
| `48894ba3-9799-481e-a772-f75186a559ad` | `harness/s4-K2/` | 14 | the historical 1.5.0 attempt that exposed the gap: `9=ladder.1b` relocated the pair and left the watcher behind |
| `102cd701-4341-4def-83e4-6fbc21b1ab81` | `artifacts/validation/s4-natural-33/` | 32 | the historical 1.5.0 negative control (unpinned) |

**The pins are storylet pins, not state pins.** `--pin-storylet N=<id>` asks the orchestrator to play one storylet at
one step; it is refused by name (`DRAMA-SEL-001`) if that storylet is not eligible, and it never writes state. Every
fact quoted below was committed by the beat that names it (`concealed` by `conceal.watcher.take`, `watch-response` by
the commit that witnessed the step, `recorded` by `frame.camera.plant`, `finish`/`discovered` by `watch.confront`).
The three `--husband-dimension` values are review-screen draft edits — the readings `WatcherPass` consults, never the
choice — exactly the S4 recipe (`affect.tension=60` is a seed value; `disposition.discretion=45` is inside the
`husband.resentful` preset's [40, 60] band).

---

## The follow mechanism (S4b-1/S4b-2) — why (b) is reachable after a move

`conceal.watcher.follow` (new in 1.5.1), payload from `content/drama/Storylet/conceal.watcher.follow.md`:

* **preconditions:** `present(husband) and present(wife) and present(other)` + `hidden(husband)` +
  `not together(husband, wife)` + `together(wife, other)` + `exists(fact('intimacy-step', {a: wife, b: other}))`.
  `hidden(agent)` is a new CEL predicate reading the in-force `ConcealmentState`; `exists(fact('concealed', …))` cannot
  be used because the fact store is append-only and the query stays true after a later `cover: 'none'` release.
* **effects:** `move_to('husband', 'wife')` (the engine's declared movement: the plan records him as arrived, the
  committer journals the move, the contract stages the walk) and `add(agent(husband).affect.tension, 3)`. It writes no
  second `concealed` fact: the existing one is not location-scoped, so he arrives hidden.
* **presence:** only the husband renders (`renders: true`); wife and other are bound `renders: false`. There is
  therefore no pair-side prompt on his beat whose contract could carry him, and the one shared scene prompt is his
  own (the S4-9 `PresentAgents(…, stagedAgentIds)` rule). The pair's PRESENT stays clean because he is neither visible
  nor staged on their beats. In the run: beat 8's watcher position prompt reads `Location: garden` /
  `Present: Becky (wife), Dean (other)`, while the pair's own step-10 prompt is `Present: Dean (other)` (Becky) and
  `Present: Becky (wife)` (Dean).

## The relocation condition (S4b-3/S4b-4/S4b-5)

The ladder declares `relocation: "private-if-needed"` from 1b. `ScenePlacement` suppresses it when the place the beat
starts in has `privacy >= LocationMap.PrivateEnoughPrivacy` (`67m`, the engine's private band edge). Suppressed means:
the scene is the initiator's place, the selector gathers the other bound role to her (`ScenePlacement.Movements` adds a
`ToRole` movement; no top-level `move_to` effect is stacked with the relocation), and the contract gets the plain
arrival clause instead of the relocation walk (`ContractRequest.RelocationApplied`). `"private"` itself remains
unconditional and still walks a pair out of a private place if content ever needs that.

**In play, both sides of the condition are in one run.** Beat 6 (`conceal.watcher.take`) staged the trio in the living
room and its prose moved the pair to the hallway; beat 7 (`ladder.1b`) therefore resolved from a privacy-10 place and
**relocated both to the garden** (`- garden; arrived: a9e0782a…, 4a3e7417…`). Beat 10 (`ladder.1c`) started in the
garden (privacy 90), **stayed there** (`- garden; arrived: (none)`), which is precisely what makes the scene
witnessable. A second run shows the same condition from the private side with no relocation: `s4b-k3` beat 6
(`ladder.1b`) is `- Guest Room (guest-room)` with no arrival.

---

## (a) Covert presence in one room — PROVEN

`s4b-k3`, beat 5 is `conceal.watcher.take` (staged: Ken, Becky, Dean). Its facts
(`artifacts/validation/s4b-k3/run-0/transcript.md`) are:

> `concealed(agent=Ken, cover=dark) (Private); seen(loc=guest-room, observer=Becky, target=Dean) (Private); seen(loc=guest-room, observer=Dean, target=Becky) (Private); seen(loc=guest-room, observer=Ken, target=Becky) (Private); seen(loc=guest-room, observer=Ken, target=Dean) (Private)`

Read the sightings: **Ken sees Becky and Dean; neither of them sees Ken.** The next beat is the pair's own ladder
rung (`ladder.1b`, staged: Becky, Dean) and its scene prompt (`DramaLlmCalls` for `…:step:6:1`, the `## PRESENT`
section) is:

> `- Becky (wife)`
>
> `- Dean (other)`

and nothing else. The pair's position prompts at the same step are `Present: Dean (other)` (Becky) and
`Present: Becky (wife)` (Dean); Becky's belief block reads `- You do not know where Ken is.` and Dean's reads
`- You believe Ken is at Guest Room; you have not seen them for 2 beats (confidence 70%).` The watcher is in the room
and in neither pair-side prompt. The analyser prints `concealment facts: 1`.

**Why this is not a whole-prompt grep:** the pair legitimately know Ken's name (he is the husband), so a raw `Ken`
search hits their beliefs and history; the acceptance is the **section** grep (`PRESENT`, `PLACE`), which is where the
S1b leak lived.

### The cover-change is room-visible — PROVEN (the near-miss hook)

`ec2dae45…`, beat 5 is `cover.pair.take` (with all three co-located, the husband still visible, `--ignore-prose-moves`).
It commits the pair's cover **and** the room-visible change:

> `cover(a=Becky, b=Dean, kind=table) (Private); cover-change(a=Becky, b=Dean, how=taken, scene=1, to=table) (Public)`

Beat 6 then conceals the husband (`concealed(agent=Ken, cover=dark) (Private)`). Beat 7 (`frame.camera.plant`) renders
him, and his own prompt's `## PERCEIVED HISTORY` contains the Public event and **not** the Private cover fact:

> `Becky and Dean: Never extracted. The pair's cover changed in the room: taken, slipped, failed or recovered. The room can see them go under it or come out; nobody sees what happens under it. … — "taken / 1 / table" (step 5 @ 71)`

and the same prompt's `## LOCATION AND PRESENT AGENTS` reads `Location: guest-room` / `Present: no one else.` — the
pair are under the cover and he cannot see them under it. **He sees the cover taken; the cover is not transparent.**
The `cover` fact stays Private, `ConcealmentState.Perceives` is unchanged, and the pair's presence set is clean in
both directions.

## (b) The watcher's choice — PROVEN

`5a974d0f…`, beats 6–10. Beat 6 is `conceal.watcher.take` and commits
`concealed(agent=Ken, cover=dark) (Private)`; beat 7 is the pinned `ladder.1b`, which relocates the pair to the garden
and leaves him behind; beat 8 is `conceal.watcher.follow`, which commits `moved(a=Ken, loc=garden) (Public)` and whose
watcher prompt reads:

> `Location: garden` … `Present: Becky (wife), Dean (other)`

The prose of beat 8 is the classic "he follows them upstairs" (here, out to the garden):

> "He came down, and at the bottom he did not turn back toward the kitchen but crossed to the side door that gave onto
> the garden, and he opened it and stepped out onto the top flagstone… Through the opening the deck lay flat and dark, and
> the water gave back the sky, and Becky stood at the edge of the bamboo with Dean at her shoulder, the two of them close
> and unmoving in the smell of the wisteria, and Ken settled back into the dark behind the leaves and did not make a
> sound."

Beat 10 is `ladder.1c`; its facts (transcript, one beat line) are:

> `intimacy-step(a=Becky, b=Dean, code=1c, scene=1) (Private); … intimacy-step(a=Dean, b=Becky, code=2a, scene=1) (Public); … watch-response(a=Ken, b=Becky, drive=jealousy, reading=80, response=confront) (Backstory)`

So the engine recorded the watcher's response to a **committed intimacy-step**, with the reading that decided it
(`jealousy=80`) and the response (`confront`). The pair-side prompt for that same step (`…:step:10:1`, the `## PRESENT`
section) is:

> `- Becky (wife)`
>
> `- Dean (other)`

and Becky's position prompt reads `Present: Dean (other)` with the belief `- You believe Ken is at Living and Dining
Room; you have not seen them for 6 beats (confidence 10%).` — he is concealed in the garden and the pair do not know it.
His body moved by exactly the verdict's watch effect (`add(agent(watcher).affect.arousal, 2)`,
`add(agent(watcher).affect.tension, 5)`) net of the −2/hour drift over the 17-minute beat: snapshot step 9 → 10 gives
`affect.arousal 20.70 → 22.13` (= +2 − 0.57) and `affect.tension 70.70 → 75.13` (= +5 − 0.57).

The analyser's line (the Director's own reading of the same fact) is:

> `--- watcher's arc (S4: the recorded response and what decided it) ---`
> `  beat 10   watch-response a=Ken, b=Becky, drive=jealousy, reading=80, response=confront`
> `  beat 11   beat watch.confront carried out`

**A second, unpinned-in-place witness** in `s4b-k3`: beat 6 (`ladder.1b`, suppressed relocation, the pair stay in the
guest room) records `watch-response(a=Ken, b=Becky, drive=voyeurism, reading=4.37, response=pretend) (Backstory)` — the
same machinery firing without any relocation at all, which is what "the uncovered stretch is witnessable" means.

## (c) Path (vii): nearly caught, concealed, and the scene CONTINUES — PROVEN

`s4b-k3`, beat 7 is `frame.near.miss`, with the pair in their scene and the concealed husband in the same room. The
facts it commits (`artifacts/validation/s4b-k3/run-0/transcript.md`, beat 7):

> `near-discovery(a=Ken, b=Becky, how=heard, scene=1) (Private); opportunity-change(a=Becky, b=Dean, scene=1, to=brief, why=near-miss) (Private)`

and the frame consequences, read from the two beats' own `- frame:` lines:

> beat 7: `scene 1, … opportunity long, urgency now, interruption high, … must-not 0, recording none`
> beat 8: `scene 1, … opportunity brief, urgency now, interruption high, … must-not 1, recording none`

So the window narrowed (`long` → `brief`), the interruption reading stayed `high`, the enforceable clause count rose
(`must-not 0` → `must-not 1`), **no `scene-close` was committed at beat 7 or 8**, and the pair's scene 1 is still the
scene of beat 8. The rule that makes this possible is S4-14: a `near-discovery` closes only when it records
`how: 'saw'`; `heard` is a scare. (The scene does close later, at beat 9, on `interruption` — but that is the
camera-found beat's own prose staging a discovery, not the near miss.)

## (d) Path (vi): finish and discovery on the same beat — PROVEN

`5a974d0f…`, beat 11 is the pinned `watch.confront`, eligible on the recorded `confront`. It commits, on one beat line
(`artifacts/validation/s4b-follow/run-0/transcript.md`):

> `concealed(agent=Ken, cover=none) (Private); finish(a=Becky, act=grinding, b=Dean, place=On Thighs, scene=1, willingness=will) (Public); discovered(a=Ken, b=Becky) (Public); … scene-close(a=Becky, b=Dean, reason=interruption, scene=1) (Private); climax-event(a=Becky, b=Dean, finishes=1) (Public)`

The boundary stamping is the one the design claims: the finish carries the open scene (`scene=1`) and the close is
`reason=interruption` on the same step, with the analyser printing
`close beat 11   a=Becky, b=Dean, reason=interruption, scene=1`. The prose is the finish and the discovery in one
moment:

> "…she was a breath from the crest of it when her eyes came open over his shoulder and there, past the open stalks of
> the bamboo at eye level, stood Ken in the light from the house, still, watching her. … and he saw all of it, the arch
> and the shudder and the way her face came apart."

**Honest note:** the beat also carries a second `discovered` from the prose extraction (the transcript lists both). The
planned fact is the beat's own; the extracted duplicate is the prose landing the same event, and it is the S3 seam's
known behaviour, not an S4b regression.

## (e) The recording: a standing proposition, created by a beat, with a consequence — PROVEN

`s4b-k3`, beat 8 is `frame.camera.plant`; it commits the standing fact:

> `recorded(a=Becky, b=Dean, holder=Ken, how=camera) (Backstory)`

Beat 9 is `frame.camera.found`; it surfaces the consequence:

> `evidence-found(a=Ken, b=Becky) (Private)`

and the recording axis appears in the very next beat's `- frame:` line (beat 9):

> `… concealment exposed, noise quiet, cover none, audibility muffled, … must-not 1, recording present (camera)`

That is the fourth axis doing what the design claims it must: the other three axes say `exposed` / `cover none` /
`quiet` — nobody is looking, there is no cover, and nothing can be heard — and the room still holds a standing
proposition that sees when nobody is in the room. It is the Director's reading, not the pair's: the axis is not rendered
into the pair's SCENE FRAME section (S4-11). The prose the found beat produced shows the lever rather than the
discovery:

> "It was recording. The whole time."

**(a)/(c)/(e) were re-run on 1.5.1 because S4b touched concealment.** The new `cover-change` Public channel and the
follow beat change what a room perceives; the re-run above is the confirmation that the S4 behaviour still holds on
the new pack.

---

## The analyser

`tools/analyse-drama-session.ps1` has the `--- watcher's arc ---`, `--- suspicion and discovery ---` and
`--- recordings ---` sections and the `recording` column in the per-beat frame table. On the negative control
(`102cd701…`, historical 1.5.0) they print their empty states; on `5a974d0f…` they print the recorded response above,
the finish/discovery on beat 11 and `recorded` on the camera run.

## Summary table

| proof | status | session | artifact |
|---|---|---|---|
| (a) covert presence in one room | **proven** (1.5.1) | `9e9a9936…` beats 5 / 6 | `artifacts/validation/s4b-k3/run-0/transcript.md`, `DramaLlmCalls` step 6 |
| (b) the watcher's choice | **proven** (1.5.1) | `5a974d0f…` beats 6–10 (and `9e9a9936…` beat 6 in place) | `artifacts/validation/s4b-follow/run-0/transcript.md`, `DramaLlmCalls` steps 8 / 10 |
| (c) path (vii) continues | **proven** (1.5.1) | `9e9a9936…` beats 7–8 | `artifacts/validation/s4b-k3/run-0/transcript.md` |
| (d) path (vi) finish + discovery on one beat | **proven** (1.5.1) | `5a974d0f…` beat 11 | `artifacts/validation/s4b-follow/run-0/transcript.md` |
| (e) recording created and surfaced | **proven** (1.5.1) | `9e9a9936…` beats 8–9 | `artifacts/validation/s4b-k3/run-0/transcript.md` |

## Pack regeneration and faithfulness

The 1.5.1 pack was regenerated from the legacy database with the built harness (`convert`), after removing
`content/drama/working/session.db` to force a fresh copy. Payload diff against 1.5.0 (509 → 510): **+1**
(`conceal.watcher.follow`), **36 modified** (31 ladder rungs' `relocation` value, the four cover beats' `cover-change`
channel, and `FactType cover-change`'s extraction hint), **0 removed**. A second conversion from a fresh working copy is
payload-identical: 510/510 `.md` files byte-identical and the same pack hash; only `pack.json`'s `createdUtc` differs.
