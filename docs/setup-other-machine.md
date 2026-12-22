# Setup DreamGenClone on a New Machine — Complete Reference

**Purpose**: recreate the project on another Windows machine from git, with the full portable content (database content + asset library) and no session data or API keys in git.
**Source of truth**: this file + [`docs/db-snapshot-setup.md`](db-snapshot-setup.md) (database specifics).
**Last runtime verification**: 2026-12-21 — `content-export` and `content-verify` pass against the live dev database. The setup guidance was updated on 2026-12-22; a clean-host run remains the acceptance.

> **Windows hosts only for stored provider keys.** Database-stored provider keys are encrypted with Windows DPAPI
> (`DataProtectionScope.CurrentUser`). A Linux/macOS host can only use `CredentialReference` secrets from
> `appsettings.Local.json`; `ApiKeyEncryptionService` throws on non-Windows.

---

## What is in git (portable content)

| Path | Contents |
|---|---|
| `DreamGenClone.Web/data/dreamgenclone.snapshot.db` | Sanitized content database built by `content-export`: complete current schema, content rows only, **no session/runtime rows and no API keys**. |
| `DreamGenClone.Web/data/model-manager.export.json` | Providers, registered models and function defaults (**no keys**); refreshed by `content-export`. |
| `DreamGenClone.Web/data/scene-images/assets/` + `identity/` | The **whole** studio asset library (characters, locations, wardrobe, identity references), stored in **Git LFS**. |
| `DreamGenClone.Web/wwwroot/pose-library/` | Pose skeletons and packs (authored + pack-derived). |
| `content/drama/` | The Drama content pack (authored source; seeded at startup). |
| `pose-packs/`, source, tests, helpers, docs | Everything else needed to build and run the app. |

**Not in git** (by design): working databases (`dreamgenclone.dev.db`, `dreamgenclone.db`, `.bak*`), session images and
videos (`scene-images/<session-id>/`, `scene-videos/`), logs, backups, model weights / ComfyUI checkpoints, and API
keys. `git clean -fdx` would delete the ignored working database and session data — never run it.

The asset library is large (~3.7 GB across ~2,900 files). Git LFS stores the blobs; the GitHub LFS storage/bandwidth
quota must cover them, and a clone needs Git LFS installed (otherwise the assets come down as pointer files).

---

## 0. Prerequisites on the new machine

- [ ] Windows (for database-stored provider keys; see note above)
- [ ] Git **and Git LFS** (`git lfs version`)
- [ ] .NET SDK **9.0** (`dotnet --version` → `9.x`)
- [ ] ComfyUI / local model files on the render host — unchanged; the app's Model Manager rows only reference them
- [ ] Disk: ~3.7 GB for the asset library, plus ~3.7 GB of LFS objects inside `.git/lfs`

---

## 1. Clone the repo (with LFS assets)

```powershell
git lfs install
git clone <your-repo-url>
cd DreamGenClone
git checkout development
git lfs pull
```

---

## 2. Verify the tracked snapshot, then create the working database

`content-verify` checks the tracked snapshot directly, so it works before a working database exists. It does not
verify `dev.db`:

```powershell
dotnet run --project DreamGenClone.DbQuery -- content-verify
```

Create the Development working database from the snapshot only if it does not already exist:

```powershell
$workingDb = 'DreamGenClone.Web\data\dreamgenclone.dev.db'
if (Test-Path -LiteralPath $workingDb) {
    throw "Working database already exists at $workingDb; do not overwrite it during setup."
}
Copy-Item -LiteralPath 'DreamGenClone.Web\data\dreamgenclone.snapshot.db' -Destination $workingDb
```

The tracked `dreamgenclone.snapshot.db` is a sanitized starter copy. `dreamgenclone.dev.db` is the local working copy
that receives startup migrations, host settings, API keys, and session data. The app must use the working copy, never
the tracked snapshot. If `dev.db` already exists, keep it; do not overwrite it as part of setup.

The snapshot carries the Asset Manager location rows, including the Party room graph. A fresh host using the current
snapshot does not need to force-import that graph. An existing `dev.db` that predates a room-graph update needs the
one-time importer described in section 9; do not replace the working DB with the snapshot to pick up that change.

---

## 3. Optionally synchronize Model Manager configuration

The snapshot already includes the portable provider/model/function configuration. If you created `dev.db` from the
snapshot in step 2, skip this step. On an existing working database, run this only when you intend to synchronize its
Model Manager configuration with the tracked key-free export:

```powershell
dotnet run --project DreamGenClone.DbQuery -- modelmanager-import "DreamGenClone.Web\data\model-manager.export.json"
```

This imports provider/model/function configuration, not API keys. It is different from the encrypted
`model-manager.secrets.json` bundle used in step 6. If you run it, do so before importing that bundle.

