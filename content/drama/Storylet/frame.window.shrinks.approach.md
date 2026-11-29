---
kind: Storylet
entryId: frame.window.shrinks.approach
scope: Global
title: Someone starts toward the room
---

## Description
S3 frame beat: Someone starts toward the room. Someone starts toward the room and the window narrows (dyad.opportunity).

## Source
- generated: SCENE-FRAMING-DESIGN.md (E.3 frame.* (S3) frame.window.shrinks.approach)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003E count(fact(\u0027scene-close\u0027, {a: wife, b: other})) and dyad(wife, other).opportunity \u003E 24","interest":"clamp(8 \u002B 16 * (dyad(wife, other).opportunity / 100), 0, 40)","tags":["content:frame","agenda:frame"],"checks":[],"effects":["set(dyad(wife, other).opportunity, min(dyad(wife, other).opportunity, 20))","fact(\u0027opportunity-change\u0027, {a: wife, b: other, to: \u0027brief\u0027, why: \u0027approach\u0027, scene: world.scene.number}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 10)"],"contract":{"mustInclude":["Someone starts toward the room: a footstep in the hall, a chair pushed back, a door opening somewhere \u2014 show the two of them hearing it and the window closing."],"mustNot":["a discovery of the affair","a confession of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","another character touching either of them"],"stopCondition":"Stop when the approach has been heard and the window is minutes.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null,"exclusivePair":true}
```
