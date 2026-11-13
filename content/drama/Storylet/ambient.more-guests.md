---
kind: Storylet
entryId: ambient.more-guests
scope: Global
title: More guests arrive
---

## Description
More people arrive, shaking the weather off their coats.

## Source
- generated: CONTENT-S2.md (section 3.3 ambient ambient.more-guests)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":true,"order":0}],"preconditions":"true","interest":"1","tags":["content:ambient"],"checks":[],"effects":["fact(\u0027scene-beat\u0027, {code: \u0027ambient.more-guests\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["More people arrive, shaking the weather off their coats."],"mustNot":[],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":10},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
