---
kind: Storylet
entryId: frame.camera.plant.watching
scope: Global
title: He leaves it running, because he wants to see
---

## Description
Plants an armed camera device at the place the husband expects the encounter to happen. He uses a known plan or evidence when he has one; otherwise he guesses, and the room he is in is a valid guess. The beat stages a move when the place is not where he is. This is NOT a recording: it claims only that the camera is there and waiting. The encounter may not happen there, and planting the camera does not start it. The engine's camera capture pass writes a recording only if an intimate act is actually performed there after the camera is planted.

## Source
- generated: SCENE-FRAMING-DESIGN.md (F.4 S4 frame.camera.plant.watching)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).affect.tension \u003E= 0","strength":"agent(husband).affect.tension"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and agent(husband).disposition.voyeurism \u003E= 45 and not exists(fact(\u0027camera-planted\u0027, {holder: husband}))","interest":"clamp(6 \u002B 22 * (agent(husband).disposition.voyeurism / 100) \u002B 14 * (agent(husband).affect.thrill / 100), 0, 36)","tags":["content:frame","agenda:watchful","content:camera"],"checks":[],"effects":["camera_plant(husband)","add(agent(husband).affect.tension, 3)","add(agent(husband).affect.arousal, 2)"],"contract":{"mustInclude":["He hides a phone or a small camera in the place he expects them to use \u2014 the room he is already in, or the place he has gone to. Show him choosing the angle and leaving it running, and do not have anyone else notice it. He does not know that they will come here; placing the camera does not make an encounter happen or bring anyone into the room. The register is watching: he sets it because he wants to see her; show his own body answering the thought. The recording is not evidence yet; it is a way of being in the room without being in it."],"mustNot":["a discovery of the affair","a confession of the affair","either of them finding the camera","an encounter starting, or anyone arriving, because the camera was placed"],"stopCondition":"Stop once the camera is placed and he has stepped away from it.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":8,"scope":"Storylet"},"milestones":[],"closesBasins":null,"relocation":"anticipated-place"}
```
