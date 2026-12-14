# Encounter model — one page (draft for correction)

**Status: model draft, 2026-12-06. No code.** This is the single encounter state machine the engine should
implement; the existing code is mapped into it below. Correct the model where it is wrong, settle the states and the
return/close/interruption rules, and only then implement the transitions.

Tag key: `[code]` I read it in the implementation (file/function named); `[journal]` I queried it from the session DB
(session/step/fact named); `[inference]` I have not verified it — do not treat it as fact.

Sources: the files named per row; session `106e9af8` (the successful encounter, 2026-12-06) and session `2d7b6513`
(the choice/return failures) `[journal]`.

## 1. The states

```
        ┌────────── refusal / separation / genuine interruption ──────────┐
        ▼                                                                 │
   Closed ──(cover/seduction; an act becomes legal)──▶ WarmUp ──(first act)──▶ Open
     ▲                                                                         │
     │                                              (his terminal finish)     │
     │                                                                         ▼
     └──(scene close)── Returned ◀──(return beat)── Resolved ◀──(resolve beat)── Finished
```

## 2. States: expected beat, legal beats, boundary, exit owner, current code

| state | expected next beat | legal other beats | scene | exit / owner | current code |
|---|---|---|---|---|---|
| **Closed / Idle** | the world / the next warm-up | the world, the cover, the seduction | closed | the warm-up → WarmUp / the phase | the `None` phase when no scene and no finish; the `pair.IsOpen == false` `[code]` (`SceneSelectionContext.For`, `EncounterPhase.cs`) |
| **WarmUp** | the first act once it is legal | the om/display/world cover beats; the acts when legal | closed | the first act → Open / the act + the boundary | the `None` phase; the pre-scene stand-down (`None && ActAvailable`) `[code]` (`StoryletSelector` continuity pass, `SceneSelectionContext.Phase`); the act chosen at step 7 `[journal]` (`106e9af8`) |
| **Open** | the next act on the ladder | the acts, the finish, the genuine interruptions | open | the terminal finish → Finished; an interruption → Closed / the finish renderer; the boundary | the `Act` phase `[code]` (`EncounterPhase.Act`, `For`); the `IsOpen` continuity pass `[code]` (`StoryletSelector`); the gaze/grind at 7/8 `[journal]` |
| **Finished** | the resolve (`content:finish-resolve`) | the resolve variants (body.clean/leave, facial, mouth, pussy) | open or closed | the resolve beat → Resolved / the finish-resolve reservation | the `Finished` phase **only when the scene is closed** `[code]` (`For`); the `FinishUnresolved` flag `[code]`; `ApplyFinishResolveReservation` `[code]`; the finish at 9 and body.clean at 10 `[journal]` |
| **Resolved** | the return (`content:finish-return`) | the return variants | open (until the return) | the return beat → Returned / the finish-return reservation | the `Resolved` phase **only when the scene is closed** `[code]` (`For`); the `FinishReturnPending` flag `[code]`; `ApplyFinishReturnReservation` `[code]`; `finishresolve.return` requires `together(husband, wife)` `[code]` (the storylet preconditions); ineligible at step 12 `[journal]` |
| **Returned** | the scene close | the aftermath/world? | open until the close | the `scene-close` → Closed / `SceneBoundary` | **no phase exists** `[code]`; the `aftermath{kind:return}` fact `[code]` (`finishresolve.return` effects); never reached in `106e9af8` `[journal]` |
| **Closed** | the world / the next warm-up | the world, the cover, the seduction | closed | the next warm-up → WarmUp / the phase | the `None`/`Resolved` after the `scene-close` `[code]` (`pair.IsOpen`, `For`); the close at step 11 `[journal]` (`scene-close{reason: declared, scene: 1}`) |
| **any → Closed (interruption)** | — | — | closes | the refusal/separation/interruption / `SceneBoundary` | the `scene-close{reason}` `[code]` (`SceneBoundary.cs`, `CloseFactType`); the refusal ends the encounter `[code]` (`RefusalEndsTheEncounterTests`); the declared close at step 11 `[journal]` |

## 3. Transitions: trigger, owner, current code

