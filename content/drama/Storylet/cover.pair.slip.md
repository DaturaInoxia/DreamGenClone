---
kind: Storylet
entryId: cover.pair.slip
scope: Global
title: The cover comes away
---

## Description
The pair's cover fails or is let go (`cover(a, b, kind: 'none')`). It exists so a cover is a state content can end, and it costs tension, so taking cover again is not free.

## Source
- generated: FINISH-SYSTEM-DESIGN.md (A.1 concealment path (S1b) cover.pair.slip)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.tension \u003E= 0","strength":"agent(wife).affect.tension"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and exists(fact(\u0027cover\u0027, {a: wife, b: other})) and not exists(fact(\u0027cover\u0027, {a: wife, b: other, kind: \u0027none\u0027}))","interest":"12","tags":["content:route","agenda:conceal","content:concealment"],"checks":[],"effects":["fact(\u0027cover\u0027, {a: wife, b: other, kind: \u0027none\u0027}, channel: \u0027Private\u0027)","fact(\u0027cover-change\u0027, {a: wife, b: other, to: \u0027none\u0027, how: \u0027slipped\u0027, scene: world.scene.number}, channel: \u0027Public\u0027)","set(dyad(wife, other).concealment, 10)","add(agent(wife).affect.tension, 5)","add(agent(other).affect.tension, 4)"],"contract":{"mustInclude":["The cover fails at the worst moment: a movement, a sound, a hand where it should not be, and whatever was between them and the room is gone. Show the instant of exposure and who, if anyone, was looking."],"mustNot":["a discovery of the affair","a confession of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","another character touching either of them"],"stopCondition":"Stop when the cover has slipped and the moment of being seen (or nearly seen) has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
