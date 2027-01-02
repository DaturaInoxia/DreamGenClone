---
kind: Storylet
entryId: cover.pair.leave
scope: Global
title: Leave the cover without starting an encounter
---

## Description
A wife and other man end their cover arrangement as a standalone positioning beat. It neither opens an encounter nor declares sexual willingness.

## Source
- d628: independent cover route lifecycle

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"true","strength":"agent(wife).affect.venturesome"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and hidden(wife) and hidden(other) and exists(fact('cover', {a: wife, b: other})) and count(fact('scene-open', {a: wife, b: other})) <= count(fact('scene-close', {a: wife, b: other}))","interest":"55","tags":["content:route","agenda:conceal","content:concealment","witness:public-surface"],"checks":[],"effects":["fact('cover', {a: wife, b: other, kind: 'none'}, channel: 'Private')","fact('cover-change', {a: wife, b: other, to: 'none', how: 'left', scene: world.scene.number}, channel: 'Public')","set(dyad(wife, other).concealment, 10)"],"contract":{"mustInclude":["They leave the named cover and return to the ordinary shared room together.","The step ends the cover alone and does not invent a sexual act or an encounter."],"mustNot":["a kiss","sexual contact","going alone to a room","leaving to disappear","ending the beat by finishing"],"stopCondition":"Stop once they have left the cover and the ordinary room has resumed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":10},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
