# B-168 — Location Entity — Requirements

**Extends:** `README.md` (the plan). Decision authority: D1–D10.

---

## Functional requirements

| ID | Requirement |
|---|---|
| FR-B168-01 | A location is a **first-class node** persisted on the existing `SceneAsset` record (`Type=Location`), not a profile template and not inline scenario text. |
| FR-B168-02 | The location tree is **uniform and nests to arbitrary depth**: a node is distinguished only by `LocationNodeKind` (`World` / `Location` / `SubSpace`) and `ParentAssetId`. |
| FR-B168-03 | Every node carries a `NarrativeDescription` (RP text), an image prompt (the existing `Prompt` column), and its own named images. |
| FR-B168-04 | A **simple spot** (single image, no interior text) stays a named image on its node; a **complex interior** (own text + multiple angles) is a `SubSpace` node. |
| FR-B168-05 | The `World` node holds the shared environment; child nodes do not re-describe it. The world's text and prompt are always injected as a **separate ambient element** beside any node's own (D10) — no chain-walking, no merging. |
| FR-B168-06 | A node may carry a single, named **VoyeurVariant**: `VoyeurNarrativeDescription` + `VoyeurImagePrompt` (text only). |
| FR-B168-07 | The voyeur feature is **text only** — images are not tagged, segregated, or excluded from the normal picker. |
| FR-B168-08 | Path hints are stored as a **bitmask** of `LocationPathHint` (fixed seed list). No operator extension. |
| FR-B168-09 | The RP engine reads `PathHints` to choose/steer locations. (Storage + taxonomy ship here; the selection consumer is a follow-on.) |
| FR-B168-10 | Scenarios **reference** locations by `LocationNodeId` with an optional per-scenario `NarrativeOverride`; they no longer embed canonical text. |
| FR-B168-11 | Old scenario payloads (inline `Location.Description` / `TemplateId`) still deserialize via legacy setters and upgrade on the next save. |
| FR-B168-12 | The voyeur text/prompt is injected **only into a voyeur-path character's own prompt**. A character is on the voyeur path when `CharacterProfile.HiddenVoyeur` is set, OR `CharacterProfile.EncounterStats["Voyeurism"]` is `> 45`. It is never merged into the base/ambient description. **Drama amendment (2026-11-09):** the same profile rule gates the Drama prompt via the snapshotted `CastMember.Voyeur`; the generated Drama dimension is not the gate. |
| FR-B168-13 | Studio/Qwen reference binding uses the node's `Views` (all accepted images); Krea uses the node's image prompt compiled per-model by the existing compiler. |

> **Drama bridge amendment (2026-11-09):** `SceneAssets` also carries `DramaInclude`,
> `DramaLocationId`, `DramaPrivacy` and `DramaAdjacentJson`. Those are Drama projection metadata, not
> narrative fields; see `../B-170-rp-engine-holistic-analysis/DRAMA-LOCATION-BRIDGE-PLAN.md`.

---

## Non-functional requirements

| ID | Requirement |
|---|---|
| NFR-B168-01 | **Additive schema only** — pragma-guarded `ALTER TABLE`; no destructive migration. |
| NFR-B168-02 | **No existing RP-session data migration.** Only the scenario payload needs backward-compatible read. |
| NFR-B168-03 | **No silent fallback** — a missing/blank required value fails with an explicit message naming the remedy (repo rule). |
| NFR-B168-04 | Full test suite green before the work is called done (repo rule). |
| NFR-B168-05 | **No JSON blobs for typed location fields** — path hints are a bitmask integer; the voyeur variant is two TEXT columns. |
