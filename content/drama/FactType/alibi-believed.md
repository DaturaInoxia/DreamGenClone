---
kind: FactType
entryId: alibi-believed
scope: Global
title: alibi-believed
---

## Description
An alibi is believed.

## Source
- generated: CONTENT-S2.md (section 3.2 alibi-believed)

## Payload
```json
{"category":"LoadBearing","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":[],"influence":[{"perceiver":"a","effects":["believe(perceiver, fact(\u0027alibi-believed\u0027, {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: \u0027\u0027)"]}],"milestoneCandidate":true,"extractionHint":"An alibi is believed."}
```
