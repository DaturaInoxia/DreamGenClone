---
kind: Storylet
entryId: encounter.end.step-back
scope: Global
title: Step back and end the encounter before an act
---

## Description
The wife stops a 0-act open encounter before any ladder contact, steps back and closes the moment as a designed withdrawal.

## Source
- d628: D-625 0-act encounter ending

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"true","strength":"1 + agent(wife).disposition.boundaryFirmness"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and count(fact('scene-open', {a: wife, b: other})) > count(fact('scene-close', {a: wife, b: other}))","interest":"90","tags":["content:encounter-end","agenda:conceal"],"checks":[],"effects":["fact('cover', {a: wife, b: other, kind: 'none'}, channel: 'Private')","add(agent(wife).affect.tension, 2)","add(agent(wife).disposition.boundaryFirmness, 1)"],"contract":{"mustInclude":["She steps back from the moment and ends it before any act crosses.","She returns composed and leaves the encounter as a deliberate stop, not a cliffhanger."],"mustNot":["sexual contact","undressing","an orgasm","a finish","a new act"],"stopCondition":"Stop once she has stepped back and the encounter is closed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":3,"max":8},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
