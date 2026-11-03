# B-169 — Spatial scene graph, view resolver, vantage-aware context — Spec

**State:** `implemented` (2026-10-31 — see `implementation-notes.md` for seams, evidence and deviations)
**Created:** 2026-10-31
**Authority:** `README.md` (the brief) + this spec + `data-model.md` + `plan.md` + `tasks.md`.
**Builds on:** B-168 (first-class location entity — implemented). **Never creates a second location tree.**

---

## 1. Problem

The location tree (B-168) is containment, not geometry. The RP prompt injects room prose with no
line-of-sight; the image prompt is authored text that must be hand-audited so it does not name the room
behind the camera. The operator is doing view reasoning by hand and the content has reached the point
where the missing map causes contradictions (bedroom vs living room, T-junction vs living-room entry,
front wall vs back wall, kitchen slice vs full living room).

## 2. Goals

1. A **persisted spatial graph** for the campground, starting with the Husband and Wife Trailer:
   rooms, openings, anchors, exterior zones, paths.
2. A **deterministic view resolver** (pure geometry, no LLM, no I/O): given a location, an anchor and a
   facing, return a camera card (facts) plus the vantage's authored prose.
3. **Impossible-view detection with a reason** — e.g. bedroom → living room is rejected: opposite ends,
   no shared opening, T-junction/kitchen between.
4. **RP integration:** per-actor vantage → a `View:` element in the current-location slot; no vantage →
   byte-identical prompt (regression guard).
5. **Image integration:** the Studio lists a location's vantages and renders from the vantage's authored
   `ImagePrompt` through the existing compiler path; the compiled prompt is validated in-frame-only.
6. **World-level paths** (phase 6): the shower→other-trailer walk as an ordered vantage sequence.

## 3. Non-goals

- Full 3D, physics, ray tracing, a game engine, per-frame body/pose geometry.
- Replacing authored room prose or any B-168 text; the graph adds facts, never a replacement.
- Auto-generating prose without an operator step (regeneration drafts text; the operator edits and saves).
- A general map editor for arbitrary worlds in the first slice.
- Changing the voyeur gate. A vantage is not a voyeur path; the two coexist independently.
- RAG/MCP adapters (brief phase 7) — deferred, not part of this plan.

## 4. Functional requirements

### FR-1 — Persisted spatial graph
- Locations reuse `SceneAssets` ids. New spatial tables carry geometry only (`data-model.md` §3):
  `SpatialPlans`, `SpatialRooms`, `SpatialOpenings`, `SpatialAnchors`, `SpatialVantages`, and
  (phase 6) `SpatialExteriorZones`, `SpatialPaths`, `SpatialPathStops`, plus `ActorVantages`.
- 2D plan model. Plan coordinates are normalized (x: 0 = back wall → 1 = front wall; y: 0 = outer wall →
  1 = inner wall), matching the layout sheet frame. `SpatialPlans.Units` records the unit system;
  `ScaleMetersPerUnit` is nullable and unused until the site plan introduces metres (phase 6).
- Walls are room edges in the plan frame (`back`/`front`/`outer`/`inner` = x-min/x-max/y-min/y-max).
  There is **no separate wall table** in this slice; openings attach to `(RoomId, WallSide)` with an
  along-wall extent. This removes the shared-wall double-count problem by construction: one opening row,
  owned by one room, `ConnectsNodeId` naming the other side (NULL = exterior).
- Typed fields are columns, not JSON blobs (B-168 NFR). The only JSON columns are genuinely list-valued
  anchor-id arrays on vantages (`InFrameJson`, `BehindCameraJson`, `OffFrameJson`) and the phase-6 zone
  bounds — each validated against `SpatialAnchors`, never free-form blobs.

### FR-2 — Vantage catalog
- A vantage: `Id`, `PlanId`, `LocationNodeId`, `Name`, `AnchorId` (camera position), `Facing`
  (`+x`/`-x`/`+y`/`-y` in the plan frame), optional `HalfAngleDeg`, structured frame lists
  (`InFrame`/`BehindCamera`/`OffFrame` as anchor-id arrays), authored `ViewContext` (RP prose) and
  `ImagePrompt` (image request text), `IsPrimary`, `Provisional`, `SortOrder`.
