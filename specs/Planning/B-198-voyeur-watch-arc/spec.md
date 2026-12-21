# B-198 — Spec: the secret-voyeur watch arc

**Authority:** `README.md` (problem, evidence) and this file. `tasks.md` is the implementation order.
Everything here is stated as behaviour the engine must exhibit and content it must carry; nothing here is a UI change.

---

## 1. Definitions

**Concealed.** `hidden(x)` is true when the newest `concealed {agent: x}` fact has a `cover` other than `none`
(`ConcealmentState.IsConcealed`, `CelFunctions.Hidden`). It is **not** location-scoped: the fact follows the agent.
This is why every arrival in a new room is, in fiction, a new hiding place (the prose re-establishes cover there) even
though the fact is already true.

**Watched / unwatched.** `unobservable(a, b)` means *nobody can see them*. `unwatched(a, b)` (new) means *nobody they
know is there can see them*. The difference is exactly one class of third party: a concealed one.

**The pair** are the wife and the other man. **The watcher** is the husband.

**Payoff.** The first `intimacy-step` (or `finish`) committed while the watcher is concealed and co-located with the
pair. The engine writes `watch-response` for it (`WatcherPass.Witnesses`); no new content is needed for the payoff.

**Miss.** The watcher has been concealed for ≥ 2 beats, the pair are not with him, and he comes out with nothing.

## 2. The state machine

```
                 ┌─────────────── stakeout (solo, no pair present) ───────────────┐
                 │                                                              ▼
unhidden ────────┼──── follow (he elsewhere, she with him) ────────────────► concealed ──► payoff (WatcherPass)
                 └──── take   (he in the room with them) ─────────────────────┘   │
                                                                                   ├──► watch.join    (released, taken in)
                                                                                   ├──► watch.confront (released, discovered)
                                                                                   └──► abandon        (released, missed)
```

| Transition | Beat | Starting state |
|---|---|---|
| acquire, in place, before they come | `conceal.watcher.stakeout` | he is alone in a room, not hidden |
| acquire, by moving | `conceal.watcher.follow` | he is elsewhere, she is with the other man, not hidden |
| acquire, in place, while they are here | `conceal.watcher.take` | he is in the room with them, not hidden |
| payoff | *(none — `WatcherPass` at commit)* | concealed, co-located, an `intimacy-step` commits |
| release, taken in | `watch.join` | concealed + a `watch-response: join` |
| release, found out | `watch.confront` | concealed + a `watch-response: confront` |
| release, missed | `conceal.watcher.abandon` | concealed ≥ 2 beats, pair away, not coming |

The watcher's own *response* beat is not part of this feature: `watch.watch` / `watch.pretend` already exist and read
the `watch-response` this feature finally produces.

## 3. The new predicate: `unwatched(a, b)`

### 3.1 Definition

`unwatched(a, b)` is true iff:

1. `a` and `b` are in the same place; **and**
2. every third party present in that place who can perceive either of them is themselves concealed.

Equivalently: `unobservable(a, b)` with concealed third parties skipped — a third party who cannot see them (the pair
are under their own cover) is skipped by the first clause and needs no special case.

```csharp
// CelFunctions.cs, beside Unobservable
public static bool Unwatched(ICelState state, string a, string b)
{
    if (!Together(state, a, b)) return false;
    var location = state.LocationOf(a);
    if (location is null) return false;
    var concealment = ConcealmentState.InForce(state.AllFacts());
    foreach (var third in state.PresentAt(location))
    {
        if (string.Equals(third, a, StringComparison.Ordinal) || string.Equals(third, b, StringComparison.Ordinal))
            continue;

        // The pair's own cover still hides them: a covered pair in a crowd stays unwatched.
        if (!concealment.Perceives(third, a) && !concealment.Perceives(third, b)) continue;

        // The one new clause: a third party the pair cannot know about is not watching them as far as THEY can tell.
        if (concealment.IsConcealed(third)) continue;

        return false;
    }

    return true;
}
```

### 3.2 Why the pair's cover stays in the test

`cover.pair.take` exists so a pair in a crowd can put a table between themselves and the room; under that cover
`Perceives(third, wife)` is false and the finish is legal today. `unwatched` must preserve that, so it keeps the
`Perceives` clause and adds only the concealed-observer skip.

### 3.3 Registration

The predicate must be added in four places, or the pack will not type-check or the editor will render raw CEL:

