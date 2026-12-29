# D-601 — the facade cover: diagnosis and plan (session `227283c1`)

**Status:** IMPLEMENTED (code + content + `drama-core@2.0.37` seeded + `party.json` applied to dev DB; publish/restart and live operator-session acceptance owed).
**Origin:** the operator walked session `227283c1-4353-437a-9c53-f5027c820e1f` and found the facade encounter does not work as designed.
**Authority:** the session journal and the code are the evidence; this page is the index. Every claim is tagged `[journal]`, `[code]` or `[inference]`.

### Implementation record (2026-12-29)

- **Code correction to §3.4:** `[code: FinishMoveSelector.ActFamilyOf, ActStaging.Select]` `act.breast` (`2d`) returns `null` from `ActStaging.FamilyOf`, so `ActStaging` did not run at step 6; the second move was caused by `cover.pair.take` having `FacadeSightline == null` (letting prose choose the alcove from its brainstorm menu) followed by step 6's `FacadeCoverClause` commanding a move to `living-room.couch-back-hearth`.
- **Workstream A (DiscoverRisk + viable-cover relocation):** required `CoverZone.DiscoverRisk` (0–100) + `DiscoverRiskNote`, persisted `EngineSettings.exposureRisk.hardCeilings.maxCoverDiscoverRisk` (`60`), `PayloadSchemaValidator`, `LocationStudio.razor`, `DramaKindDescriptors`, all 44 `party.json` zones authored (added `living-room.drinks-sideboard` risk 25; `couch-back-hearth` 85 ruled out), `RoomGraph.ReadFacadeForAudience`/`HasViableCoverZone`, and `LocationMap` (`relocation: "covered"`; empty destination naturally derives `Private`).
- **Workstream C (classification):** `RoomGraph.FacadeFamily`/`FacadeFamilyForCode`/`HidingPartsOf` map `2a`/`2d` → `UpperBodyActFamily` (`upper-body`/`whole-body`) and `2b` + all grinding (`1g`/`2e`/`4c`) → `FullBodyActFamily` (`whole-body`).
- **Workstream B (single move + pinning + clean take-cover):** `SceneBriefBuilder` resolves `FacadeSightline` on `cover.pair.take`/`frame.cover.take`, `ContractBuilder.FacadeTakeCoverClause` names the zone, `StateCommitter` stamps real `kind`/`zoneId`/`scope`, `EncounterFrame.CoverZoneId` pins subsequent acts, `ContractBuilder.FacadeCoverClause(..., alreadyAtCover: true)` + `ActStaging.FacadeCoverContinuationClause` + upright cover-aware `ActStaging` (`Standing Close` for `3a`) prevent second moves; `cover.pair.take.md` and `frame.cover.take.md` rewritten to concrete LLM directives.
- **Workstream D (live risk):** added `facade.near-catch.md` (`colocated(husband, wife)` + `scope: 'facade'` → `Public` `near-discovery {how: 'saw'}`) and wired `DiscoveryObservation` (spatially grounded on authored `RoomGraph` sightlines) → `AwarenessPass`.
- **Verification:** build 0 errors; targeted 20-class union **481/481 passed** (0 failed, 0 skipped; incl. `FacadeCoverD601Tests` 17/17); `DramaFolders_HaveNoFallbacks` **0 new findings** (6 pre-existing untouched worktree hits separate); `drama-core@2.0.37` (986 entries, `905b73c3...`) seeded (`inserted=1`, `upgraded=5`) and `party.json` applied (`12 written, 1 already current`). **Next:** publish/restart (separate approval) + new operator session.

---

## 1. The session

`227283c1-4353-437a-9c53-f5027c820e1f`, scenario **The Party** (`a3f6e87d-a6b0-4161-9888-efec7db35039`), Running, created
`2026-12-29T04:16:28Z`, head **8**, all nine steps committed `[journal: DramaSessions]`. Cast: **Becky** (wife, 50),
**Dean** (other man, 45), **Ken** (husband, 51, persona, present and never turning); background host, Graham, Priya,
Dana, guests `[journal: Scenarios.PayloadJson]`.

