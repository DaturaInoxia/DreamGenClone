# DreamGenClone Non-Negotiable Rules

> **Before any Drama-engine work**, read `AGENTS.md` at the repository root, and through it
> `specs/Planning/B-170-rp-engine-holistic-analysis/HOLISTIC-STATE-2026-11-29.md` (the entry point: state, in-flight
> work, organised backlog, validation checklist). The page is an index — cite the session id / test / file, never the
> page, as evidence.

> **Then read `specs/Planning/B-170-rp-engine-holistic-analysis/DRAMA-ENGINE-INTENT.md`** — the north star (the genre,
> the encounter as the goal, the warm-up ladder, the manager's pick as the law, the gates-are-routes rule). It is
> referenced by every agent prompt (the scene and position templates carry it). Where the code, a doc or a night
> disagrees with it, the page is right.

## Hard Rule: Code Change = Design Doc Change
- When a code change corrects a behaviour, update the design documents the agents read to verify the design (the intent
  page, the component map, the relevant handoff/design doc, the backlog item) **in the same pass**. The doc is the
  authority the next change is measured against; a correction that lives only in the code will be reverted by the next
  agent reading the stale doc.

## Hard Rule: Verify Before You Claim
- Before saying a thing **needs fixing**, find it in the code.
- Before saying it is **fixed**, verify the result (the build, the test, the journal). A claim without evidence is a defect.
- **One instruction, one scope**: do not touch the app (publish/restart), the tests, or the tree beyond what was asked;
  if the asked change needs more, say so and ask first.

These rules are mandatory for all coding tasks in this repository.

## Hard Rule: Loop Guard (No Repeated Commands)
- If a command (grep, glob, shell, read) returns **identical output twice**, do NOT re-run it. The result is final.
- After a duplicate result: change approach (different pattern, different file, different tool) or stop and report
  the blocker to the user. Never retry the same command a third time.
- If the user says "STOP", "you are looping", or similar: halt the current activity immediately, acknowledge, and
  report state. Do not resume the looped activity without an explicit go-ahead.
- Background: on 2026-12-22 an agent re-issued an identical grep dozens of times after it had already returned
  "No matches found" repeatedly, burning ~7 hours. This rule exists to prevent that failure mode.

## Hard Rule: Never Use Git Restore
- Do NOT use `git restore`, `git checkout --`, `git reset --hard`, or any equivalent to revert files.
- All fixes are forward-only code changes. If a change was wrong, fix it with another forward code edit.

## Hard Rule: No Fallbacks For Gate Values
- For roleplay narrative gate thresholds, always use configured source values.
- Do not introduce fallback/default/backup threshold logic.
- Do not add alternate hidden code paths that change threshold source selection.
- If required values are missing, fail fast with explicit diagnostics instead of substituting defaults.

## Hard Rule: No Fallbacks Across RP Engine
- For all RP engine behavior (selection, phase transitions, adaptive stats, continuation, prompts, safety checks, assistant, and diagnostics), use configured values only.
- Do not introduce hardcoded runtime defaults, guessed substitute values, or hidden backup branches.
- Missing/invalid required RP configuration must fail fast with explicit diagnostics; do not silently continue.
- Any RP behavior control must be configurable in UI-backed persisted data, not hidden in code-only defaults.

## Hard Rule: Obey Explicit User Constraints
- Treat explicit user constraints as requirements, not suggestions.
- Do not re-introduce behavior the user explicitly removed.
- If a requested behavior conflicts with existing code patterns, follow the user requirement and surface the conflict in plain language.

## Hard Rule: All Tests Must Pass On Implementation Changes
- Every implementation change must leave the test suite green — do not introduce or leave failing tests.
- After any code change (implementation, fix, or refactor), run **only the targeted tests** for the changed decision — a `--filter` on the affected class/namespace/test name (e.g. `dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~FinishMoveSelector"`) — and confirm they pass before declaring the task complete.
- Do **not** run the full unit-test suite. It is slow and its noise hides the change's own reds; the targeted run plus the pre-existing-reds list is the proof.
- Report any pre-existing failing tests separately (run the focused namespace before/after if in doubt) — never present them as the change's reds, and never silently ignore them.
- Do not mark a task done, request review, or report a fix while any test is failing.
- New tests written to cover the change must also pass — no skipped or disabled tests as a way to hide failures.
- If a test fails after a change, the change is not complete: fix the code (or, only with explicit user approval, the test) forward — never via `git restore`/reverting.
- Pre-existing failing tests must be reported and resolved (fixed or explicitly removed with user approval) rather than silently ignored.

## Hard Rule: The Session Harness Is Opt-In (Single-Session Default, DQ-17 = A)
- Do not run the SessionHarness (`drama-create`, the seeded/harness nights) unless the operator explicitly asks to include it.
- For ad-hoc checks, run **exactly one session** (`--runs 1`) to validate — no unapproved multi-seed or multi-run sweeps.
- When explicitly authorized by the operator, named situation suites (1 run per named situation) and paired A-vs-B preset comparisons (2 runs: A vs B, same seed) are permitted.
- The harness is a validation aid, not the default proof; the operator's own app session is the acceptance.
- **Before any live write, check the harness executable's integrity label** with
  `icacls DreamGenClone.SessionHarness\bin\Debug\net9.0\DreamGenClone.SessionHarness.exe`. A
  `Mandatory Label\Low Mandatory Level` makes the exe launch at Low integrity; it cannot write the Medium-integrity dev
  DB, so SQLite reports `Error 8: 'attempt to write a readonly database'` while reads and copy runs work. Rebuild into a
  Medium output directory; never lower the DB's permissions or label. See `DreamGenClone.SessionHarness/README.md`
  (§ "Integrity preflight before a live write").

## Hard Rule: Reuse Shared Components — Do Not Invent New UI For What Already Exists
- Before creating a new Razor component, page, picker, panel, or UI pipeline, SEARCH for an existing shared one and use it.
- The image composition UI is **exactly one component**: `ImageStepComposer` (`DreamGenClone.Web/Components/Shared/ImageStepComposer.razor`). Every surface that produces an image — Asset Creator/Manager, Studio Composer, LoRA cells, the edit workspace, the pose library, and the Body tab — MUST present its step through it. Do NOT build a bespoke model picker, reference/face/body/pose selector, prompt box, or generate button for image work; express what differs as data via `ImageStepBlueprintFactory`.
- New surface behaviours belong in `ImageStepBlueprint` / `ImageStepBlueprintFactory` / `ImageStepProfile` (the single place host knowledge lives), never as a second layout or a second pipeline.
- If a shared component cannot express a surface's need, extend the shared component/factory forward — do not fork a private copy.
- The **metadata rail** of every review surface is **exactly one component**: `ImageMetadataRail` (`DreamGenClone.Web/Components/Shared/ImageMetadataRail.razor`). Every route of the review deck — the production-studio attempt deck, the asset batch, the LoRA-dataset scope — renders it, so "what is this image" is answered the same way everywhere. A route difference (which tag store the id belongs to, whether the image is a library asset or one of the app's own renders) is **data the caller passes**, never a second rail.
- **What an image was generated with** is **exactly one record and one view**: `ImageGenerationInputDetails` (one factory per store — `FromAssetImage`, `FromSceneImage`) rendered by `GenerationDetails`. Read provenance from the image's OWN row, by property, and never deserialize `SceneImageStudioSettings` (its defaults would report a recipe the render never used). For a scene image the model shown is `ModelIdentifier` — the model that actually RAN — falling back to `RequestedModelId` only when the render never resolved one; `RequestedModelId` on a rendered row is the **registration's id**, i.e. a GUID, so preferring it prints a GUID where a model name belongs.
- **Tags** are read/written through `IImageTagService` + the `ImageTags` component, which is handed an image id and an `ImageTagTarget`; never write a tag store directly and never add a second tag editor.
- **Every free-text box** (prompt, intent, notes, search, description) is `CommittedTextInput` — one component, one rule, so no box can be truncated by a render while it is being typed into. See the "Free-Text Boxes Must Go Through `CommittedTextInput`" rule below; do not hand-bind `value` + `@oninput`.

## Hard Rule: No RP Engine Code Changes Without Plan + Confirmation
- Before ANY code change to RP engine files (`RolePlayEngineService.cs`, `RolePlayContinuationService.cs`, prompt slots, etc.), present: root cause, proposed fix with file list, and blast radius.
- Wait for explicit "go ahead" or "yes" before touching any code. This applies even when the fix seems obvious.
- **The approved plan IS the approval unit.** Once the user approves a plan ("go ahead", "yes", "run the plan"), execute every step of that plan in one run and finish it. Do NOT stop between steps to ask again.
- **Stop only for:** (a) a scope change beyond the approved plan, (b) a destructive/DB/pod mutation not covered by the plan, (c) a blocker you cannot resolve. Otherwise keep going and report the complete result once at the end.
- If the root cause is a config/data issue (not a code bug), state that and do not change code.

## Required Verification Before Declaring A Fix
- Show where the value source is resolved.
- Confirm there is exactly one active decision path for gate threshold source.
- Confirm no fallback branch remains for this behavior.
- Validate with build/tests when available and summarize concrete evidence.

## Required Verification For RP Engine Changes
- Show the exact configuration source for every RP behavior changed.
- Confirm exactly one active decision path exists for each changed behavior.
- Confirm no fallback/default branch remains for each changed behavior.
- Confirm missing required configuration now fails explicitly instead of silently continuing.
- Confirm UI/config surface exists for newly introduced RP behavior settings.

## Forbidden Patterns In This Repo For Gate Threshold Source
- "if missing then default profile" for roleplay gate thresholds.
- silent fallback to global defaults.
- duplicate source selection logic in multiple services.

## Forbidden Patterns In This Repo For RP Engine
- hardcoded runtime behavior defaults that bypass configured RP data.
- "best effort" or guessed RP values when configuration is missing.
- duplicated configuration-source resolution logic across services.
- hidden recovery paths that alter RP behavior without explicit configured data.

## Razor Editing Rules

When editing or creating `.razor`, `.razor.cs`, or `.razor.css` files, follow the rules in [`.github/instructions/razor-editing.instructions.md`](instructions/razor-editing.instructions.md). These rules enforce full-context reads, anti-hallucination constraints, Razor grammar reminders, a self-validation checklist, and diff-only / micro-step workflows. They are mandatory for all models editing Razor files in this repository.

For this project's Razor style conventions and patterns, see [`.github/razor-style-reference.md`](razor-style-reference.md).

## Hard Rule: Free-Text Boxes Must Go Through `CommittedTextInput` (No Caret Jumps)

Any `<textarea>` or text `<input>` the operator types into MUST draw committed text through
`DreamGenClone.Web/Components/Shared/CommittedTextInput.razor`. Do NOT bind a text box with `value="@field" @oninput="…"`,
`@bind … @bind:event="oninput"`, or a per-keystroke `@bind:get`/`@bind:set` — on Blazor Server those let every render
write the server's (older) copy back into the DOM, which truncates the box and throws the caret to the end. A periodic
poll makes it happen while the operator types; that is the standing "**the cursor jumps to the end while I type**"
report (operator, 2026-11-19, Composition Composer).

Read [`.github/instructions/blazor-text-input-caret.instructions.md`](instructions/blazor-text-input-caret.instructions.md)
before binding or debugging any text box. It carries the mechanism, the `Live` / `LiveChanged` / `Committed` contract,
the conversion checklist (including the "host falls back to a generated value when empty" pitfall), the one-line
PowerShell scan for remaining offenders on other pages, and the dated list of boxes still to convert.

## Pacing Directive Findings (MANDATORY for pacing work)

When working on pacing, scene tempo, beat advancement, or encounter pacing, read [`.github/instructions/pacing-directive-findings.instructions.md`](instructions/pacing-directive-findings.instructions.md) first. It documents verified findings from session `7763f8a8`:

- The pacing HARD CONSTRAINT is **position-1-only** (`FinalInstructionSlot.cs`) — positions 2/3 receive no pacing directive, which is why theme guidance/directive prose can dominate and produce full one-turn scenes.
- The **phase-default table is all Medium** (`SceneDirectionResolver`) — Climax is NOT Fast; the reference doc's old table was wrong.
- The `rp-prompt-injection-reference.instructions.md` doc describes the pre-redesign injector architecture and has been corrected (see its warning banner).

## RP Engine Re-architecture - Drama Engine (B-170, MANDATORY for new RP engine work)

New RP engine work follows `specs/Planning/B-170-rp-engine-holistic-analysis/ARCHITECTURE-V2.md` (accepted
2026-11-03): a separate "Drama Engine" module (`.../RolePlay/Drama/` folders) built next to the legacy pipeline,
which is deprecated at cutover and purged later. Slices, gates, and the planning brief live in the same folder
(`EXECUTION-PLAN.md`, `IMPLEMENTATION-HANDOFF.md`); the content scope (legacy content migrated into the new catalogs,
guided editors, a new session runs on first start) is `CONTENT-MIGRATION-PLAN.md`; folder-scoped rules are
auto-applied from `.github/instructions/drama-engine.instructions.md`. The implementation plans (2026-11-03) are in the
same folder: `DATA-MODEL.md` (tables, payloads, CEL, diagnostics), `SLICE-S0/S1/S2.md` + `TASKS-S0/S1/S2.md` (work in
order: S0 -> S1 -> G1 -> S2), `CONTENT-S2.md`, `EDITORS-S2.md`; the character and genesis model is
`specs/Planning/B-193-character-relationship-genesis-model/DESIGN-SPEC.md`.

- **Legacy freeze (operator decision O-6, 2026-11-03):** legacy RP files get bug fixes only while the Drama Engine is
  built. No new features or refactors on legacy RP code.
- **No script (invariant I-18, 2026-11-03):** never give the Drama Engine or its content (including conversion prompts)
  stages, phases, step/turn counters or threshold gates as causes, ordered situation lists, or arc-driven selection -
  that rebuilds the legacy phase system under a new name. Characters' intentions and world events propose situations;
  arcs are only recognized afterwards.
- **Genesis starts every session (invariant I-19):** a Drama session never takes a step without its own accepted
  genesis seed; genesis never invents the cast and never changes hard limits.

## Hosted Model Behaviour and Configuration

When changing model resolution, thinking control, Prompt Tester, Model Manager defaults, or anything that decides
which hosted model runs, read [`.github/instructions/model-evaluation.instructions.md`](instructions/model-evaluation.instructions.md).
It records the verified 2026-10 sweep across Together AI and DeepSeek direct: which models write explicit prose and
which refuse or sanitise, per-model context/output ceilings, the three different thinking-control shapes, and the
peak/off-peak cost comparison. Full evidence (prompts, samples, runner scripts) is in
[`specs/model-evaluation/`](../specs/model-evaluation/README.md).

- Thinking control is **provider-specific**: `chat_template_kwargs.thinking` (Together), `thinking: {type}`
  (DeepSeek direct), `reasoning_effort` (gpt-oss). An ignored parameter looks identical to a working one.
- `max_tokens`, context and output ceilings are **per model** — a shared default starves reasoning models into
  empty answers that look like refusals.


## DB Query Tool

A permanent .NET 9 console project lives at `DreamGenClone.DbQuery/DreamGenClone.DbQuery.csproj` and is part of the solution.
- **Use it for all SQLite database queries**, inspections, data seeding, and data updates against `DreamGenClone.Web/data/dreamgenclone.dev.db`.
- Run with: `dotnet run --project DreamGenClone.DbQuery -- <command> [args...]`
- **Program.cs is a permanent named-command dispatcher — do NOT rewrite it per task.** (Permanent capability additions to the dispatcher are fine.)
- For ad-hoc SQL: write a `.sql` file and use the `sql` command: `dotnet run --project DreamGenClone.DbQuery -- sql myquery.sql [id]`
- **Data updates are allowed.** Agents may run `UPDATE`/`INSERT`/`DELETE` against the dev DB through this tool — via the `sql` command (single-statement `.sql` file; runs transactionally and reports rows affected) or the allowlisted named mutation commands. Only mutate `dreamgenclone.dev.db` (the tool targets it); never the git-tracked `dreamgenclone.snapshot.db`. For destructive/bulk changes, back the dev DB up first.
- Full schema, all commands, and usage examples are in `.github/instructions/dbquery-reference.instructions.md`.
- **Do not create ad-hoc query projects.** This first-class project is the supported query entry point.

## Approved Agent Tools (MANDATORY — see tools/README.md)

- **Approved developer/validation tools live in `tools/` (git-tracked), NOT in `artifacts/tmp/`** — `artifacts/` is git-ignored, so anything only in `artifacts/tmp/**` is ephemeral and not reproducible/committed. Promote a tool into `tools/<name>/` (script + README.md + pinned requirements.txt) and register it in `tools/README.md` before relying on it. Tools must write outputs to git-ignored paths.
- **Face/eye validation** (identity refs, IP-Adapter renders, character faces) MUST use the canonical `tools/eye-validation/measure_iris.py` (MediaPipe iris landmarks). Haar box centers / dark-region centroids / Hough circles are KNOWN-BAD for pinpointing irises on photoreal faces — do not re-derive a checker from them. Agent rules: `.github/instructions/agent-tools.instructions.md`.

## Hard Rule: Never Kill The Web App (No Blanket `dotnet` Kills)

The user keeps the web app running while agents build and test. Killing it is a hard failure.

- **NEVER** run `Stop-Process -Name dotnet`, `Get-Process dotnet | Stop-Process`, `Stop-Process -Name DreamGenClone`, or `taskkill` on `dotnet`/`DreamGenClone`. It kills the user's app, other agents' in-flight builds/tests, and `DbQuery` runs.
- **Do not "stop the web app before building".** The app runs from a published release folder (`artifacts\runtime\web\<release>`) via `helpers/publish-and-run.ps1`, so it holds **no** lock on `DreamGenClone.Web\bin` or `obj` — plain `dotnet build` / `dotnet test` work while it stays up. (Only a legacy `bin`-based instance locks the build output; that instance is not the user's current app.)
- If a build reports `file is locked by: "..." (PID)`, report the lock. Do **not** fix it by killing processes.
- **Do not start the app yourself** unless the user asks. Use `helpers/publish-and-run.ps1` to publish + restart, or `helpers/publish-and-run.ps1 -UseExistingRelease` to restart the bits already published. The `bin`-based starters (`start-webapp.ps1`, `start-webapp-dev.ps1`, `start-webapp-dev-clean.ps1`) run from `bin`, so they both stop the user's app and re-introduce the locked-file problem; they now refuse to run while a release instance is up unless `-TakeOver` is passed.
- Session/server logs for the running app: `artifacts\runtime\web\logs\<release>.out.log` (stdout) and `DreamGenClone.Web\logs\dreamgenclone-<date>.log` (Serilog).

## DB Snapshot & Portable Database (IMPORTANT)

- **All SQLite access goes through `DreamGenClone.DbQuery` via `helpers/dbq.ps1`** (`tables`, `schema <Table>`, `queries [filter]`, `sql <file> [id]`). The complete schema of every table is checked in at `docs/db-schema.md`; the table roster is in `AGENTS.md` §"The database (SQLite)". **Do not write a throwaway Python/sqlite3 script to list tables or discover the schema.** After any schema-changing migration run `helpers/dbq.ps1 schema-export` and `schema-verify`. A harness copy is read by setting `DREAMGEN_DB=<path>`.
- There are TWO databases in `DreamGenClone.Web/data/`:
  - `dreamgenclone.dev.db` — the **live working DB** (has encrypted API keys). Git-ignored and untracked.
  - `dreamgenclone.snapshot.db` — a **sanitized snapshot** (same content, API keys blanked). **This is the only DB tracked by git.**
- **NEVER** commit `dreamgenclone.dev.db` or any other `.db`/`.bak` file — only `dreamgenclone.snapshot.db` is allowed in git.
- **NEVER run `git clean -fd` / `git clean -fdx`** — it deletes ignored files, including the live `dreamgenclone.dev.db`.
- A `git pull` never touches `dev.db` (it is ignored); it only updates `snapshot.db` and the rest of the repo.
- The app resolves its DB path **relative to the working directory + environment**: Development → `data/dreamgenclone.dev.db`, Production → `data/dreamgenclone.db`. Always start the app from `DreamGenClone.Web` with `ASPNETCORE_ENVIRONMENT=Development`. Starting it from the repo root, or without the env var, reads the WRONG near-empty DB.
- **Run the app without blocking builds**: `helpers/publish-and-run.ps1` publishes to `artifacts/runtime/web/<release-id>` and runs the app from that copy, so the running process never locks `DreamGenClone.Web\bin` or `obj` — agents can keep building while the app stays up. It pins working directory + content root to `DreamGenClone.Web` and the Development environment, so it still uses the live `data/dreamgenclone.dev.db`, `logs\`, `..\specs\` and the source `wwwroot`. An app started from `bin` does hold those locks; that is the only reason a build would need the app stopped.
- The dev DB balloons because `RolePlayDebugEvents.MetadataJson` stores full built LLM prompts (600 KB+ each); keep session data out of git via the snapshot model.
- Full workflow (why the DB grows, pruning, snapshot refresh, other-machine setup) is in `.github/instructions/db-snapshot-workflow.instructions.md` and `docs/db-snapshot-setup.md`.

## RunPod ComfyUI Checkpoint Outage (RECURRING — read before re-diagnosing)

When the Juggernaut/ComfyUI pod returns `400: ckpt_name '...' not in [...]`, or when **"no
prompt works in the app"** after a pod recycle/migrate, the cause is the lost
`/ComfyUI/extra_model_paths.yaml` (container overlay wiped; the checkpoint is still on the
persistent `/workspace` volume). This has recurred across pods `qguv5e029u58lb` →
`emqmxptqdxu7pp` → `orknbkfc0pxktv`.

Fix = run the idempotent provisioner ONCE over SSH (it also patches `/pre_start.sh` to
self-heal on stop/resume):

```bash
ssh -i artifacts/runpod/ssh_ed25519 -p <SSH_PORT> root@<SSH_IP> \
  'bash -s' < helpers/runpod/deployments/image-gen-juggernaut/provision-runtime.sh
```

Full runbook: `helpers/runpod/deployments/image-gen-juggernaut/README.md`. Do not tune prompts
or settings to chase this — it is an infrastructure issue.

## Project Roadmap

All new planning, design, feature and bug documents for code agents go under `specs/Planning/ROADMAP/`, following
`specs/Planning/ROADMAP/CONVENTIONS.md`. Do not create new `specs/Planning/B-*` or `specs/###-*` folders.

## Project Backlog

The project backlog is at `specs/Planning/backlog.md`.
When the user refers to "the backlog", "backlog item", "add to the backlog", or "update the backlog", they mean this file.
- Each item has a number (B-###), title, state, and notes.
- Valid states: `new`, `designed`, `planned`, `implemented`, `debugging`, `done`, `done done`.
- New ideas are added as `new`. Items progress through states as work advances.
- Do not remove items from the backlog — change their state to `done done` when fully closed.

## Hard Rule: RunPod Pod Changes Must Be Documented (MANDATORY)

Applies to ALL work on DreamGenClone RunPod pods (`helpers/runpod/**`, deployment manifests, pod
provisioning, Model Manager RunPod endpoints).

- **Every change added to a pod** (a model/checkpoint, a ComfyUI custom node, a config file, a
  system package, an installed service, an env var) **MUST be recorded** in
  `helpers/runpod/pod-registry.json` (as an idempotent `provision` step) and reflected in the pod's
  deployment manifest. A change is not "done" until it is documented AND reproducible from scratch
  by the `runpod-pod-creation` skill.
- **Pods must keep their changes across restart.** RunPod pods have a persistent `/workspace`
  volume and an ephemeral container overlay (wiped on restart/recycle). Models, venvs, custom-node
  clones, and config "masters" go on `/workspace`; anything that must live in the overlay
  (e.g. `/ComfyUI/extra_model_paths.yaml`, `/pre_start.sh`, custom-node symlinks) MUST be restored
  automatically on every boot via an idempotent `/pre_start.sh` patch. Services (ComfyUI, vLLM)
  MUST auto-start on boot — never rely on a manual SSH start surviving a restart.
- **Verify restart-proofness**: after provisioning, restart the pod and re-run the smoke test
  before declaring the pod ready.
- Read `helpers/runpod/POD-PERSISTENCE.md` (the standard) and use the `runpod-pod-creation` skill
  (`.github/skills/runpod-pod-creation/SKILL.md`) and `helpers/runpod/pod-registry.json` as the
  source of truth. If you add something to a pod and do NOT update the registry/provision script,
  you are breaking this rule.
- Also see the recurring checkpoint-outage note above: container-overlay loss after recycle is a
  KNOWN cause of "missing after restart"; the fix is the documented provisioner + `/pre_start.sh`
  self-heal, never re-diagnosing from scratch.

