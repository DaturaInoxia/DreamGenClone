---
kind: Storylet
entryId: frame.camera.plant.proving
scope: Global
title: He leaves it running, because he needs the proof
---

## Description
Creates a `recorded` fact in the proving register: he sets the camera because he does not trust the answer he would be given, and the recording is what he will be able to hold. His assertiveness and his tension are the reason.

**Disabled for now (operator, 2026-12-25):** the D-546 camera special is off; the precondition ends `and false`.

## Source
- generated: SCENE-FRAMING-DESIGN.md (F.4 S4 frame.camera.plant.proving)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).affect.tension \u003E= 0","strength":"agent(husband).affect.tension"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and agent(husband).disposition.voyeurism \u003E= 45 and not together(husband, wife) and exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) and not exists(fact(\u0027recorded\u0027, {a: wife, b: other})) and false","interest":"clamp(6 \u002B 22 * (agent(husband).disposition.assertiveness / 100) \u002B 14 * (agent(husband).affect.tension / 100), 0, 36)","tags":["content:frame","agenda:watchful"],"checks":[],"effects":["fact(\u0027recorded\u0027, {a: wife, b: other, how: \u0027camera\u0027, holder: husband}, channel: \u0027Backstory\u0027)","add(agent(husband).affect.tension, 3)","add(agent(husband).affect.tension, 2)"],"contract":{"mustInclude":["He puts a phone or a small camera where it will see them: propped on a shelf, the light taped over, the screen dark. Show him setting it and leaving it running, and do not have anyone else in the room notice it. The register is proving: he sets it because he will not be lied to \u2014 show the deliberation of it, the test he is preparing, the way he checks that it is running before he leaves the room. The camera is the answer he will be able to hold up, not a thing he wants to watch."],"mustNot":["a discovery of the affair","a confession of the affair","either of them finding the camera"],"stopCondition":"Stop once it is running and he has stepped away from it.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":8,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
