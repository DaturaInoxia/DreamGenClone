---
kind: FactType
entryId: intimacy-step
scope: Global
title: intimacy-step
---

## Description
One coded step of the pair escalation ladder (codes 1a..8g) that the prose actually depicts at the code's depth: a real kiss, a touch under clothing, a sexual act. Not a hug, a hand on the shoulder, or a chaste touch.

## Source
- generated: CONTENT-S2.md (section 3.2 intimacy-step)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"code","type":"Text","required":true}],"effects":["add(agent(a).affect.arousal, 2)","add(agent(a).need.intimacy, -1)"],"influence":[],"milestoneCandidate":true,"extractionHint":"One coded step of the pair escalation ladder (codes 1a..8g) that the prose actually depicts at the code\u0027s depth: a real kiss, a touch under clothing, a sexual act. Not a hug, a hand on the shoulder, or a chaste touch."}
```
