---
kind: FactType
entryId: alibi-doubted
scope: Global
title: alibi-doubted
---

## Description
A character's account of where they were is questioned: the listener does not believe it (a is the one who doubts it, b the one whose account it is). Not a story already accepted.

## Source
- generated: CONTENT-S2.md (section 3.2 alibi-doubted)

## Payload
```json
{"category":"LoadBearing","observability":"Interpretive","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":[],"influence":[{"perceiver":"a","effects":["believe(perceiver, fact(\u0027alibi-doubted\u0027, {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: \u0027\u0027)"]}],"milestoneCandidate":true,"extractionHint":"A character\u0027s account of where they were is questioned: the listener does not believe it (a is the one who doubts it, b the one whose account it is). Not a story already accepted."}
```
