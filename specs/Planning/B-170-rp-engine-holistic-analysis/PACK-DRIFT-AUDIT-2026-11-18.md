# Pack drift audit — `content/drama` vs HEAD

**Date:** 2026-11-18 (local) / 2026-11-19T00:54Z (pack)
**Repo:** `D:\src\DreamGenClone`
**Scope:** read-only audit. No source, converter, or pack file was modified, regenerated, or built. The only file written is this report.
**Question:** the 2026-11-18 regeneration (pack hash `18035248a211ac0a465e7efb12c1e45a595e200a2ef0d4f8e659114a4da7ba76`, 432 entries) was meant to add only `DimensionDefinition/agent.appeal` + an `appeal` range on 28 `CharacterPreset` payloads. It also changed 11 `FactType`, 29 `Storylet`, emitted 4 new `DriftRule` and 1 new `Storylet`. Account for every one.

---

## 0. Verdict in one paragraph

All 74 changed/new entry files are accounted for. **Every one of them is produced by uncommitted converter work in the working tree**; exactly one also carries a genuine DB-side addition — the `FactType/encounter-completed` provenance id `exv3-semencountercompleted` — and that row is a required hand-repair, not stale data. The 4 new `DriftRule`s and the new `Storylet` are code-defined content from the crossover change set (`DriftRuleConverter`, `AgendaStoryletConverter`), not stale DB rows. `pack.json` and `content/drama/working/session.db` are generated artefacts. Nothing is unexplained.

Consequence: the committed pack at HEAD is **not reproducible from HEAD**. A fresh clone + regenerate with HEAD converters would produce the *old* pack hash (`2f6cb703…`, 426 entries), not this one. The working tree is ahead of HEAD by two uncommitted change sets: (1) the appeal work and (2) a larger crossover/propensity/approach change set. The DB catalog (`DramaCatalogEntries`) is **downstream** of the pack and already matches the working pack exactly — it is not the source of the drift the worker suspected.

---

## 1. What the pack now contains (verified)

| Fact | HEAD | Working tree |
|---|---|---|
| `pack.json` `createdUtc` | `2026-11-11T23:10:48.3111424Z` | `2026-11-19T00:54:04.2143974Z` |
| `packVersion` | `1.2.2` (unchanged) | `1.2.2` (unchanged) |
| `entryCount` | 426 | **432** |
| `packHash` | `2f6cb7031da4a917b5da469a14f95ee65b1f8c6efb349a5ad4d9432b5db9a9df` | `18035248a211ac0a465e7efb12c1e45a595e200a2ef0d4f8e659114a4da7ba76` |

I recomputed the manifest from the 432 files using the production algorithm (`ContentPackFormat.ComputePackHash`: SHA-256 over the sorted per-entry payload hashes, and per-entry payload hash = SHA-256 of the JSON block only):

```
entries=432  computedPackHash=18035248a211ac0a465e7efb12c1e45a595e200a2ef0d4f8e659114a4da7ba76
```

So the pack on disk is internally consistent: 432 entries, correct hash. Per-kind counts (working vs HEAD):

| Kind | HEAD | Now | Δ |
|---|---:|---:|---:|
| ArcRecognizer | 3 | 3 | 0 |
| BoundaryRule | 2 | 2 | 0 |
| CharacterDefinition | 12 | 12 | 0 |
| CharacterPreset | 42 | 42 | 0 |
| CompatibilityRule | 6 | 6 | 0 |
| DimensionDefinition | 61 | **62** | +1 |
| DriftRule | 9 | **13** | +4 |
| EngineSettings | 1 | 1 | 0 |
| FactType | 74 | 74 | 0 |
| GenesisRule | 18 | 18 | 0 |
| IntensityRung | 5 | 5 | 0 |
| OriginType | 15 | 15 | 0 |
| ReasonDefinition | 4 | 4 | 0 |
| RoleDefinition | 4 | 4 | 0 |
| ScenarioSetup | 2 | 2 | 0 |
| Storylet | 144 | **145** | +1 |
| TempoBounds | 4 | 4 | 0 |
| TendencyBundle | 9 | 9 | 0 |
| TimeframeProfile | 2 | 2 | 0 |
| VerifierPolicy | 1 | 1 | 0 |
| Vocabulary | 6 | 6 | 0 |
| WritingStyle | 2 | 2 | 0 |
| **Total** | **426** | **432** | **+6** |

`git status --porcelain content/drama` = **76 paths**: 70 modified + 6 untracked, i.e. **74 entry files** (68 modified + 6 new), plus `pack.json` and `working/session.db`. Breakdown of the 74 entry files:

