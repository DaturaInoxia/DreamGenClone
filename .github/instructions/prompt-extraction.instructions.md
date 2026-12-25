---
description: 'How to extract full LLM prompts from RolePlayDebugEvents and save them for analysis. Use when asked to "pull the prompt", "show the full prompt", "extract prompts", or analyze model behavior via prompts.'
applyTo: '**/*.py,**/*.md,**/*.txt'
---

# Extracting LLM Prompts from RolePlayDebugEvents

## Overview

Every prompt sent to the LLM is logged as a `PromptBuilt` event in the `RolePlayDebugEvents` table. The full prompt text is stored in the `MetadataJson` column under the `prompt` key — up to ~85KB per prompt.

## Output Directory

**All extracted prompts MUST be saved to `specs/debug/`** — this is the single, permanent location. Create a subfolder per session using the session short ID.

Example: `specs/debug/prompts_89df/` for session `89dfe0ab-...`

## Quick Command

Use the permanent DB tool through `helpers/dbq.ps1` — **never `python -c "import sqlite3 ..."`**. The schema is already
known (`docs/db-schema.md`); see `AGENTS.md` §"The database (SQLite)":

```powershell
# List the PromptBuilt events for a session (metadata + prompt size, not the prompt text):
helpers/dbq.ps1 sql DreamGenClone.DbQuery/queries/rp-prompt-built-events.sql <sessionId>
```

Read one full prompt by the event `Id` from that list:

```powershell
helpers/dbq.ps1 sql DreamGenClone.DbQuery/queries/rp-prompt-built-prompt.sql <eventId>
```

Prompts (and model reasoning) are also stored directly on each interaction in `Sessions.PayloadJson`. List them with
[`rp-session-prompts.sql`](../../DreamGenClone.DbQuery/queries/rp-session-prompts.sql) and read one with
[`rp-session-interaction-prompt.sql`](../../DreamGenClone.DbQuery/queries/rp-session-interaction-prompt.sql)
(`{{id}}` = session GUID and interaction GUID respectively).

## Finding the Right Prompt for a Specific Interaction

The `PromptBuilt` event does NOT store the interaction ID directly. To match a prompt to an interaction:

1. Find the interaction's `createdAt` timestamp from the session payload (`rp-session-prompts.sql`).
2. Find the last `PromptBuilt` event with `CreatedUtc` <= the interaction's `createdAt`.
3. That PromptBuilt is the one that generated the interaction.

Do the matching in a checked-in `.sql` file under `DreamGenClone.DbQuery/queries/` (a join against
`json_each(Sessions.PayloadJson, '$.interactions')`), not in a throwaway Python script. `helpers/dbq.ps1 queries prompt`
lists the existing prompt queries.

## Saving a Prompt to Disk

All prompt files MUST be saved under `specs/debug/prompts_{session_short_id}/`.

```powershell
$dir = "specs/debug/prompts_89dfe0ab"
New-Item -ItemType Directory -Force $dir | Out-Null
helpers/dbq.ps1 sql DreamGenClone.DbQuery/queries/rp-prompt-built-prompt.sql <eventId> > "$dir/prompt_<eventId>.txt"
```

## Key Notes

- `MetadataJson` contains: `actor`, `customActorName`, `intent`, `prompt` (full text), `promptLength`
- Interaction ID is NOT stored in `MetadataJson` — match by timestamp proximity
- Prompts range from ~30KB (early session) to ~85KB (late session, more context)
- The "Active Instruction (persistent)" section, if present, indicates a user steer or engine instruction was re-injected
- Check `HARD CONSTRAINT` lines for behavioral frames, theme constraints, and scenario rules
- Check the last few lines for the `Message:`, `Instruction:`, or `Narrative Direction:` label with the per-turn prompt text
- Query the schema from `docs/db-schema.md` or `helpers/dbq.ps1 schema RolePlayDebugEvents` — do not introspect the DB with a throwaway script.
