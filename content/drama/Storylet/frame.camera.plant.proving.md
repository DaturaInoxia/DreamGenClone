---
kind: Storylet
entryId: frame.camera.plant.proving
scope: Global
title: He leaves it running, because he needs the proof
---

## Description
Plants an armed camera device at the husband's current place. This is NOT a recording: it claims only that the camera is there and waiting. The husband is anticipating an encounter in this room, but he does not know that one will happen, and planting the camera does not start one. The engine's camera capture pass writes a recording only if an intimate act is actually performed here after the camera is planted.

## Source
- generated: SCENE-FRAMING-DESIGN.md (F.4 S4 frame.camera.plant.proving)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).affect.tension \u003E= 0","strength":"agent(husband).affect.tension"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and agent(husband).disposition.voyeurism \u003E= 45 and not exists(fact(\u0027camera-planted\u0027, {holder: husband}))","interest":"clamp(6 \u002B 22 * (agent(husband).disposition.assertiveness / 100) \u002B 14 * (agent(husband).affect.tension / 100), 0, 36)","tags":["content:frame","agenda:watchful","content:camera"],"checks":[],"effects":["camera_plant(husband)","add(agent(husband).affect.tension, 3)","add(agent(husband).affect.tension, 2)"],"contract":{"mustInclude":["He hides a phone or a small camera where it will see the room: propped on a shelf, the light taped over, the screen dark. Show him setting it and leaving it running, and do not have anyone else in the room notice it. He is guessing that she and the other man might come here \u2014 he does not know that they will, and placing the camera does not make an encounter happen or bring anyone into the room. The register is proving: he sets it because he will not be lied to, and he checks that it is running before he leaves. The camera is the proof he will be able to hold if something happens, not a thing he wants to watch."],"mustNot":["a discovery of the affair","a confession of the affair","either of them finding the camera","an encounter starting, or anyone arriving, because the camera was placed"],"stopCondition":"Stop once the camera is placed and he has stepped away from it.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":8,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