| Kind | entry files differing | payload changed | provenance-only | new |
|---|---:|---:|---:|---:|
| CharacterPreset | 28 | 28 | 0 | 0 |
| DimensionDefinition | 1 | 1 | 0 | 1 |
| FactType | 11 | 1 | 10 | 0 |
| Storylet | 30 | 29 | 1 | 1 |
| DriftRule | 4 | 4 | 0 | 4 |
| **Total** | **74** | **63** | **11** | **6** |

`packHash` is computed over payload hashes only (`ContentPackFormat.ComputePackHash`), so the 11 provenance-only file changes do **not** move the hash. The hash delta is entirely the 63 payload changes + 6 new entries.

---

## 2. Classification key

The task's buckets mix cause and effect; I use them as follows and say which is which per entry.

| Tag | Meaning |
|---|---|
| **A (payload)** | Payload change caused by an **uncommitted converter change** in the working tree. Cite: converter file + line/hunk. |
| **A (source)** | File changes only in `## Source`/provenance because of an uncommitted converter change; payload hash unchanged. |
| **B (source)** | Provenance change because the **dev DB has a row the committed pack did not have**. Here: only the `exv3-semencountercompleted` mapping. |
| **C (artefact)** | Generated artefact only: `createdUtc`/`packHash`/`entryCount`, or the working DB copy. |
| **D** | Unexplained. **None.** |

---

## 3. Full inventory, per kind

### 3.1 `CharacterPreset` — 28 entries, all **A (payload)**, all intended appeal work

Every one of the 28 changed presets differs by **exactly one appended range** — `{"path":"appeal","min":…,"max":…}` — and by **nothing else**. I verified this mechanically: remove the `appeal` range from the working payload, and the remaining ranges array (order, paths, min/max) and every other top-level field are identical to HEAD (`bad=0` across all 28).

| # | Entry | `appeal` range added | Class |
|---:|---|---|---|
| 1 | `CharacterPreset/bg.guest` | 45–65 | A (payload) |
| 2 | `CharacterPreset/bg.host` | 50–68 | A (payload) |
| 3 | `CharacterPreset/bg.observant-friend` | 55–70 | A (payload) |
| 4 | `CharacterPreset/bg.reveller` | 45–65 | A (payload) |
| 5 | `CharacterPreset/husband.caring` | 40–65 | A (payload) |
| 6 | `CharacterPreset/husband.confident` | 55–80 | A (payload) |
| 7 | `CharacterPreset/husband.controlling` | 45–68 | A (payload) |
| 8 | `CharacterPreset/husband.distracted` | 30–50 | A (payload) |
| 9 | `CharacterPreset/husband.inexperienced` | 30–52 | A (payload) |
| 10 | `CharacterPreset/husband.oblivious` | 25–45 | A (payload) |
| 11 | `CharacterPreset/husband.resentful` | 28–48 | A (payload) |
| 12 | `CharacterPreset/husband.watchful` | 45–65 | A (payload) |
| 13 | `CharacterPreset/om.awkward` | 25–45 | A (payload) |
| 14 | `CharacterPreset/om.charmer` | 72–92 | A (payload) |
| 15 | `CharacterPreset/om.dominant` | 68–88 | A (payload) |
| 16 | `CharacterPreset/om.eager` | 55–75 | A (payload) |
| 17 | `CharacterPreset/om.experienced` | 65–85 | A (payload) |
| 18 | `CharacterPreset/om.nice-guy` | 40–60 | A (payload) |
| 19 | `CharacterPreset/om.rival` | 58–78 | A (payload) |
| 20 | `CharacterPreset/om.vulnerable` | 40–60 | A (payload) |
| 21 | `CharacterPreset/wife.calculating` | 70–92 | A (payload) |
| 22 | `CharacterPreset/wife.confident` | 65–90 | A (payload) |
| 23 | `CharacterPreset/wife.conflicted` | 40–65 | A (payload) |
| 24 | `CharacterPreset/wife.curious` | 55–80 | A (payload) |
| 25 | `CharacterPreset/wife.devoted` | 55–80 | A (payload) |
| 26 | `CharacterPreset/wife.drifting` | 40–65 | A (payload) |
| 27 | `CharacterPreset/wife.reserved` | 35–60 | A (payload) |
| 28 | `CharacterPreset/wife.uninhibited` | 65–90 | A (payload) |

Converter evidence: `DreamGenClone.Infrastructure/RolePlay/Drama/Migration/CharacterPresetConverter.cs:427` (`Ap`), `:429` (`AppealByPresetId`, all 28 ids), `:489`–`:495` (`MergeExtras` appends `appeal` only when the range is absent). Supporting registry change: `DreamGenClone.Domain/RolePlay/Drama/Catalog/DimensionRegistry.cs:26` adds `appeal` to `AgentDims`. Design sanction: `specs/Planning/B-170-rp-engine-holistic-analysis/ARCHITECTURE-V2.md` §10.1 (amended 2026-11-18) — *“`agent.appeal` is a scored agent dimension (0-100) … seeded at genesis from the character's personality preset, which authors an `appeal` range per preset … fixed for the session: no S2 drift rule writes it.”*

