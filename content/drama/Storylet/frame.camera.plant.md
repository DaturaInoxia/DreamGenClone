---
kind: Storylet
entryId: frame.camera.plant
scope: Global
title: He leaves it running
---

## Description
Creates a `recorded` fact: a standing proposition that outlives the moment and sees when nobody is in the room.

**Disabled for now (operator, 2026-12-25):** the D-546 camera special is off; the precondition ends `and false`.

## Source
- generated: SCENE-FRAMING-DESIGN.md (F.4 S4 frame.camera.plant)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).affect.tension \u003E= 0","strength":"agent(husband).affect.tension"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and agent(husband).disposition.voyeurism \u003E= 45 and not together(husband, wife) and exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) and not exists(fact(\u0027recorded\u0027, {a: wife, b: other})) and false","interest":"clamp(10 \u002B 12 * (agent(husband).affect.jealousy / 100) \u002B 8 * (1 - agent(husband).disposition.discretion / 100), 0, 30)","tags":["content:frame","agenda:watchful"],"checks":[],"effects":["fact(\u0027recorded\u0027, {a: wife, b: other, how: \u0027camera\u0027, holder: husband}, channel: \u0027Backstory\u0027)","add(agent(husband).affect.tension, 3)"],"contract":{"mustInclude":["He puts a phone or a small camera where it will see them: propped on a shelf, the light taped over, the screen dark. Show him setting it and leaving it running, and do not have anyone else in the room notice it."],"mustNot":["a discovery of the affair","a confession of the affair","either of them finding the camera"],"stopCondition":"Stop once it is running and he has stepped away from it.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":8,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
