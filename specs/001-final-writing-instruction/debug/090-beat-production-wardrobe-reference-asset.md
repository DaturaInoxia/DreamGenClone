# 090 — Beat production rejected the wardrobe reference the assembler itself bound

**Report**

- Session: `0b960363-0d3a-4891-afbd-913bd87280d4`
- Studio route: `/roleplay/studio/0b960363-0d3a-4891-afbd-913bd87280d4/2f900ba3-051e-4a0b-9159-6b826903a1b7`
- Failed plan: `ef1c9106-c1d1-43e7-9f56-821b9952f424` (catalogue `dedd2458-23c7-4a2b-9d7e-7b9ad7616b49`,
  Beat `b1` "The Axe Falls Silent"), status `Failed`
- Error: `scene_beat_production_output_invalid` — "Reference 'wardrobe-p0' cannot invent source records or assets
  during analysis."
- Pass trace: structure 03:16:49–03:17:21Z, spoken 03:17:21–03:17:51Z, continuity 03:17:21–03:17:48Z — all
  `Complete`, so the failure was in validation, not in a model pass.
- Same error on 2026-11-13 for the same session, plans `f2713698` (b1), `36768185` (b2), `a66d0773` (b4),
  `b1486eee` (b5), `3e66f694` (b6). Every one of those snapshots has
  `p0 wardrobeAssetId = c0b80d2239c44a43a56775e51313da57`; `p1`/`p2` are null.

**Analysis**

Beat production does not ask a model for `typedReferences`. The handler runs three LLM passes (structure, spoken,
continuity) and then `SceneBeatProductionAssembler` computes the canonical JSON, including
`wardrobe-{profileKey}` with `assetId` taken from `SceneBeatCatalogueProfileSnapshot.WardrobeAssetId`
(B-196 §5.2): the character's linked, approved wardrobe item, resolved upstream by the catalogue builder.

`SceneBeatProductionParser.ParseReference` still enforced the pre-assembly contract rule — "sourceRecordId and
assetId must be null during analysis" — and threw for any non-null `assetId`. The assembler is the only producer of
this JSON, so the plan failed deterministically for every participant whose character has a linked wardrobe item,
with no model involvement. The full-plan `SystemPrompt` still documented the same stale rule.

**Plan**

Validate lineage instead of forbidding the field: `sourceRecordId` must stay null, and `assetId` is accepted only
on a `WardrobeContinuity` reference with a participant subject, and only when it equals the wardrobe asset the
immutable source snapshot itself supplies for that participant. Everything else still fails by name. Correct the
contract sentence.

**Resolution**

- `SceneBeatProductionParser.ResolveReferenceAssetId` (new): rejects a non-null `sourceRecordId`; rejects an
  `assetId` on any role other than `WardrobeContinuity`; resolves the subject profile and rejects an `assetId` that
  differs from `profile.WardrobeAssetId`; otherwise projects the asset onto `TypedMediaReference.AssetId`.
- `SceneBeatProductionContract.SystemPrompt`: typed references are assembled by the application; `sourceRecordId`
  stays null and `assetId` may name only the participant's linked wardrobe item from the snapshot.
- Regressions: `SceneBeatProductionParserTests` — accepts the snapshot-supplied wardrobe asset, rejects a different
  wardrobe asset, rejects an asset on a non-wardrobe role, rejects an invented source record.
  `SceneBeatProductionPlanJobHandlerTests.Handle_SnapshotBoundWardrobeReferenceCompletesPlan` — the full
  assemble → parse → persist path with a wardrobe-bound `p0` completes and stores `dress-1`.

**Validated**

- [x] The new handler regression failed before the fix with the reported message, then passed.
- [x] Targeted suites (parser, handler, assembler/wardrobe binding, contract): 44 passed, 0 failed.
- [x] Beat / moment / wardrobe surface: 315 passed, 0 failed.
- [x] Full `DreamGenClone.Tests`: 6731 passed, 21 skipped, 1 failed. The failure is
  `PromptSuiteCameraClauseTests.EveryCatalogPromptNamesAFramingAndAnAngle` (57 fields in the untracked
  `dean-lora-validation` prompt fixtures name no camera framing) and touches no beat-production code.
- [x] Republished to release `20261119-100149-beat-production-wardrobe-reference` and restarted at
  `http://localhost:5177` (PID 6608, HTTP 200). The deployed assembly carries the new validation branch.
- [ ] Live re-run of Beat `b1` not performed (it spends a provider generation); retrying from the Studio now
  runs against the fixed bits.

