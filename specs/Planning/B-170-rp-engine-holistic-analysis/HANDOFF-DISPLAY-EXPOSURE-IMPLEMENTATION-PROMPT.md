# Implementation Handoff — Display + Encounter Exposure

**Status:** Slice 1 (display) is **implemented in source/content/tests** under D-383 on 2026-12-15; Slice 2 (encounter
exposure) is **implemented in source/content/tests** under D-385/D-385-completion on 2026-12-15 (metadata/reader/context/
actor-risk/gate, config, content, pack `drama-core@1.9.134`, the shared `ExposureRoutePlanner` for the selected act/S2/
D-284, D-189 and manager soft-condition retirement, and `SceneBriefBuilder` context consumption). D-386 fixes the
`64fcc280` facade budget loop. No publish, restart, reseed, harness or new session has been run. This is not a D-379
acceptance record and no S5 closure is proposed.

**Source plan:** [DRAFT-EXPOSURE-DISPLAY-APPROACH-PLAN.md](DRAFT-EXPOSURE-DISPLAY-APPROACH-PLAN.md), section 0A. It is
the current decision-ready plan; older sections are review history and are superseded where they conflict.

---

## Prompt for the implementation agent

You are the implementation agent working in `D:\src\DreamGenClone`. Implement one approved slice at a time. The two
features are separate and must not be merged.

Read these before any code:

- `AGENTS.md`
- `.github/copilot-instructions.md`
- `specs/Planning/B-170-rp-engine-holistic-analysis/HOLISTIC-STATE-2026-11-29.md`
- `specs/Planning/B-170-rp-engine-holistic-analysis/DRAMA-ENGINE-INTENT.md`
- `DECISIONS.md`
- `specs/Planning/B-170-rp-engine-holistic-analysis/DRAFT-EXPOSURE-DISPLAY-APPROACH-PLAN.md` (section 0A)
- `specs/Planning/B-170-rp-engine-holistic-analysis/ENCOUNTER-ENGINE-REFERENCE.md`
- `specs/Planning/B-170-rp-engine-holistic-analysis/NIGHT-INVARIANTS.md`

### Mission

- **Slice 1 — DISPLAY:** the wife flashing/seducing the other man; the husband's proximity, perception, knowledge and
  response; her believed-proximity risk/thrill; the original pick is not silently replaced.
- **Slice 2 — ENCOUNTER EXPOSURE:** encounter clothing removal/nudity, live place/entry/actor risk, and legal routing.

**Display is not an encounter act.** It must never be passed into `ExposurePolicy`, `ExposureRoutePlanner`,
`exposureTier`, `publicContact`, or `exposureRisk`. They may share presence/environment/location/belief inputs, not
one policy, config, gate or route.

### Approval gate — stop before code

Before each slice, post a concise implementation summary with:

1. exact files to add/edit;
2. every config/data source;
3. test names and acceptance matrix;
4. docs to update;
5. blast radius/risks;
6. for Slice 1, the `display.upskirt.showpussy` panty-state resolution.

Wait for the explicit `go` for that slice. Execute it end-to-end once approved. Stop only for a scope change, a
destructive/DB mutation outside the approved work, or a blocker. Do not ask again between approved steps.

---

## Slice 1 — DISPLAY

### Goal

A display is the wife's seduction of the **other man**. The husband may be absent or nearby. His proximity, perception,
knowledge and response are separate axes. Her thrill uses her belief, never hidden truth.

### Requirements

1. Remove `EncounterIntentBuilder.SoftAlone` and the `EncounterManager.Alone` condition/branch. Preserve privacy/cast
   behavior for now.
2. Correct display eligibility:
   - 16 display rows may work with the husband absent;
   - only `display.unaware`, `display.pretends`, `display.knows-she-does-not` require him;
   - all nearby displays can still resolve perception/response.
3. Update `DisplayStoryletConverter` and all generated `content/drama/Storylet/display*.md` rows in one pass. This
   handoff is the explicit approval to edit migration source for this change.
4. Remove the base family's universal "husband must not see" clauses where they prevent perception; preserve
   row-specific knowledge and visible-audience safety constraints.
