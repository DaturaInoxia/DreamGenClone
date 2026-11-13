---
kind: FactType
entryId: suspected
scope: Global
title: suspected
---

## Description
A character forms a specific suspicion about another and acts on it: a pointed question, a story checked, a watch kept. Not vague unease, and not a suspicion already confirmed.

## Source
- generated: CONTENT-S2.md (section 3.2 suspected)

## Payload
```json
{"category":"LoadBearing","observability":"Interpretive","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":[],"influence":[{"perceiver":"a","effects":["believe(perceiver, fact(\u0027suspected\u0027, {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: \u0027\u0027)"]}],"milestoneCandidate":true,"extractionHint":"A character forms a specific suspicion about another and acts on it: a pointed question, a story checked, a watch kept. Not vague unease, and not a suspicion already confirmed."}
```
