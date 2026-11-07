---
kind: ArcRecognizer
entryId: arc.affair
scope: Global
title: The affair (wife x other man)
---

## Description
Tracks the pair escalation from first flirtation to a crossing, a lie, and a confession, ending in a fling, feelings, a hidden ongoing affair, or a recommitment.

## Source
- generated: B-193-DESIGN-SPEC.md (section 7.2 arc.affair)

## Payload
```json
{"roles":[{"name":"wife","eligibility":"true"},{"name":"other","eligibility":"true"},{"name":"husband","eligibility":"true"}],"milestones":[{"id":"first-flirt","label":"A first flirtation","repeatable":false,"factPattern":"exists(fact(\u0027desire-spoken\u0027, {a: wife, b: other}))"},{"id":"first-private-moment","label":"A first private moment","repeatable":false,"factPattern":"exists(fact(\u0027stepped-out\u0027, {a: wife, b: other}))"},{"id":"first-kiss","label":"A first kiss","repeatable":false,"factPattern":"exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00271c\u0027}))"},{"id":"crossing","label":"A crossing","repeatable":false,"factPattern":"exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00272b\u0027}))"},{"id":"repeat","label":"They do it again","repeatable":true,"factPattern":"count(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) \u003E= 2"},{"id":"lie","label":"A lie to the husband","repeatable":true,"factPattern":"exists(fact(\u0027lied\u0027, {a: wife, b: husband}))"},{"id":"confession","label":"A confession","repeatable":false,"factPattern":"exists(fact(\u0027confessed\u0027, {a: wife, b: husband}))"},{"id":"recommitment","label":"A recommitment","repeatable":false,"factPattern":"exists(fact(\u0027loyalty-reaffirmed\u0027, {a: wife, b: husband}))"}],"episode":null,"basins":[{"id":"fling-ended","label":"A fling that ends","ending":"ending.fling-ended","predicate":"count(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) == 1","closingTags":["closing:fling-ended"]},{"id":"feelings","label":"He catches feelings","ending":"ending.feelings","predicate":"agent(other).disposition.attachment \u003E= 60","closingTags":["closing:feelings"]},{"id":"hidden-ongoing","label":"Hidden ongoing affair","ending":"ending.hidden-ongoing","predicate":"count(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) \u003E= 3","closingTags":["closing:hidden-ongoing"]},{"id":"recommits","label":"She recommits","ending":"ending.recommits","predicate":"exists(fact(\u0027loyalty-reaffirmed\u0027, {a: wife, b: husband}))","closingTags":["closing:recommits"]}],"unnamedBasin":{"label":"Nothing happened between them.","closingTags":["closing:arc.affair"]}}
```
