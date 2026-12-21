# Wardrobe as a first-class, character-linked entity — implementation plan

**Status:** approved for S1 + S2 + P3 (operator, 2026-11-12). R2/R3 remain planned, NOT authorized.
**Backlog:** [B-196](../../Planning/backlog.md).
**Created:** 2026-11-12
**Model:** mirrors [B-168 (First-class Location Entity)](../B-168-location-entity/README.md) — one record carrying
both registers, references not embeds, a fixed hint vocabulary, per-character gating.
**Operator decisions settled 2026-11-12:** simple per-character link (not the versioned-look scaffold) ·
a fixed wardrobe-hint vocabulary IS wanted · this document is the deliverable (no backlog row written).
**Added same day (second operator message):** the system must also make **stat-driven wardrobe choices** —
the wife example: low desire/confidence leans comfortable and non-revealing; high desire or high exhibitionism
leans revealing, or garments that support exhibitionism / flashing / peek views (§4.4, increment R3).
**Authorization (operator, 2026-11-12):** S1 + S2 + P3 approved — the increments that do NOT touch the legacy RP
prompt path. R2 (RP wardrobe block) and R3 (stat lean line in the prompt) stay `planned` and need an explicit
legacy-freeze exception (O-6). The lean-rules table, its editor and the Studio pre-fill's lean preference ship with
S1/S2/P3 and take RP effect only when R2/R3 are approved.

---

## 0. One-paragraph summary

Wardrobe items become first-class entities that carry BOTH registers the way location nodes do: an **RP prose
description** (`NarrativeDescription`) the RP Session injects, and the **Studio image prompts** the renders already
compile per image. Characters gain explicit **links** to wardrobe items — a simple link table keyed by the character
template id, the same identity key every character-scoped surface already resolves through
`ICharacterIdentityOwnerResolver` — and each item carries a **fixed garment-hint bitmask** (the wardrobe equivalent of
`LocationPathHint`) that the RP prompt uses to *lean* towards contextually right garments without limiting the scene to
them. The Image Production Studio's wardrobe slot is pre-filled from the character's links, and the beat pipeline's
unbound `WardrobeContinuity` reference gets a real asset. The unused `CharacterWardrobeLookVersion` scaffold is removed
so exactly one link mechanism exists. On top of the base lean, a **stat-driven lean** (configured, role-scoped rules)
reads the character's current adaptive stats and marks which linked garments she would lean towards right now —
comfortable and modest when desire and self-respect are low; revealing or exhibition-friendly when desire or
exhibitionism runs high — while never limiting the scene to them.

---

## 1. Current state (verified 2026-11-12, code + dev DB)

### 1.1 How locations work (the model being followed)

A location is a first-class node — a `SceneAsset` with `Type=Location` — carrying every consumer's need in one record
([SceneAssetModels.cs](../../../DreamGenClone.Domain/RolePlay/SceneAssetModels.cs)):

| Field | Consumer |
|---|---|
| `NarrativeDescription` | RP Session — "what the place is" prose |
| `Prompt` | Studio — the Krea-compatible image brief |
| `Views[]` (named `SceneAssetImages`) | Studio — reference images |
| `PathHints` (fixed 8-bit vocabulary) | RP engine — location selection/steering |
| `VoyeurNarrativeDescription` / `VoyeurImagePrompt` | RP Session — gated per character (voyeur path) |

The scenario **references** the node ([Location.cs](../../../DreamGenClone.Web/Domain/Scenarios/Location.cs):
`LocationNodeId` + optional `NarrativeOverride`) — it does not embed the text. Consumption:

- **RP Session:** [LocationNodeTextResolver](../../../DreamGenClone.Web/Application/RolePlay/LocationNodeTextResolver.cs)
  resolves world-ambient + current-node prose → `PromptBuildContext.LocationTexts` →
  [CurrentLocationSlot](../../../DreamGenClone.Web/Application/RolePlay/Prompts/Slots/CurrentLocationSlot.cs) injects it.
  Per-character gating via `CharacterLocationAffinity` (Preferred / Required / Excluded).
- **Studio:** the node's `Prompt` + views feed the render; the composer's Location slot takes the node's approved images.
- **Drama:** [DramaLocationsProjector](../../../DreamGenClone.Web/Application/RolePlay/Drama/DramaLocationsProjector.cs)
  projects the asset tree into the session setup once at creation.

### 1.2 How wardrobe works today

1. **The library** (B-134, implemented): `SceneAsset` `Type=Wardrobe`, deliberately **shared, not character-owned**
   ("the same dress serves any character"). Each item holds images; each *image* carries its own compiled garment
   prompt ([WardrobeItemService](../../../DreamGenClone.Web/Application/RolePlay/WardrobeItemService.cs)). The item
   container's own `Prompt` is empty in the dev DB (all 8 items) — prompts live on image rows. There is **no RP prose**
   on a wardrobe item and **no character links**.
2. **RP Session: zero wardrobe awareness.** What a character wears comes from static template text —
   `PhysicalAttributes.ClothingStyle` / `DefaultClothing` via
   [PhysicalAttributesFormatter.FormatVisualClothing](../../../DreamGenClone.Web/Application/RolePlay/PhysicalAttributesFormatter.cs)
   — and in the dev DB those fields are **empty** on all four templates; scenario characters carry only broad labels
   ("Casual", "Rugged/Casual"). The wardrobe library is never consulted; nothing tracks what a character is wearing.
3. **Image Production Studio:**
   - Beat-catalogue profiles carry the same static `clothing` text
     ([SceneBeatCatalogueSnapshotBuilder](../../../DreamGenClone.Web/Application/RolePlay/SceneBeatCatalogueSnapshotBuilder.cs));
     the moment-enrichment LLM rewrites it per moment under the affirmative-wardrobe rule.
   - [SceneBeatProductionAssembler](../../../DreamGenClone.Web/Application/RolePlay/SceneBeatProductionAssembler.cs)
     emits a `WardrobeContinuity` typed reference per participant with `assetId = null` — **unbound**.
   - The live production finish step (`SceneImageStudio.razor` → `ForEditElements`) DOES declare a Wardrobe slot
     (per actor, `ApprovedSceneAsset` + `ScratchImage`, multi-valued) — but the picker offers the whole shared library
     with no knowledge of which items belong to the character, and nothing pre-fills it.
   - `ImageStepBlueprintFactory.ForProductionStudio` (no wardrobe slot) is referenced only by tests; the live path is
     `ForEditElements`.
