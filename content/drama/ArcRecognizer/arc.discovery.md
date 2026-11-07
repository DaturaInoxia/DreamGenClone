---
kind: ArcRecognizer
entryId: arc.discovery
scope: Global
title: Discovery (husband x wife x other man)
---

## Description
Tracks the husband's suspicion and what he learns; ends in a confrontation or in pretending not to know.

## Source
- generated: B-193-DESIGN-SPEC.md (section 7.2 arc.discovery)

## Payload
```json
{"roles":[{"name":"husband","eligibility":"true"},{"name":"wife","eligibility":"true"},{"name":"other","eligibility":"true"}],"milestones":[{"id":"suspicion","label":"A suspicion forms","repeatable":false,"factPattern":"exists(fact(\u0027suspected\u0027, {a: husband, b: wife}))"},{"id":"near-discovery","label":"A near miss","repeatable":true,"factPattern":"exists(fact(\u0027near-discovery\u0027, {a: husband, b: wife}))"},{"id":"evidence","label":"Evidence turns up","repeatable":false,"factPattern":"exists(fact(\u0027evidence-found\u0027, {a: husband, b: wife}))"},{"id":"discovery","label":"Discovery","repeatable":false,"factPattern":"exists(fact(\u0027discovered\u0027, {a: husband, b: wife}))"}],"episode":null,"basins":[{"id":"confronted","label":"Discovered and confronted","ending":"ending.confronted","predicate":"exists(fact(\u0027discovered\u0027, {a: husband, b: wife}))","closingTags":["closing:confronted"]},{"id":"pretends","label":"He discovers and pretends not to know","ending":"ending.pretends","predicate":"exists(fact(\u0027hides-knows\u0027, {a: husband, b: wife}))","closingTags":["closing:pretends"]}],"unnamedBasin":{"label":"The husband never found out.","closingTags":["closing:arc.discovery"]}}
```
