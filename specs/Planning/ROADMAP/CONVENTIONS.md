# Roadmap conventions (operator agreed 2027-01-02, D-632)

## Where a document goes

Every new planning, design, feature and bug document goes under `specs/Planning/ROADMAP/`.

| Document | Location |
|---|---|
| Operator goals and state of a leg | `0N-<LEG>/REQUIREMENTS.md`, `DIGEST.md` |
| A large capability | `EPICS/E##-slug/EPIC.md` |
| Contracts shared by an epic's stages | `EPICS/E##-slug/DESIGN.md` |
| A stage of an epic | `EPICS/E##-slug/S#-slug/STAGE.md` |
| An agent-sized piece of a stage | `EPICS/E##-slug/S#-slug/P#-slug.md` |
| A standalone feature | `FEATURES/B-###-slug.md` |
| A bug | `BUGS/B-###-slug.md` |
| Research spanning legs | `RESEARCH/slug.md` |

A feature or bug gets a folder (`B-###-slug/`) only when it needs more than one file. Start from `TEMPLATES/`.

## Levels

| Level | Meaning | Done when |
|---|---|---|
| Epic | A large capability with an end | Every stage is accepted |
| Stage | Something the operator can use or check | The operator accepts it |
| Phase | One agent-sized, independently testable piece | Its tests and acceptance pass |
| Task | A checklist line inside a phase | Ticked, with evidence |

A later epic or stage gets detailed phase files only when it is next.

## Status

The status is the `**Status:**` line at the top of the file. Files never move when status changes.

| Status | Meaning |
|---|---|
| `draft` | Being written, or waiting for operator rulings |
| `ready` | An agent may start |
| `in-progress` | Being built |
| `blocked` | Cannot continue; the file says why |
| `accepted` | Done and verified |

`backlog.md` keeps its own states for `B-###` rows.

## Ids

- `B-###` comes from `specs/Planning/backlog.md`, the one number list. Never reuse or renumber.
- `E##` numbers epics, `S#` stages within an epic, `P#` phases within a stage. Cite a phase as `E01-S1-P2`.
- `D-###` decisions live in `DECISIONS.md` at the repository root (append-only). An epic holds only open questions.

## Working a phase

1. Read the epic, the stage, then the phase.
2. Start only a `ready` phase, and follow the repository rules (`AGENTS.md`, plan and confirmation for RP engine code).
3. Tag claims `[code]`, `[journal]` or `[inference]`.
4. Before stopping, update the status line, tick tasks and add a session log entry. Not logged = not done.

## Legacy folders

Folders elsewhere under `specs/` stay where they are and are linked. Do not move them without an operator ruling.
Drama engine work items stay in the B-170 `DRAMA-BACKLOG.md`.