- The catalog covers the **7 trailer vantages + 1 site vantage (provisional)** from the layout sheet.
- One `IsPrimary = 1` vantage per location node (partial unique index). `(LocationNodeId, Name)` unique.

### FR-3 — `describe_view`
- Input: `locationNodeId` + `vantageId` (or `anchorId` + `facing`). **No `timeOfDay`, no `eyeHeight`**
  (nothing stores them; dead parameters are a no-fallback-rule violation — brief §14a Q19).
- Output (`ViewResolution`, `data-model.md` §5):
  - `Status`: `Ok` / `Partial` / `Impossible`; `Reason` for the latter two.
  - `InFrame`: anchors visible from the camera — same-room anchors inside the frustum, plus
    through-opening anchors with the aperture slice noted (`ViaOpeningId`).
  - `BehindCamera`: anchors behind the camera plane.
  - `OffFrame`: anchors in front but outside the frustum, or in rooms with no visible opening path.
  - `VisibleOpenings`: openings inside the frustum with the slice of the connected space they frame.
- Detection rules: through an opening only the aperture's angular slice is visible (never the whole next
  room); a target with no opening-chain path from the camera room is `Impossible` with the named reason;
  furniture-level occlusion is **deferred** (anchors carry `Width`/`Depth` columns for a later phase).
- The resolver is pure, deterministic and unit-testable. No LLM call, no I/O in the geometry path.

### FR-4 — RP `ViewContext`
- New `ActorViewTexts(string ViewContext, string VantageName)` on `PromptBuildContext` as a **sibling of
  `LocationTexts`**, not inside it — the slot must render a `View:` line even when `LocationTexts` is
  null (semantic inference off, or no node resolved; brief §14a Q17d).
- `CurrentLocationSlot` writes `  View: {ViewContext}` after `Hidden vantage:` and before
  `Other locations`. Trim order (Q16): `Setting` > `Scene` > `Hidden vantage` > `View` > `Other locations`.
- The vantage is resolved **per actor**. `ActorVantages` is keyed `(SessionId, CharacterId)` using the
  canonical scenario `Character.Id` — the same identity `LocationNodeTextResolver.FindActor` resolves
  (it prefix-matches `Name + " ("` persona variants; Q17c). Never the raw display name.
- A vantage row is node-scoped: it applies only while the actor's resolved location node equals the row's
  `LocationNodeId`. A node change makes the row stale → no `View:` line (explicit, never guessed).
- Setter (Q17a): an operator control in the RP workspace (per-actor vantage picker) writing through the
  service — the "staged direction" path. The narrative model's structured request is a later phase.
  **No default vantage** is ever applied implicitly (no-fallback rule).
