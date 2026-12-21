# D-527 complete second-pass handoff

**Status:** REVIEW REQUIRED — not implementation approval. Read this with
`D527-NEON-SECOND-PASS-HANDOFF.md`, `DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md`, and `ISSUES.md` I-527-A..H.

## Objective

Red-team and verify D-527. Do **not** expand it indiscriminately. Produce a stable architecture core plus focused
subject handoffs, resolving the questions below before implementation starts. If evidence is missing, downgrade the
claim to `[inference]`; never present a plausible architecture as a proven one.

The master plan and situation/policy design are drafts under review, not authority above code/spec/operator rulings.

## Required output

1. A claim-to-evidence audit for every load-bearing claim: `[code]` (file/type/member), `[journal]`
   (session/step/fact plus evidence path), or `[inference]`. Identify claims that are only fixture-proven.
2. Reproduction results for the defects below. Each gets a minimal test or is explicitly downgraded.
3. A policy coverage matrix over the configured ranges, not only sample rows: every reachable
   `(Setting, Exposure, Time, Origin, OtherManCount, HusbandRole)` or an explicit authored impossible/no-policy
   outcome. Explain invalid configuration versus legitimately not applicable.
4. A shared-encounter keying model for concurrent/overlapping encounters, mid-join/leave, exact budget accounting,
   and per-participant finish/resolve/return. Name the single owner of each identity/transition.
5. One stable architecture plus specialist handoffs where useful. Remove repeated/contradictory prose from the
   master plan rather than adding another large layer on top.
6. An implementation sequence with consumers, targeted test filters, migration scope, forward-only correction and
   phase boundaries. Identify any phase that must be split/reordered.
7. A data-needed register: exact DB fact needed, why it changes design, tables/columns, smallest acceptable subset,
   and whether a fixture can replace it.
8. A final decision queue with options, pros/cons and a recommendation per unresolved choice.

## Findings from our second pass — verify independently

### A. Binding order

- `[code]` `StoryletSelector.TrySelect:1334` sorts agents by `AgentId`; `RoleBinder.Enumerate:39-46` builds `poolMen`
  from that supplied list, so the Nth slot becomes the Nth GUID-sorted agent, not the cast-order man.
- `[journal]` Historical sessions' cast files in `evidence-d527/` contain one `other` plus husband/background; the
  active Party ScenarioSetup has two `other` men, so real-guid order matters for current content.
- `[code]` `MultiOtherMenCompleteTests.LevelProofB` uses literal "dean"/"sam" and does not catch real GUID order.
- **Prove:** through `StoryletSelector` with real Party GUIDs (`a9e0...`, and the actual Sam GUID from active
  scenario setup), `other`/`other2` bind cast order. Show the failure before proposing a fix.

### B. Facade shared-cover defect

- `[code]` `RoomGraph.ReadFacadeForAudience:212-238` calls `ReadFacade` once per role and takes the worst of
  independently selected zones; it never intersects one shared zone.
- **Prove:** Zone A hides only husband, Zone B only guests → null. Zone C hides all → one shared reading. Extend to
  two other men in the participant-aware model.

### C. `other2` goal/proposal identity

- `[code]` `AgentGoals.ForRole` (`AgentPolicy.cs:21`) maps only exact "other" to `PursueSex`; `other2` gets
  `HisAgenda`. `AgentDirector.cs:175` uses the first exact-role agent, not the candidate's bound agent id.
- **Prove:** with two real cast men, a Sam-bound storylet produces a Sam proposal with the same goal/utility rules as
  a Dean-bound one; no wrong-agent attribution.

### D. No-fallback baseline is red

- `[code]` `RolePlayNoFallbackGuardTests.DramaFolders_HaveNoFallbacks` fails on `development`. Full log:
  `artifacts/tmp/d527-fallback-guard.log`; examples are `DirectorPanelView.cs:506` and `:562`,
  `DramaNightView.cs:343`.
- **Correct:** classify each Drama-scope hit. Do not claim a green baseline or move Drama hits to the legacy debt
  list.

### E. Live multi-man proof is absent

- `[journal]` The compact evidence `group-facts.json` shows none of the four group-act sessions proves two other men
  in one running encounter:
  - `020dc906`: one `other`; `c` is the wife's own id; Prose/Public.
  - `882f9755`: one `other`; husband join; Engine/Private.
  - `4f1b1890`: `c: "other2"` — a role placeholder, not an agent id; Prose/Public.
  - `342a2401`: wife + other + husband; Prose/Public.
- The corresponding `cast-<sessionId>.json` files show exactly one `other` in the resolved state; the active Party
  ScenarioSetup has two, but those historical sessions do not carry both.
- **Correct:** mark multi-man as fixture/unit-proven only until an approved real session exists.

### F. Operator-edited rows and range ownership