Open content question (not a drift defect): **14 of 42** presets have **no** `appeal` range — all six `marriage.*` and all eight `sexself.*` presets. They are untouched by this regeneration. If any character can be built from only those layers, genesis has no appeal source for them. See §6.

### 3.2 `DimensionDefinition` — 1 entry, new, **A (payload)**, intended

| Entry | Change | Class |
|---|---|---|
| `DimensionDefinition/agent.appeal` | New entry. Payload `{"path":"agent.appeal","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Genesis"],…}`. Note: `Drift` is deliberately **excluded** from `writableBy` (appeal is fixed at genesis; only an `Effect` may write it). | A (payload) |

Converter evidence: `DimensionDefinitionConverter.cs:26` adds `"appeal"` to the path list; `:78`–`:91` special-cases `writableBy` for `agent.appeal` to `[Effect, Genesis]` (every other dimension keeps `[Effect, Drift, Genesis]`). Design sanction: ARCHITECTURE-V2 §10.1(i).

### 3.3 `FactType` — 11 entries: 10 **A (source)**, 1 **A (payload)**, 1 of the 10 also **B (source)**

The 11 changes split cleanly into provenance regrouping (no payload change) plus one curated-effects payload change. I verified the payload hashes: **only `tension-spike` has a different payload**; the other ten payloads are byte-identical to HEAD.

| # | Entry | Diff vs HEAD | Payload | Class |
|---:|---|---|---|---|
| 1 | `FactType/desire-spoken` | `## Source` 29 lines → 25: 11 event-mapping rows collapse to 7 contribution groups; no ids added/removed | unchanged | A (source) |
| 2 | `FactType/emotional-surrender` | 41 → 37; 12 rows → 8 groups; no id change | unchanged | A (source) |
| 3 | `FactType/encounter-completed` | 3 → 3; the single event line now names **`exv2-semencountercompleted,exv3-semencountercompleted`** | unchanged | **B (source)** for the new id + A (source) for grouping |
| 4 | `FactType/exclusion-felt` | 13 → 9; 9 rows → 5 groups; no id change | unchanged | A (source) |
| 5 | `FactType/excuse-cover` | 21 → 17; 12 rows → 8 groups; no id change | unchanged | A (source) |
| 6 | `FactType/focus-shift` | 22 → 18; 12 rows → 8 groups; no id change | unchanged | A (source) |
| 7 | `FactType/forbidden-touch` | 28 → 24; 12 rows → 8 groups; no id change | unchanged | A (source) |
| 8 | `FactType/near-discovery` | 28 → 24; 11 rows → 7 groups; no id change | unchanged | A (source) |
| 9 | `FactType/resistance-breaks` | 27 → 23; 11 rows → 7 groups; no id change | unchanged | A (source) |
| 10 | `FactType/seduction-push` | 26 → 22; 11 rows → 7 groups; no id change | unchanged | A (source) |
| 11 | `FactType/tension-spike` | 20 → 16; 12 rows → 8 groups; **plus** `effects` gains `add(agent(a).disposition.boundaryFirmness, -0.4)` and `add(agent(a).disposition.conscience, -0.25)` | **changed (effects)** | **A (payload)** |

Converter evidence: `EventTypeConverter.cs:328`–`:333` now emits one provenance line per *contribution group* via `MigrationCommon.LegacyGroup` (`MigrationCommon.cs:26`); `GroupByContribution` at `EventTypeConverter.cs:379` groups on direction, delta, confidence bounds, reason code, attribution key, sort order and description (i.e. identity columns `Id`/`ThemeId` are ignored, content columns are not). `EventTypeConverter.cs:187`–`:195` adds `CuratedEffects["tension-spike"] = [boundaryFirmness -0.4, conscience -0.25]`, applied at `:322`.

DB check that the regrouping is arithmetic, not new data — `RPThemeSemanticEventMappings` (166 rows, 48 events):

| Event | rows | distinct contributions | pack Source: mapping lines |
|---|---:|---:|---:|
| desire-spoken | 11 | 7 | 7 |
| emotional-surrender | 12 | 8 | 8 |
| encounter-completed | 2 | 1 | 1 |
| exclusion-felt | 9 | 5 | 5 |
| excuse-cover | 12 | 8 | 8 |
| focus-shift | 12 | 8 | 8 |
| forbidden-touch | 12 | 8 | 8 |
| near-discovery | 11 | 7 | 7 |
| resistance-breaks | 11 | 7 | 7 |
| seduction-push | 11 | 7 | 7 |
| tension-spike | 12 | 8 | 8 |