- The voyeur text remains separate and gated as today. `ViewContext` is RP text only; it never leaks into
  the image path (the image path uses the vantage's `ImagePrompt`).
- Flag: `RolePlayFeatureFlags:EnableViewContext` (default **false**). Flag off or no vantage → the prompt
  is byte-identical to today (acceptance #6).

### FR-5 — Image camera cards
- The location's Studio page lists the node's vantages and offers, per vantage: a **describe-this-view
  preview** (camera card + authored prose) and **Render this vantage**.
- Render path: the vantage's authored `ImagePrompt` becomes the request text of the **existing**
  location-image generation entry point; the model's own compiler translates it (B-167 translation
  layer). No second pipeline, no second validator.
- The compiled prompt passes through `SceneImagePromptContractValidator`, which gains the geometry rules:
  reject a room name that is in the vantage's `BehindCamera`/`OffFrame` set, compass terms
  (`north/south/east/west`), people/observer bodies, and a whole-room description where only an aperture
  slice is visible. One corrective retry, then a named refusal (B-166 proportions).
- The primary `SceneAssets.Prompt` stays hand-authored (Q3). Alternate angles become named
  `SceneAssetImages` with `DisplayName = vantage.Name`.
- Flag: `SceneImageFeatureFlags:EnableVantagePicker` (default **false**; new options class).

### FR-6 — World-level graph (phase 6)
- Exterior zones and paths are first-class rows (`SpatialExteriorZones`, `SpatialPaths`,
  `SpatialPathStops`). A path is an ordered list of vantage stops; `describe_path` returns the sequence.
- The shower→other-trailer walk is expressible as 2–4 stops. Outdoor visibility is **authored path
  stops first** (Q7); a computed 2D site plan is a later increment inside phase 6, not a blocker.
- Cross-node visibility: the other trailer's yard features are exterior anchors **owned by its node** and
  referenced by this trailer's vantage frame lists (Q13).

### FR-7 — Authoring, import and validation
- The layout sheet (schema **v2**, `data-model.md` §2) is the authoring format: per-anchor `x`/`y`, a
  top-level `openings[]` with `wallSide`/`alongStart`/`alongEnd`/`kind`/`connects`, vantage camera as
  `anchorId` + `facing`, frame lists as anchor-id arrays plus free-text notes. Prose `position` strings
  become `notes`; coordinates are authoritative (Q12).
- `DreamGenClone.DbQuery` gains two permanent named commands:
  - `validate-layout <sheet.json>` — parses the sheet, checks every room/opening/anchor/vantage against
    the live DB (unknown node/anchor/opening = named error, never a silent skip), checks every `inFrame`
    anchor is resolvable from its camera, no `behindCamera`/`offFrame` anchor name appears in
    `imagePrompt`, no compass terms, **no people** in `imagePrompt` (the check FR-5's list required,
    present in both validators), and reports DB-vs-sheet drift without overwriting.
  - `import-layout <sheet.json>` — idempotent upsert of the validated sheet into the spatial tables
    (one-off operator action; **no automatic sync**, Q9).
- The DbQuery commands use the **Domain** parser/validator (DbQuery references Domain only) with a
  node-existence callback over raw SQL. The runtime never imports; the UI edits persisted rows.
- Vantage authoring UI: a **Vantages tab in `LocationStudio.razor`** (beside the B-168 Voyeur tab) over
  the persisted `SpatialVantages` rows — the UI-backed surface the repo hard rule requires (Q20). The
  sheet import is the bulk-seed path only.

## 5. Non-functional requirements

| # | Requirement |
|---|---|
| NFR-1 | Resolver geometry is pure in-memory: no I/O, no LLM, no locks in the RP turn path. |
| NFR-2 | The plan loads once per request scope and caches per `SpatialPlans.Version`; a version bump invalidates. |
| NFR-3 | Indexes: `SpatialAnchors(OwnerNodeId)`, `SpatialOpenings(RoomId)`, `SpatialVantages(LocationNodeId)`, `ActorVantages` PK `(SessionId, CharacterId)`. |
| NFR-4 | Additive schema only (new tables + `CREATE TABLE IF NOT EXISTS`); no destructive migration; no backfill. |
| NFR-5 | Every phase leaves the test suite green. Known pre-existing failures (`CharacterLoraCoverage*` / `CharacterLoraCellTemplateSeedTests`, 27) are the documented baseline — reported, not fixed here. |
| NFR-6 | Both feature flags default **false**; with both off, no RP prompt and no Studio surface changes (rollback = flags). |

## 6. Design decisions (dispositions of brief §14 + §14a)

| # | Question | Decision |
|---|---|---|
| D1 (Q1) | Units | Normalized for the trailer slice; `Units`/`ScaleMetersPerUnit` columns ready; metres arrive with the phase-6 site plan. |
| D2 (Q2) | 2D vs 2.5D | Pure 2D aperture model. Every opening is an aperture; `SillHeight`/`HeadHeight` columns exist, nullable, unused by the slice-1 resolver (documented, not consumed). |
| D3 (Q3) | Primary vs alternate | `SceneAssets.Prompt` stays hand-authored; the primary vantage is a separate named image. |
| D4 (Q4/Q17) | Actor vantage | Operator picker in the RP workspace (staged direction); clears by node mismatch; keyed on `Character.Id`; no default. Model-request setter = later phase. |
| D5 (Q5) | Vantage count | As many as the operator wants; `VantageId` (GUID) is the stable key; `(LocationNodeId, Name)` unique. |
| D6 (Q6) | Room prose | Room `NarrativeDescription` stays canonical on the node; the sheet's `viewContext` is vantage-only prose. |
| D7 (Q7) | Outdoor | Authored path stops first; computed site plan later within phase 6. |
| D8 (Q8) | RAG/MCP | Deferred; not in this plan. |
| D9 (Q9) | Migration | One-off `import-layout` via DbQuery + validator; no background sync. |
| D10 (Q10) | Flags | `RolePlayFeatureFlags:EnableViewContext`, `SceneImageFeatureFlags:EnableVantagePicker`; both default false. |
| D11 (Q11) | Kitchen table | Resolved 2026-10-31 (sheet JSON authoritative). |
| D12 (Q12) | Sheet geometry | Schema v2 with coordinates and aperture extents; prose demoted to notes. **Phase-2 blocker resolved by this decision.** |
| D13 (Q13) | Missing tables | Exterior zones, paths, path stops added; cross-node visibility via anchor ownership + frame-list references. |
| D14 (Q14) | Prose vs facts | Resolver owns facts only; rows own authored prose; validator cross-checks; regeneration is an explicit operator action. |
| D15 (Q15) | Validator home | The existing compiler path + `SceneImagePromptContractValidator` gains the geometry rules; no second validator. |
| D16 (Q16) | Trim order | `Setting` > `Scene` > `Hidden vantage` > `View` > `Other locations`. |
| D17 (Q19) | Dead parameters | `timeOfDay`/`eyeHeight` removed from the MVP API. |
| D18 (Q20) | UI-backed config | Vantages tab in `LocationStudio.razor` over persisted rows; sheet import is seed-only. |
| D19 (Q21) | Consistency | 7 trailer + 1 site vantage; acceptance phase-tagged; flags named above. |

## 7. Acceptance criteria (phase-tagged)

| # | Criterion | Phase |
|---|---|---|
| 1 | Sliding-doors view: deck, lawn, other trailer's sliders/deck, its bay with BBQ/lawn chair/blue cooler, its bedroom window with wood chopping, clothesline, gardens; kitchen behind camera, absent from `imagePrompt`. | 3 |
| 2 | Second-La-Z-Boy view: bay frame/curtains + other trailer's bay/BBQ/chair/cooler in frame; TV, couch, first chair behind camera, absent from `imagePrompt`. | 3 |
| 3 | Shower path view: ordered 2–4 stop sequence describing the walk; shower block behind the camera. | 6 |
| 4 | Impossible view: bedroom → living room returns `Impossible` with reason (opposite ends, no shared opening, T-junction/kitchen between); the RP prompt never invents the sightline. | 3 |
| 5 | No off-frame leakage: no compiled vantage prompt names a `behindCamera`/`offFrame` room, compass term, or person; validator enforces with one retry then named refusal. | 4 |
| 6 | RP fallback: flag off or no vantage → `CurrentLocationSlot` output byte-identical to today (snapshot test). | 5 |
| 7 | Per-actor: two actors in one location hold different vantages and get different `View:` blocks; the voyeur gate works independently. | 5 |
| 8 | Authoring: `validate-layout` reports unknown node/anchor/opening as a named error; drift is reported, never silently overwritten. | 2 |
| 9 | World path: shower→other-trailer returns the ordered stop sequence. | 6 |
| 10 | Tests: resolver geometry/occlusion, prompt-slot snapshots, importer/validator, no-vantage regression, per-actor identity. | all |

## 8. Design review note for the operator

All nineteen open questions now carry dispositions (§6). Three need operator awareness, not action:

1. **D12 makes the sheet schema v2 the import format.** Anchor coordinates will be derived from the
   existing prose positions and marked `estimated: true` where uncertain — review them after phase 1.
2. **D4 means vantages never apply implicitly.** An actor sees a `View:` line only after you pick a
   vantage for them in the RP workspace. If you want a location default later, that is a new decision.
3. **D14 means geometry never rewrites your prose.** "Regenerate draft from geometry" produces a draft
   you edit and save; the validator only *rejects* contradictions, it never silently fixes them.
