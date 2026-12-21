---
kind: FactType
entryId: hides-knows
scope: Global
title: hides-knows
---

## Description
A character who knows a specific hidden fact acts to conceal that knowledge: hides evidence, deflects a direct question, or lies about what they saw. Not someone who has merely not said it yet.

## Source
- generated: CONTENT-S2.md (section 3.2 hides-knows)

## Payload
```json
{"category":"LoadBearing","observability":"Interpretive","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":[],"influence":[{"perceiver":"a","effects":["believe(perceiver, fact(\u0027hides-knows\u0027, {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: \u0027he knows and shows nothing\u0027)"]}],"milestoneCandidate":true,"extractionHint":"A character who knows a specific hidden fact acts to conceal that knowledge: hides evidence, deflects a direct question, or lies about what they saw. Not someone who has merely not said it yet."}
```
