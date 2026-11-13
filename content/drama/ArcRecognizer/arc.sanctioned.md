---
kind: ArcRecognizer
entryId: arc.sanctioned
scope: Global
title: A sanctioned arrangement (couple x other man)
---

## Description
Tracks a sanctioned arrangement: the husband allows it, and may join in.

## Source
- generated: B-193-DESIGN-SPEC.md (section 7.2 arc.sanctioned)

## Payload
```json
{"roles":[{"name":"wife","eligibility":"true"},{"name":"husband","eligibility":"true"},{"name":"other","eligibility":"true"}],"milestones":[{"id":"husband-allows","label":"The husband allows it","repeatable":false,"factPattern":"agent(husband).disposition.compersion \u003E= 60"},{"id":"first-sanctioned","label":"A first sanctioned night","repeatable":false,"factPattern":"exists(fact(\u0027consensual-contact\u0027, {a: wife, b: other}))"},{"id":"husband-joins","label":"The husband joins in","repeatable":false,"factPattern":"exists(fact(\u0027shared-pleasure\u0027, {a: husband, b: wife}))"},{"id":"shared","label":"They share it","repeatable":false,"factPattern":"exists(fact(\u0027mutual-engagement\u0027, {a: husband, b: wife})) or exists(fact(\u0027no-exclusion\u0027, {a: husband, b: wife})) or exists(fact(\u0027husband-arousal\u0027, {a: husband, b: wife})) or exists(fact(\u0027exclusion-felt\u0027, {a: husband, b: wife}))"},{"id":"refused","label":"The other man was refused","repeatable":true,"factPattern":"exists(fact(\u0027advance-refused\u0027, {a: other}))"}],"episode":null,"basins":[{"id":"open","label":"An open arrangement","ending":"ending.open","predicate":"agent(husband).disposition.compersion \u003E= 60 and exists(fact(\u0027consensual-contact\u0027, {a: wife, b: other})) and not exists(fact(\u0027shared-pleasure\u0027, {a: husband, b: wife}))","closingTags":["closing:open"]},{"id":"joins","label":"The husband joins in","ending":"ending.joins","predicate":"exists(fact(\u0027shared-pleasure\u0027, {a: husband, b: wife}))","closingTags":["closing:joins"]}],"unnamedBasin":{"label":"The arrangement never happened.","closingTags":["closing:arc.sanctioned"]}}
```
