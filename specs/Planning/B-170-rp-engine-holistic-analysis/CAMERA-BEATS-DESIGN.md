# D-565 — Camera beats: a planted device, engine-captured footage, and a separate view beat

**Status:** IMPLEMENTED at source + targeted tests (2026-12-25); design D-565, the **D-569** view-recovery fix, the
**D-570** anticipated-place placement, and the **D-589** husband-actor/suspicion gate (2026-12-26); pack
`drama-core@2.0.22`. Rebuild/restart + one operator session is the acceptance. This is the design authority for the
camera family. It is separate from **D-546** (the live watcher should be allowed to keep hiding) and **D-564** (the
watcher-interference review).

**Operator confirmation (2026-12-25).** "the plant should be a beat by the voyuur watcher actor, they are anticpating an
encounter to happen in that locaiton they do not know it will happen nor does planting the camera force an encounter to
happen in that location" and "the reriveal and waching of what was captured is another separate beat". The operator
agreed to the three ruled points: (1) the first slice is the husband-only core and evidence only, no generated media;
(2) an armed camera in the location records every pair intimacy there regardless of cover; (3) the camera is independent
of the live watcher — no watch thread, no `WatcherPov`, no watcher-return dependency.

---

## 1. What a camera is

A camera is a **persistent thing in the room**, not a scene thread and not a concealed observer. The old family was a
regular Storylet whose effect wrote `recorded` on the plant; that was the defect: it claimed footage before anything
was caught, and it entangled the camera with the watch lifecycle.

Three separate records, never one:

| layer | fact | who writes it | meaning |
|---|---|---|---|
| device | `camera-planted {holder, loc}` | the `camera_plant(holder)` engine effect | a camera is armed at the holder's current place |
| footage | `recorded {a, b, how: 'camera', holder, loc, source}` | `CameraRecordingPass` at commit | footage of a pair actually exists; `source` is the device fact |
| knowledge | `camera-viewed` / `evidence-found` / beliefs | the later view beat and the belief layer | what a person has seen and knows; `camera-viewed` is the camera-specific once-gate |

The plant creates only the device. The engine creates footage only after an intimate act is actually performed at the
device's place. A later view beat is a separate rendered action. Planting never reaches an encounter and an encounter
does not need the camera.

**Targetless capture.** The device fact names only its holder and place; it does not target a particular man. Any
`intimacy-step` or `finish` fact committed at the device's place becomes footage for that pair (one `recorded` fact per
camera and pair). The view beat currently asks for the wife + other-man pair's footage, which is the first slice's
evidence use. Cover, noise, concealment and audibility do not gate the camera: it is a fourth reading, not a
combination of the other three (S4 D.6).

**The view requires access.** `camera_here(holder)` is true only while the holder is standing in a place where their own
`camera-planted` fact still places a camera. The view beat therefore needs the holder to go back to the camera. It does
not yet move or remove the device or model custody after the view; that is a later slice.

