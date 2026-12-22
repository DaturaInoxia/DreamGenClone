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

## One-time setup on a new host

1. Clone the repo (with Git LFS: `git lfs install`, then `git clone …`, `git lfs pull`).
2. Optionally verify the snapshot directly (no working DB needed): `content-verify`.
3. Create the working database from the snapshot:
   ```powershell
   copy DreamGenClone.Web\data\dreamgenclone.snapshot.db DreamGenClone.Web\data\dreamgenclone.dev.db
   ```
   (macOS/Linux: `cp …`; note that DB-stored API keys require Windows DPAPI — see the main setup doc.)
4. Refresh Model Manager config from the tracked mirror:
   ```powershell
   dotnet run --project DreamGenClone.DbQuery -- modelmanager-import
   ```
5. Apply host-local configuration commands (endpoints/analyzer) as needed:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\helpers\dbq.ps1 b100-analyzer-configure
   ```
6. Start the app (Development): `powershell -ExecutionPolicy Bypass -File .\helpers\start-webapp-dev-clean.ps1`.
7. Transfer API keys without git, either by encrypted transfer:
   ```powershell
   # source host, as the Windows user that entered the keys
   dotnet run --project DreamGenClone.DbQuery -- modelmanager-secrets-export D:\secure\model-manager.secrets.json
   # target host, as the Windows user that runs the app, after modelmanager-import
   dotnet run --project DreamGenClone.DbQuery -- modelmanager-secrets-import D:\secure\model-manager.secrets.json
   ```
   or by re-entering each provider key in **Model Manager** and setting the `ModelManagerSecrets` values in the
   target's git-ignored `DreamGenClone.Web/appsettings.Local.json`.

## Keeping your working DB safe

- `dreamgenclone.dev.db` is git-ignored. A `git pull` will **never** overwrite it.
- **NEVER run `git clean -fd` or `git clean -fdx`** — this deletes ignored files, including your working database and
  session media.
- Always start the app from the `DreamGenClone.Web` folder in Development mode (the helper script does this). If you
  launch the DLL manually, run it from `DreamGenClone.Web` with `ASPNETCORE_ENVIRONMENT=Development`, otherwise the app
  opens a different, empty database.

## Refreshing content from git later

`git pull` updates the snapshot, the model-manager mirror and LFS assets. To adopt the updated snapshot on an existing
host, either re-copy it over `dev.db` (loses local sessions and re-requires keys/step 4+5) or run the idempotent
`modelmanager-import` / seeding commands you need. Re-enter or re-import API keys after replacing `dev.db` from the
key-free snapshot.

## What is intentionally not portable in the DB

- API keys (`Providers.ApiKeyEncrypted` cleared; `ModelManagerSecrets` lives in git-ignored `appsettings.Local.json`).
- RP/Drama session history and debug events, session scene images/videos and their edit history, transient job queue
  rows, health checks, prompt test runs and internal backup tables.
- Model weights/checkpoints themselves are host files on the ComfyUI/render host, not database rows.