---

## 4. Apply host-local data configuration

Run the configuration commands for this host's endpoints/analyzer (they are idempotent and only touch this host's
`dev.db`). At minimum:

```powershell
powershell -ExecutionPolicy Bypass -File .\helpers\dbq.ps1 b100-analyzer-configure
powershell -ExecutionPolicy Bypass -File .\helpers\dbq.ps1 b137-krea2-configure
```

If this host reaches ComfyUI at its own address, run the matching provider command too, e.g.:

```powershell
powershell -ExecutionPolicy Bypass -File .\helpers\dbq.ps1 local-comfyui-configure http://<this-host's-comfyui>:8188
```

Provider endpoint commands are documented in [`docs/local-comfyui-model-manager-setup.md`](local-comfyui-model-manager-setup.md).
This is host configuration (depends on the network), not portable content.

---

## 5. Build the app

```powershell
dotnet build DreamGenClone.sln
```

---

## 6. Import the encrypted Model Manager secrets bundle

The encrypted bundle exported from the other host is at
`C:\zPersonal\src\DreamGenClone\model-manager.secrets.json`. It is git-ignored; do not open it or add it to Git.
Import it into this machine's Development database from the repository root:

```powershell
dotnet run --project DreamGenClone.DbQuery -- modelmanager-secrets-import ".\model-manager.secrets.json"
```

This command prompts for the bundle passphrase, re-encrypts provider keys for the current Windows user, and merges
`ModelManagerSecrets` into the git-ignored `DreamGenClone.Web/appsettings.Local.json`. It fails if the provider rows
are missing. The fresh snapshot from step 2 already contains the provider rows; if they are missing from an existing
working DB, intentionally synchronize the key-free configuration in step 3 first. If the bundle is stored elsewhere,
pass its full path instead.

### Creating or transferring the bundle (never through git)

The provider keys in the database are DPAPI-encrypted for the **source Windows user**, so they cannot be copied with
the DB. `modelmanager-export`/`modelmanager-import` deliberately carry no keys. Use one of:

### Option A — passphrase-encrypted transfer (recommended)

**On the source host** (must be run as the Windows user who entered the keys):

```powershell
dotnet run --project DreamGenClone.DbQuery -- modelmanager-secrets-export D:\secure\model-manager.secrets.json
```

- Prompts for a passphrase twice (masked; or reads one line from stdin when redirected — never pass the passphrase on
  the command line).
- Writes an **AES-256-GCM / PBKDF2-SHA256** encrypted envelope containing the decrypted provider keys and the
  `ModelManagerSecrets` entries from the git-ignored `DreamGenClone.Web/appsettings.Local.json`.
- The file is git-ignored (`*.secrets.json`, `model-manager.secrets*.json`); no plaintext key is written.
- Copy it to the target host over a private channel (USB/SCP), then delete it from the source.

**On the target host**, place the encrypted bundle at the repository root as `model-manager.secrets.json` and run the
import command above as the Windows user who will run/debug the app. A wrong passphrase or tampered file fails without
changing anything. Delete the transfer file from both hosts after confirming the import succeeded.

### Option B — manual re-entry

Web app → **Model Manager** → edit each provider → enter its API key. For providers whose `CredentialReference` is set
(e.g. `runpod`, `lmstudio-local`), add the matching named secret under `ModelManagerSecrets` in the target's
git-ignored `DreamGenClone.Web/appsettings.Local.json`:

```json
{
  "ModelManagerSecrets": {
    "RunPod": "<key>"
  }
}
```

### Other local credentials

`helpers/runpod/.runpod-env.ps1` (RunPod/Civitai/S3/GHCR helper-script credentials) is git-ignored and is **not**
part of the Model Manager transfer. If you use those helper scripts on the new host, copy that file over a private
channel separately.

---

## 7. Run and debug the app

For IDE debugging, launch `DreamGenClone.Web` with the `http` profile in
[`DreamGenClone.Web/Properties/launchSettings.json`](../DreamGenClone.Web/Properties/launchSettings.json). It sets
`ASPNETCORE_ENVIRONMENT=Development` and listens on `http://localhost:5003`. Ensure the working directory is
`DreamGenClone.Web`; the app resolves the active DB relative to that directory and will use
`DreamGenClone.Web\data\dreamgenclone.dev.db`.

The equivalent PowerShell launch from the repository root is:

```powershell
Push-Location .\DreamGenClone.Web
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --launch-profile http
```

Do not use the tracked snapshot as the app's working database. `start-webapp-dev-clean.ps1` is a standalone starter,
not an IDE debugging profile; it stops an existing dev app before rebuilding, so avoid it when an app is already
running.

## 8. Verify the host is healthy