| from → to | trigger | owner (proposed) | current code |
|---|---|---|---|
| Closed → WarmUp | the cover/seduction; an act becomes legal | the phase (the manager) + the content | no explicit transition; the acts' gates/the pre-scene envelope `[code]` |
| WarmUp → Open | the first act writes `scene-open` | the act + the boundary | `scene-open` at step 7 `[journal]`; the pre-scene envelope puts the act on the beat `[code]` |
| Open → Finished | the terminal `finish` fact | the finish renderer | `finish.him`/the finish effects `[code]`; the finish at step 9 `[journal]` |
| Finished → Resolved | a `finish-resolved` fact | the finish-resolve reservation | `ApplyFinishResolveReservation` `[code]`; body.clean at step 10 `[journal]` |
| Resolved → Returned | an `aftermath{kind:return}` fact | the finish-return reservation | `ApplyFinishReturnReservation` `[code]`; `finishresolve.return` `[code]`; never reached `[journal]` |
| Returned → Closed | a `scene-close` after the return | `SceneBoundary` | the `scene-close` `[code]`; not observed after a return `[journal]` |
| any → Closed (interruption) | a refusal/separation/genuine interruption | `SceneBoundary` | the refusal close `[code]`/`[code test]`; the step 11 declared close `[journal]` |

## 4. The gaps observed (what the model exposes)

1. **The phase precedence hides the return.** `SceneSelectionContext.For` returns `Act` when the scene is open, even
   when the finish is resolved and the return is pending `[code]`. At step 11 the phase was therefore `Act` (the
   close happens at the same step's commit) `[inference]`; the journal shows `IntentMatch = true` for
   `husband.check-in` `[journal]`, and the `Serves` `Act` branch returns true for every non-act when
   `ActAvailable == false` `[code]`. The model's `Finished`/`Resolved` inside an open scene do not exist in the code.
2. **The world beats bypass the manager.** At step 12 the manager blocked 12 agent candidates
   (`phase:not-the-encounter`) `[journal]`; no return was eligible (`together(husband, wife)` failed) `[journal]`;
   the orchestrator re-selected the selector's draw, which played `world.movement.husband-cards` — a world beat that
   is not an agent proposal (`AgentDirector` requires an initiator) `[code]` and does not appear in `blocked`
   `[journal]`. The phase filter only covers the agent path.
3. **The boundary closes before the return.** `SceneBoundary` treats a refusal as ending the encounter
   `[code/test]`; the husband's failed check-in closed the scene `declared` at step 11 `[journal]`, before the
   return. The model's `Returned` is never reached.
4. **The return's own preconditions.** `finishresolve.return` requires `beats_since(finish) <= 3`,
   `present(wife)`, `present(husband)`, `together(husband, wife)`, and no prior return `[code]`. The pair were not
   together at step 12 `[journal]`; the 3-beat window then expired.

## 5. Decisions to settle (the operator's call)

1. **The states/names** — is the eight-state model above right (Closed/Idle, WarmUp, Open, Finished, Resolved,
   Returned, Closed, interruption)? Should `Closed` and `Idle` be one state?
2. **The owner of each arrow** — the phase/manager, the selector's reservation, or `SceneBoundary`? The proposal:
   the phase/manager owns every transition; the reservations and the boundary are its mechanics.
3. **The interruption/refusal rule** — may a refusal/separation close `declared` while the return is pending? Or must
   the return happen first (the boundary defers), or may the return happen after the close (the wife finds the
   husband again at the party)?
4. **The world beats** — must the phase filter the selector/world path too, or is the agent path enough? (Step 12
   shows the world bypass.)
5. **The phase precedence** — should `FinishUnresolved`/`FinishReturnPending` override `Act` inside an open scene
   (so the return is the expected beat, not a non-act)?
6. **The return prerequisites** — the pair together at the party vs the bunkie; the 3-beat window; what happens if
   the window expires.
7. **The encounter end** — is `Returned → Closed` always required, or can the scene close on a genuine interruption
   in any state (and the aftermath resume in the world)?

## 6. What this draft is not

- It is not implemented. The current code maps only `None`, `Act`, `Finished`, `Resolved` `[code]`; `Returned` and the
  separation of `Idle`/`WarmUp` are model gaps.
- The step-11/12 phase assignments are `[inference]` from `For` and the journal's `IntentMatch`/blocked data; the
  plan journal does not record the phase field.
- No code is changed by this draft. The next step is the operator's correction of the states/transitions, then the
  code.
