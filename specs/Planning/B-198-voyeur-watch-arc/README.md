# B-198 — The secret-voyeur watch arc

**Status:** planned, not started.
**Authority:** this `README.md` (problem and evidence), `spec.md` (behaviour and payloads), `tasks.md` (implementation order and acceptance).
**Supersedes nothing; amends** `B-170` S1b-7/S1b-9 (`unobservable` keeps the pair observable while a concealed watcher
is present) and `SCENE-FRAMING-DESIGN.md` §A.4/path (iv).

---

## 1. The behaviour this must produce

The husband is in a **secret-voyeur mode**: his own state makes watching the thing he wants, he **follows** them when
he suspects something, he gets **into cover at the place they have gone to**, **they never know he is there**, and he
either **sees it through** or **misses out** because they went somewhere else. He does not confront, and he does not
announce what he knows.

The chain is:

```
kink (voyeurism + compersion)  →  suspicion  →  follow / stake out  →  concealed and co-located
                                                                        →  watches (watch-response)
                                                                        →  stays hidden, or is found out
                                                                        →  or the wait was wasted (miss)
```

## 2. Why it does not happen today

Measured on the live dev database (`DreamGenClone.Web/data/dreamgenclone.dev.db`, 109 sessions, 1036 planned beats):

| Observation | Count | Meaning |
|---|---|---|
| `conceal.watcher.take` drawn | 3 | the entry exists and fires rarely |
| `conceal.watcher.follow` drawn | 1 | the follow exists but is gated on already being hidden |
| `concealed` facts committed | 3 | he does get hidden |
| `concealed {cover: none}` releases | **0** | he never comes out of the dark, in any session |
| `watch-response` facts | **0** | the watcher's own arc has never fired |
| `suspected` facts | 2 (both prose-extracted) | no storylet ever forms a suspicion |
| `feigns-innocence` facts | 0 | nothing writes the pretence |
| LLM calls carrying `Your hidden vantage` | 336 | the **prompt** gate works; the **behaviour** gate does not |

The three sessions where he was concealed show the same shape every time — he hides, and the pair walk out of the room:

```
fab77aa8  take at step  7 (hallway) → concealed; same beat the pair move to the kitchen;
          he is still concealed at step 32, having wandered living-room/garden, never co-located with an intimacy-step.

247e4781  take at step  9 (hallway, all three present) → concealed;
          step 14-15: pair in the den, intimacy-step; he is in the guest-room, one door away, and never moves.

0cebe4e5  take at step 24 (living-room with Dean) → concealed;
          step 30: pair in the den, intimacy-step; he is in the guest-room, one door away, and never moves.
```

The pair's movements in those steps are `provenance: Prose` (`moved`/`arrived` facts extracted from the rendered
prose). Nothing in the plan carries him with them, and `conceal.watcher.follow` — the one beat that could — requires
`hidden(husband)` *and* an already-committed `intimacy-step`, so it is either unavailable or a beat too late.

Four breaks, each with a named cause:

1. **No entry on suspicion.** `take` needs him in the room *and* an intimacy-step already committed; `follow` needs
   him already hidden; `husband.watchful` moves him but never conceals (and has a flat interest of 5). There is no
   beat that reads "he suspects → he goes → he hides on arrival".
2. **The chase is not carried.** The pair's movement is prose; his is not. `follow` is eligible in exactly the
   observed moments but caps at interest 40 against a ladder that saturates at 80.
3. **The finish gate forbids a watcher.** All 12 `finish.*` storylets require `unobservable(wife, other)`, and a
   concealed third party at the location makes that false. A hidden watcher can watch the ladder and never see a
   finish; the pair's only escape is `cover.pair.take`, which blinds him.
4. **The suspicion and pretence states are dormant.** `suspected` declares a belief influence and no beat writes it.

## 3. What this feature adds

- **Five storylets** in `ConcealmentStoryletConverter`: `conceal.watcher.suspect`, `conceal.watcher.stakeout`,
  `conceal.watcher.follow` (re-gated), `conceal.watcher.abandon` (new), `conceal.watcher.take` (gate fixed).
- **One CEL predicate**, `unwatched(a, b)`: "as far as the pair can tell, nobody is watching" — `unobservable` except
  that a concealed third party they do not know about does not count.
- **14 content swaps**: the 12 finish gates, plus `cover.pair.take` and `frame.cover.take`, move to `unwatched`.
- **No new state**, no schema change, no migration.

## 4. Why the beats are these beats

`follow` and a "stalk" beat are the same beat; this plan has only `follow`. The distinction that survives is
**whether the beat moves him**, because the scene's place is resolved from the initiator or from the beat's declared
`move_to` (`StoryletSelector.cs:2489-2493`):

| Beat | Roles | Starts | Ends | The dramatic question |
|---|---|---|---|---|
| `stakeout` | husband | elsewhere, alone, not hidden | concealed, waiting | will they come to this room? |
| `follow` | husband + pair | elsewhere, she is with him | concealed in their room | can he get there and into cover unseen? |
| `take` | husband + pair | in the room with them | concealed, in place | can he get out of sight under their noses? |
| `abandon` | husband | concealed, they never came | released, nothing gained | the miss |

The stakeout is the only beat in the family whose success is decided by somebody else's later movement — that is
where "he can miss out" comes from, and `abandon` is what makes the miss a recorded outcome instead of silence.

## 5. Files

| Concern | File |
|---|---|
| `README.md` | this file — problem, evidence, scope |
| `spec.md` | state machine, exact CEL, contracts, decisions, edge cases |
| `tasks.md` | phases, file list, test matrix, runbook, A/B protocol |
