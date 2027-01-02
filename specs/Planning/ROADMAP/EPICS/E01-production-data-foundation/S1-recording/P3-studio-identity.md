# E01-S1-P3 — Resolvable references

**Status:** draft

## Goal

Every Drama cast member resolves to a studio character profile, every Drama location to a location asset, and every
worn garment to a wardrobe asset, or an explicit "none" ([DESIGN](../DESIGN.md) §11;
[research §4](../../../RESEARCH/studio-image-dependencies-and-pov.md)).

## Rulings

D-638 and D-641: every character, including Marcus and the background cast, is an Asset Manager character. Only the
wife, husband and other man or men get a point of view. Each Drama agent id then needs a
recorded link to its Asset Manager character, because the studio resolves a character only from an app-scenario
character, template or character asset `[code: CharacterIdentityOwnerResolver.cs]`.

Still open: Sam's differing id.

## Code sites

- `DreamGenClone.Web/Application/RolePlay/SceneBeatPipelineService.cs` (profiles come from the app scenario)
- `DreamGenClone.Web/Application/RolePlay/SceneBeatCatalogueSnapshotBuilder.cs`
- `DreamGenClone.Web/Application/RolePlay/Drama/DramaWardrobeResolver.cs`
- `DreamGenClone.Web/Application/RolePlay/Drama/DramaLocationsProjector.cs` (`LegacyLocationId`; asset id not kept)
- `DreamGenClone.Web/Application/RolePlay/CharacterIdentityOwnerResolver.cs` (no owner path for Drama-only cast)
- `DreamGenClone.Application/RolePlay/ISceneImageWardrobeContext.cs` (garment text only, no asset id)

## Tasks

- [ ] Verify on a dev session which cast members and locations fail to resolve, including Sam's wardrobe.
- [ ] Present the options, plan and any data change; wait for approval.
- [ ] Implement. An unresolved person fails loudly, never with a substitute profile.

## Tests (targeted filters only)

New `DramaStudioIdentityTests`: principal, background character, mismatched id, location with no backdrop.

## Acceptance

The studio lists a profile for every person in a new session of both scenarios.

## Session log
