---
kind: ActSituation
entryId: actsituation.brief
scope: Global
title: Brief â€” the pair have slipped away
---

## Description
A short window: the pair have slipped away from the group or are under a cover, nobody is watching, and the encounter is
minutes rather than an hour. Act budget 2, finish allowed: once two act beats have landed in the scene, the matching
finish is promoted on the first beat it is eligible; if none is eligible before the return closes the scene, the act
closes with the return and no finish (spec Â§4's weaker acceptance, recorded in D142-ELIGIBILITY-AUDIT.md). First in
precedence: a cover in force or a slipped-away record makes the scene brief whatever the place or the company.

## Source
- generated: D-142 ACT-SITUATION (2026-11-29)
- corpus: specs/Planning/B-170-rp-engine-holistic-analysis/D142-ACT-IN-PROGRESS-SPEC.md#sections-1-2-4-7 (operator choice (a))
- corpus: specs/Planning/B-170-rp-engine-holistic-analysis/D142-ACT-IN-PROGRESS-SPEC.md#section-11 (brief acceptance: 1-2 acts, then the matching finish on its first eligible beat)
- generated: D142-ELIGIBILITY-AUDIT.md (the four finish.her variants are reachable after one act; the his-finishes are not)

## Payload
```json
{"kind":"Brief","actBudget":2,"finishAllowed":true,"privacyFloor":0}
```
