---
kind: FactType
entryId: confessed
scope: Global
title: confessed
---

## Description
A character admits the affair, a betrayal, or what they did. Nothing smaller counts here.

## Source
- generated: CONTENT-S2.md (section 3.2 confessed)

## Payload
```json
{"category":"LoadBearing","outcomeClass":"Disclosure","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":[],"influence":[{"perceiver":"b","effects":["believe(perceiver, fact(\u0027confessed\u0027, {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: \u0027\u0027)"]}],"milestoneCandidate":true,"extractionHint":"A character admits the affair, a betrayal, or what they did. Nothing smaller counts here."}
```
