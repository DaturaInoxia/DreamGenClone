# RP Session Debug — Pre-Baked Query Library

The authoritative index is the tool itself: `helpers/dbq.ps1 queries [filter]` lists every checked-in
`DreamGenClone.DbQuery/queries/*.sql` file with the leading `--` line that describes its purpose. Run a query via:

```powershell
powershell -ExecutionPolicy RemoteSigned -File helpers/dbq.ps1 sql DreamGenClone.DbQuery/queries/<file>.sql <sessionId>
```

`{{id}}` in the `.sql` file is replaced by the optional argument (quote it in SQL for a text id such as a session GUID).
The complete schema is `docs/db-schema.md`; use `helpers/dbq.ps1 schema <TableName>` for one table. Do not introspect
the DB with a throwaway Python/sqlite3 script, and do not rely on files under `artifacts/tmp/` (git-ignored, not
portable).

## Core session queries (tracked)

| Query | Description |
|-------|-------------|
| `session-overview.sql` | Session name, type, schema, last updated |
| `session-phase.sql` | Current phase and phase counters |
| `turns.sql` | Turns ordered by index |
| `turn-interaction-counts.sql` | Turn vs interaction counts |
| `adaptive-state.sql` | Full adaptive state row |
| `char-snapshots.sql` | Full `CharacterSnapshotsJson` (stat values, `LastStatDeltas`, timestamps) |
| `stat-deltas.sql` | `SemanticStatDeltaBreakdownsJson` |
| `intensity-profile.sql` | Intensity profile ladder |
| `party-profiles.sql` | Party profiles |
| `theme-scores.sql` | All themes ordered by score DESC |
| `theme-tracker.sql` | Primary/secondary theme, selection rule, turn counts |
| `theme-observer.sql` | Theme observer state |
| `theme-guidance.sql` | Theme guidance text with markers |
| `evals.sql` | Candidate evaluations with score breakdown |
| `gates.sql` | Gate evaluation debug events |
| `phase-transitions.sql` | Phase transition history |
| `phase-summary.sql` | Phase summary |
| `phase-blockers.sql` | What is blocking phase transitions |
| `semantic-analysis.sql` | Per-interaction per-character semantic analysis results |
| `semantic-applied.sql` | Semantic evidence applied (signals, theme/stat deltas) |
| `debug-events.sql` | Debug event timeline |
| `prompt-hard-constraints.sql` | Prompts containing the HARD CONSTRAINT stat text |
| `rp-session-prompts.sql` | Per-interaction prompt/reasoning sizes from `Sessions.PayloadJson` |
| `rp-session-interaction-prompt.sql` | One interaction's full `promptText` + `reasoningContent` |
| `rp-prompt-built-events.sql` | `PromptBuilt` events for a session (metadata + prompt size) |
| `rp-prompt-built-prompt.sql` | One full stored `PromptBuilt` prompt |
| `rp-theme-semantic-event-mappings-count.sql` | Semantic event mapping count |
| `rp-theme-semantic-event-mappings-census.sql` | Semantic event mapping census |

For Drama sessions, use the journal commands/query files in `DreamGenClone.DbQuery/queries/` (filter with
`helpers/dbq.ps1 queries drama`) and `.agents/skills/drama-night-analysis/queries/` — see `AGENTS.md` §"The database
(SQLite)".
