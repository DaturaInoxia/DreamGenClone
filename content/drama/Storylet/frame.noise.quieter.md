---
kind: Storylet
entryId: frame.noise.quieter
scope: Global
title: Go quiet
---

## Description
S3 frame beat: Go quiet. The pair's noise drops (dyad.noise), making them harder to hear.

## Source
- generated: SCENE-FRAMING-DESIGN.md (E.3 frame.* (S3) frame.noise.quieter)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003E count(fact(\u0027scene-close\u0027, {a: wife, b: other})) and dyad(wife, other).noise \u003E= 34","interest":"clamp(4 \u002B 10 * (dyad(wife, other).noise / 100), 0, 24)","tags":["content:frame","agenda:frame"],"checks":[],"effects":["set(dyad(wife, other).noise, max(0, dyad(wife, other).noise - 35))","add(agent(wife).affect.tension, 2)"],"contract":{"mustInclude":["The noise drops: they go still, muffle a sound, move off the creaking boards \u2014 show the room getting quieter around them and the listening that follows."],"mustNot":["a discovery of the affair","a confession of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","another character touching either of them"],"stopCondition":"Stop when the quiet has settled and they have listened.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null,"exclusivePair":true}
```
