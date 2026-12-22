# Setup DreamGenClone on a New Machine — Complete Reference

**Purpose**: recreate the project on another Windows machine from git, with the full portable content (database content + asset library) and no session data or API keys in git.
**Source of truth**: this file + [`docs/db-snapshot-setup.md`](db-snapshot-setup.md) (database specifics).
**Last verified**: 2026-12-21 — `content-export` and `content-verify` pass against the live dev database; the fresh-clone steps below are the maintained runbook (a clean-host run remains the acceptance).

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

`content-verify` checks the snapshot file directly, so it works before a working database exists:

```powershell
dotnet run --project DreamGenClone.DbQuery -- content-verify
```

Then create the Dev working database from the snapshot:

```powershell
copy DreamGenClone.Web\data\dreamgenclone.snapshot.db DreamGenClone.Web\data\dreamgenclone.dev.db
```

The app's startup migrations and seeders run against this database exactly as before.

---

## 3. Refresh Model Manager configuration from the tracked export

```powershell
dotnet run --project DreamGenClone.DbQuery -- modelmanager-import
```

This replaces the Providers / RegisteredModels / FunctionModelDefaults rows with the key-free mirror in
`model-manager.export.json` (preserving any API keys already entered on this host for matching provider Ids).
The snapshot already carries the same configuration, so this is a consistency step.

---

## 4. Apply host-local data configuration

Run the configuration commands for this host's endpoints/analyzer (they are idempotent and only touch this host's
`dev.db`). At minimum:

```powershell
powershell -ExecutionPolicy Bypass -File .\helpers\dbq.ps1 b100-analyzer-configure
```

If this host reaches ComfyUI at its own address, run the matching provider command too, e.g.:

```powershell
powershell -ExecutionPolicy Bypass -File .\helpers\dbq.ps1 local-comfyui-configure http://<this-host's-comfyui>:8188
```

Provider endpoint commands are documented in [`docs/local-comfyui-model-manager-setup.md`](local-comfyui-model-manager-setup.md).
This is host configuration (depends on the network), not portable content.

---

## 5. Build and start the app

```powershell
dotnet build DreamGenClone.sln
powershell -ExecutionPolicy Bypass -File .\helpers\start-webapp-dev-clean.ps1
```

Always start from `DreamGenClone.Web` in **Development** (the helper does this); otherwise the app opens a different,
empty database. App: `http://localhost:5177`.

---

## 6. Transfer the API keys (never through git)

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

**On the target host** (must be run as the Windows user who will run the app, **after** step 3):

```powershell
dotnet run --project DreamGenClone.DbQuery -- modelmanager-secrets-import D:\secure\model-manager.secrets.json
```

- Prompts for the passphrase; a wrong passphrase or a tampered file fails without changing anything.
- Re-encrypts each provider key with the target user's DPAPI and updates the target `Providers` row (matched by
  provider Id; fails if a provider row is missing, so run `modelmanager-import` first).
- Merges the credential secrets into `DreamGenClone.Web/appsettings.Local.json` (`ModelManagerSecrets`), preserving
  other settings and existing keys.
- Delete the transfer file from both hosts afterwards.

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

## 7. Verify the host is healthy

- [ ] `dotnet run --project DreamGenClone.DbQuery -- content-verify` passes
- [ ] `http://localhost:5177` loads
- [ ] **Templates**, **Scenarios**, **Characters**, **Model Manager**, the scene **asset library**, and the pose library
      show content on the new host
- [ ] **Model Manager → Test Connection** succeeds on a provider with a transferred key
- [ ] `RolePlaySceneBeatAnalyzer` is assigned to the DeepSeek flash model

---

## 8. Refreshing the portable content later (maintainer, on the source host)

When content changes (templates, scenarios, characters, models, asset library, operator-edited Drama rows, …):

```powershell
# Builds the key-free, session-free snapshot from the live dev DB and refreshes model-manager.export.json.
dotnet run --project DreamGenClone.DbQuery -- content-export
dotnet run --project DreamGenClone.DbQuery -- content-verify
git status   # snapshot.db + model-manager.export.json + any changed asset-library files
git add DreamGenClone.Web/data/dreamgenclone.snapshot.db DreamGenClone.Web/data/model-manager.export.json
git add DreamGenClone.Web/data/scene-images/assets DreamGenClone.Web/data/scene-images/identity
git commit
```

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