The encounter `enc:5:1` opened at step 5 by `cover.pair.take` — a **covered facade** in the living room, policy
`public.covered.brief`, axes Public/Covered/Outsider/Brief/Spontaneous/One, act budget 2, `AllActiveMenMustFinish`,
husband role Outsider, cover zone `living-room.couch-back-hearth` `[journal: DramaFacts step 5]`. Acts: `2d` breast
(step 6), `4c` grind (step 7); finish at step 8 (Dean on her tits, place "On Tits"); scene closed on satiety
`[journal: DramaFacts steps 6–8]`. The manager's intent was constant across steps 3–8: encounter / with Dean /
outcome finish / secrecy concealed / urgency 1 `[journal: PlanJson agentDirection]`.

## 2. What the night played, and the two moves

- **Step 5 — the cover beat.** `cover.pair.take` wrote `cover {kind: table, scope: facade}` and the prose staged the
  pair in the **alcove behind the chimney breast** — "a foot of brick and plaster between her and the hearth"
  `[journal: RendersJson step 5]`. This is the move the cover beat is supposed to be.
- **Step 6 — the first act moved them again.** `act.breast` re-staged them **behind the long couch's back**: "dropped
  down together behind the long couch's back… The back of the couch stood between them and Ken at chest height. His
  shoulders showed above it" `[journal: RendersJson step 6]`. A second move, from the alcove to the couch.
- **Steps 7–8 — behind the couch.** The grind rearranged them within the same spot (him against the couch base, her
  straddling him on the boards); the finish stayed there `[journal: RendersJson steps 7/8]`.

The journal's cover kind (`table`) never matched the prose's staging (couch-back / alcove) — a labelling mismatch the
gate never caught `[journal: DramaFacts step 5 vs RendersJson steps 5–8]`.

## 3. The diagnosis — what the engine did, and why

### 3.1 The cover gate and the data it reads

The gate is `EvaluateSharedCover` → `RoomGraph.ReadFacadeForAudience`: for each act in a facade scene it reads the
act's facade family, gathers the audience (everyone outside the pair), and keeps only a cover zone whose authored
`Covers` list contains a part the act's family must hide, with enough capacity, and a blocked/partial sightline from
every audience vantage `[code: EncounterLegalityEvaluator.cs:281-340; RoomGraph.cs:246-343]`.

