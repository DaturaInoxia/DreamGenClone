---
kind: Storylet
entryId: frame.window.shrinks.phone
scope: Global
title: A message from her husband
---

## Description
S3 frame beat: A message from her husband. A message from the husband shrinks the window (dyad.opportunity).

## Source
- generated: SCENE-FRAMING-DESIGN.md (E.3 frame.* (S3) frame.window.shrinks.phone)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":false,"order":2}],"preconditions":"present(wife) and present(other) and together(wife, other) and count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003E count(fact(\u0027scene-close\u0027, {a: wife, b: other})) and dyad(wife, other).opportunity \u003E 24 and not hidden(husband)","interest":"clamp(8 \u002B 14 * (dyad(wife, other).opportunity / 100), 0, 36)","tags":["content:frame","agenda:frame"],"checks":[],"effects":["set(dyad(wife, other).opportunity, 15)","fact(\u0027opportunity-change\u0027, {a: wife, b: other, to: \u0027brief\u0027, why: \u0027phone-message\u0027, scene: world.scene.number}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 6)"],"contract":{"mustInclude":["A phone lights up with a message from her husband: he is in the house, and the message is a time, a room, or a reason he will come to her \u2014 not a claim that he has gone. She reads it, and the time they thought they had is gone. Show the message\u0027s effect, not a clock."],"mustNot":["a discovery of the affair","a confession of the affair","a character moved, left or was placed somewhere else, or the household emptied, unless this beat\u0027s own effects stage that move","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","another character touching either of them"],"stopCondition":"Stop when the window has closed to minutes and they both know it.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null,"exclusivePair":true}
```
