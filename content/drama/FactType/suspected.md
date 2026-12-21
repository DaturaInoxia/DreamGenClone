---
kind: FactType
entryId: suspected
scope: Global
title: suspected
---

## Description
A character forms a specific suspicion about another and acts on it: a pointed question, a story checked, a watch kept. `how` is the evidence it was formed from: `saw` (a partial sighting), `heard` (a sound), `told` (hearsay), `found-evidence` (a photograph, a receipt), `cover-failure` (a cover was not where it should have been), `excuse` (a story that does not add up). Not vague unease, and not a suspicion already confirmed.

## Source
- generated: CONTENT-S2.md (section 3.2 suspected)

## Payload
```json
{"category":"LoadBearing","observability":"Interpretive","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"how","type":"Text","required":false}],"effects":[],"influence":[{"perceiver":"a","effects":["believe(perceiver, fact(\u0027suspected\u0027, {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: \u0027\u0027)"]}],"milestoneCandidate":true,"extractionHint":"A character forms a specific suspicion about another and acts on it: a pointed question, a story checked, a watch kept. \u0060how\u0060 is the evidence it was formed from: \u0060saw\u0060 (a partial sighting), \u0060heard\u0060 (a sound), \u0060told\u0060 (hearsay), \u0060found-evidence\u0060 (a photograph, a receipt), \u0060cover-failure\u0060 (a cover was not where it should have been), \u0060excuse\u0060 (a story that does not add up). Not vague unease, and not a suspicion already confirmed."}
```
