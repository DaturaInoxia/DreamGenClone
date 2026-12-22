# Drama storylets missing agendas

## Report
[journal] Session `ff03136f-f533-4bc2-946f-85e7bd8a8577` failed on first opening with `DRAMA-CFG-002` for
`group.invite-join` and had no interactions. It pinned Storylet v1.

## Analysis
[journal] The pinned catalog contained three character-initiated storylets without `agenda:*` tags:
`group.invite-join`, `om.ask-to-join`, and `group.leave-early`.
[code] `IntentionCalculator.Compute` calls `AgendaTags` before evaluating actor eligibility and the latter rejects a
character storylet without a tag. The original authored entries likewise lacked tags. The Phase 6 handoff records
their intended content scope; the engine's no-script contract requires character intentions.

## Plan and resolution
[code] Add the operator-approved `agenda:intimacy`, `agenda:pursue`, and `agenda:back-off` respectively to those three
authored entries. Regenerate `content/drama/pack.json` via the approved manifest-only command, add actual-pack
regressions in `PackValidityTests`, and update the D-527 handoff, issue, backlog, and index.

## Validated
[code] The new pack-level agenda test failed before the repair on `group.invite-join`; the agenda, approved choices,
pack round-trip and manifest tests passed 6/6 after the repair. No app, database, or session mutation was performed.

- [ ] Operator confirms a session succeeds after separately approved seeding and session creation or recovery.
