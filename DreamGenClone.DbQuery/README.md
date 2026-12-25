# DreamGenClone.DbQuery — the permanent database project

This is the repository's first-class SQLite tool for the **working database**. It is a permanent dispatcher, not a
scratchpad: do not rewrite `Program.cs` for a one-off question.

- **Working DB:** `DreamGenClone.Web/data/dreamgenclone.dev.db` (resolved by walking up for
  `DreamGenClone.Web/data/`, or `DREAMGEN_DB=<path>` when set).
- **Tracked sanitized copy:** `DreamGenClone.Web/data/dreamgenclone.snapshot.db` — never point the app or a write at it.
- **Complete schema reference:** [`docs/db-schema.md`](../docs/db-schema.md) — every table, every column, type, PK,
  default, FK, explicit index and the `CREATE TABLE` DDL (the generated header carries the table count). Generated;
  do not edit by hand.

## Run it

Always go through the helper (it sets the working directory to the repo root):

```powershell
helpers/dbq.ps1 tables
helpers/dbq.ps1 schema DramaSteps
helpers/dbq.ps1 queries prompt
helpers/dbq.ps1 sql DreamGenClone.DbQuery/queries/rp-session-prompts.sql <sessionId>
```

or directly:

```powershell
dotnet run --project DreamGenClone.DbQuery -- <command> [args]
```

The helper is also what the pre-baked `.sql` files in `queries/` are run with. Use one statement per `.sql` file and
`{{id}}` for the optional argument (quote it in SQL for a text id).

## Discover the schema and SQL — do not introspect with a throwaway script

| call | result |
|---|---|
| `tables` | every table name |
| `schema <TableName>` | `PRAGMA table_xinfo`: column, type, NOT NULL, default, PK, hidden/generated |
| `schema-export [file]` | regenerate `docs/db-schema.md` from the live schema (default path) |
| `schema-verify [file]` | fail when `docs/db-schema.md` no longer matches the live schema |
| `queries [filter]` | list `queries/*.sql` with each file's leading `--` description |
| `sql <file> [id]` | run a `.sql` file; SELECT/WITH/PRAGMA prints rows, a write runs transactionally and reports rows affected |

**Never** create a throwaway Python/sqlite3 script to list tables or read the schema. The roster is in `AGENTS.md`,
the full schema is in `docs/db-schema.md`, and `schema`/`tables` answer the live question.

After any migration that changes the schema, run `helpers/dbq.ps1 schema-export`, review the `docs/db-schema.md` diff,
and run `schema-verify`.

## Write path rules

- `sql` opens the working DB **ReadWrite**: `SELECT`/`WITH`/`PRAGMA`/`EXPLAIN`/`VALUES` print rows; `UPDATE`/`INSERT`/
  `DELETE`/`REPLACE`/DDL run in one transaction and report `Rows affected: N`.
- Prefer an existing named command for a change; named commands validate their target, run transactionally, and fail
  without partial changes. Query files are for one-off reads/edits; a change needed on every host belongs in a named
  idempotent command.
- Only the working dev DB is mutated. For destructive or bulk changes, back up `dreamgenclone.dev.db` and confirm the
  target rows with a `SELECT` first.
- Never commit `.db`, `.bak`, or `dreamgenclone.dev.db`; only `dreamgenclone.snapshot.db` is tracked.

## Adding a query

Write `DreamGenClone.DbQuery/queries/<name>.sql` with a leading `--` line describing its purpose (that line is shown
by `queries [filter]`) and `{{id}}` for the one argument. Checked-in queries live in git; `artifacts/` is ignored.

## Named commands

The complete command table, key tables/columns and workflow examples are in
[`dbquery-reference.instructions.md`](../.github/instructions/dbquery-reference.instructions.md). The dispatcher's
current list is printed by `dotnet run --project DreamGenClone.DbQuery` with no arguments.
