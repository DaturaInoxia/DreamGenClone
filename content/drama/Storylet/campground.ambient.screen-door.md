---
kind: Storylet
entryId: campground.ambient.screen-door
scope: Scenario:135a9237-bcc1-45ee-afa1-ff2f14c49e50
title: A screen door bangs
---

## Description
A screen door bangs shut somewhere across the grass, and a radio plays under it.

## Source
- generated: CONTENT-MIGRATION-PLAN.md (section 7 Campground ambient campground.ambient.screen-door)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":true,"order":0}],"preconditions":"true","interest":"1","tags":["content:ambient"],"checks":[],"effects":["fact(\u0027scene-beat\u0027, {code: \u0027campground.ambient.screen-door\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["A screen door bangs shut somewhere across the grass, and a radio plays under it."],"mustNot":[],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":10},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