5. Add a dedicated **display witness/response seam**:
   - role binding/placement for an optional nearby husband;
   - perception from perceptiveness + attentiveness and actual presence/sight;
   - knowledge: miss / explain away / knows-it-was-for-the-other-man;
   - response: miss / explain away / pretend / thrill / knows-and-does-not-care / later confrontation or participation
     where the situation allows;
   - facts and affect writes; disposition traits do not change.
6. Do **not** use `WatcherPov` (the concealed encounter watcher). The husband may be openly nearby.
7. The other man remains the display target and answer consumer. `pretends` writes `hides-knows`; high
   acceptance/low jealousy may resolve "knows and does not care" without forced confrontation.
8. Her risk/thrill reads only believed proximity (`BelievedPresenceBuilder`) and her knowledge of his personality.
   Never read `hides-knows`, `knows-she-does-not`, `watched`, private stance, or hidden location as hers.
9. Add display-owned audience/safety mechanics for explicit nudity: uninvolved visible people still block it. This is
   not the encounter exposure policy and gets no encounter route. Resolve the `display.upskirt.showpussy` panty-state
   prerequisite in the Slice 1 approval summary, because it must not borrow encounter undress mechanics.
10. Update `DirectorPanelView` to show the original proposal/pick and the final played storylet/route reason
    separately with plain conditions. A legitimate route must not read as "the slip was proposed".
11. Preserve D-012/D-182/D-294 unless explicitly ruled otherwise. Do not hard-code a flash → flirt → facade sequence.

### Expected scope (verify exact files after full reads)

- `DreamGenClone.Domain/RolePlay/Drama/Director/EncounterIntentBuilder.cs`
- `DreamGenClone.Domain/RolePlay/Drama/Director/EncounterManager.cs`
- `DreamGenClone.Infrastructure/RolePlay/Drama/Migration/DisplayStoryletConverter.cs`
- all 19 `content/drama/Storylet/display*.md`
- new display witness/response Domain component(s), orchestrator wiring, and required binding/placement seam
- `DreamGenClone.Web/Application/RolePlay/Drama/Journal/DirectorPanelView.cs`
- targeted tests and docs

Do not add generic optional-role semantics unless your approval summary proves it is the smallest safe option with a
full consumer/test audit.

### Slice 1 targeted tests

- all 16 optional-presence rows bind/stage with the husband absent; only the three knowledge rows require him; no
  unbound-role/check exception;
- nearby husband misses / perceives / explains away / pretends / thrills / knows-and-does-not-care, with correct
  facts/state;
- the other man remains the target;
- her risk/thrill reads believed proximity, never concealed truth or private stance;
- display explicit nudity is blocked for uninvolved visible people by display logic;
- `act.gaze` with concealed intent + company remains the selected beat; no `unmet:["alone"]` and no slip route;
- the panel shows original pick and final played beat distinctly;
- no display path calls `ExposurePolicy`, `ExposureRoutePlanner`, `exposureTier`, `publicContact`, or `exposureRisk`.

Build and run targeted tests only, including the affected existing classes: `AgentPolicyTests`,
`AgentDirectorTests`, `EncounterPhaseTests`, `DisplayContentTests`, `PackValidityTests`,
`DisplayPerceptionDecisionTests`, Director panel tests. Report pre-existing reds separately. **Never the full suite.**

### Slice 1 acceptance (after explicit publish/reseed approval)

One fresh non-harness session must show:

- legal `act.gaze` at the party is not replaced by a slip;
- display works alone with the other man and with the husband nearby;
- the same display produces different husband outcomes for different states;
- "knows and does not care" is legal and does not force confrontation;
- no hidden knowledge leaks into her risk/prose;
- original pick and final played beat are distinguishable in the panel.

Report the session id, beats, facts and observed prose. Without that, the status is `wired + targeted-tested`, not
night-proven.

---

## Slice 2 — ENCOUNTER EXPOSURE / PRIVACY

### Goal

Encounter exposure is the pair removing clothing / needing bare or full nudity. It is separate from display. Gate
encounter acts only; do not route displays.

### Requirements