Every group count matches the new file exactly, and the union of ids in the DB matches the union in both HEAD and the new files (`addedIds` empty for all ten except encounter-completed). So for ten of eleven entries the *DB rows are unchanged* since HEAD; the file changed because the converter now dedupes provenance.

**The one real DB-side difference.** `encounter-completed` has two mapping rows, identical in every content column and differing only in `Id`/`ThemeId`:

| Id | ThemeId | EventId | Direction | Delta | Conf | ReasonCode | AttributionKey | SortOrder | Description |
|---|---|---|---|---|---|---|---|---:|---|
| `exv2-semencountercompleted` | `exhibitionism-v2` | `encounter-completed` | neutral | 0 | 0.85–1 | `encounter_peak_reached` | `multi-encounter-boundary` | 100 | A sexual encounter concludes. |
| `exv3-semencountercompleted` | `infidelity-brief-disappearance-v3` | `encounter-completed` | neutral | 0 | 0.85–1 | `encounter_peak_reached` | `multi-encounter-boundary` | 100 | A sexual encounter concludes. |

`exv3` is not in the HEAD pack (HEAD has only `exv2` on that line; the old converter wrote one line per row, so it would have shown both had it existed on 2026-11-11). It was added by the hand-repair script `DreamGenClone.DbQuery/queries/fix-infidelity-brief-disappearance-v3-encounter-completed-mapping.sql` (untracked, dated 2026-11-13), backed up and annotated on 2026-11-18: `_RPThemeSemanticEventMappingsBackup.BackupReason` = *“delete reverted 2026-11-18: row restored byte-identical after RolePlayEngineService.EnsureEncounterCompletedMappingAsync was found to require it for theme infidelity-brief-disappearance-v3; kept as an audit copy”*. **This is a wanted row, not a stale one.**

### 3.4 `Storylet` — 29 modified + 1 new = 28 modified payload + 1 modified source-only + 1 new payload

These are all `AgendaStoryletConverter` changes. The converter no longer hand-authors a propensity per beat; it derives one from the beat's semantic event's `RPThemeSemanticStatMappings` rows (`AgendaPropensityDerivation.cs`, new untracked file; formula `clamp(mean(sign-corrected dimension/100), 0, 1)`), and it changes several preconditions/effects. The `## Source` detail of every agenda beat also gains `; semantic-event <event>` (`AgendaStoryletConverter.cs:741`).

**Cross-check that this is converter behaviour, not DB drift.** For 27 of the 29 beats I compared the dimensions named in the new propensity against the dimensions named in the *HEAD* `FactType` effects for the same semantic event (the FactType effects are generated from the same `RPThemeSemanticStatMappings` rows). They match exactly, `extra=[] missing=[]` for every beat except the two keep-distance beats, whose extra `boundaryFirmness`/`conscience` terms come from the hand-written gate (§ below), not from a DB row. That proves the stat-mapping rows behind the propensities are unchanged since HEAD for those events.

