---
kind: FactType
entryId: act-closed
scope: Global
title: The act that has ended
---

## Description
The superseding record that an open act is over: the same pair and code, the scene, and how it ended â€” `finished` (a
finish landed), `escalated` (a different act replaced it; the legacy replacement marker — D-462's acts are a menu, so
it does not claim the new act is deeper), or `scene-closed` (the encounter ended under it). Clearing is an
appended fact, never an edit of the open record (D-142 spec v2 Â§9), so the journal keeps the whole sequence and a replay
reads the same open/closed history. The contract stops emitting the continuity clause as soon as the newest pair record
is a close.

## Source
- generated: D-142 ACT-IN-PROGRESS (2026-11-29)
- corpus: specs/Planning/B-170-rp-engine-holistic-analysis/D142-ACT-IN-PROGRESS-SPEC.md#section-9 (clearing is a superseding fact, appended)
- corpus: content/drama/FactType/slipped-away.md#description (the precedent: returned-composed supersedes instead of editing)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Presence","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"code","type":"Text","required":true},{"name":"how","type":"Text","required":true},{"name":"scene","type":"Number","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The engine writes it when an open act ends: finished, escalated, or scene-closed."}
```
