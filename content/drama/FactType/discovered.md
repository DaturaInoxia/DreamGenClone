---
kind: FactType
entryId: discovered
scope: Global
title: discovered
---

## Description
A character learns a specific hidden fact (the affair, a lie, who was where) from evidence, a witness, or being caught. Not learning ordinary news, and not merely suspecting. gravity/band/what record how much of a betrayal he learned about.

## Source
- generated: CONTENT-S2.md (section 3.2 discovered)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"gravity","type":"Number","required":false},{"name":"band","type":"Text","required":false},{"name":"what","type":"Text","required":false}],"effects":[],"influence":[{"perceiver":"a","effects":["believe(perceiver, fact(\u0027discovered\u0027, {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: \u0027\u0027)"]}],"milestoneCandidate":true,"extractionHint":"A character learns a specific hidden fact (the affair, a lie, who was where) from evidence, a witness, or being caught. Not learning ordinary news, and not merely suspecting. gravity/band/what record how much of a betrayal he learned about."}
```
