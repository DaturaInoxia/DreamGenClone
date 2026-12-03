---
kind: Storylet
entryId: frame.near.miss.breathless
scope: Global
title: Nearly caught, and it goes through her like a charge
---

## Description
Path (vii) in the breathless register: someone almost comes in, and the near miss is the best part of the night. Her thrill and her arousal are the reason the risk raises her instead of frightening her.

## Source
- generated: SCENE-FRAMING-DESIGN.md (F.4 S4 frame.near.miss.breathless)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":false,"order":2}],"preconditions":"present(wife) and present(other) and together(wife, other) and count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003E count(fact(\u0027scene-close\u0027, {a: wife, b: other})) and not exists(fact(\u0027near-discovery\u0027, {a: husband, b: wife, scene: world.scene.number}))","interest":"clamp(6 \u002B 22 * (agent(wife).affect.thrill / 100) \u002B 14 * (agent(wife).affect.arousal / 100), 0, 40)","tags":["content:frame","agenda:conceal"],"checks":[],"effects":["fact(\u0027near-discovery\u0027, {a: husband, b: wife, how: \u0027heard\u0027, scene: world.scene.number}, channel: \u0027Private\u0027)","set(dyad(wife, other).opportunity, min(dyad(wife, other).opportunity, 24))","fact(\u0027opportunity-change\u0027, {a: wife, b: other, to: \u0027brief\u0027, why: \u0027near-miss\u0027, scene: world.scene.number}, channel: \u0027Private\u0027)","set(dyad(wife, other).concealment, max(0, dyad(wife, other).concealment - 25))","add(agent(wife).affect.tension, 8)","add(agent(other).affect.tension, 6)","add(agent(wife).affect.thrill, 3)","add(agent(wife).affect.thrill, 2)"],"contract":{"mustInclude":["A sound at the door: a hand on the latch, a footstep in the hall, a voice that is closer than it was. Someone almost comes in and does not. Show the two of them going still, the cover they hold, and the moment passing with nobody in the room. They do not see anyone and no one sees them. The register is breathless: the near miss goes through her as a charge \u2014 the laugh she has to swallow, the way she pulls him back to her the moment the sound has passed, the risk making her want him more. Show her frightened and lit up at once, and the fear losing."],"mustNot":["a discovery of the affair","a confession of the affair","the newcomer entering the room","anyone naming or seeing the person in the hall"],"stopCondition":"Stop when the sound has passed and they are still alone, with the risk now on them.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"exclusivePair":true}
```
