---
kind: Storylet
entryId: frame.cover.take
scope: Global
title: Take cover
---

## Description
S3 frame beat: Take cover. The pair get under one cover; dyad.concealment rises and a cover-change records it.

## Source
- generated: SCENE-FRAMING-DESIGN.md (E.3 frame.* (S3) frame.cover.take)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003E count(fact(\u0027scene-close\u0027, {a: wife, b: other})) and dyad(wife, other).concealment \u003C= 33 and (not unobservable(wife, other) or location(wife).privacy \u003C= 45)","interest":"clamp(6 \u002B 14 * (1 - location(wife).privacy / 100) \u002B 12 * ((100 - dyad(wife, other).concealment) / 100), 0, 40)","tags":["content:frame","agenda:frame"],"checks":[],"effects":["fact(\u0027cover\u0027, {a: wife, b: other, kind: \u0027table\u0027}, channel: \u0027Private\u0027)","fact(\u0027cover-change\u0027, {a: wife, b: other, to: \u0027table\u0027, how: \u0027taken\u0027, scene: world.scene.number}, channel: \u0027Public\u0027)","set(dyad(wife, other).concealment, 50)","add(agent(wife).affect.thrill, 12)","add(agent(other).affect.thrill, 8)","add(agent(wife).affect.tension, 4)"],"contract":{"mustInclude":["They get out of sight together: name the cover they put between themselves and the room \u2014 a table, a counter, a coat over a lap, the dark at the edge of it \u2014 and show the moment the room stops being able to see them. Whoever else is there stays on the page, unaware."],"mustNot":["a discovery of the affair","a confession of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","another character touching either of them"],"stopCondition":"Stop once they are hidden and the room has gone on without noticing.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null,"exclusivePair":true}
```
