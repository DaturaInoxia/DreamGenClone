---
kind: FactType
entryId: suspected
scope: Global
title: suspected
---

## Description
One character forms a suspicion about another.

## Source
- generated: CONTENT-S2.md (section 3.2 suspected)

## Payload
```json
{"category":"LoadBearing","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":[],"influence":[{"perceiver":"a","effects":["believe(perceiver, fact(\u0027suspected\u0027, {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: \u0027\u0027)"]}],"milestoneCandidate":true,"extractionHint":"One character forms a suspicion about another."}
```
