---
applyTo: 'DreamGenClone.Web/data/**,artifacts/tmp/dbquery/**,DreamGenClone.DbQuery/**,docs/db-schema.md,docs/db-snapshot-setup.md,helpers/start-webapp-dev-clean.ps1,helpers/start-webapp.ps1'
description: 'DB snapshot workflow: why the dev DB grows, the two-DB model (live dev.db vs git-tracked snapshot.db), git safety rules, correct app startup, snapshot refresh, and other-machine setup.'
---

# DB Snapshot Workflow — Complete Reference

## Why the dev database grows
- `RolePlayDebugEvents.MetadataJson` stores FULL built LLM prompts (600 KB+ per `PromptBuilt` event). ~138k events ≈ 1.37 GB, never pruned automatically.
- Other session-runtime bloat: `Sessions` (PayloadJson/AdaptiveStateJson), `RolePlaySemanticInteractionAnalysisState` (full prompts), `RolePlayV2EncounterSummaries` (LLM summaries + enrichment prompts).
- The actual content (characters/scenarios/themes/profiles/config) is **< 1 MB** total; story data ~7 MB.

## Two-DB model
| File | Role | Git |
|---|---|---|
| `DreamGenClone.Web/data/dreamgenclone.dev.db` | Live working DB, has encrypted API keys | **IGNORED** — never tracked |
| `DreamGenClone.Web/data/dreamgenclone.snapshot.db` | Sanitized copy, keys blanked | **TRACKED** — the only DB in git |

The committed `snapshot.db` is a separate point-in-time copy, NOT the live DB. `dev.db` and `snapshot.db` are identical except: API keys (blanked in snapshot), and any timestamps/health-check rows written by the app after the snapshot was taken.

## Hard rules
1. **NEVER commit `dreamgenclone.dev.db` or any `.db`/`.bak` file** — only `dreamgenclone.snapshot.db` is allowed in git.
2. **NEVER run `git clean -fd` / `git clean -fdx`** — it deletes ignored files, including the live `dreamgenclone.dev.db`.
3. `git pull` never touches `dev.db` (it is ignored); it only updates `snapshot.db` and the rest of the repo.
4. App DB path is relative to cwd + environment: **Development → `data/dreamgenclone.dev.db`**, **Production → `data/dreamgenclone.db`**. Always start the app from `DreamGenClone.Web` with `ASPNETCORE_ENVIRONMENT=Development` (as `helpers/start-webapp-dev-clean.ps1` does). Starting it from the repo root, or without the env var, opens the WRONG near-empty DB.
5. Never point the app at `snapshot.db` as its working DB; the snapshot is only for cloning/restoring on a fresh machine.

## Refreshing the snapshot
The supported snapshot-refresh command is `dotnet run --project DreamGenClone.DbQuery -- content-export`, run from the
repository root while the Development working database exists. It builds the sanitized tracked snapshot and refreshes
`model-manager.export.json`; verify it with `dotnet run --project DreamGenClone.DbQuery -- content-verify`. Never
hand-copy `dev.db` over `snapshot.db`: the live database contains encrypted provider keys and session/debug data.

Share portable configuration as reviewed, idempotent named commands in `DreamGenClone.DbQuery`, then run those commands on each host after copying the sanitized base snapshot. Named commands that must be run on every host after a clone:
- `helpers/dbq.ps1 b100-analyzer-configure` (B-100 scene-beat analyzer model)
- `helpers/dbq.ps1 b137-krea2-configure` (B-137 Krea 2 model row + scene-LoRA catalog)

Commands like these exist because an ad-hoc `.sql` seed is not portable: it is not in git, it is not reviewed, and it cannot be re-run safely. When a feature needs data on every host, add a named idempotent command rather than a query file.

For authored Party room-graph changes, apply `content/drama/room-graph/party.json` to the source dev DB with
`helpers/dbq.ps1 drama-room-graph` before `content-export`. The command backs up and validates the data; `--force`
replaces non-empty graph data that differs from the pack, so review those differences before using it. The snapshot
copies `SceneAssets`, which means new hosts receive the imported graph without a per-host force import. Existing
working databases do not receive snapshot changes through `git pull` and need a one-time migration when stale.

## Pruning the dev DB (only when explicitly asked)
- Stop the web app first (it locks the DB).
- Prune session tables: `helpers/dbq.ps1 exec artifacts/tmp/dbquery/queries/prune_sessions.sql`, then `VACUUM`.
- Content tables (characters/scenarios/themes/profiles/config/story) are never touched by the prune.

## Other machine setup
Follow `docs/setup-other-machine.md` for the complete, current procedure, including the guarded snapshot copy,
required host-local configuration, optional key-free Model Manager synchronization, encrypted secrets import, and
Development-profile debugging. Never overwrite an existing `dreamgenclone.dev.db` as part of setup.

## Tooling
- Use `helpers/dbq.ps1` / `helpers/dbq-session.ps1` for all DB queries against `dreamgenclone.dev.db`. See `dbquery-reference.instructions.md`.
- The complete schema is checked in at `docs/db-schema.md`; after a schema-changing migration run `helpers/dbq.ps1 schema-export` and `schema-verify`.
- Helper scripts for size analysis, snapshot creation, and DB diffing live in `artifacts/tmp/dbquery/*.py`.
