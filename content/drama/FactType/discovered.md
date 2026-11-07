---
kind: FactType
entryId: discovered
scope: Global
title: discovered
---

## Description
One character discovers what happened.

## Source
- generated: CONTENT-S2.md (section 3.2 discovered)

## Payload
```json
{"category":"LoadBearing","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":[],"influence":[{"perceiver":"a","effects":["believe(perceiver, fact(\u0027discovered\u0027, {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: \u0027\u0027)"]}],"milestoneCandidate":true,"extractionHint":"One character discovers what happened."}
```
