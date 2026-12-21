---
kind: FactType
entryId: discovered
scope: Global
title: discovered
---

## Description
A character learns a specific hidden fact (the affair, a lie, who was where) from evidence, a witness, or being caught. `what` is required and names the fact learned in plain words ("alone with him", "his hand at her dress"); a scene he merely witnessed is not this fact, and the find of the pair is `found-out`/`watched`, not `discovered`. Not learning ordinary news, and not merely suspecting. gravity/band record how much of a betrayal he learned about.

## Source
- generated: CONTENT-S2.md (section 3.2 discovered)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"gravity","type":"Number","required":false},{"name":"band","type":"Text","required":false},{"name":"what","type":"Text","required":true}],"effects":[],"influence":[{"perceiver":"a","effects":["believe(perceiver, fact(\u0027discovered\u0027, {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: \u0027\u0027)"]}],"milestoneCandidate":true,"extractionHint":"A character learns a specific hidden fact he did not know, named in `what` (the affair, a lie, who was where) from evidence, a witness, or being caught. Not a scene he merely witnessed (the find writes found-out/watched), not ordinary news, and not merely suspecting. gravity/band record how much of a betrayal he learned about."}
```
