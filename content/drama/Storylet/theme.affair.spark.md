---
kind: Storylet
entryId: theme.affair.spark
scope: Global
title: The Affair: they have done this before
---

## Description
The routine: these two have been with each other before, and the night is another meeting rather than a first. The theme's husband component is his absence or his inattention, and his suspicion if it grows.

## Source
- generated: THE AFFAIR AND THE FLING (2026-11-23) (the family's spark; its two halves are the finalised formula in SparkFormulas)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.sexual \u003E= 0","strength":"agent(wife).need.sexual"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"exists(fact(\u0027lovers-before\u0027, {a: wife, b: other}))","interest":"7","tags":["agenda:conceal","content:theme","theme:affair"],"checks":[],"effects":[],"contract":{"mustInclude":["they have done this before: there is no first time to negotiate","the routine of it \u2014 a meeting that has its own way of happening","someone in this house is not being told"],"mustNot":[],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":30},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"themeClass":"scene-transforming","themeStage":"spark","themeCondition":"She has been with him before, and her husband is somewhere in this house not looking."}
```