- [ ] `content-verify` passed against the tracked snapshot in step 2
- [ ] `http://localhost:5003` loads under the `http` Development profile
- [ ] **Templates**, **Scenarios**, **Characters**, **Model Manager**, the scene **asset library**, and the pose library
      show content on the new host
- [ ] **Model Manager → Test Connection** succeeds on a provider with an imported key
- [ ] `RolePlaySceneBeatAnalyzer` is assigned to the DeepSeek flash model

---

## 9. Refreshing the portable content later (maintainer, on the source host)

When content changes (templates, scenarios, characters, models, asset library, operator-edited Drama rows, …):

```powershell
# Apply authored Party room-graph changes to SceneAssets before exporting the snapshot.
powershell -ExecutionPolicy Bypass -File .\helpers\dbq.ps1 drama-room-graph

# Builds the key-free, session-free snapshot from the live dev DB and refreshes model-manager.export.json.
dotnet run --project DreamGenClone.DbQuery -- content-export
dotnet run --project DreamGenClone.DbQuery -- content-verify
git status   # snapshot.db + model-manager.export.json + any changed asset-library files
git add DreamGenClone.Web/data/dreamgenclone.snapshot.db DreamGenClone.Web/data/model-manager.export.json
git add DreamGenClone.Web/data/scene-images/assets DreamGenClone.Web/data/scene-images/identity
git commit
```

`content/drama/room-graph/party.json` is the authored source for the Party's Asset Manager graph. The importer takes a
timestamped backup and validates the whole graph. If an existing non-empty graph differs, it reports a conflict and
leaves it alone; use `--force` only after reviewing the difference, because that replaces the graph fields from the
authored source. `content-export` then carries the imported `SceneAssets` rows into the portable snapshot, so new hosts
inherit the graph without running a force import individually. Existing working databases are not overwritten by
`git pull` and need the importer once if they still contain the older graph.

`content-export` copies the complete schema and content rows only, empties session/runtime tables, clears every
`Providers.ApiKeyEncrypted`, and refuses to write the file if any key, session row, or integrity failure remains.
**Never** hand-copy `dev.db` over the snapshot and never commit `dev.db`/`.bak` files.

### What `content-export` keeps and what it excludes

**Kept** (everything not listed under Excluded): templates, scenarios, characters, character identity packs/angles/body
views and the whole asset-library metadata (`SceneAssets`, `SceneAssetImages`, `SceneImageReferenceAssets`, …), RP
themes/config tables, pose libraries/presets, scene LoRAs, image compiler/staging/profile config, story library
(`ParsedStories`, stories/analyses/ratings/collections), studio production/playground assets, provider/model
configuration (keyless), and the full Drama catalog including **operator-edited rows** (`DramaCatalogEntries`).

**Excluded** (schema is kept; rows are emptied):
- Session history: `Sessions`, `RolePlayV2*`, `RolePlayDebugEvents`, `RolePlaySemanticInteractionAnalysisState`,
  `SteeringGenerationRecords`, `DramaSessions`, `DramaSteps`, `DramaStateSnapshots`, `DramaBeliefs`, `DramaFacts`,
  `DramaLlmCalls`, `DramaGenesisSeeds`.
- Session media/studio outputs: `SceneImages`, `SceneImagePrompts`, `SceneImageProductionGroups`, `SceneVideos`,
  `SceneVideoCoveragePlans`, `SceneImageBeatAnalyses`, `MediaEdit*` sessions/attempts/revisions,
  `SceneImageEdit*` sessions/attempts/revisions, the `SceneBeat*` and `SceneMoment*` pipelines,
  `ProducedImages`, `Production*`, `CompiledMediaBriefs/Requests`, `ActorVantages`.
- Transient runtime: `DurableBackgroundJobs` (never carry a job queue to a new host), `HealthCheckResults`,
  `PromptTestRuns`, `DatabaseBackups`, `_*` internal backup tables, `sqlite_*`.
- `Providers.ApiKeyEncrypted` is always cleared.

Session image/video **files** (`scene-images/<session-id>/`, `scene-videos/`) are not tracked; the asset library
(`scene-images/assets/`, `scene-images/identity/`) is.

---

## Safety rules

- **NEVER** `git clean -fd` / `git clean -fdx` — deletes the live `dev.db` and ignored media.
- **NEVER** commit `dev.db`, any `.db`/`.bak` other than `dreamgenclone.snapshot.db`, or secrets files.
- `git pull` never touches `dev.db` (ignored); it updates `snapshot.db`, `model-manager.export.json` and LFS assets.
- The snapshot is binary and merge-prone: refresh it from the source host with `content-export`, one owner at a time.
- API keys never go through git; use the encrypted secrets transfer or re-enter them.
