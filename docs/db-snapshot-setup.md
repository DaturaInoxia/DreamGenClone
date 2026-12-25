# Setting up DreamGenClone on another machine (database)

> **Complete step-by-step (clone → DB → content → keys → build → run → verify): see
> [`docs/setup-other-machine.md`](setup-other-machine.md).** This file covers the database-specific details.

## What you get from git

The repo tracks exactly **one** database file: `DreamGenClone.Web/data/dreamgenclone.snapshot.db`.

- It is a **sanitized content snapshot** of the working database: complete current schema and every content table
  (templates, scenarios, characters, themes, profiles, the asset-library metadata, story library, studio
  production/playground rows, provider/model configuration, operator-edited Drama catalog rows) — but **no session
  or runtime rows and no API keys**.
- The live working database (`dreamgenclone.dev.db`) is git-ignored and is created from the snapshot.
- The whole asset library (`DreamGenClone.Web/data/scene-images/assets/` and `identity/`) and the pose library
  (`DreamGenClone.Web/wwwroot/pose-library/`) are tracked alongside the DB (assets via Git LFS).
- Provider/model configuration is also mirrored key-free in `DreamGenClone.Web/data/model-manager.export.json`.

## How the snapshot stays current

```powershell
# Build the snapshot from the live dev DB and refresh model-manager.export.json in the same run.
dotnet run --project DreamGenClone.DbQuery -- content-export
# Verify: no keys, no session rows, required content present, all referenced assets exist.
dotnet run --project DreamGenClone.DbQuery -- content-verify
```

`content-export` copies the complete schema, copies rows only for content tables, empties session/runtime tables
(including `DurableBackgroundJobs`, debug events, session images/videos metadata, edit sessions, the production
pipeline and `_*` backups), clears `Providers.ApiKeyEncrypted`, runs `PRAGMA integrity_check`, and refuses to write
the file if any key or session row remains. The exact keep/exclude list lives in
`DreamGenClone.DbQuery/ContentSnapshot.cs`.

Never hand-copy `dreamgenclone.dev.db` over the snapshot — it contains DPAPI-encrypted API keys, session history and
session media. Portable changes are either content (refreshed by `content-export`) or idempotent named
`DreamGenClone.DbQuery` commands (host-local configuration such as `b100-analyzer-configure`).

The Party room graph is authored in `content/drama/room-graph/party.json` and persisted on `SceneAssets`. Apply graph
changes to the source dev DB with `helpers/dbq.ps1 drama-room-graph` before `content-export`; the importer takes a
backup and refuses to replace a different non-empty graph unless `--force` is explicitly supplied. After export, a
fresh host gets the migrated `SceneAssets` from the snapshot. An existing working DB remains independent and needs a
one-time import if it still has the older graph.

## One-time setup on a new host

1. Clone the repo (with Git LFS: `git lfs install`, then `git clone …`, `git lfs pull`).
2. Optionally verify the snapshot directly (no working DB needed): `content-verify`.
3. Create the working database from the snapshot:
   ```powershell
   $workingDb = 'DreamGenClone.Web\data\dreamgenclone.dev.db'
   if (Test-Path -LiteralPath $workingDb) {
       throw "Working database already exists at $workingDb; do not overwrite it during setup."
   }
   Copy-Item -LiteralPath 'DreamGenClone.Web\data\dreamgenclone.snapshot.db' -Destination $workingDb
   ```
   (macOS/Linux: `cp …`; note that DB-stored API keys require Windows DPAPI — see the main setup doc.)
4. The snapshot already contains Model Manager configuration. If you intentionally need to synchronize an existing
   working DB from the key-free tracked export, run:
   ```powershell
   dotnet run --project DreamGenClone.DbQuery -- modelmanager-import "DreamGenClone.Web\data\model-manager.export.json"
   ```
5. Apply the required host-local configuration commands:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\helpers\dbq.ps1 b100-analyzer-configure
   powershell -ExecutionPolicy Bypass -File .\helpers\dbq.ps1 b137-krea2-configure
   ```
6. Import the encrypted Model Manager secrets bundle **before** starting the app. If it is at the repository root:
   ```powershell
   dotnet run --project DreamGenClone.DbQuery -- modelmanager-secrets-import ".\model-manager.secrets.json"
   ```
   or by re-entering each provider key in **Model Manager** and setting the `ModelManagerSecrets` values in the
   target's git-ignored `DreamGenClone.Web/appsettings.Local.json`. `model-manager.secrets.json` is the encrypted
   bundle from the source host; it is different from the key-free tracked
   `DreamGenClone.Web/data/model-manager.export.json`.
7. For IDE debugging, launch `DreamGenClone.Web` with the `http` profile from its launch settings, from the project
   directory, in Development mode. The URL is `http://localhost:5003`; the app uses the `dreamgenclone.dev.db`
   working copy, not the tracked snapshot.

## Keeping your working DB safe

- `dreamgenclone.dev.db` is git-ignored. A `git pull` will **never** overwrite it.
- Only copy the snapshot to `dev.db` when `dev.db` does not already exist. Overwriting an existing working DB loses
  local sessions, host settings, and API keys.
- **NEVER run `git clean -fd` or `git clean -fdx`** — this deletes ignored files, including your working database and
  session media.
- Always start the app from the `DreamGenClone.Web` folder in Development mode (the helper script does this). If you
  launch the DLL manually, run it from `DreamGenClone.Web` with `ASPNETCORE_ENVIRONMENT=Development`, otherwise the app
  opens a different, empty database.

## Refreshing content from git later

`git pull` updates the snapshot, the model-manager mirror and LFS assets. Do not overwrite an existing `dev.db` just
to adopt the updated snapshot: that replaces local sessions, host settings, and API keys. Use the appropriate
idempotent import/seeding commands for changed content. Recreate `dev.db` from the snapshot only when intentionally
resetting the working database, after backing up anything you need.

**Operator-edited Drama rows are not migrated by seeding.** Startup seeding (and `drama-seed`) intentionally skips any
catalog entry whose current version has `Origin = Operator` (the R-5 rule), including operator-edited `ScenarioSetup`
and `CharacterDefinition` rows. A pack change or a newly required payload field therefore reaches the tracked
snapshot and fresh hosts, but not an existing `dev.db`; the skipped row can remain stale until a session starts and
fails with `DRAMA-CFG-002`. When a pulled pack adds or changes a required field, back up `dev.db` and migrate the
active operator row explicitly (copy the repaired row from the snapshot only after confirming it differs by exactly
that field, keep one active version, and record the payload, hash, and recovery SQL). The known D-527 case is Party
`ScenarioSetup` v25 → v26 adding `maxOtherMen`; see the Drama backlog and handoff 07.

**Drama room graphs are also not applied by seeding.** A location asset's cover zones/vantages/sightlines live on
`SceneAssets` and are written by the `drama-room-graph` importer, not by `drama-seed`. After pulling a room-graph
change, an existing `dev.db` keeps its older graph (a missing `maxCoveredParticipants` then fails the Drama place
projection with `DRAMA-CFG-002` at session create). Run `helpers/dbq.ps1 drama-room-graph` once on that working DB
(or `--force` after reviewing a reported difference); fresh hosts inherit the graph from the snapshot.

## What is intentionally not portable in the DB

- API keys (`Providers.ApiKeyEncrypted` cleared; `ModelManagerSecrets` lives in git-ignored `appsettings.Local.json`).
- RP/Drama session history and debug events, session scene images/videos and their edit history, transient job queue
  rows, health checks, prompt test runs and internal backup tables.
- Model weights/checkpoints themselves are host files on the ComfyUI/render host, not database rows.
