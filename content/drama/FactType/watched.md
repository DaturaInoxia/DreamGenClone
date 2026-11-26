---
kind: FactType
entryId: watched
scope: Global
title: He watched, unseen
---

## Description
The husband sees his wife's intimate or exposing act without her knowing he saw: a is the husband, b the wife. Written on the Covert channel by the display variants that stage his hidden looking, so only he perceives it; the acceptance ladder reads it as a near miss and moves him up one step. Not him looking at her openly, and not a display she meant for him.

## Source
- generated: THEME-MODEL.md (section 2b facts: watched)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":[],"influence":[{"perceiver":"a","effects":["believe(perceiver, fact(\u0027watched\u0027, {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: \u0027he watched without being seen\u0027)"]}],"milestoneCandidate":true,"extractionHint":"The husband sees something intimate or exposing his wife does without her knowing he saw (a is the husband, b the wife). Covert: only he perceives it. Not him looking at her openly, not a display aimed at him, and not a display she knows he watched."}
```
