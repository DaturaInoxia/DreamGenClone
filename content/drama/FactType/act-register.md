---
kind: FactType
entryId: act-register
scope: Global
title: Which register the act took
---

## Description
The register an encounter's pivotal act was done in: `a` is the wife (the one who acted), `b` the other man, `kind` one of `hesitant` (she does it and hates it a little, and then goes on), `hungry` (she takes it before the thought finishes) or `performative` (she does it for the room, for being seen). It is the record the aftermath, the husband's stance and the betrayal gradient can read, so 'she surrendered' and 'she dared' need not lead to the same next night. Not an event on its own: the act is the `intimacy-step` beside it, and this fact says only HOW it was done.

## Source
- generated: EROTIC-ARC PHASE 3 (2026-12-02) (the register record the act.* variants write and the night's later beats read)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"kind","type":"Text","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The act-register variants write it on the Private channel from their own effects: the register is chosen by the selector from her state, never guessed from prose. kind is hesitant | hungry | performative."}
```