1. Add encounter-act metadata:
   - `exposureTier`: `none | cloth | freed | bare | undressed`
   - `publicContact`: `open | covered | private`
   Variants inherit unless explicitly re-authored. Required for encounter acts; forbidden on `display.*`.
2. Create one reader, e.g. `ActExposure.For(...)`. `ExposurePolicy`, `ActStaging.ReadingOf`, `GarmentClauses`,
   contract/verifier logic, and relevant converters consume it. Runtime must not derive exposure from `IntensityBand`,
   ladder code, or family.
3. Explicitly exclude `display.*` from `ExposurePolicy.RequiredCap`; add a proof test.
4. Add one live `ExposureContext` reader: place + resolved environment/clock + visible occupancy + nearby/traffic +
   `WalkIn` + existing `lock` facility + concealment/cover + pair/frame. `SceneBriefBuilder` and `ExposurePolicy`
   consume it; no duplicate environment/clock resolution.
5. Use existing `LocationDefinition.Facilities` value `"lock"` with `WalkIn`; do not add a duplicate lock field.
6. Add actor risk:
   - `requiredTier <= placeCap` AND `requiredTier <= actorCap`;
   - wife dispositions/state + bounded surge;
   - `BelievedPresenceBuilder` proximity and the husband she knows; her risk never reads secret stance facts;
   - other man as bounded modifier, never a veto;
   - `SituationKnowledge.Open` alone turns off husband-caution; `husband-allows` is not silently Open;
   - visible-bystander/entry/place hard ceilings are never removed by arousal;
   - missing required config/dimension/affordance fails `DRAMA-CFG-002` naming the storylet/agent/place/field; no
     defaults or zero substitution.
7. Use the operator-approved `exposureRisk` values from plan 0A.9, then add the required block to EngineSettings
   payload/schema/editor via `DramaKindDescriptors` (the `commitments` pattern), not `TendencyEditor`. Display does not
   read it.
8. Add one `ExposureRoutePlanner`:
   - selected encounter act requirement pre-scene;
   - open frame policy/stuck need in-scene;
   - validate destination against both caps;
   - once-only and named producer;
   - no route for public gaze/display/flirt/proposition/pursue;
   - no eligible producer/destination = named ineligible result, never unsafe prose.
9. Retire the D-189 `Unmet` substitution, `RoutingCandidateOrNull`, `IsRoutingBeat`, and manager-unmet routing only
   after the planner is proven. S2 and D-284 become callers of the same planner.
10. Retire `NoUndressBand`, `SoftPrivacy`, `SoftCast` from `EncounterManager` only after `publicContact` preserves
    D-187/D-242 behavior and tests prove it.
11. Update `ENCOUNTER-ENGINE-REFERENCE.md`, `NIGHT-INVARIANTS.md`, `HOLISTIC-STATE-2026-11-29.md`, the relevant
    backlog item, and the design docs in the same pass.

### Expected scope (verify exact files after full reads)

- `DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/Storylet.cs`
- `DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/EngineSettings.cs`
- `DreamGenClone.Domain/RolePlay/Drama/Director/ExposurePolicy.cs`
- `DreamGenClone.Domain/RolePlay/Drama/Director/ActStaging.cs`
- `DreamGenClone.Domain/RolePlay/Drama/Director/GarmentClauses.cs`
- `DreamGenClone.Domain/RolePlay/Drama/Director/StoryletSelector.cs`
- new ExposureContext/ActExposure/ExposureRoutePlanner components
- `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs`
- `DreamGenClone.Web/Application/RolePlay/Drama/Editors/DramaKindDescriptors.cs`
- relevant converters and encounter-act content, excluding `display.*`
- targeted tests and docs

### Slice 2 targeted tests

- metadata required on encounter acts, absent on displays; register variants match base metadata;
- one source drives `ExposurePolicy`, `ActStaging`, and garment/contract output;
- gaze/kiss/touch/grope while naked -> no exposure failure and no clothing step;
- 8 PM full living vs 3 AM empty -> different live place caps;
- visible bystanders/entry `WalkIn`/high traffic -> hard ceiling blocks bare/undressed;
- cautious vs uninhibited wife -> different actor caps in the same place;
- concealed watcher/secret stance -> no change to her risk;
- Open -> husband term off only; visible-bystander term remains; `husband-allows` is not Open;
- missing config/dimension/affordance -> exact `DRAMA-CFG-002`;
- first exposure-blocked act routes once before a frame exists when an eligible producer/destination exists;
- no route for public gaze/display/flirt/proposition/pursue;
- open frame policy/stuck route and D-284 use the same planner;
- D-187 low-act legality and D-242 cover behavior survive after manager retirement.

