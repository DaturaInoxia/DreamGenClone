---
kind: FactType
entryId: evidence-found
scope: Global
title: evidence-found
---

## Description
A character finds physical or documentary evidence bearing on the affair or a lie: a message, a receipt, a photograph, a mark. Not an object merely present in the room. gravity/band/what record how much of a betrayal the evidence proves.

## Source
- generated: CONTENT-S2.md (section 3.2 evidence-found)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"gravity","type":"Number","required":false},{"name":"band","type":"Text","required":false},{"name":"what","type":"Text","required":false}],"effects":[],"influence":[{"perceiver":"a","effects":["believe(perceiver, fact(\u0027evidence-found\u0027, {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: \u0027\u0027)"]}],"milestoneCandidate":true,"extractionHint":"A character finds physical or documentary evidence bearing on the affair or a lie: a message, a receipt, a photograph, a mark. Not an object merely present in the room. gravity/band/what record how much of a betrayal the evidence proves."}
```