| Place | Change |
|---|---|
| `Domain/RolePlay/Drama/Cel/CelFunctions.cs` | `Unwatched` (above) |
| `Domain/RolePlay/Drama/Cel/CelEvaluator.cs` | dispatch case `"unwatched"` beside `"unobservable"` |
| `Domain/RolePlay/Drama/Cel/CelTypeChecker.cs` | add `"unwatched"` to the two-arg Bool predicate group (the `unobservable`/`hidden` case) |
| `Web/Application/RolePlay/Drama/Editors/CelPlainLanguage.cs` | a plain-language sentence for `unwatched`, beside the `"hidden"` case |

### 3.4 What it must NOT do

- It must not change `unobservable`. `PresenceBeliefTests.Unobservable_IsTheCoverAwarePredicate_NotThePhysicalAlone`
  (line 594) pins the current answer for a concealed watcher and stays green.
- It must not change `Alone`, `Together`, `Sees`, or `Present`.
- It must not be used anywhere except the 14 gates listed in §5. In particular the temptation and exhibition families
  keep reading what they read (`wife.keep-distance.witnessed` is built on a visible third person).

## 4. The content

All five beats are authored in `Infrastructure/RolePlay/Drama/Migration/ConcealmentStoryletConverter.cs`, in the same
style as `WatcherTake()` / `WatcherFollow()`. `Prohibitions` (the watcher's four must-nots) is shared.

Shared prohibitions for every watcher beat:

```
"a discovery of the affair the beat did not decide (the watch.confront beat's own discovery is the exception)",
"a confession of the affair",
"the pair seeing or hearing the concealed watcher before the beat lets them (until then he is not on the page)",
"another character touching either of the pair",
```

### 4.1 `conceal.watcher.suspect` — NEW

*He forms a suspicion, and it is what starts the arc.*

| Field | Value |
|---|---|
| Initiator | `husband` |
| Intention | `agent(husband).affect.tension >= 0` / `agent(husband).affect.tension` |
| Roles | `husband` (renders), `wife` (**does not render** — her prompt must not carry his suspicion) |
| Tags | `agenda:watchful`, `content:watch` |
| Tempo / duration | `tempo.steady`, 5-15 min |
| Intensity band | 1-2 |
| Cooldown | steps 0 |

**Preconditions**

```
present(husband) and present(wife)
and not exists(fact('suspected', {a: husband, b: wife}))
and not exists(fact('discovered', {a: husband, b: wife}))
and not exists(fact('hides-knows', {a: husband, b: wife}))
and (exists(fact('near-discovery', {a: husband}))
     or exists(fact('overheard', {by: husband}))
     or exists(fact('both-absent', {}))
     or exists(fact('slipped-away', {a: wife}))
     or exists(fact('excuse-cover', {a: wife}))
     or exists(fact('cover-change', {a: wife})))
and (agent(husband).disposition.voyeurism >= 35
     or agent(husband).disposition.compersion >= 35
     or agent(husband).disposition.attentiveness >= 45)
```

**Check** `beat`, class `Perception`, subject `husband`, propensity `clamp(agent(husband).disposition.perceptiveness / 100, 0, 1)`

| Outcome | Effects | Contract |
|---|---|---|
| `lands` | `fact('suspected', {a: husband, b: wife, how: 'excuse'}, channel: 'Private')`, `add(agent(husband).affect.tension, 4)` | must-include: he checks the story and finds it does not add up — a question he already knows the answer to, a door he listens at, a thing where it should not be. He says nothing about it. must-not: an accusation, a confrontation, a discovery |
| `falls-flat` | `fact('advance-refused', {a: husband, b: wife, beat: 'agenda:watchful'}, channel: 'Private')`, `add(agent(husband).affect.tension, 2)` | must-include: the moment passes; he tells himself he is imagining it |

`how: 'excuse'` is the generic evidence label; the extraction may later replace the belief's basis. The fact's own
`influence` writes `believe(perceiver, fact('suspected', …), value: true, confidence: 0.7, level: 2, pretence: '')`
for `a` only (`StateCommitter.Influences` filters to the arg named by `influence.perceiver`), so a storylet-written
fact is enough — no separate `believe()` effect.

**Interest** `clamp(14 + 18 * (agent(husband).disposition.voyeurism / 100) + 12 * (agent(husband).disposition.attentiveness / 100) + 10 * (agent(husband).affect.tension / 100), 0, 48)`

### 4.2 `conceal.watcher.stakeout` — NEW (the gamble)

*He picks the room, hides, and waits; whether it pays off is not his to decide.*

| Field | Value |
|---|---|
| Initiator | `husband` |
| Intention | `agent(husband).affect.tension >= 0` / `agent(husband).affect.tension` |
| Roles | `husband` only (renders). **The pair are not bound** — this is the solo beat, so it cannot fail on `presence:wife` |
| Tags | `agenda:watchful`, `content:concealment` |
| Tempo / duration | `tempo.steady`, 20-40 min |
| Intensity band | 1-2 |
| Cooldown | steps 3 (he does not re-stakeout immediately after a miss) |

**Preconditions**

```
present(husband)
and not hidden(husband)
and not together(husband, wife)
and location(husband).privacy >= 50
and (exists(fact('suspected', {a: husband, b: wife}))
     or agent(husband).disposition.voyeurism >= 55)
and (agent(husband).disposition.voyeurism >= 45
     or agent(husband).disposition.compersion >= 45)
```

**Effects**

```
fact('concealed', {agent: husband, cover: 'dark'}, channel: 'Private')
add(agent(husband).affect.tension, 3)
```

**Contract**

- must-include: *"He picks the place before they come: the room he expects them to use, the cover he will need, the
  angle it gives him. Show him settling into it and making his peace with the wait — the door, the light, the thing he
  moves so it will not give him away. Nobody else is in the room, and he does not know whether anyone will come."*
- must-not: the pair arriving or being on the page; any discovery; any sexual contact.
- stop-condition: *"Stop once he is hidden and the room is ready, before anyone comes."*

**Interest** `clamp(18 + 22 * (agent(husband).disposition.voyeurism / 100) + 12 * (agent(husband).affect.tension / 100), 0, 52)`

### 4.3 `conceal.watcher.follow` — RE-GATED

*The normal path: he goes to where they are and gets into cover there.*

Changes from today's beat:

1. **Delete `hidden(husband)`.** The beat acquires concealment; it does not require it. This is the entry that breaks
   the circular gate (`hidden` was only obtainable from `take`, which required him to be in the room already).
2. **Delete the `intimacy-step` requirement.** He follows on suspicion, not after the act has begun.
3. **Add** `fact('concealed', {agent: husband, cover: 'dark'}, channel: 'Private')` to the effects. It is idempotent
   when he is already hidden (same cover, newest fact wins). The duplicate-fact cost is one fact per follow and is
   accepted for the single-beat design.
4. **Add a suspicion/kink gate.**

| Field | Value |
|---|---|
| Roles | `husband` (renders), `wife` (bound, **does not render**), `other` (bound, **does not render**) |
| Tags | `agenda:watchful`, `content:concealment` |
| Tempo / duration | `tempo.steady`, 5-15 min |
| Intensity band | 1-3 |
| Cooldown | steps 2 |

**Preconditions**

```
present(husband) and present(wife) and present(other)
and not together(husband, wife)
and together(wife, other)
and (exists(fact('suspected', {a: husband, b: wife}))
     or agent(husband).disposition.voyeurism >= 55
     or exists(fact('hides-knows', {a: husband, b: wife})))
```

**Effects**

```
move_to('husband', 'wife')
fact('concealed', {agent: husband, cover: 'dark'}, channel: 'Private')
add(agent(husband).affect.tension, 3)
```

**Contract** — keep the existing walk, but it must work whether or not he was already hidden:

- must-include: *"He gets to the place they have gone to without being seen on the way — the walk, the door, the
  moment he finds the angle — and he is in cover there before either of them looks up. What he sees of them from the
  new place is the last thing on the page, and he is still unseen."*
- must-not: the shared prohibitions; plus *"either of them leaving this place"* (see §6.3).
- stop-condition: *"Stop once he is in cover in the place they have gone to, still unseen."*

**Interest** `clamp(26 + 20 * (agent(husband).disposition.voyeurism / 100) + 10 * (agent(husband).affect.tension / 100), 0, 55)`

### 4.4 `conceal.watcher.abandon` — NEW (the miss)

*The wait goes wrong and comes out of the dark with nothing.*

| Field | Value |
|---|---|
| Roles | `husband` only (renders) |
| Tags | `agenda:watchful`, `content:concealment` |
| Tempo / duration | `tempo.steady`, 5-15 min |
| Intensity band | 1-2 |
| Cooldown | steps 2 |

**Preconditions**

```
present(husband)
and hidden(husband)
and not together(husband, wife)
and beats_since(fact('concealed', {agent: husband, cover: 'dark'}), none: 9999) >= 2
```

**Effects**

```
fact('advance-refused', {a: husband, b: wife, beat: 'agenda:watchful'}, channel: 'Private')
fact('concealed', {agent: husband, cover: 'none'}, channel: 'Private')
add(agent(husband).affect.tension, 5)
add(agent(husband).disposition.selfRegard, -2)
```

**Contract**

- must-include: *"The wait goes wrong: he hears them somewhere else in the house, or the room stays empty past the
  point of it being worth it. Show him listening, the moment he understands they are not coming, and him coming out of
  the dark with nothing to show for it."*
- must-not: the pair discovering him; a confrontation; any sexual contact.
- stop-condition: *"Stop once he is out of his hiding place and the night has moved on without him."*

**Interest** `clamp(30 + 14 * (agent(husband).affect.tension / 100), 0, 44)`

The high base is deliberate: the miss must be able to beat the chase on the second beat, or he would stay hidden
forever — which is the current live defect (0 releases in 109 sessions).

### 4.5 `conceal.watcher.take` — KEPT, one gate fixed

The beat stays as it is (in the room with them, hide in place, `concealed` only). One change:

- **`not exists(fact('concealed', {agent: husband, cover: 'dark'}))` → `not hidden(husband)`.**

Reason: the fact store is append-only, so the existence query stays true after a `cover: 'none'` release. With
`abandon` shipping, the first miss would permanently disqualify `take` for the rest of the session. `hidden()` is
the in-force answer (the same reason the S4b follow used it).

## 5. The content swaps (`unobservable` → `unwatched`)

| Where | Today | Becomes |
|---|---|---|
| 12 × `finish.*` | `unobservable(wife, other)` | `unwatched(wife, other)` |
| `cover.pair.take` | `(not unobservable(wife, other) or location(wife).privacy <= 45)` | `(not unwatched(wife, other) or location(wife).privacy <= 45)` |
| `frame.cover.take` | same shape | same swap |

Nothing else changes: the scene-scoped `boundary-asserted` / `advance-refused` terms stay.

**Why `cover.pair.take` also swaps.** Its purpose is "they get out of sight because someone is around". A concealed
watcher they do not know about is not someone they are hiding from — and if the beat kept reading `unobservable`, the
pair would take cover the moment he hid, which kills the watch he just acquired.

## 6. Decisions

### D1 — A new `unwatched` predicate, not a change to `unobservable`

- **Chosen:** add `unwatched`; leave `unobservable` untouched.
- **Rejected:** changing `unobservable` in place. It would change a documented S1b semantic and its pinned test
  (`PresenceBeliefTests:594`), and it would silently change every future reader of `unobservable` rather than the 14
  gates that need the new answer.
- **Rejected:** a boolean flag on `ConcealmentState` ("ignore concealed observers"). It moves policy into state and
  leaves content with no way to ask the old question.

### D2 — `follow` acquires concealment; there is no separate "stalk" beat

- **Chosen:** one `follow` with `move_to` + `concealed`, gated on suspicion.
- **Rejected:** `follow` (requires `hidden`) + a new `stalk` (acquires). They are the same beat under two names; the
  `hidden` requirement is not just circular, it models concealment as portable between rooms, which the fiction does
  not support (every `VoyeurDescription` is a hiding place *in that room*).
- **Rejected:** two variants of `follow` for "was hidden" / "was not", to avoid re-writing the `concealed` fact. One
  duplicate Private fact per follow is cheaper than a second beat and a second contract.

### D3 — `stakeout` binds only the husband

- **Chosen:** solo beat. It is the only way "he hides before they arrive" can exist (with the pair bound it fails
  `presence:wife`/`presence:other` — the measured failure on 487 eligibility checks).
- **Rejected:** making the pair optional roles. The role model has no optional binding.
- **Rejected:** moving him to the wife's place in the stakeout. That is `follow`.

### D4 — The miss is a beat, not silence

- **Chosen:** `abandon` records `advance-refused` and releases concealment.
- **Rejected:** letting the watcher stay hidden until something happens. That is today's behaviour and it is a state
  leak: 3 concealments, 0 releases, one man hidden from beat 7 to beat 32.
- **Rejected:** reusing `missed` for this. `missed` is the display fact ("the offer went unseen", `by` = the person who
  did not look); overloading it would corrupt the display-pair accounting.

### D5 — v1 does not gate `follow` on "he perceived them leave"

- **Chosen:** v1 follows on suspicion; the risk of a wasted chase comes from `follow` losing the draw and `abandon`
  firing.
- **Rejected for v1:** a `seen`/`overheard` term. In the observed sessions the watcher is hidden when the pair leave, so
  no `seen` fact is ever written for him (sightings are written only for non-concealed *targets*, and they are no
  longer co-located at commit) — a perception gate would make the chase nearly unreachable. Recorded as the first
  tuning knob if the A/B shows the arc too reliable (`tasks.md` T7.1).

## 7. Edge cases the implementation must handle

| Case | Expected |
|---|---|
| He is already concealed and `follow` fires | `concealed` is written again; newest wins; same cover; no state change. Contract prose is still correct (new room, new cover). |
| He is concealed and `take` becomes eligible (they walk in on him) | `take` is blocked by `not hidden(husband)`; the payoff is `WatcherPass` on their first `intimacy-step`. No beat is needed. |
| `abandon` and `follow` both eligible | `abandon` needs ≥2 beats hidden, so `follow` gets the first beat alone. If it loses the draw, the second beat can miss. That is the intended gamble. |
| The pair take cover while he watches | `cover` makes `Perceives(husband, wife)` false → no `watch-response`, and `unwatched` stays true (their cover, not his). He sees them go under it and cannot see through it — the recorded S4b near-miss hook. |
| He is concealed and the scene's place is another room | He is not in `PresentAt`, so `unobservable` at the pair's room is unaffected; only the pair's own scene runs. |
| The pair's history window | It cannot carry him either: no sighting of a concealed target is ever written (`SightingWriter`), so he never enters the pair's recent-facts window. The leak would have to come from the scene cast, and `PresentAgents(visibleOnly, stagedAgentIds)` already excludes him. |
| Two watchers (not possible today) | `unwatched` skips all concealed third parties, symmetric by construction. |
| A released watcher (`cover: none`) | `hidden` false → `abandon`/`take`/`follow` are all available again. `watch.*` gates still use `exists(fact('concealed', …))` — see §8. |
| Replay of pre-B-198 sessions | Plans are journaled; eligibility is not re-derived on replay. `DramaReplayer` is unaffected. `RetryProseAsync` re-derives *checks* only, and no check reads `unwatched`. |

## 8. Known adjacent issues (out of scope, recorded)

1. **`watch.*` gates on `exists(fact('concealed', …))`.** After `abandon` releases concealment, `watch.watch` etc.
   remain eligible (append-only facts). `watch.watch` has a 3-step cooldown, so the practical effect is bounded, but
   the correct gate is `hidden(husband)`. Recommended as T6.3.
2. **`watch-response` / `hides-knows` are read with `exists`.** After the first response, the `watch.*` family remains
   eligible for the rest of the session. Bounded by cooldowns; same fix shape as (1).
3. **`take`'s old gate** is fixed here (§4.5) because `abandon` makes it observable immediately.

## 9. Non-goals

- No UI change. The five beats and the predicate appear in the existing catalog editors.
- No location/sightline model. Watching happens **in the same location node**; the location's `VoyeurDescription`
  supplies the vantage prose in the watcher's own position prompt, as it does today.
- No new FactType, DimensionDefinition, or schema. `unwatched` is CEL, the beats are storylets.
- No change to `WatcherPass` thresholds, to `PresentAgents`, or to the scene prompt's PRESENT rule.
- No change to `husband.watchful` (the open, un-concealed version of "go and watch her"). It stays as the non-voyeur
  variant.

## 10. Acceptance criteria

A1. `unwatched(wife, other)` is true with a concealed third party in the room and false with a visible one; a covered
    pair in a crowd is `unwatched` true. `unobservable` still answers the old way (test unchanged).

A2. `conceal.watcher.stakeout` is eligible and drawn in a live run with a voyeur husband; it commits a `concealed`
    fact with no `moved` fact, and the pair are not staged in it.

A3. `conceal.watcher.follow` is drawn at least once in a 30-beat run with a suspicious/voyeur husband, commits
    `move_to(husband, wife)` + `concealed`, and in the following beats the husband is co-located with the pair while
    remaining absent from the pair's scene `PRESENT` (no position prompt for them; the rendered scene names only them).

A4. A concealed co-located watcher sees a committed `finish` in the pair's room: the pair's scene renders, the finish
    commits, and `watch-response` is written for the watcher in the same step.

A5. `conceal.watcher.abandon` fires when the pair never arrive; it commits `advance-refused`, releases concealment
    (`cover: 'none'`), and no `concealed` fact survives more than 4 beats without either a payoff or a release.

A6. No session commits a `concealed` fact that is still in force at the session's last beat unless a payoff happened.

A7. The pack validates and seeds (`PackValidityTests`, `PackCatalogValidationTests`, `PackSeedingTests` green), and the
    suite carries no new failures against the documented baseline.
