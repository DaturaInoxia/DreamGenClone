---
kind: FactType
entryId: advance-refused
scope: Global
title: advance-refused
---

## Description
A character's advance fell flat: a is the actor whose attempt failed, b the other party, beat the coded attempt (agenda:<tag> or theme:<family>:<stage>). A rebuff leaves a trace the arcs can read.

## Source
- generated: CONTENT-S2.md (section 3.2 advance-refused)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"beat","type":"Text","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"A character\u0027s advance fell flat: a is the actor whose attempt failed, b the other party, beat the coded attempt (agenda:\u003Ctag\u003E or theme:\u003Cfamily\u003E:\u003Cstage\u003E). A rebuff leaves a trace the arcs can read."}
```
