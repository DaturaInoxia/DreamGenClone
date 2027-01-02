---
kind: Storylet
entryId: encounter.end.without-finish
scope: Global
title: End the encounter without finishing
---

## Description
The wife stops an unfinished encounter by pulling back, straightening her clothes and leaving the pair composed rather than pretending it reached an orgasm or resolution.

## Source
- d628: D-559 designed without-finish encounter ending

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.tension >= 0","strength":"max(1 + agent(wife).affect.tension, 1 + agent(wife).disposition.boundaryFirmness)"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and count(fact('scene-open', {a: wife, b: other})) > count(fact('scene-close', {a: wife, b: other}))","interest":"90","tags":["content:encounter-end","agenda:conceal"],"checks":[],"effects":["fact('cover', {a: wife, b: other, kind: 'none'}, channel: 'Private')","add(agent(wife).disposition.boundaryFirmness, -1.5)","add(agent(wife).disposition.conscience, -1)","add(agent(wife).affect.tension, 3)","add(agent(other).affect.tension, 3)"],"contract":{"mustInclude":["She pulls back and straightens her clothes, naming clearly that the encounter stops short of finishing.","Both of them feel what crossed and what did not finish."],"mustNot":["an orgasm","a finish","a new sexual act","a cut-away that leaves the encounter unresolved without the close"],"stopCondition":"Stop once the encounter has ended unfinished and they are composed enough to leave it behind.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":3,"max":8},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":5},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
