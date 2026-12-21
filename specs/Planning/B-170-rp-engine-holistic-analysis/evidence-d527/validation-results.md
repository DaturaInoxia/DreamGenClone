# Validation and evidence checks performed for this package

**Run on:** 2026-12-21, repository `development`, before standalone commits `ead7dae9` and `991cdd60`.

## DbQuery exporter build

`dotnet build DreamGenClone.DbQuery --nologo` → **BUILD_OK, 0 errors, 0 warnings**.

## Compact exporter smoke test

Generated a two-session compact package to a temp directory:

```
dotnet run --project DreamGenClone.DbQuery --no-build -- drama-evidence-export <tmp> --compact \
  020dc906-5aa8-4be5-a722-7e280fb41821 \
  882f9755-d2f4-4a8a-9537-c6263c5325cb
```

Checks:

- exit code 0;
- 16.9 KB;
- no `catalog/` directory (no full active catalog payload);
- no `.db`, `.sqlite`, `.bak`, or `.wal` files;
- no `RequestJson`, `ResponseText`, `MetadataJson`, or `ApiKey` fields found.

## Compact package integrity

For the committed package:

- `manifest.json` format is `d527-evidence-compact/v1`;
- all manifest file hashes/byte counts re-verified against the files on disk:
  `MANIFEST_OK`;
- `NO_DB_FILES`;
- `NO_SENSITIVE_PAYLOAD_FIELDS`;
- `checksums.sha256` covers the top-level package files.

## No-fallback guard (NOT GREEN — treat as input, not a pass)

`RolePlayNoFallbackGuardTests.DramaFolders_HaveNoFallbacks` was run with:

```
dotnet test DreamGenClone.Tests --nologo \
  --filter "FullyQualifiedName~RolePlayNoFallbackGuardTests.DramaFolders_HaveNoFallbacks"
```

**Result: FAIL.** This is a pre-existing/current tree finding, not D-527 fix evidence. The offenders reported by the
scanner include:

- `DreamGenClone.Web/Application/RolePlay/Drama/Journal/DirectorPanelView.cs:506` (F6,
  `.OrderBy(candidate => candidate.EligibleAfter ? 1 : 0)`)
- `DreamGenClone.Web/Application/RolePlay/Drama/Journal/DirectorPanelView.cs:562` (F1,
  `var blocked = journal.Blocked ?? []`)
- `DreamGenClone.Web/Application/RolePlay/Drama/Journal/DramaNightView.cs:343` (F1,
  `(ClockStart is { } ? ... : plan.Time?.ElapsedMinutes ?? 0)`)

Do not claim a "zero fallback" baseline in the architecture. The scanner log is intentionally not committed because
it is large/includes warnings; capture the exact remaining offenders from the test output during the next pass and
classify them rather than adding them to the legacy debt list.

## ArcRecognizer active rows (DQ-11)

`active-arc-recognizers.json` contains the three active rows: `arc.affair`, `arc.discovery`, `arc.sanctioned`. They
are `Origin = ContentPack`, `PackVersion = 1.6.27`, `Version = 1` — old content rows, not operator edits. Any
"retire vs restore" migration should not call them duplicate operator rows. The content pack source tree has no
`content/drama/ArcRecognizer/` folder while `DramaStepCatalog`/ArcRecognizer code and these old DB rows exist; DQ-11
must decide whether to restore them to the pack or retire them in a backed-up migration.

## Final review delta

One last review pass over `00-IMPLEMENTATION-ENTRY-GATE.md` and `d527-handoffs/01` checked the policy invariant
arithmetic and count assertions. The disjoint impossible partition is 48 + 48 + 48 + 12 = 156 (Public+None,
Private+Covered, Private+Exposed, Private+None+Husband=Outsider), leaving 288 - 156 = 132 structurally reachable
cells. The engine invariant is simply `Private => Exposure None`; do not describe the disjoint sub-counts as an
implementation that forgets one. `Public + Exposed` is policy-covered but has no reachable Open-contact exhibition
act today.

`4f1b1890` has 8 cast rows because of its legacy `other2` entry; the other inspected sessions have 7 each.
`active-arc-recognizers.json` records the three old ContentPack 1.6.27 ArcRecognizer rows.

No runtime code, content, DB, publish, or harness run is authorised by this review.

## Multi-man evidence truth

`group-facts.json` contains all four live group-act rows. The matching `cast-<sessionId>.json` and
`session-inventory.json` prove that the inspected historical sessions do not establish two other men in one running
encounter. Treat live multi-man as unproven. `4f1b1890` step 17 has `c: "other2"` which is a role placeholder, not
an agent id.