- `[journal]` `pack-state.json` reports `skippedOperatorEdited=[char.becky, a3f6...]`, `unchanged=959`.
- `[journal]` Active operator-edited rows in `operator-rows.json`: `CharacterDefinition char.becky` v9 and
  `ScenarioSetup a3f6e87d-a6b0-4161-9888-efec7db35039` v25. Most earlier versions are Retired, not duplicate active
  rows.
- `[code]` `PayloadSchemaValidator.ValidateActBudgetPolicy` caps `ActBudget<=8` but
  `ValidateActBudgetPolicyPacket` caps `<=6`. Reconcile the owner/range rather than preserving two sources.
- **Correct:** preserve exact active operator rows with a backed-up migration; one validation owner.

## Architecture challenges to resolve

1. **Demote and split the plan.** Remove "single, implementation-ready" and the implication that all 14 areas are
   done because they have a heading. Keep a short architecture core; use specialist handoffs for bindings, encounter
   identity/frame, exposure/cover, advance/consent, lifecycle/finish, commit/replay, content migration, and prompts.
2. **Encounter identity.** `enc:<sceneNumber>` cannot be the whole answer for concurrent/overlapping encounters.
   Define a durable identity plus scene/epoch and an explicit resolver for world beats, joiners, leavers, hidden
   observers, and another concurrent encounter. One owner; no first-pair or first-other fallback.
3. **Policy completeness.** Sample policy rows are not coverage. Cover every configured axis combination or an
   explicit authored impossible result. Resolve mixed 1-man/2-man transitions and policy replacement on material
   change. Decide whether a missing matched policy is an invalid configuration versus an intentional no-op.
4. **Binding cardinality.** Avoid generating all N!/cartesian bindings before cheap filtering. Give the concrete
   upper bound, ordering of eligibility filters, role-symmetric dedupe, deterministic ordering, and behavior when no
   valid binding exists.
5. **Consent.** Separate join consent, per-act consent, and finish consent. A display answer or accepted proposition
   is not blanket consent to contact/finish. Define partial refusal/defer and the next legal route without silently
   substituting another man.
6. **Shared primitives.** Every change to `ConcealmentState`, `RoomGraph`, `CelFunctions`, `RoleBinder`, `AgentGoals`,
   `SceneBoundary`, `StateCommitter.ApplyDelta`, `Belief` or prompt projection needs a grep-derived consumer list
   plus one failing-without-change test per consumer family.
7. **Config classification.** Mark each new constant/setting as structural invariant, authored content, or UI-backed
   persisted behavior control. The last category requires editor/validation/seed/migration. No hidden C# behavior
   weights or fallback values.
8. **Phase boundaries.** Assess whether dynamic binding should ship before true encounter identity and finish
   semantics exist. Do not leave a phase where live sessions can create half-valid participant sets.
9. **Commit/replay.** Preserve byte-identical old snapshot/delta hashes. Load-bearing participant identity comes from
   engine bindings; extraction claims with role placeholders/invalid ids are rejected by name. D-514 evidence is
   actor-perceived only.
10. **Headless parity.** Explain how `HeadlessSimulator` avoids bypassing the new real director/policy/binder/
    legality/finish path; test-only confidence is not acceptance.

## Evidence package in Git

`specs/Planning/B-170-rp-engine-holistic-analysis/evidence-d527/` contains the compact package:

- `pack-state.json`, `operator-rows.json`, `catalog-inventory.json`;
- `group-facts.json`;
- `session-inventory.json` and `cast-<sessionId>.json` for eight candidate sessions;
- `manifest.json` (row/byte counts + SHA-256) and `checksums.sha256`;
- `generator/` for further allowlisted SQL requests.

It contains **no** `.db`, WAL, provider/credential rows, full step plans/snapshots, prompts, full model payloads, or
`RolePlayDebugEvents.MetadataJson`. It is intentionally small (24 KB), not the raw DB. Do not ask for the entire
4 GB database. If a different field is necessary, request the exact field/rows and the decision it changes.

`DreamGenClone.DbQuery/DramaEvidenceExport.cs` can regenerate the compact pack:

```powershell
dotnet run --project DreamGenClone.DbQuery -- drama-evidence-export <newOutputDir> --compact <sessionId...>
```

Output dir must be absent or empty. This is the only remote data transport mechanism needed.

## Constraints for any implementation that follows

- Planning pass remains read-only: no runtime/content DB mutations.
- No git restore/reset/clean/stash, no blanket process kills, no app publish/restart, no reseed/harness without
  explicit approval (and at most one harness run).
- No fallback defaults or hidden alternate RP behavior paths; missing config fails with explicit diagnostics.
- Domain decisions stay pure/deterministic; behavior controls live in UI-backed persisted config/content.
- No script/phase machine. Arcs observe; actor-derived intentions/state drive selection.
- The manager's pick is law once selected; route requirements are handled before the pick.
- Actor prompts are built only from that actor's `ActorView`.
- Targeted tests only, never the full suite. Name the exact filter.
- Report pre-existing reds separately; no JSON payload dumps or full DB in Git.