The data is there. Each `CoverZone` is authored with `Height` (waist/chest), `Covers` (the parts it hides), `Opacity`,
`MaxCoveredParticipants` `[code: ScenarioSetup.cs:209-221]`. The Party's living room carries them: the dining table is
`height: waist, covers: [lap, lower-body, seated-act]`; the couch-backs are `height: chest, covers: [lap,
lower-body, seated-act], maxCoveredParticipants: 3`, with the note "a thirty-four-inch back; a couple on the floor
behind it is hidden to the shoulders from the couch side, with the heads over the back" `[content:
room-graph/party.json]`. There is also a place-level `EncounterRisk` (0–100, the cost of being seen) and `RiskNote`
`[code: ScenarioSetup.cs:184-191]`.

### 3.2 Break one — the breast act was never classified as a chest act

`HidingPartsOf` maps an act family to the parts it must hide: `manual`/`oral` → `[lap, lower-body]`; `grinding` →
`[lap, standing-grope]`; warm-up → `[lap, lower-body, standing-grope]`; face-level → `[faces, whole-body]`
`[code: RoomGraph.cs:549-561]`. There is **no `"breast"` case**. So `act.breast` (code `2d`) falls through
`FacadeFamily` to the warm-up branch — rung ≤ 2 becomes `WarmUpFamily`, which needs only `[lap, lower-body,
standing-grope]` `[code: RoomGraph.cs:475]`. The couch-back covers `lap` and `lower-body`, so the gate said "hidden"
and let the breast act through. But the breast is chest-height contact — the couch-back's own note says the heads go
*over* the back. The act's family was never mapped to the parts it actually exposes, so a chest-height cover looked
sufficient when it was not.

### 3.3 Break two — the floor-hide is invisible to the data

The gate reads the cover *fact* (`kind: table`, zone `couch-back-hearth`) and the zone's authored `Covers`/`Height`.
It never sees that the prose put them **down on the floor behind** the couch. The discover-risk of being flat on the
floorboards in a room full of standing people is not a value anything reads — so the model had no reason to reject
it. That is the missing attribute: a discover-risk value on the cover/room data that eliminates the floor-hide as a
model option when the risk is too high.

### 3.4 The staging moved them twice, because the act re-derives its position

`ActStaging.Select` picks the position from the act's own identity (code, family, mechanics body) filtered against the
room's surfaces — it never reads where the previous beat left the pair `[code: ActStaging.cs:76-164]`. The only
continuity link is D-505, which holds them in place only when an act is already open *and* the previous staging equals
this beat's `[code: ContractBuilder.cs:1047-1051]`. Neither held at step 6 (the breast act was new; the stagings
differed), so the entry clause fired and the prose moved them from the alcove to the couch. The grind did not move
them only because its staging coincidentally chose the same couch spot.

## 4. The rulings, as discussed (with the operator's corrections)

1. **The facade is not "crouch behind furniture."** In *this* situation — the crowded party room, the husband present
   — the pair should have remained standing, not gone down on the floor behind a couch. This is **situation-specific,
   not a universal facade rule**, and carries **no MUST BE STANDING clause**. *(The operator corrected an earlier
   over-generalisation that said "the facade is standing.")*
2. **The act set is not a fixed list.** It is whatever the **actual cover** can hide. Touch and below-the-waist
   manuals survived because the couch-back hides them; breast and grind failed because it does not. *(The operator:
   "IT DEPENDS ON THE ACTUAL COVER.")*
3. **The grind is classified like kissing and missionary** — not impossible, but it needs a cover that can hide two
   bodies pressed together. It is refused here because *this* cover (a low couch-back) cannot, not because grinding is
   too obvious.
4. **The floor-hide should not be allowed in a crowded room** — the risk is too high. A **discover-risk attribute** on
   the cover/room data eliminates it as an option for the model. In another room or cover the floor-hide may be fine;
   the attribute decides.
5. **The data should already be there.** The cover zones already carry `Height`/`Covers`; what is missing is the
   discover-risk value and the correct chest-level classification.

## 5. The plan

The operator's two main issues, in their words: **(1) it moved from where the take-cover took them**, and **(2) they
hide and layed down behind a couch**. The plan fixes those two first. The chest-level classification and the live risk
are supporting changes that fall out of the same diagnosis, not separate goals.

### Main issue 1 — the move

The cover beat is *the* move; the act continues from where the cover placed them, standing — no second move.
Generalise the D-505 continuity so a new act picks up the cover beat's placement instead of re-deriving a position and
relocating. Site: `ActStaging` / `ContractBuilder`. Class: component.

### Main issue 2 — the floor-hide

They hid and lay down behind a couch. A **discover-risk attribute** on the cover/room data eliminates the floor-hide as
a model option when the risk is too high; the model never sees it as available when the attribute rules it out. In
another room or cover the floor-hide may be fine — the attribute decides. Site: cover/room data (`CoverZone` / place)
+ the selector that reads it. Class: data-model + component.

### Supporting changes (fall out of the same diagnosis)

- **Chest-level classification.** The breast act (and other chest-level acts) get their real hiding parts, so a
  chest-height cover fails them. Add the missing `"breast"` case to `HidingPartsOf` and map `act.breast` to it in
  `FacadeFamily`. Site: `RoomGraph`. Class: component.
- **Live risk.** The near-discoveries nearly catch them, the husband's suspicion climbs, and "not seen" is never
  settled. Site: `DiscoveryObservation` / `AwarenessPass` / the `discovery.*` storylets. Class: component/content.

**Tests:** one per changed decision — the chest-level classification (P1), the discover-risk elimination (P2), the
continuity rule (P3), the risk raise (P4). Targeted `--filter` runs only; pre-existing reds reported separately.

**Trail:** record P2–P4 as rulings in `DECISIONS.md` (append-only; D-601 already carries R1/R2 and the corrections);
backlog item (next free number) with the evidence, the tests and the open acceptance; re-manifest + seed the pack
(`drama-core@2.0.37`); re-stamp `HOLISTIC-STATE` §2/§4 and update the design doc the change contradicts, in the same
pass.

**Acceptance is a new session** on the republished build: a facade encounter that opens standing, never moves twice,
offers only the acts the actual cover can hide, and where the risk of being seen is live.

## 6. Open questions for the operator

- **P2's home:** does the discover-risk attribute live on the `CoverZone` (each authored cover carries its own value),
  or on the place / the encounter frame? The data already carries `Height`/`Covers` per zone and `EncounterRisk` per
  place; the attribute should sit where the model reads it.
- **P1's scope:** which acts are chest-level and need the new classification — breast only, or neck/kiss too (they are
  already face-level)? Confirm the exact set before the gate is written.
- **P3's reach:** does the continuity rule apply to every act after a cover beat, or only to the first act of the
  encounter?