Build and run targeted tests only plus affected consumers. Report pre-existing reds separately. **Never the full suite.**

### Slice 2 acceptance (after explicit publish/reseed approval)

One fresh non-harness session must show:

- 8 PM vs 3 AM live-cap difference;
- named route at the first real exposure need;
- no display/public-approach routing;
- different wife states produce different exposure depth;
- no nudity in plain sight of uninvolved people;
- no gate/staging disagreement;
- no fallback for missing config.

Report session id, beats, config, route/exposure facts, and exact prose outcomes.

### Slice 2 implementation status (2026-12-15, D-385 complete; D-386 loop fix)

**Landed in source/content/tests:** `Storylet.exposureTier`/`publicContact` (all encounter acts; forbidden on
`display.*` and all non-encounter rows); `ActExposure`; `ExposureContextReader` (place, environment via
`SceneBriefBuilder.SelectEnvironment`, clock/traffic, visible occupancy, `WalkIn` + existing `Facilities` `"lock"`,
cover/concealment, pair/frame); `ExposureRisk` (wife willingness + bounded state/other-man + husband belief/personality;
`SituationKnowledge.Open` only; secret stance not read); `ExposurePolicy.Evaluate` (place cap, visible/entry/traffic hard
ceilings, actor cap, frame floor; `display.*` explicitly excluded); `ExposureRoutePlanner` (exposure/open-frame/stuck/
D-284 decision, destination validation for the selected exposure act, named producer, once-only, no non-exposure/display
route); required `EngineSettings.exposureRisk` schema/editor with the approved block; pack `drama-core@1.9.134`. The
agent-directed path routes a selected exposure-blocked act and re-selects if no route exists; the non-agent path keeps the
gate. D-189 manager-unmet routing, `RoutingCandidateOrNull`, `IsRoutingBeat`, `NoUndressBand`, `SoftPrivacy` and
`SoftCast` are retired; S2/D-284 now call the planner; `SceneBriefBuilder` consumes the live context.

**Explicit design gaps (not fallbacks):** the plan 4.3b known-stance term is not read (the approved block has no stance
weight), and the other-man term is the configured disposition modifier rather than the plan's separate "min of the pair's
own undress willingness" (the approved block has no other-man willingness weights). D-386 fixes the `64fcc280` facade
budget loop by preserving the D-284 relocation candidates in the open-act ownership pass. Slice 2 is **implemented in
source/content/tests** and is not night-proven. See D-385/D-386 for the targeted test results.

---

## Mandatory constraints

- No `git restore`, `git checkout --`, `git reset --hard`, or stash; forward-only edits.
- No fallback/default/guessed values for RP behavior. Missing required values fail loudly with named diagnostics.
- One active decision path per behavior; no duplicate config/source resolution.
- No hand-edit of `pack.json`; use the approved `pack-manifest` tool after approved content changes.
- No publish, restart, reseed, SessionHarness, or new session unless explicitly asked. The harness is opt-in and one
  session only when approved; the operator's app session is the acceptance.
- No full test suite; targeted tests only.
- Update design docs in the same pass: intent/component/encounter reference/backlog item/holistic state as applicable.
- Every final factual claim carries `[code]`, `[journal]`, or `[inference]`, naming the file/session/test. Never cite
  the holistic page as evidence.
- No D-379 acceptance claim and no S5 closure.

## Final report format

1. Slice implemented and approval state.
2. Exact files changed.
3. Behavior before/after, tagged with file links.
4. Configuration source and proof of one decision path.
5. Display vs encounter-exposure separation proof.
6. Targeted test commands/results; pre-existing reds separately.
7. Pack/manifest/publish/reseed status, if any.
8. Night status with session id/beats, or clearly `not night-proven`.
9. Remaining decisions/blockers and the exact next action.
