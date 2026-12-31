---
kind: FactType
entryId: asked
scope: Global
title: asked
---

## Description
A character demands or presses for something that matters: the truth, an explanation, a promise. Not small talk, and not a request for a small favour.

## Source
- generated: CONTENT-S2.md (section 3.2 asked)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Disclosure","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":[],"influence":[{"perceiver":"b","effects":["believe(perceiver, fact(\u0027asked\u0027, {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: \u0027\u0027)"]}],"milestoneCandidate":true,"extractionHint":"Never extracted. The engine writes it from the storylet that owns the question: discovery.the-question (husband to wife), om.claim/om.claim.tender/om.proposition (other to wife), wife.proposition (wife to other)."}
```