4. **Scaffolded, near-dead:** `CharacterWardrobeLookVersion` + `CharacterWardrobeAssetBinding`
   ([CharacterAppearanceVersionModels.cs](../../../DreamGenClone.Domain/RolePlay/CharacterAppearanceVersionModels.cs))
   with a repository whose tables are created lazily — **the tables do not exist in the dev DB**. One UI path writes a
   row ([ReferenceBootstrapService.PromoteAcceptedWardrobeAsync](../../../DreamGenClone.Web/Application/RolePlay/ReferenceBootstrapService.cs)
   via `ReferenceBootstrapPanel`), and one repository test covers it. No other consumer reads wardrobe looks.

### 1.3 The gaps, mapped to the operator's requirements

| Requirement | Gap |
|---|---|
| Same list for RP Session + Studio | Wardrobe items exist only as a Studio reference library; RP never reads them |
| RP prose + Studio image prompt per item | Items have per-image prompts but **no `NarrativeDescription`** |
| Per-character links to wardrobe items | No link exists (B-134 explicitly removed ownership; the look-version scaffold is unused) |
| RP "leans towards" known wardrobes | No mechanism — RP has no wardrobe vocabulary (no equivalent of `PathHints`/affinities) |
| Studio uses the same items | The wardrobe slot exists but is unscoped and never pre-filled; the beat pipeline's wardrobe reference is unbound |

---

## 2. Settled decisions

