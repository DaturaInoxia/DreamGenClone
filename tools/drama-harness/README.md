# drama-harness (B-177, S1)

Recipes for the `DreamGenClone.SessionHarness` `legacy` command. A recipe is the session-create wizard's request,
expressed as data: the fields the `RolePlayCreate.razor` page sends for one scenario.

## the-party-legacy.json

A **draft** for operator review (T-S1-05 requires review before the live run, T-S1-10). Derived 2026-11-03 from the dev
DB (`DreamGenClone.DbQuery/queries/b170-s2-party-manifest.sql`).

Derived from data:

- `scenarioId` / `scenarioName` — the scenario row `The Party`.
- `characterStatOverrides` — Becky (`4a3e7417-…`) and Dean (`a9e0782a-…`) starting stats from their `BaseStats`.
- `themeSelections` — empty (the wizard sends an empty list unless the operator explicitly selects themes, in which
  case the scenario's `DefaultRPThemeProfileId` is used).

**Needs operator input (not derivable — the IDs dangle):**

- `personaCharacterId` — the persona (the husband) is a persona template referenced as
  `persona-template:e5043e83-e414-4ced-9f79-239623df0ab3`, but that row is not in `Templates`. Currently null.
- The scenario's `DefaultRPThemeProfileId` (`b8d7bf4866f24676a468468c55c2b345`) is not in `RPThemeProfiles`, so the
  default theme profile is dangling. This is the known data issue recorded in the B-192 backlog note.

The loader (`LegacyRecipeLoader`) fails on any missing required field (`scenarioName`, `title`, `scenarioId`); optional
fields parse as empty.

## Rule

Live harness runs execute only on the operator's main machine (O-17); other machines run offline tests.
