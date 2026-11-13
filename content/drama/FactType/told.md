---
kind: FactType
entryId: told
scope: Global
title: told
---

## Description
A character puts a hidden truth into words for another: the affair, a betrayal, or a secret that changes what the other knows. Not ordinary conversation, a hint, or something the other already knew.

## Source
- generated: CONTENT-S2.md (section 3.2 told)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Disclosure","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":[],"influence":[{"perceiver":"b","effects":["believe(perceiver, fact(\u0027told\u0027, {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: \u0027\u0027)"]}],"milestoneCandidate":true,"extractionHint":"A character puts a hidden truth into words for another: the affair, a betrayal, or a secret that changes what the other knows. Not ordinary conversation, a hint, or something the other already knew."}
```
