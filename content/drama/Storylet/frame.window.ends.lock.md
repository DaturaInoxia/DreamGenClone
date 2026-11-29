---
kind: Storylet
entryId: frame.window.ends.lock
scope: Global
title: A key turns in the lock
---

## Description
S3 frame beat: A key turns in the lock. A key turns and the window ends (dyad.opportunity).

## Source
- generated: SCENE-FRAMING-DESIGN.md (E.3 frame.* (S3) frame.window.ends.lock)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003E count(fact(\u0027scene-close\u0027, {a: wife, b: other})) and dyad(wife, other).opportunity \u003E 24","interest":"clamp(6 \u002B 12 * (dyad(wife, other).opportunity / 100), 0, 32)","tags":["content:frame","agenda:frame"],"checks":[],"effects":["set(dyad(wife, other).opportunity, 5)","fact(\u0027opportunity-change\u0027, {a: wife, b: other, to: \u0027brief\u0027, why: \u0027lock-turned\u0027, scene: world.scene.number}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 16)","add(agent(other).affect.tension, 12)"],"contract":{"mustInclude":["A key turns in the lock: the window they had is gone and whoever it is, is at the door. Show the sound, the pair\u0027s stillness, and what they do in the seconds it leaves them \u2014 do not stage an entrance the beat has not made."],"mustNot":["a discovery of the affair","a confession of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","another character touching either of them"],"stopCondition":"Stop at the door, before anyone comes through it.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null,"exclusivePair":true}
```
