---
kind: Storylet
entryId: frame.cover.fail
scope: Global
title: The cover comes away
---

## Description
S3 frame beat: The cover comes away. The cover comes away; dyad.concealment falls, tension rises, a cover-change records it.

## Source
- generated: SCENE-FRAMING-DESIGN.md (E.3 frame.* (S3) frame.cover.fail)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003E count(fact(\u0027scene-close\u0027, {a: wife, b: other})) and dyad(wife, other).concealment \u003E= 34","interest":"clamp(10 \u002B 12 * (dyad(wife, other).concealment / 100) \u002B 8 * (agent(wife).affect.tension / 100), 0, 40)","tags":["content:frame","agenda:frame"],"checks":[],"effects":["fact(\u0027cover\u0027, {a: wife, b: other, kind: \u0027none\u0027}, channel: \u0027Private\u0027)","fact(\u0027cover-change\u0027, {a: wife, b: other, to: \u0027none\u0027, how: \u0027failed\u0027, scene: world.scene.number}, channel: \u0027Public\u0027)","set(dyad(wife, other).concealment, 10)","add(agent(wife).affect.tension, 16)","add(agent(other).affect.tension, 12)","add(agent(wife).affect.thrill, 8)"],"contract":{"mustInclude":["The cover fails at the worst moment: a movement, a sound, a hand where it should not be, and whatever was between them and the room is gone. Show the instant of exposure and who, if anyone, was looking \u2014 and the pair carrying on with the risk now on them."],"mustNot":["a discovery of the affair","a confession of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","another character touching either of them"],"stopCondition":"Stop when the cover has slipped and the moment of being seen (or nearly seen) has passed; the encounter does not end here.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null,"exclusivePair":true}
```