| # | Entry | Changed fields (payload) | Class | Review? |
|---:|---|---|---|---|
| 1 | `Storylet/bg.games` | propensity: `0.4 + fact terms` → `clamp((sex.libido/100 + (1-impulseControl/100))/2,0,1)` | A (payload) | yes, odds |
| 2 | `Storylet/bg.gossip` | propensity → same derived shared/desire expression | A (payload) | yes, odds |
| 3 | `Storylet/bg.host` | propensity → `clamp(disposition.conscience/100,0,1)` | A (payload) | yes, odds |
| 4 | `Storylet/bg.notice` | propensity → `clamp(sex.libido/100,0,1)` | A (payload) | yes, odds |
| 5 | `Storylet/bg.retire` | propensity → `clamp(1-libido/100,0,1)` | A (payload) | yes, odds |
| 6 | `Storylet/husband.check-in` | propensity → conscience; preconditions `together(husband,wife)` → `present(husband) and present(wife)`; effects `[]` → `[move_to('husband','wife')]` | A (payload) | **yes** |
| 7 | `Storylet/husband.confront` | propensity → selfRegard; preconditions → `present…`; effects `+move_to` | A (payload) | **yes** |
| 8 | `Storylet/husband.couple-time` | propensity → conscience; preconditions → `present…`; effects `+move_to` | A (payload) | **yes** |
| 9 | `Storylet/husband.drink` | propensity → `clamp(1-conscience/100,0,1)` | A (payload) | yes, odds |
| 10 | `Storylet/husband.encourage` | propensity → conscience | A (payload) | yes, odds |
| 11 | `Storylet/husband.games` | propensity → libido/impulse mean | A (payload) | yes, odds |
| 12 | `Storylet/husband.socialize` | propensity → conscience/impulse mean | A (payload) | yes, odds |
| 13 | `Storylet/husband.watchful` | propensity → libido; preconditions → `present…`; effects `+move_to` | A (payload) | **yes** |
| 14 | `Storylet/om.back-off` | propensity → assertiveness/libido/impulse mean | A (payload) | yes, odds |
| 15 | `Storylet/om.befriend` | propensity → conscience/impulse mean | A (payload) | yes, odds |
| 16 | `Storylet/om.brag` | propensity → libido/impulse; preconditions `together + exists(noticed)` → `present…`; effects `+move_to`, `+fact('stepped-out',{a:other},Public)` | A (payload) | **yes** |
| 17 | `Storylet/om.claim` | propensity → selfRegard; preconditions drop the `noticed` gate; `+move_to`, `+stepped-out` | A (payload) | **yes** |
| 18 | `Storylet/om.more-time` | propensity → conscience/impulse/libido; preconditions drop `noticed`; `+move_to`, `+stepped-out` | A (payload) | **yes** |
| 19 | `Storylet/om.opportunity` | `## Source` only: detail becomes `section 3.3 om.opportunity; semantic-event (none: travel beat)` | A (source) | no |
| 20 | `Storylet/om.pursue` | propensity → libido/assertiveness/tension; preconditions drop `noticed`; `+move_to`, `+stepped-out` | A (payload) | **yes** |
| 21 | `Storylet/om.socialize` | propensity → conscience/impulse mean | A (payload) | yes, odds |
| 22 | `Storylet/wife.conceal` | propensity → `clamp(1-conscience/100,0,1)` | A (payload) | yes, odds |
| 23 | `Storylet/wife.confess` | propensity → libido/conscience/selfRegard mean | A (payload) | yes, odds |
| 24 | `Storylet/wife.couple-time` | propensity → conscience | A (payload) | yes, odds |
| 25 | `Storylet/wife.get-air` | propensity → assertiveness/libido/impulse mean | A (payload) | yes, odds |
| 26 | `Storylet/wife.keep-distance` | check `class` **Perception → Crossing**; propensity replaced by derived appetite × resistance gate; both outcome `contract.mustInclude` texts and both outcome effect lists rewritten (lands writes `tension-spike`…) | A (payload) | **YES — top item** |
| 27 | `Storylet/wife.retire` | propensity → `clamp(1-libido/100,0,1)` | A (payload) | yes, odds |
| 28 | `Storylet/wife.seek-attention` | propensity → libido/impulse mean | A (payload) | yes, odds |
| 29 | `Storylet/wife.socialize` | propensity → conscience/impulse mean | A (payload) | yes, odds |
| 30 | **`Storylet/wife.keep-distance.witnessed`** | **NEW entry** (see §4.2) | A (payload) | **YES** |

Converter evidence: `AgendaStoryletConverter.cs:57` (`HusbandApproachEntryIds` = check-in, watchful, confront, couple-time), `:79` (`OtherApproachEntryIds` = pursue, claim, brag, more-time), `:166` (the witnessed spec), `:475`/`:593` (`WillingnessAwareCrossingPropensity`), `:550`–`:551` (`CrossingGateLowResistance = "0.55"`, `CrossingGateHighResistance = "0.90"`), `:660` (`ApproachEffects`), `:741` (Source detail). Derivation: `AgendaPropensityDerivation.cs` (untracked new file).

The keep-distance gate is not the plain derived mean; it is:

```
appetite   = derived expression for the beat's event (tension-spike)
resistance = ((boundaryFirmness/100) + (conscience/100)) / 2
gate(r)    = clamp(1 - (r - 0.55) / (0.90 - 0.55), 0, 1)
propensity = clamp(appetite * gate(resistance), 0, 1)
```

That is why its propensity names four dimensions where the HEAD `tension-spike` FactType named three: the two extra terms are authored in the converter, not read from a DB row.

### 3.5 `DriftRule` — 4 entries, all new, all **A (payload)**

| # | Entry | `perHour` | `applies` | Class |
|---:|---|---|---|---|
| 1 | `DriftRule/drift.affect.arousal-proximity` | `add(agent(self).affect.arousal, 3)` | `ExposedToTemptation`: `since(advance-refused {a:self, beat:'agenda:keep-distance'}) <= 240 or since(tension-spike {a:self}) <= 240 or since(forbidden-touch {a:self}) <= 240 or since(desire-spoken {a:self}) <= 240` | A (payload) |
| 2 | `DriftRule/drift.affect.tension-proximity` | `add(agent(self).affect.tension, 3)` | same | A (payload) |
| 3 | `DriftRule/drift.disposition.boundaryFirmness` | `add(agent(self).disposition.boundaryFirmness, -1)` | same | A (payload) |
| 4 | `DriftRule/drift.disposition.conscience` | `add(agent(self).disposition.conscience, -0.5)` | same | A (payload) |

