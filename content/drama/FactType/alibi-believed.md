---
kind: FactType
entryId: alibi-believed
scope: Global
title: alibi-believed
---

## Description
A character's account of where they were is accepted as true by the person who doubted it (a is the one who believes it, b the one whose account it is). Not a story merely told, and not one still in question.

## Source
- generated: CONTENT-S2.md (section 3.2 alibi-believed)

## Payload
```json
{"category":"LoadBearing","observability":"Interpretive","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":[],"influence":[{"perceiver":"a","effects":["believe(perceiver, fact(\u0027alibi-believed\u0027, {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: \u0027\u0027)"]}],"milestoneCandidate":true,"extractionHint":"A character\u0027s account of where they were is accepted as true by the person who doubted it (a is the one who believes it, b the one whose account it is). Not a story merely told, and not one still in question."}
```
