---
kind: FactType
entryId: act-in-progress
scope: Global
title: The act that is still happening
---

## Description
The physical act a pair are in the middle of, as state: which two people, the ladder code the act writes (`3a`), what the
act is in the act's own authored words, the step it started at, and the scene it belongs to. It is written by the engine
when an act lands and superseded by `act-closed` when the act ends, escalates, or the scene closes â€” never edited in
place. Its one consumer is the contract: while an act is open, the act's own "one act per beat" clause and its "a new act
starting" prohibition are replaced by the continuity clause (D-142 spec v2 Â§3), and the matching finish is promoted once
the scene kind's act budget is spent (spec Â§4/Â§5). It never gates a beat on its own.

## Source
- generated: D-142 ACT-IN-PROGRESS (2026-11-29)
- corpus: specs/Planning/B-170-rp-engine-holistic-analysis/D142-ACT-IN-PROGRESS-SPEC.md#section-9 (the record with its subject args, written by the pair that lands the act)
- corpus: content/drama/FactType/slipped-away.md#description (the precedent: an engine-written record of a physical state, never extracted)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Presence","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"code","type":"Text","required":true},{"name":"what","type":"Text","required":true},{"name":"started","type":"Number","required":true},{"name":"scene","type":"Number","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The engine writes one act-in-progress when an act lands (the pair that lands it), and one act-closed when that act ends."}
```