Converter evidence: `DriftRuleConverter.cs:62`–`:66` (`ExposedToTemptation`), `:90`, `:97`, `:105`, `:108`. `DriftRuleConverter.Convert()` takes **no `SqliteConnection`** — it cannot read the DB at all (see `ConvertRunner.cs:44`). These four entries therefore cannot be DB rows. They are part of the crossover fix ("being near him must MOVE her, not merely slow her decay", the operator's *"they should break; it only needs a small crossover"*), and are covered by the untracked `DreamGenClone.Tests/RolePlay/Drama/Content/CrossoverErosionTests.cs`.

### 3.6 Generated artefacts — **C (artefact)**

| Path | Diff |
|---|---|
| `content/drama/pack.json` | `createdUtc` 2026-11-11T23:10:48Z → 2026-11-19T00:54:04Z; `entryCount` 426 → 432; `packHash` `2f6cb7…` → `1803…`. Recomputed and verified. |
| `content/drama/working/session.db` | Binary copy of `DreamGenClone.Web/data/dreamgenclone.dev.db` made by `WorkingDatabase.CreateAsync` (SQLite online backup) at conversion time. `git cat-file -s HEAD` = 577,134,592 bytes; working = 680,824,832 bytes (same size as the current dev DB). Not part of the pack hash; no code reads it (no references in tests/tools). It is a research/resume artefact, not pack content. |

---

## 4. The four new `DriftRule`s and the one new `Storylet`

### 4.1 The four `DriftRule`s — **wanted content, not stale DB rows**

`drift.affect.arousal-proximity`, `drift.affect.tension-proximity`, `drift.disposition.boundaryFirmness`, `drift.disposition.conscience`.

Evidence they are wanted:
- They are emitted by code that has no DB handle (`DriftRuleConverter.Convert()`, `ConvertRunner.cs:44`), so they cannot be rows.
- They are referenced by the same change set's model: the keep-distance gate uses `boundaryFirmness` and `conscience` as its resistance; the drift rules are what erodes those two over a party. The class comment in `AgendaStoryletConverter.cs:508`–`:538` does the arithmetic (loyal wife boundary 90/conscience 95 averages 0.925, above the 0.90 shut gate; -1 and -0.5 per hour cracks it over the night).
- They are covered by the untracked `CrossoverErosionTests` (which cites the defect session `3d22aa48`, where conscience and boundary were flat at 96.6 and 90.0 for twelve beats).
- The DB catalog already contains them as pack-origin rows, not operator rows: `DramaCatalogEntries` `Origin='ContentPack'`, `CreatedBy='seeder:1.2.2'`, version 1 at `2026-11-18T20:39:04Z` (i.e. seeded from an earlier working-tree regeneration).

### 4.2 The new `Storylet` — **wanted content, not a stale DB row**

`Storylet/wife.keep-distance.witnessed` — the witnessed variant of the temptation: same decision as `wife.keep-distance` (she closes the distance or keeps it) plus a third rendering role (`husband`, `order: 2`) so the engine requires all three co-present; the landed branch writes `tension-spike`, the refusal branch writes `advance-refused`; its semantic event is `near-discovery` and it uses the same 0.55/0.90 gate. It is declared in `AgendaStoryletConverter.Specs` at `AgendaStoryletConverter.cs:166`, so it is code, not a DB row. It is additive by design (the comment says "the WITNESSED variant of the same temptation (additive, not a replacement)"), and is covered by the untracked `KeepDistanceWitnessedTests` / `KeepDistanceWitnessedContractTests`.

**Not stale; do not delete.** Deleting these from the pack while the DB keeps them active is the worse failure mode: `drama-seed` only inserts/upgrades and never deletes, so the catalog would drift from the pack silently.

---

## 5. Is the committed pack stale relative to the DB? Would a fresh clone + regenerate reproduce this?

**No — not in the way the worker supposed.**

- Every one of the 63 payload changes maps to an uncommitted converter hunk in the working tree (the six modified migration converters + the new `AgendaPropensityDerivation.cs` + `DimensionRegistry.cs`), or to a new entry defined in code. None of it maps to a legacy DB row change except the single `exv3` provenance id.
- The dev-DB **output catalog** (`DramaCatalogEntries`) is *downstream* of the pack: `drama-seed` reads `content/drama` and writes these rows (`DreamGenClone.DbQuery/DramaSeed.cs`). It has **432 Active `ContentPack` rows** (430 distinct `EntryId`s — `bg.host` and `husband.watchful` exist as both `Storylet` and `CharacterPreset`), i.e. it is already in sync with the working pack, not ahead of it. Spot-checked payload hashes are identical to the working files: `agent.appeal` `afa6ede6…`, `wife.keep-distance` `9e091cf6…`, `wife.keep-distance.witnessed` `ae5983d1…`, `tension-spike` `6ebcba3f…`, `bg.guest` `25ce9720…`, `drift.disposition.conscience` `e6195ca1…`. The newest versions record the uncommitted regeneration sequence (`DriftRule` v1 20:39Z, `Storylet` v20/8 23:22Z, `CharacterPreset` v3 / `agent.appeal` v1 00:56Z), and `DramaContentPackState` says `drama-core 1.2.2 / 1803… / applied 2026-11-19T02:03:28Z`.
- **Fresh-clone test.** HEAD's converters do not contain the appeal, drift, propensity, approach or curated-effect code. A fresh clone at HEAD, run against the *current* dev DB, would therefore produce **426 entries**, pack hash **`2f6cb703…`** (source lines are not hashed), and differ from the committed HEAD pack only in: (i) the `FactType/encounter-completed` `## Source` line gaining `exv3-semencountercompleted` (legacy DB row), (ii) `pack.json.createdUtc`, (iii) a new `working/session.db` copy. It would **not** produce the 63 payload changes or the 6 new entries. The working tree is ahead; HEAD is not merely stale against the DB.

One caveat, stated honestly: I could not run the converters (read-only, no build), so this is a source-diff + data argument, not a re-execution. It is nevertheless exhaustive at the file level: every changed file's changed keys were extracted and matched to a converter hunk, and the pack hash was independently recomputed.

---

## 6. Payload changes the operator should review

Ranked by behavioural impact, not by count. Everything here is "correct relative to the uncommitted design", but it is *content/balance* review, not mechanical drift.

1. **`Storylet/wife.keep-distance` (and its new witnessed sibling).** Check class changes `Perception → Crossing`, so the director/verifier now treats the beat as a crossing; the propensity is gated (fully shut above resistance 0.90, fully open below 0.55); the landed branch now writes `tension-spike` (+2 arousal) and the refusal branch writes `advance-refused` with new contract text. This is the single largest change in the pack.
2. **`FactType/tension-spike` effects.** Every `tension-spike` fact now also does `boundaryFirmness -0.4` and `conscience -0.25`. This compounds with `drift.disposition.*`: the same event that marks a crossing now also erodes the two dimensions that gate the next one. Small per event, but it fires from `wife.keep-distance`, the ladder, and extraction alike.
3. **`DriftRule/drift.disposition.conscience` + `drift.disposition.boundaryFirmness`.** `-0.5/h` and `-1/h` conditional on `ExposedToTemptation` (240-minute window keyed to `advance-refused`/`tension-spike`/`forbidden-touch`/`desire-spoken`). Over a six-hour party this is `-3` conscience and `-6` boundary — enough to move a loyal wife across the 0.90 gate. Confirm the intended crossing pace and that "exposure" should include a *refused* advance (the comment says yes by design).
4. **The eight approach beats** (`husband.check-in/confront/couple-time/watchful`, `om.pursue/claim/brag/more-time`). Preconditions loosen from `together(x,y)` (same room) to `present(x) and present(y)` (same stage, different rooms allowed), and the beats gain `move_to(...)`; the `om.*` four also drop the `exists(noticed)` gate and write `fact('stepped-out', {a:other}, Public)`. This changes which beats are eligible when someone is in another room, and feeds the brief-disappearance theme chain.
5. **The other 19 propensity-only Storylets.** Hand-authored `need.attention / 100` (or the background constant `0.4 + …`) are replaced by dimension-derived odds. Worth a spot-check of the new odds at the genesis presets (e.g. a low-libido `wife.devoted` now has low `bg`/`wife.seek-attention` odds rather than `need.attention`).
6. **CharacterPreset appeal ranges** (28 values, table in §3.1). Content tuning; also decide whether the 14 `marriage.*`/`sexself.*` presets deliberately have no `appeal` (they are unchanged, so a character built only from them gets no appeal seed). ARCHITECTURE-V2 §10.1 says appeal is authored "per preset"; the implementation authors it on 28 of 42.
7. **`DimensionDefinition/agent.appeal`** `writableBy=["Effect","Genesis"]`. Confirm the intent to forbid `Drift` while `Effect` is allowed (the design text allows a future makeover effect; genesis is the normal writer).

Not review-worthy: the 10 `FactType` source regroupings and `om.opportunity`'s source detail (provenance only, hash-neutral), and the `encounter-completed` `exv3` id (a required engine row; payload unchanged).

---

## 7. What the operator should decide

1. **Commit the converter work, or split it.** The pack cannot be reproduced from HEAD. At minimum the appeal change set is `DimensionRegistry.cs`, `DimensionDefinitionConverter.cs`, `CharacterPresetConverter.cs` (+ appeal tests); everything else (drift rules, propensity derivation, approach beats, keep-distance gate, curated `tension-spike` effects, witnessed storylet) is a second, larger change set. If they must land separately, regenerate twice (appeal-only pack first, then the crossover pack) so the committed pack is reproducible from a clean tree. Do not commit this 432-entry pack while HEAD cannot regenerate it.
2. **Do not "discard stale DB rows".** The `DramaCatalogEntries` rows are downstream and already match the working pack; they are the record of the uncommitted regenerations, not the cause. Only the `RPThemeSemanticEventMappings.exv3-semencountercompleted` row is DB-side and it is *required* by `RolePlayEngineService.EnsureEncounterCompletedMappingAsync` for `infidelity-brief-disappearance-v3` — keep it, and make the hand-repair durable: the SQL that added it is **untracked** (`DreamGenClone.DbQuery/queries/fix-infidelity-brief-disappearance-v3-encounter-completed-mapping.sql`, plus its delete/restore/backup siblings). If the dev DB is rebuilt from migrations or the repo is cloned elsewhere, that row must be seeded or migrated or the pack will name provenance the DB cannot produce.
3. **Decide about `content/drama/working/session.db`.** It is a tracked 680 MB binary (HEAD version 577 MB) that is rewritten by every successful convert and is not part of the pack hash; `WorkingDatabase.CreateAsync` even refuses to run if it already exists, so a rerun needs it deleted first. If it is a research artifact, keep it and say so; if it is only a convert-time scratch copy, untrack/gitignore it before this pack commit (otherwise the commit carries a ~200 MB binary diff with no content value). Note it is also the reason a "regenerate into `content/drama`" is not idempotent.
4. **Do the content review in §6 before committing**, in particular the keep-distance gate thresholds (0.55 / 0.90), the drift rates (-1 boundary, -0.5 conscience per exposed hour), the `tension-spike` curated effects, and the loosened approach preconditions. These are balance decisions, not bugs.
5. **Optional: bump `packVersion`.** It stays `1.2.2` although content changed (`ConvertRunner.cs` explicitly documents this). If catalog rows are to distinguish this pack, bump to `1.2.3` before seeding; if payload hashes are the only identity, leave it and note it.

**What not to do:** do not revert the 4 `DriftRule`s or `wife.keep-distance.witnessed` as "stale DB rows" — they are code-defined, tested content; and do not treat the 29/11 `FactType`/`Storylet` changes as DB drift — they are the uncommitted converters.

---

## Appendix A — evidence commands (all read-only)

- `git status --porcelain content/drama` → 70 `M` + 6 `??` (76 paths).
- `git diff -- content/drama/FactType`, `git diff -- content/drama/Storylet`, `git diff --stat -- content/drama` (70 files, 110 insertions, 150 deletions; binary `working/session.db`).
- `git cat-file blob HEAD:<path>` for every changed entry; payload JSON extracted from the ```` ```json ```` block and compared key-by-key.
- `git show HEAD:content/drama/pack.json` vs `content/drama/pack.json`.
- Payload hash recomputation (SHA-256 of the JSON block, sorted, concatenated) → `18035248…`, 432 entries.
- `dotnet run --project DreamGenClone.DbQuery --no-build -- sql <file>` (one statement per file, as instructed):
  - `DramaCatalogEntries` counts by `Kind`, version history for the changed ids, `Status`/`Origin` census (432 Active, all `ContentPack`).
  - `DramaContentPackState` (`drama-core`, `1.2.2`, `1803…`, applied `2026-11-19T02:03:28Z`).
  - `RPThemeSemanticEventMappings` census (166 rows / 48 events), `encounter-completed` rows, rows-vs-contributions per event.
  - `_RPThemeSemanticEventMappingsBackup` row for `exv3-semencountercompleted` + `BackupReason`.
  - `DramaCatalogEntries` payload hashes vs recomputed file hashes (6 spot checks, all equal).
- `git diff -- DreamGenClone.Infrastructure/RolePlay/Drama/Migration/*.cs` and `DimensionRegistry.cs` (the cited hunks).
- `git status --porcelain -- DreamGenClone.Tests/RolePlay/Drama/Content/` (the crossover tests are untracked, i.e. mid-change).

## Appendix B — method / limitations

- Classification is by source-diff plus data, because the audit is read-only and nothing was rebuilt or re-run. Every changed entry's changed JSON keys were enumerated (not eyeballed), every `## Source` id set was diffed, and the pack hash was independently recomputed. The only place this method cannot see is behaviour that is identical in the source but different because of unmodified code reading changed data; the fact that only `encounter-completed`'s id set moved is the check that rules that out for the FactTypes, and the HEAD-FactType-dimension cross-check rules it out for the 29 Storylets.
- One residual asymmetry: `content/drama/working/session.db` is binary and was not opened. It does not affect the pack hash; its size/identity is reported from the filesystem and `git cat-file -s`.
- "Payload" throughout means the `## Payload` JSON block; `## Source` is provenance and does not enter `packHash`.
