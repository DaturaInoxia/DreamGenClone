---
kind: FactType
entryId: noticed
scope: Global
title: noticed
---

## Description
A character perceives a sign that something is wrong or hidden: a mark, a lie slipping, a mood that does not fit. Not an ordinary glance, and not a conclusion drawn without a sign.

## Source
- generated: CONTENT-S2.md (section 3.2 noticed)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"source","type":"Text","required":false},{"name":"observationId","type":"Text","required":false},{"name":"other","type":"Text","required":false}],"effects":[],"influence":[{"perceiver":"a","effects":["believe(perceiver, fact(\u0027noticed\u0027, {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: \u0027\u0027)"]}],"milestoneCandidate":true,"extractionHint":"A character perceives a sign that something is wrong or hidden: a mark, a lie slipping, a mood that does not fit. Not an ordinary glance, and not a conclusion drawn without a sign."}
```
