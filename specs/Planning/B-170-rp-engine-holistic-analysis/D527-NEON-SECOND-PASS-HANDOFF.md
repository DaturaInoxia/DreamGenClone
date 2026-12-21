# D-527 Neon second-pass handoff

**Status:** REVIEW REQUIRED — not implementation approval. Created 2026-12-21 after the first Neon review was committed
as `5eb304bb` (`Neon Review 1`). This handoff is the exact next assignment for the remote architect.

## Objective

Red-team and verify D-527. Do **not** expand it indiscriminately. Produce a stable architecture core plus focused
handoffs, resolving the questions below before implementation starts. If evidence is missing, downgrade the claim to
`[inference]`; do not present a plausible architecture as a proven one.

Read `DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md` and `ACT-SITUATION-DERIVATION-AND-ENCOUNTER-POLICY-DESIGN.md` as the
draft under review, not as authority above the code/spec.

## Required output

1. **A claim-to-evidence audit** for every load-bearing architectural claim: `[code]` (file/type/member), `[journal]`
   (session/step/fact, including evidence bundle path where used), `[inference]`. Identify claims that are actually
   only fixture-proven.
2. **Reproduction results** for the defects listed below. Each gets a minimal test or is explicitly downgraded to
   unverified/inferior to a different root cause.
3. **A policy coverage matrix** over the configured ranges, not only sample policy rows: every reachable
   `(Setting, Exposure, Time, Origin, OtherManCount, HusbandRole)` or an explicit authored impossible/no-policy
   outcome. Explain what makes a configuration invalid versus legitimately not applicable.
4. **A shared-encounter keying model** that explicitly handles concurrent separate encounters, overlapping
   participants, mid-join/leave, exact budget accounting, and per-participant finish/resolve/return. State the owner
   of each identity and transition.
5. **One stable architecture** plus specialist handoffs where useful. Reduce the master plan's repeated prose and
   mark superseded sections rather than accumulating contradictory detail.
6. **An implementation sequence** with consumers, targeted test filters, migration scope, rollback/forward-only
   correction and phase boundaries. Identify any phase that must be split or reordered.
7. **A data-needed register:** the exact database-derived fact needed, why it changes the design, table/columns, the
   smallest acceptable subset, and whether it can be replaced with a fixture.
8. **A final decision queue** with options, pros/cons and recommendation for each unresolved operator decision.

## Findings from the second pass (starting point, verify independently)

### A. Binding order: the asserted bug is real in production calls; use real fixtures

- `[code]` `StoryletSelector.TrySelect` sorts `agents` by `AgentId` (`StoryletSelector.cs:1334)` and passes that list
  into `Evaluate`. `RoleBinder.Enumerate` builds `poolMen` from the supplied list **without preserving scenario cast
  order** (`RoleBinder.cs:39-46`), so the Nth slot becomes the Nth guid-sorted agent, not the Nth cast member.
- `[code]` The cast-order arrangement appears intentional in `ScenarioSetup` and `DramaSteps`; this is therefore a
  LIVE identity bug, not merely a test fixture concern. Retest with the Party's real GUIDs
  (`a9e0782a-...` Dean and `28d6...` Sam), not `