---
kind: Storylet
entryId: frame.near.miss
scope: Global
title: Nearly caught, and concealed
---

## Description
Path (vii): a `near-discovery {how: 'heard'}` that raises the window, cover and tension and does NOT close the scene.

## Source
- generated: SCENE-FRAMING-DESIGN.md (F.4 S4 frame.near.miss)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":false,"order":2}],"preconditions":"present(wife) and present(other) and together(wife, other) and count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003E count(fact(\u0027scene-close\u0027, {a: wife, b: other})) and not exists(fact(\u0027near-discovery\u0027, {a: husband, b: wife, scene: world.scene.number}))","interest":"clamp(10 \u002B 14 * (dyad(wife, other).concealment / 100) \u002B 10 * (agent(wife).affect.tension / 100) \u002B 8 * (1 - dyad(wife, other).opportunity / 100), 0, 36)","tags":["content:frame","agenda:conceal"],"checks":[],"effects":["fact(\u0027near-discovery\u0027, {a: husband, b: wife, how: \u0027heard\u0027, scene: world.scene.number}, channel: \u0027Private\u0027)","set(dyad(wife, other).opportunity, min(dyad(wife, other).opportunity, 24))","fact(\u0027opportunity-change\u0027, {a: wife, b: other, to: \u0027brief\u0027, why: \u0027near-miss\u0027, scene: world.scene.number}, channel: \u0027Private\u0027)","set(dyad(wife, other).concealment, max(0, dyad(wife, other).concealment - 25))","add(agent(wife).affect.tension, 16)","add(agent(other).affect.tension, 12)","add(agent(wife).affect.thrill, 6)"],"contract":{"mustInclude":["A sound at the door: a hand on the latch, a footstep in the hall, a voice that is closer than it was. Someone almost comes in and does not. Show the two of them going still, the cover they hold, and the moment passing with nobody in the room. They do not see anyone and no one sees them."],"mustNot":["a discovery of the affair","a confession of the affair","the newcomer entering the room","anyone naming or seeing the person in the hall"],"stopCondition":"Stop when the sound has passed and they are still alone, with the risk now on them.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"exclusivePair":true}
```