**The view's once-gate is the camera's own footage, not any evidence (D-569).** The view writes a `camera-viewed
{holder}` marker and requires `not exists(camera-viewed {holder})`; a prior `evidence-found` from a note or discovery
does not block it. The wife/other roles are **reference roles** (the footage's subjects); only the holder is required to
be present, and the post-encounter other-man-away exclusion does not apply to the camera view. The view writes
`evidence-found` as well as `camera-viewed`; it is the separate retrieval/view beat, not a new discovery of the camera by
the pair.

**The plant goes to the anticipated place (D-570).** The target is the place the husband expects the encounter: a pair
plan on the shared page (Public) that he actually saw — the engine sighting fact for him at the same step — or his own
evidence note naming a declared place; otherwise he guesses, and the room he is in is a valid guess. A past plan is not
a target. The target must resolve to a declared, reachable place with an authored surface; privacy is not a gate
because a public/facade encounter is still an encounter. The `relocation: anticipated-place` policy moves **only the
husband** there (nothing when the target is his current room), and `camera_plant(holder)` writes the device at the beat's
recorded place, not his pre-step room. The camera may still catch nothing there: this placement never starts or forces
the encounter. On session `14f907b0` the known Public plan (garden, minute 120) and the step-5 note both named the
garden; the plant now goes there instead of the living-room.

## 2. The flow

```
(no camera)
   -- frame.camera.plant* (anticipated-place relocation + rendered, husband) --> camera-planted {holder, loc}     no footage
   -- an intimate act at that loc commits     --> CameraRecordingPass writes recorded {a,b,..., source}
   -- frame.camera.found* (rendered, husband) --> camera_here + recorded -> camera-viewed + evidence-found
   -- (future) find / show / remove            --> their own rendered beats
```

The plant's preconditions are the holder being present, his voyeurism, and that he at least suspects his wife is cheating
(D-589): a `husband-stance` whose recorded stances are not all `unaware`, or a `suspected`, `evidence-found` or
`discovered` fact on `{a: husband, b: wife}`. A display he merely watched (the display witness's `hides-knows` alone) is
not enough. There is no requirement that an encounter is already open, that the pair are in the room, or that anyone has
performed anything. The plant does not force, stage or imply an encounter; he is acting on a known plan or guessing, and
the encounter may not happen at the place he chose.

## 3. The special code paths

- **`camera_plant(holder)`** (`CelEffects`) writes the device fact at the beat's recorded place (the relocation target),
  never at the holder's pre-step room. A missing beat place fails `DRAMA-CEL-003`; there is no fallback place.
- **The camera beat is the husband's action (D-589).** `ContractBuilder` names the bound husband as the camera's owner
  and actor on his rendering position (`CameraSubjectClause`) and adds `CameraImpersonationProhibition`, so the other man
  already in the room cannot take the planting — or, on `frame.camera.found*`, the viewing — from him. The authored
  contract says "He hides a phone...", which is not anchored to the bound husband; on session `ec027a37` step 5 the page
  gave the phone to the other man while the device fact was the husband's.
- **`CameraPlacement.AnticipatedPlace`** + `relocation: anticipated-place` (`StoryletSelector` / `ScenePlacement`) resolves
  the target — a known Public pair plan he saw, or his own evidence note, else the room he is in — validates it as a
  declared reachable place with a surface, and moves only the husband there when it differs. The plan's `SceneLocationId`
  is that target, which is what the effect and the capture pass read. Plans whose `atMinute` has passed are not targets;
  evidence text must name exactly one declared location (ambiguous or undeclared text never picks a place).
- **`camera_here(agent)`** (`CelFunctions` / `CelEvaluator`) reads the committed device facts and the agent's current
  location. It is the access check the view beat uses.
- **`CameraRecordingPass`** (`Journal`) runs inside `StateCommitter` after the step's facts and watcher pass. It reads
  every `camera-planted` device whose place is the beat's recorded place, every `intimacy-step`/`finish` in the step,
  and writes one `recorded` fact per distinct camera and pair. One `recorded` fact per camera+pair is enough while the
  device records continuously. It is pure and replayable and never chooses a beat.
- **The view is content, the capture is not.** `frame.camera.found*` writes `camera-viewed` and `evidence-found`; it is
  the rendered judgement that he has seen what the camera caught. No storylet writes `recorded`.
- **`content:camera` is its own lane.** `SceneThread.IsCameraBeat` makes a camera action kindless; the watch mapping no
  longer includes `frame.camera.*`; `StoryletSelector.ApplyThread` keeps the camera lane eligible under a live watch,
  escalation or concealment thread. A camera beat never starts, continues or resolves a thread and therefore never
  creates `secret-voyeur-watch` or a watch return. The existing D-357 frame-in-encounter rule still applies while a pair
  act is open: the camera does not take the beat from an open encounter, so the plant is the pre-encounter action and
  the view is for after the encounter has released the beat.
- **No leakage.** Device and footage facts are Backstory; they do not enter the pair's prompt. The only knowledge beat is
  the holder's view. The pair discovering the camera, or anyone using the footage, is not in this slice.

## 4. First-slice scope

**In:** the three `frame.camera.plant*` variants (voyeurism gate, camera_plant effect, no recording) and the three
`frame.camera.found*` variants (camera_here + captured footage + the pair in either argument order, evidence-found),
the engine capture pass, the device/footage facts, and the camera lane.

**Out (deliberately deferred):** generated image/video media; the pair finding the camera; showing or confronting with
the footage; destroying, taking or moving the camera; a custody model after viewing; repeat viewing of later footage;
a second active camera for the same holder (the plant precondition gates on one `camera-planted` device per holder);
a device that targets a named pair; and a visible cue/marker that tells the pair the camera is there (discovery). These
are separate stories on top of the same facts and pass, not content changes to this flow.

## 5. Acceptance and evidence

**Operator acceptance (one fresh session on the rebuilt/restarted app):** the plant is not offered until the husband at
least suspects the affair (D-589), and the page shows the husband, not the other man, planting and checking the device;
the husband plants the camera in a room before the encounter; the plant creates no footage; an intimate act in that room
creates footage; an act in another room does not; the view beat is available when the husband is at the camera and footage
exists, not merely because he planted it; the camera does not start a watch thread; the pair's page never names the
camera.

**Tests run (2026-12-25).**
- Camera/CEL unit run: **58 passed**, including `CelEffectsTests.CameraPlant_*`, `CelEvaluatorTests.CameraHere_*` and
  `CameraRecordingPassTests` (capture at the place, nothing at another place, one recording per camera+pair, no
  duplicate on a later step, malformed device fails).
- `StateCommitterTests` includes `Commit_CapturesAnActIntoThePlantedCamera`; the camera content is covered by
  `S4WatcherArcTests` and `Phase3FinalBatchTests`. `SceneThreadTests.ALiveWatchThread_DoesNotExcludeTheCameraLane`
  covers the lane. The combined S4/Phase 3/StateCommitter/SceneThread run was **126 passed / 5 failed**; the five are the
  pre-existing `SceneThreadTests` D-513 fixture gaps (ladder band and open-scene frame), not camera failures.
- Pack validation: `PackValidityTests`, `PackCatalogValidationTests`, `ObservabilityCatalogueTests` **19 passed** after
  updating the FactType count for the new device fact and the already-stale nine-entry drift in that ratchet.
  `PackSeedingTests` / `PackCelSyntaxTests` / `SceneFrameStateTests` / `Session04cd8e4cTests` / `WatcherTrailTests`
  **52 passed, 12 skipped**.
- Pack: `drama-core@2.0.9`, 981 entries, hash `7ad7c68b9a9c1a06e6eb9cae903721d6204837df4b3f9c2eb07f2e1dfa6496e4`.
  D-569 added `camera-viewed` (185 FactTypes) and the three view beats' marker/presence fix; D-570 adds the
  `anticipated-place` relocation to the three plant beats (no new FactType/entry).
- Final targeted union (camera/CEL, S4, Phase 3, StateCommitter, PackValidity, PackCatalogValidation,
  ObservabilityCatalogue, ConsequenceWiring, DramaStepOrchestrator, StoryletSelector): **258 passed / 0 failed**;
  `SceneThreadTests` 59/64 with the same five pre-existing D-513 fixture reds; `PackMappingAuditTests` 9/11 with its two
  pre-existing reds (`conceal.watcher.return` believed-place relocation; `wife.realizes` thread-start); the seeding /
  state / watcher target set 52 passed / 12 skipped.
- **D-569 fix (2026-12-25):** camera/view/Post/CEL/pack union **132 passed / 0 failed** (includes
  `CameraViewSelectionTests`: view eligible after an unrelated `evidence-found` with the pair elsewhere, and ineligible
  after its own `camera-viewed`; `PostEncounterTests` camera-view-while-other-man-away); seeding/state/watcher/selector/
  orchestrator set **163 passed / 12 skipped**; `SceneThreadTests` 59/64 with the same five pre-existing D-513 reds;
  `drama-seed --check` validates 981 entries.
- **D-570 placement (2026-12-25):** clean camera/pack union **256 passed / 12 skipped**, including
  `CameraPlacementTests` (known Public plan, private/unseen plan, own evidence note, guess, past plan, ambiguous text,
  session-like plan+note), `CameraViewSelectionTests` (pinned plant targets garden and moves the husband), PackValidity,
  Observability and the view/Post/CEL sets; `SceneThreadTests` 59/64 with the same five pre-existing D-513 reds;
  `PackMappingAuditTests` now accepts `anticipated-place`/`believed-place` (remaining red is the pre-existing
  `wife.realizes` unknown `thread-start`). Broader union 347/4, the four outside the camera path (two
  `PrivateRouteTests`, two concurrently edited `ResolveRetryFrame` tests).

**Not a D-546 change.** D-546 remains the live watcher's keep-hiding design. The camera family no longer treats itself as
that watcher: it is an object lane, and D-546's return/keep-hiding questions are still open on their own terms.