| # | Decision |
|---|---|
| D1 | A wardrobe item is a **first-class entity** that carries both registers: RP prose (`NarrativeDescription`) and the Studio image prompts (already per image; the container `Prompt` stays the canonical garment brief when written). |
| D2 | The RP prose reuses the **existing** `SceneAsset.NarrativeDescription` column — one column, one meaning ("the RP-facing prose for this asset"), no duplicate field. Its doc comment is widened to cover wardrobe. |
| D3 | Wardrobe hints are a **separate** `WardrobeHints` bitmask column with its own fixed enum — never mixed into `PathHints`, because the two vocabularies are different enums and per-type validation must not cross. |
| D4 | The character→wardrobe link is a **simple link table** keyed by the character **template id** (the identity key), one row per (character, wardrobe item), with an optional operator-authored context note. No versioning, no approval flow. |
| D5 | The link is resolved through the **existing** `ICharacterIdentityOwnerResolver` path (B-127) — the same resolution `SceneImagePromptGenerationJobHandler.ResolveCanonicalAppearanceAsync` already uses. No new resolution logic. |
| D6 | The RP prompt **leans, not limits**: linked items are listed as the garments the character is known to wear, with one line telling the model to prefer them while allowing the scene to dress the character otherwise. No gate, no hard constraint. |
| D7 | The Studio **pre-fills** the wardrobe slot from the character's links (a convenience the operator can always change, like every pre-fill), and the beat pipeline's `WardrobeContinuity` reference is bound to the linked item's approved image when one exists. |
| D8 | The `CharacterWardrobeLookVersion` / `CharacterWardrobeAssetBinding` scaffold is **removed** (models, repository members, catalog branch, its test) and the reference-bootstrap wardrobe promotion is **rewired** to write the new simple link — one link mechanism, not two. |
| D9 | The wardrobe item stays in the **shared library** (B-134's decision stands): the link is per-character, the item is not. `ReferencePicker` scoping is unchanged. |
| D10 | **No existing RP-session data is migrated** (the B-168 rule). Sessions already running keep their behaviour; new prompt builds pick up the wardrobe element immediately because it is resolved at build time, not snapshotted. |
| D11 | The **stat-driven lean** is *configured, role-scoped rules in persisted, UI-editable data* — never a hardcoded stat→garment mapping. Rules match a canonical stat or behavioral dimension against a configurable threshold and name the preferred hint bitmask; matching rules union. The lean marks preferred items and states its stat basis with the character's REAL runtime values; it never restricts (D6 holds: out-of-lean items stay listed). An empty rule set is a valid configuration meaning "no stat lean", not a missing-config failure; an INVALID stored rule fails fast with a named diagnostic. |

---

## 3. Data model

### 3.1 The wardrobe item (reuses `SceneAsset`)

No new entity. `SceneAsset` with `Type=Wardrobe` gains two nullable, wardrobe-scoped capabilities:

| Field | Type | Meaning |
|---|---|---|
| `NarrativeDescription` | TEXT NULL (existing) | The RP prose — "what the garment is, how it fits, how it moves, when she wears it". Reused from the location node (D2); the doc comment is widened to state the per-type register. |
| `WardrobeHints` | INTEGER NULL (new) | Bitmask of `WardrobeGarmentHint` (the fixed seed list, §3.3). NULL = no hints declared. |

`Prompt` (existing container field) is **reinterpreted as the canonical garment brief** — the Studio-facing register,
aligned with the prose but a different register, exactly the split B-168 documents for locations ("the narrative says
what the place is; the prompt says what a camera standing there sees"). The per-image compiled prompts remain the
per-render truth; the container brief is what a *new* render starts from and what the RP-facing tooling may quote.
Writing it is optional; an item with images but no container brief keeps working (the images carry their own prompts).

### 3.2 The character→wardrobe link (new table)

```sql
CREATE TABLE IF NOT EXISTS CharacterWardrobeLinks (
    Id                  TEXT PRIMARY KEY,
    CharacterTemplateId TEXT NOT NULL,
    WardrobeAssetId     TEXT NOT NULL,
    Ordinal             INTEGER NOT NULL CHECK (Ordinal >= 0),
    ContextNote         TEXT NULL,          -- operator-authored, e.g. "her usual around the trailer"
    CreatedUtc          TEXT NOT NULL,
    UNIQUE (CharacterTemplateId, WardrobeAssetId),
    FOREIGN KEY (WardrobeAssetId) REFERENCES SceneAssets(Id) ON DELETE RESTRICT
);
CREATE INDEX IF NOT EXISTS IX_CharacterWardrobeLinks_Character
    ON CharacterWardrobeLinks (CharacterTemplateId, Ordinal);
CREATE INDEX IF NOT EXISTS IX_CharacterWardrobeLinks_Asset
    ON CharacterWardrobeLinks (WardrobeAssetId);
```

- Keyed by `CharacterTemplateId` (D4): the identity key `CharacterStudio` already resolves to
  (`IdentityKey = _owner?.TemplateId`), and the key every character-scoped surface uses. One maintenance point per
  character across scenarios (Becky's wardrobe is maintained once, not once per scenario).
- `Ordinal` orders the list the RP prompt and the Studio pre-fill read.
- `ContextNote` is the optional per-link context the RP prompt may quote (D4).
- The FK is `ON DELETE RESTRICT`; the app-level guard (the service refuses deleting a wardrobe item that is linked,
  with a named message telling the operator to unlink first) mirrors `SceneAssetService.DeleteImageAsync` refusing an
  in-use image. The repository enables `PRAGMA foreign_keys = ON` like `CharacterAppearanceVersionRepository` does.

Domain record (`DreamGenClone.Domain/RolePlay/CharacterWardrobeLinkModels.cs`, new file):

```csharp
public sealed class CharacterWardrobeLink
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string CharacterTemplateId { get; set; } = string.Empty;
    public string WardrobeAssetId { get; set; } = string.Empty;
    public int Ordinal { get; set; }
    public string? ContextNote { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
```

Repository interface (`DreamGenClone.Application/RolePlay/ICharacterWardrobeLinkRepository.cs`, new):

```csharp
public interface ICharacterWardrobeLinkRepository
{
    Task<IReadOnlyList<CharacterWardrobeLink>> ListForCharacterAsync(string characterTemplateId, ...);
    Task<CharacterWardrobeLink> AddAsync(CharacterWardrobeLink link, ...);   // refuses a duplicate (character, asset)
    Task RemoveAsync(string linkId, ...);
    Task ReorderAsync(string characterTemplateId, IReadOnlyList<string> linkIdsInOrder, ...);
}
```

`AddAsync` validates: the character template exists (`ITemplateService`), the asset exists and `Type == Wardrobe`,
and the (character, asset) pair is unique — fail fast with named diagnostics, no silent dedupe.

### 3.3 Wardrobe hint vocabulary (fixed seed list, D3)

Code-owned, closed, bitmask — the same pattern as `LocationPathHint` ("deliberately a closed seed list rather than
operator-extensible free text: the RP selection step needs stable keys to match on"). New enum in
`DreamGenClone.Domain/RolePlay/SceneAssetModels.cs` beside `LocationPathHint`:

```csharp
[Flags]
public enum WardrobeGarmentHint
{
    None = 0,
    // ── Situation axis: what the garment is FOR ──────────────────────────────────────────
    Everyday    = 1,    // casual daily wear
    Formal      = 2,    // dressed up, events, evenings out
    Swimwear    = 4,    // pool, lake, beach
    Sleepwear   = 8,    // night, bedroom
    Athletic    = 16,   // workout, running, sport
    Workwear    = 32,   // rugged, outdoor work, manual labour
    Loungewear  = 64,   // around the home, relaxed
    Intimate    = 128,  // lingerie and similar
    // ── Coverage axis: how much it shows (orthogonal to situation) ───────────────────────
    Modest      = 256,  // covering, concealing — the "comfortable and not revealing" pole
    Revealing   = 512,  // shows skin, low coverage, tight or sheer
    // ── Exhibition-support axis ──────────────────────────────────────────────────────────
    ExhibitionFriendly = 1024 // built for flashing / peek views / easy access (wrap fronts, loose legs)
}
```

Two axes, deliberately one bitmask: a garment carries its situation AND its coverage independently ("Sleepwear +
Modest" is the oversized shirt; "Everyday + Revealing" is the low-cut sundress), and the stat lean (§4.4) matches on
the coverage/exhibition bits while the situation bits serve scene context. A garment with no coverage bit is neutral —
it matches neither lean and is never excluded by one.

With a `WardrobeGarmentHintCatalog` static class mirroring `LocationPathHintCatalog`: labels + help text, `ToMask`,
`ToList`, and a `Validate` that refuses unknown bits. Adding a member is a code change by design (D7 of B-168's
reasoning applies verbatim).

The RP prompt does NOT match hints mechanically in this increment — the hints are rendered as short labels beside each
garment ("Blue Swimsuit — swimwear") so the model can lean by reading, the same way `PathHints` are stored for a
selection step that does not exist yet. The ONE mechanical consumer shipped in this plan is the stat-driven lean
(§4.4), which matches on the coverage/exhibition bits. A mechanical scene→hint matcher (time of day, location kind,
activity → situation bits) remains a follow-on (§8).

### 3.4 Stat-driven lean rules (persisted, role-scoped, UI-editable — D11)

The stat→garment mapping is a behavior control, so it lives in UI-backed persisted data — never in code. New table
`WardrobeLeanRules` (created by its repository's `EnsureSchemaAsync`, the `CharacterWardrobeLinks` pattern):

```sql
CREATE TABLE IF NOT EXISTS WardrobeLeanRules (
    Id          TEXT PRIMARY KEY,
    TargetRole  TEXT NOT NULL,      -- Wife | Husband | OtherMan | Any
    StatName    TEXT NOT NULL,      -- a canonical stat or a behavioral dimension name
    Comparison  TEXT NOT NULL,      -- AtOrBelow | AtOrAbove
    Threshold   INTEGER NOT NULL CHECK (Threshold BETWEEN 0 AND 100),
    PreferHints INTEGER NOT NULL,   -- WardrobeGarmentHint bitmask (validated, unknown bits refused)
    SortOrder   INTEGER NOT NULL DEFAULT 0,
    CreatedUtc  TEXT NOT NULL
);
CREATE INDEX IF NOT EXISTS IX_WardrobeLeanRules_Role ON WardrobeLeanRules (TargetRole, SortOrder);
```

- **StatName** is validated at write time and again at read time against
  `AdaptiveStatCatalog.CanonicalStatNames` ∪ `BehavioralDimensionCatalog.AllDimensionNames` — an unknown name is a
  named failure, never an ignored row. This is what lets a rule name `Exhibitionism` (a Wife-role encounter dimension
  that drifts at runtime in `CharacterStatProfileV2.RuntimeEncounterStats`) or `SelfRespect` (the canonical stat that
  carries "confidence": *stability of personal boundaries and self-valuing* — the operator's "confidence" maps here;
  the rules are editable, so any other stat can be used instead).
- **Role matching** reuses `BehavioralDimensionCatalog.NormalizeRole` so "The Other Man" / "Other Man" / "OtherMan"
  resolve to one key, and `Any` matches every role.
- **Evaluation** (pure, unit-testable): a rule matches when the character's current value for `StatName` satisfies
  `Comparison`/`Threshold`. Canonical stats read from `CharacterStatProfileV2`'s named properties; encounter
  dimensions read from `RuntimeEncounterStats` (a dimension the character's role does not carry reads as absent — the
  rule does not match, it does not fail: a Husband simply has no `Exhibitionism` to evaluate). Matching rules **union**
  their `PreferHints`.
- **Seeded with the operator's example** (visible, editable rows — configuration, not a hidden default). Thresholds
  confirmed by the operator 2026-11-12 (low 25 / high 50; neutral band 26–49):

  | Role | Stat | Comparison | Threshold | Prefer |
  |---|---|---|---|---|
  | Wife | Desire | AtOrBelow | 25 | `Modest` |
  | Wife | SelfRespect | AtOrBelow | 25 | `Modest` |
  | Wife | Desire | AtOrAbove | 50 | `Revealing` |
  | Wife | Exhibitionism | AtOrAbove | 50 | `Revealing \| ExhibitionFriendly` |

- **Empty rule set = the stat lean is off.** That is a valid configuration (the base D6 lean still renders), not a
  missing-config failure. An INVALID stored rule (unknown stat, out-of-range threshold, unknown hint bit) fails the
  prompt build with a named diagnostic naming the rule row — the `LocationPathHint.Validate` precedent.

### 3.5 Scaffold removal (D8)

Removed outright — models, interface members, repository SQL, catalog branch, bootstrap promotion body, and the
repository test's wardrobe case:

| Removed | Where |
|---|---|
| `CharacterWardrobeLookVersion`, `CharacterWardrobeAssetBinding` | [CharacterAppearanceVersionModels.cs](../../../DreamGenClone.Domain/RolePlay/CharacterAppearanceVersionModels.cs) |
| 9 wardrobe members on `ICharacterAppearanceVersionRepository` | [ICharacterAppearanceVersionRepository.cs](../../../DreamGenClone.Application/RolePlay/ICharacterAppearanceVersionRepository.cs) |
| Wardrobe SQL (table DDL, selects, inserts, approve/supersede/delete) | [CharacterAppearanceVersionRepository.cs](../../../DreamGenClone.Infrastructure/RolePlay/CharacterAppearanceVersionRepository.cs) |
| The wardrobe branch of `LoadVersionsAsync` + `ResolveWardrobeAssetsAsync` | [CharacterAssetCatalogService.cs](../../../DreamGenClone.Web/Application/RolePlay/CharacterAssetCatalogService.cs) |
| `PromoteAcceptedWardrobeAsync` rewritten to the new link (see §6.3) | [ReferenceBootstrapService.cs](../../../DreamGenClone.Web/Application/RolePlay/ReferenceBootstrapService.cs) |
| `WardrobeLookVersionApprovalAndSupersession_PreserveCoverageAndBinding` test case | CharacterAppearanceVersionRepositoryTests.cs |
| `OrderedMediaReferenceBinding.WardrobeLookVersionId` + its carry-through | `ProductionMediaModels` / `ProductionStudioService` / `ProductionWorkspace.razor` / `ProductionPrepareReference` |

The `OrderedMediaReferenceBindings.WardrobeLookVersionId` **column is left in place** (additive-only rule; no column
drops) but stops being read or written — it is always null today because no look version can exist.

---

## 4. RP Session consumption

### 4.1 Resolution (one path)

New service `CharacterWardrobeTextResolver` (`DreamGenClone.Web/Application/RolePlay/`, new file), injected into
`RolePlayContinuationService` exactly as `ILocationNodeTextResolver` and `IActorViewTextResolver` are:

```
for each scenario character in the prompt's cast:
    owner   = ICharacterIdentityOwnerResolver.ResolveAsync(character.Id)   // existing single path (D5)
    links   = ICharacterWardrobeLinkRepository.ListForCharacterAsync(owner.TemplateId)
    assets  = the linked SceneAssets (Type must be Wardrobe; a linked row pointing at a
              non-wardrobe asset is a named failure, never skipped silently)
    text    = compose per item: name + NarrativeDescription + hint labels (+ ContextNote)
```

- A character with **no links** contributes no wardrobe block — the prompt is byte-identical to today for that
  character (the `LocationTexts` null-keeps-previous pattern).
- A character whose owner cannot resolve (no template, no link row) contributes no wardrobe block **with a debug log**,
  the same treatment `ResolveCanonicalAppearanceAsync` gives a character with no body card. This is not a fallback: it
  is the documented "no wardrobe configured" state, and the operator sees it in the UI (§6.1 shows unlinked characters).
- A linked asset that is missing or not a wardrobe item **fails the prompt build** with a named diagnostic naming the
  link row and the asset id — a broken link is a data fault, not a silent omission (no-fallback rule).

### 4.2 The prompt element

`ResolvedCharacterDetail` gains `WardrobeText` (nullable). [CharacterDataSlot](../../../DreamGenClone.Web/Application/RolePlay/Prompts/Slots/CharacterDataSlot.cs)
renders it after the character's appearance block, for the POV character and for present partners (the slot already
renders full data for present characters and comparison-only for absent ones — the wardrobe block follows the same
rule: present characters get the list, absent characters get nothing).

Shape (illustrative):

```
  Known wardrobe (prefer these when the scene calls for clothing; the scene may still
  dress her in something else when it demands it):
    - Blue Sundress — everyday. A light cotton sundress that clings when damp...
    - Night Shirt — sleepwear. An oversized shirt she sleeps in...
```

- The lean sentence is written ONCE, in the slot, and states preference not restriction (D6). It is prose guidance to
  the model, not a gate — there is no threshold, no fallback, no hidden branch.
- Hint labels come from `WardrobeGarmentHintCatalog` labels; an item with no hints renders name + prose only.
- `ContextNote` is appended after the prose when present.
- Trim behaviour: the wardrobe block is part of `CharacterDataSlot`'s existing trimmable text (priority 2). Under
  budget pressure the block drops whole (it is one labelled section), never mid-item — the slot's line-level trim
  gains the block's header as a drop candidate after the comparison text, before the appearance block.

### 4.4 The stat-driven lean (D11, increment R3)

The resolver extends with the character's CURRENT state, read from the runtime snapshot the prompt build already
holds — `session.AdaptiveState.CharacterSnapshots[characterId]` (`CharacterStatProfileV2`: the five canonical stats,
`RuntimeEncounterStats` for the drifting dimensions, `CharacterRole` for rule matching). No new stat source, no second
resolution path:

```
lean = WardrobeLeanRuleEvaluator.Evaluate(
           rules for the character's role,          // persisted, §3.4
           canonical stats + RuntimeEncounterStats) // the snapshot's real values
```

The wardrobe block gains one closing line when the lean is non-empty:

```
  Known wardrobe (prefer these when the scene calls for clothing; the scene may still
  dress her in something else when it demands it):
    - Blue Sundress — everyday, revealing. A light cotton sundress that clings when damp...
    - Night Shirt — sleepwear, modest. An oversized shirt she sleeps in...
  Right now (desire 78, exhibitionism 82) she leans towards revealing or exhibition-friendly
  garments — the sundress rather than the night shirt.
```

- **The stat values quoted are the snapshot's real values** — never invented, never defaulted. A stat the rules
  reference but the snapshot does not carry (a dimension the role has not seeded yet) makes that rule not match; it
  does not fabricate a 50.
- **The lean names, it does not remove.** Items outside the lean stay listed in full — the model may still dress her
  in the night shirt when the scene demands it. The lean sentence is guidance with a stated basis, not a gate; there
  is no threshold branch that hides garments, no fallback, no second decision path.
- **Item marking:** a linked item whose `WardrobeHints` intersect the preferred bitmask is named in the lean sentence
  ("the sundress rather than the night shirt"). Items with no coverage bit are never named in a lean either way.
- **No rules / no match / neutral stats** → no lean line; the block is exactly the R2 output. The stat lean is an
  enhancement on the base lean, never a replacement for it.
- **Image pipeline follows the prose (deliberately no second path):** the moment enrichment derives clothing from turn
  evidence; the RP lean shapes the prose; the prose shapes the evidence; the enrichment follows. The enrichment
  contract is NOT given the lean directly — that would be a second owner for the wardrobe fact (B-167's rule). The
  Studio pre-fill (§5.1) may *prefer* the linked item matching the current lean when several linked items have
  approved images — a convenience the operator can always change, never a lock.

### 4.3 What does NOT change

- `PhysicalAttributes.ClothingStyle` / `DefaultClothing` keep their current consumers (beat catalogue, scene-image
  beat analysis, body-reference briefs). The wardrobe element is additive; nothing reads it instead of the static
  clothing text.
- No session-state field is added in this increment. "What is she wearing right now" tracking (a `CurrentWorn`
  sibling of `CurrentSceneLocation`) is explicitly a follow-on (§8) — the lean works without it because the model
  already tracks clothing state in prose across turns.
- Drama: untouched (§8). The Drama engine has no wardrobe concept today; a Drama wardrobe bridge is a Drama-engine
  design question (invariants I-18/I-19), not a port of this one.

> **Legacy-freeze note (operator decision needed for increment R2):** the RP Session element lands in the legacy
> prompt builder, and operator decision O-6 (2026-11-03) restricts legacy RP files to bug fixes while the Drama Engine
> is built. This plan treats R2 as requiring the operator's explicit go-ahead as a legacy-path feature addition; the
> other increments do not touch legacy RP code.

---

## 5. Image Production Studio consumption

### 5.1 Pre-fill the wardrobe slot from the character's links

The live production finish step (`SceneImageStudio.razor` → `ForEditElements`) and the composition
(`ForPackIdentityComposition`) already declare per-actor Wardrobe slots. The pre-fill follows the page's existing
identity-readiness pattern (`LoadProductionIdentityFaceSelectionsAsync` → `ProductionService.ResolveIdentityReadinessAsync`):

- New `ICharacterWardrobeReadinessResolver` (or a method on the existing production service) that, per cast character,
  resolves owner → links → the linked items' **approved** images (`Complete` + `Approved` + `ProductionVersion` +
  `Sha256` — the same usability state the reference picker requires).
- The page pre-selects the first approved image of each linked item into the character's Wardrobe slot, in link
  `Ordinal` order, and shows a notice when a linked item has no approved image ("Blue Sundress has no approved
  reference image — approve one on the Wardrobe tab") instead of binding nothing silently.
- When several linked items have approved images, the pre-fill **prefers the item matching the current stat lean**
  (§4.4) before falling back to link order — a convenience the operator can always change or clear (the blueprint's
  own rule: "Never a lock"). The lean is read from the same rules and snapshot the RP prompt uses; no second
  evaluation path.

### 5.2 Bind the beat pipeline's `WardrobeContinuity` reference

`SceneBeatProductionAssembler.BuildTypedReferences` emits `wardrobe-{profileKey}` with `assetId = null`. The assembler
is a **pure function over the source snapshot**, so the binding is resolved UPSTREAM and travels as data — one owner,
no second resolution path:

- [SceneBeatCatalogueSnapshotBuilder.CreateProfiles](../../../DreamGenClone.Web/Application/RolePlay/SceneBeatCatalogueSnapshotBuilder.cs)
  — the one place that turns scenario characters into plan data — resolves each character's linked wardrobe asset
  through the SAME `ICharacterWardrobeReadinessResolver` §5.1 uses (owner → links → the first approved image's asset
  id, in link order) and carries it on `SceneBeatCatalogueProfileSnapshot` as a new **nullable** `WardrobeAssetId`
  (additive: persisted catalogue JSON from before the field deserializes with null, no migration).
- `SceneBeatProductionSnapshotBuilder` passes the field through to the source snapshot; the assembler reads it when
  emitting `wardrobe-{profileKey}`. A character with no linked item (or no approved image) keeps `assetId = null` —
  the reference stays a requirement statement, not a binding, exactly as today.

The moment's enrichment `clothing` prose **stays the authority** for what is worn in the moment (B-167's one-owner-
per-fact rule). The linked item supplies the reference image and the canonical garment text; it never overwrites the
moment's wardrobe fact.

### 5.3 The wardrobe item's own surfaces (unchanged)

`CharacterWardrobePanel`'s create/render/edit flow, the garment compiler, one-click "use as reference", and the
standard edit route are untouched except for the additions in §6.

---

## 6. UI

### 6.1 `CharacterWardrobePanel` (the Wardrobe tab in Character Studio)

- The tab's header text changes from "Shared library — an item you add here can be worn by any character" to state the
  new model: the library is shared, and this tab also manages **this character's links**.
- Each item card gains a **Link to {character} / Unlink** toggle (the character is the page's resolved owner; the panel
  receives the resolved template id, not the raw route id, so all three owner namespaces work).
- A linked item shows its link ordinal and `ContextNote` inline (editable, committed on change like the label field).
- The item editor gains an **RP prose** textarea (`NarrativeDescription`) and a **hints** chip multi-select over the
  fixed `WardrobeGarmentHintCatalog` — the same chip pattern the location editor uses for `PathHints`.
- Unlinked characters are visible: the panel lists the character's linked items first, then the rest of the library,
  so "what does she wear" is answered at the top of the tab.

### 6.2 `AssetStudioView` / asset inspector (wardrobe items outside a character page)

The wardrobe item's inspector gains the same prose + hints editors, so an item can be authored from the Asset Manager
without opening a character page. Same fields, same components — no second editor.

### 6.3 `ReferenceBootstrapPanel` wardrobe promotion (rewired, D8)

`PromoteAcceptedWardrobeAsync` keeps creating the wardrobe asset from the accepted candidate, then writes a
`CharacterWardrobeLink` (batch.CharacterProfileId → resolved template id) instead of a look version + binding. The
batch's frozen text block seeds the item's `NarrativeDescription` (it is prose about the garment — the right register)
instead of a look-version descriptor snapshot.

### 6.4 `ScenarioEditor`

No change. Wardrobe links are per character (template-keyed), not per scenario — the scenario does not reference
wardrobe the way it references locations, because a character's wardrobe travels with the character across scenarios
(D4's reason).

### 6.5 Wardrobe lean rules editor (D11)

A small dedicated page (`/wardrobe-lean-rules`, sidebar entry beside the other RP config surfaces) over the
`WardrobeLeanRules` table: role select (Wife / Husband / OtherMan / Any), stat select (canonical stats + behavioral
dimensions, grouped), comparison + threshold, hint chip multi-select over `WardrobeGarmentHintCatalog`, reorder, and
delete. The seeded wife rules are visible rows on first open and editable like any other. Validation errors
(unknown stat, out-of-range threshold, no hints selected) are refused at the UI with the same message the repository
enforces — one validation owner, two surfaces.

---

## 7. Migration & back-compat

- **Schema: additive only.** One new table (`CharacterWardrobeLinks`, created by its repository's `EnsureSchemaAsync`,
  the `CharacterAppearanceVersionRepository` pattern) + one new nullable `SceneAssets.WardrobeHints` column via the
  pragma-guarded ALTER list in [SceneAssetRepository.cs](../../../DreamGenClone.Infrastructure/RolePlay/SceneAssetRepository.cs).
  `NarrativeDescription` already exists — no migration for it.
- **No session migration** (D10). No scenario payload change (D4/§6.4). No existing row is rewritten.
- **The removed scaffold's tables** (`CharacterWardrobeLookVersions`, `CharacterWardrobeAssetBindings`) do not exist in
  the dev DB and are never created again (the DDL is deleted with the repository members). A DB that somehow has them
  keeps them as dead tables — harmless, never read.
- **Old wardrobe items** (all 8 in the dev DB) read fine: null prose, null hints, no links. They appear in the library
  and can be linked and authored forward; nothing back-fills.

---

## 8. Explicitly out of scope (follow-ons, named)

| Follow-on | Why not now |
|---|---|
| Mechanical **situation**→hint matching (time of day / location kind / activity → situation bits) | The stat-driven lean (§4.4) is in scope; the SITUATION matcher is a separate selection-step design like B-168 §5's path-hint consumer. The situation hints are stored and rendered now so that consumer can be wired later without schema change. |
| Current-worn-state tracking (`CurrentWorn` in session state, a `CurrentSceneLocation` sibling) | The lean works without it; the model tracks clothing state in prose. A separate design pass (state transitions, undress events) is its own item. |
| Per-character lean-rule overrides (rules scoped to one encounter profile instead of a role) | The role-scoped rules cover the operator's example; per-profile overrides are a refinement once the role rules have been played with. |
| Drama engine wardrobe bridge (a `DramaLocationsProjector` equivalent) | Drama has no wardrobe concept; the legacy-freeze rule (O-6) and the Drama invariants (no script, genesis-only) make this a Drama-engine design question, not a port. |
| Per-scenario wardrobe overrides (a `NarrativeOverride` equivalent) | No scenario-level wardrobe need stated; the link's `ContextNote` covers per-character context. |
| LoRA-dataset wardrobe scoping | The LoRA cell's wardrobe slot is supplied by the body reference by design (B-130); linking does not change training-set composition. |

---

## 9. Test plan

- **Round-trip:** `WardrobeHints` persists and reads back; unknown-bit refusal (`WardrobeGarmentHintCatalog.Validate`).
- **Link repository:** add/list/reorder/remove; duplicate (character, asset) refused with a named message; non-wardrobe
  asset refused; missing character template refused; FK restrict on asset delete (service guard message names the link).
- **RP resolution:** owner → links → prose composition; no links ⇒ no block (prompt byte-identical); unresolvable owner
  ⇒ no block + debug log; broken link (missing/non-wardrobe asset) ⇒ named failure; hint labels and `ContextNote`
  rendered; the lean sentence present exactly once per character block.
- **Stat lean (R3):** rule evaluation (comparison/threshold matching, union of matching rules, role normalisation,
  `Any` role, absent dimension ⇒ rule does not match); the lean line quotes the snapshot's real values; no rules /
  no match ⇒ no lean line (block identical to R2); out-of-lean items still listed (never restricted); invalid stored
  rule ⇒ named failure naming the row; seeding writes the four wife rules exactly once.
- **CharacterDataSlot:** wardrobe block renders after appearance for present characters; absent characters get none;
  trim drops the whole block under pressure, never mid-item.
- **Studio pre-fill:** linked item's approved image pre-selected in link order; no approved image ⇒ notice, no binding;
  operator can clear (pre-fill is not a lock).
- **Assembler:** `WardrobeContinuity.assetId` bound when a linked approved image exists; null when not; the moment's
  `clothing` prose unchanged.
- **Scaffold removal:** the wardrobe-look repository test case is deleted with the members; `CharacterAssetCatalogService`
  no longer lists wardrobe looks; `ReferenceBootstrapPanel` wardrobe promotion writes a link; production binding
  carry-through compiles without `WardrobeLookVersionId`.
- **Suite:** full `DreamGenClone.Tests` run green (the repo rule: every implementation change leaves the suite green).

---

## 10. File-by-file change list

**Domain**
- `DreamGenClone.Domain/RolePlay/SceneAssetModels.cs` — `WardrobeGarmentHint` + catalog; widen `NarrativeDescription`
  doc comment; `SceneAsset.WardrobeHints`.
- `DreamGenClone.Domain/RolePlay/CharacterWardrobeLinkModels.cs` — new (`CharacterWardrobeLink`).
- `DreamGenClone.Domain/RolePlay/WardrobeLeanRuleModels.cs` — new (`WardrobeLeanRule` + the pure evaluator).
- `DreamGenClone.Domain/RolePlay/CharacterAppearanceVersionModels.cs` — remove the two wardrobe records.

**Application**
- `DreamGenClone.Application/RolePlay/ICharacterWardrobeLinkRepository.cs` — new.
- `DreamGenClone.Application/RolePlay/IWardrobeLeanRuleRepository.cs` — new.
- `DreamGenClone.Application/RolePlay/ICharacterAppearanceVersionRepository.cs` — remove 9 wardrobe members.

**Infrastructure**
- `DreamGenClone.Infrastructure/RolePlay/CharacterWardrobeLinkRepository.cs` — new (DDL + CRUD + reorder).
- `DreamGenClone.Infrastructure/RolePlay/WardrobeLeanRuleRepository.cs` — new (DDL + CRUD + seed-once).
- `DreamGenClone.Infrastructure/RolePlay/CharacterAppearanceVersionRepository.cs` — remove wardrobe SQL.
- `DreamGenClone.Infrastructure/RolePlay/SceneAssetRepository.cs` — `WardrobeHints` ALTER + select/upsert round-trip.
- `DreamGenClone.Infrastructure/RolePlay/ProductionMediaRepository.cs` — stop reading/writing `WardrobeLookVersionId`.

**Web — services**
- `DreamGenClone.Web/Application/RolePlay/CharacterWardrobeLinkService.cs` — new (validation + guards over the repo).
- `DreamGenClone.Web/Application/RolePlay/WardrobeLeanRuleService.cs` — new (validation + guards over the repo).
- `DreamGenClone.Web/Application/RolePlay/CharacterWardrobeTextResolver.cs` — new (RP resolution, §4.1 + §4.4).
- `DreamGenClone.Web/Application/RolePlay/WardrobeItemService.cs` — prose/hints read-write; delete guard for linked items.
- `DreamGenClone.Web/Application/RolePlay/CharacterAssetCatalogService.cs` — remove the wardrobe branch.
- `DreamGenClone.Web/Application/RolePlay/ReferenceBootstrapService.cs` — rewire wardrobe promotion (§6.3).
- `DreamGenClone.Web/Application/RolePlay/CharacterWardrobeReadinessResolver.cs` — new (the ONE owner→links→approved-image
  resolution; consumed by the Studio pre-fill §5.1 AND the catalogue builder §5.2).
- `DreamGenClone.Web/Application/RolePlay/SceneBeatCatalogueSnapshotBuilder.cs` — `SceneBeatCatalogueProfileSnapshot`
  gains nullable `WardrobeAssetId`; `CreateProfiles` resolves it through the readiness resolver.
- `DreamGenClone.Web/Application/RolePlay/SceneBeatProductionSnapshotBuilder.cs` — pass the field through to the
  source snapshot.
- `DreamGenClone.Web/Application/RolePlay/SceneBeatProductionAssembler.cs` — bind `WardrobeContinuity.assetId` (§5.2).
- `DreamGenClone.Web/Application/RolePlay/ProductionStudioService.cs` — drop `WardrobeLookVersionId` carry-through.
- `DreamGenClone.Web/Application/RolePlay/Prompts/PromptBuildContext.cs` — `ResolvedCharacterDetail.WardrobeText`.
- `DreamGenClone.Web/Application/RolePlay/Prompts/Slots/CharacterDataSlot.cs` — render the wardrobe block (§4.2 + §4.4).
- `DreamGenClone.Web/Application/RolePlay/RolePlayContinuationService.cs` — resolve + pass `WardrobeText` (§4.1).
- `DreamGenClone.Web/Program.cs` — DI registrations.

**Web — UI**
- `DreamGenClone.Web/Components/Assets/CharacterWardrobePanel.razor` — links, prose, hints (§6.1).
- `DreamGenClone.Web/Components/Pages/AssetStudioView.razor` — inspector prose + hints (§6.2).
- `DreamGenClone.Web/Components/Pages/WardrobeLeanRules.razor` — new rules editor (§6.5) + sidebar entry.
- `DreamGenClone.Web/Components/Assets/ReferenceBootstrapPanel.razor` — unchanged call site; service rewired beneath it.
- `DreamGenClone.Web/Components/Pages/SceneImageStudio.razor` — wardrobe pre-fill from links (§5.1).
- `DreamGenClone.Web/Components/Pages/ProductionWorkspace.razor` — drop `WardrobeLookVersionId` from seeding.

**Tests**
- New: link repository, resolver, slot rendering, assembler binding, pre-fill, catalog validation.
- Removed: the wardrobe-look repository test case.
- Updated: any test asserting the old panel header text or the production binding record shape.

---

## 11. Execution order (increments, each green before the next)

| # | Increment | Contents |
|---|---|---|
| S1 | Schema + scaffold removal **(AUTHORIZED)** | `WardrobeGarmentHint` (all three axes) + catalog; `SceneAssets.WardrobeHints`; `CharacterWardrobeLinks` table + repository + service; `WardrobeLeanRules` table + repository + service + seed (≤25 / ≥50); remove the look-version scaffold end-to-end (D8); rewire bootstrap promotion. Suite green. |
| S2 | Authoring UI **(AUTHORIZED)** | Panel + inspector prose/hints editors; link/unlink/reorder/context-note; delete guard; lean-rules editor page (§6.5). Suite green. |
| R2 | RP Session element (**NOT authorized** — legacy prompt path, O-6) | Resolver + `ResolvedCharacterDetail.WardrobeText` + `CharacterDataSlot` block (base lean, §4.2). Suite green. |
| R3 | Stat-driven lean (**NOT authorized** — same legacy path) | Pure rule evaluator + resolver extension + lean line in the block (§4.4). Suite green. |
| P3 | Studio consumption **(AUTHORIZED)** | Readiness resolver; pre-fill from links with lean preference (SceneImageStudio + composition); catalogue profile `WardrobeAssetId` + `WardrobeContinuity.assetId` binding (§5.2). Suite green. |

S1 + S2 + P3 are the authorized unit and stand alone: the library, links, prose, hints, lean rules and Studio
pre-fill all work. R2/R3 (the RP prompt elements) are designed and waiting on an explicit legacy-freeze exception;
until then the lean rules are authored, stored and consumed by the Studio pre-fill, but no RP prompt carries them.

---

## 12. Implementation record (2026-11-12)

**S1 — shipped.** `WardrobeGarmentHint` (11 members, three axes) + `WardrobeGarmentHintCatalog` beside
`LocationPathHint`; `SceneAsset.WardrobeHints` (own column, never `PathHints`); `SceneAssetRepository` gains the
pragma-guarded `WardrobeHints` ALTER, the select/upsert round-trip, and the narrow writer `SetWardrobeAuthoringAsync`
(the ONE writer of the wardrobe prose + hints, the `SetLocationNodeAsync` pattern); `CharacterWardrobeLinks` table
(its asset column is `SceneAssetId`, matching the binding-table convention the asset-delete guard queries) +
`CharacterWardrobeLinkRepository` + `ICharacterWardrobeLinkService`/`CharacterWardrobeLinkService` (the ONE
owner→links path through B-127's resolver); `WardrobeLeanRules` table + `WardrobeLeanRuleRepository` (with the
seed-once marker in `AppMetadata`) + `IWardrobeLeanRuleService`; the pure `WardrobeLeanRuleEvaluator` in the Domain.
The look-version scaffold is removed end-to-end: models, 9 interface members, all repository SQL, the catalog branch
(+ `CharacterAssetVersionKind.Wardrobe`), the repository test case, and `OrderedMediaReferenceBinding.WardrobeLookVersionId`
with its carry-through (the DB column stays, dead and always null). `ReferenceBootstrapService.PromoteAcceptedWardrobeAsync`
now writes a link and seeds the item's prose from the frozen text block; the bootstrap panel's character dropdown
lists CHARACTER TEMPLATES (it listed encounter profiles, whose ids the identity owner resolver refuses — bootstrap
packs were unreachable; the same dropdown feeds the face/body promotions, so this fixes them too). `WardrobeItemService`
gains `SetItemAuthoringAsync`; the asset-delete guard refuses an item that is linked ("a character's wardrobe links").

**S2 — shipped.** `CharacterWardrobePanel`: link/unlink per item card, link ordinal + context note inline, a
garment-details editor (prose + hint chips) per item, linked items first in link order, the header states the new
model. `AssetStudioView`: the same prose + hint editors in the container card for wardrobe items (seeded once per
asset, like the name box). `WardrobeLeanRules.razor` (`/wardrobe-lean-rules`, Configuration group in the nav): role,
stat (canonical + encounter dimensions, grouped), comparison, threshold, hint chips, reorder, delete — one validation
owner shared with the repository.

**P3 — shipped.** `ICharacterWardrobeReadinessResolver`/`CharacterWardrobeReadinessResolver`: the ONE
owner→links→approved-image resolution, with `TryResolveForOwnerAsync` returning null for the documented
"no identity, no wardrobe" state and failing by name on a broken link. `SceneBeatCatalogueProfileSnapshot` gains
nullable `WardrobeAssetId`, resolved in `CreateProfilesAsync` (the builder's `Build` became `BuildAsync`; the corpus
harness composes the builder without the wardrobe stack, which is a composition boundary, not a value substitution).
`SceneBeatProductionAssembler` binds `WardrobeContinuity.assetId` from the profile. `WardrobeSlotPrefill` seeds the
finish step's wardrobe slot from the character's linked items — preferring the item matching the character's current
stat lean (evaluated from the SAME rules and runtime snapshot the RP prompt reads), then link order — and reports
items with no approved image instead of binding nothing silently.

**Tests:** 20 S1 (catalog, authoring round-trip, links, lean rules + evaluator), 4 S2 UI contract, 8 P3 (readiness,
pre-fill, assembler binding) — plus the updated builder/contract/corpus tests for the async `BuildAsync`. Full suite
green at close.

**Deviations from the plan (all recorded, none silent):**
- The link table's asset column is `SceneAssetId` (the plan's DDL said `WardrobeAssetId`) so the asset-delete
  guard's generic in-use query works unchanged; the domain property keeps the clearer `WardrobeAssetId`.
- The bootstrap panel's character dropdown now lists character templates — a fix the rewire forced, because the
  encounter-profile ids it listed before cannot own a wardrobe link (and could not own identity packs either).
- `SceneBeatCatalogueSnapshotBuilder.Build` became `BuildAsync` (the wardrobe resolution is async); the one sync
  caller moved to the async form rather than blocking.
- The corpus benchmark harness composes the catalogue builder without the wardrobe stack (nullable resolver at the
  composition boundary); the app's registration is unconditional, so the app's one decision path is intact.

**R2 + R3 — shipped 2026-11-12 (operator go-ahead same day).** `ICharacterWardrobeTextResolver` /
`CharacterWardrobeTextResolver`: per prompt build, every character in the filtered cast resolves through the SAME
readiness resolver (one owner→links path) and the SAME lean rules + runtime snapshot the Studio pre-fill reads; the
block composes the header, one line per linked garment (name — hint labels — prose — context note), and the lean
line when the character's current state matches a configured rule. The three documented absences are not fallbacks:
no links ⇒ no block (the prompt is byte-identical to the pre-B-196 output), an unresolvable owner ⇒ no block with a
debug log, no matching rule ⇒ no lean line. A BROKEN LINK fails the prompt build by name. The lean line quotes the
character's REAL stat values for the rules that matched (`WardrobeLeanRuleEvaluator.EvaluateDetailed`, with
`Evaluate` delegating to it so one decision path remains), names the preferred garments and weighs them against the
out-of-lean ones — the lean NAMES, it never removes. Hint prose reads the catalog LABEL (`LabelOf`), never the enum
member name. `ResolvedCharacterDetail.WardrobeText` carries the block; `CharacterDataSlot` renders it after the
appearance text for every full-data character (narrative variant, POV persona via the persona character's detail,
NPC self, present partners) and never for comparison-only ones; `Trim` drops the whole block before any truncation,
so no orphan garment line or lean line naming an unlisted garment can survive budget pressure. Tests: 11 R2/R3
(resolver composition, absences, broken-link failure, lean line with real values, neutral state, slot placement,
comparison-only exclusion, trim-whole, detailed evaluator match).

**No-fallback guard:** the R2/R3 code introduces no coalescing — `WardrobeLeanCharacterState` takes a nullable role
and nullable encounter dimensions (a null is the documented absence: no role-scoped rule matches, no dimension rule
matches, nothing fabricated), and the slot's truncation floor is an explicit comparison rather than the flagged
`Math.Max` literal. The guard's debt list lost its one fixed `CharacterDataSlot` F5 entry (baselineCount 900 → 899)
and gained nothing.
