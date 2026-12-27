---
kind: Storylet
entryId: frame.camera.plant
scope: Global
title: He leaves it running
---

## Description
Plants an armed camera device at the place the husband expects the encounter to happen. He uses a known plan or evidence when he has one; otherwise he guesses, and the room he is in is a valid guess. The beat stages a move when the place is not where he is. This is NOT a recording: it claims only that the camera is there and waiting. The encounter may not happen there, and planting the camera does not start it. The engine's camera capture pass writes a recording only if an intimate act is actually performed there after the camera is planted. He plants it only once he at least suspects his wife is cheating: the gate is a `husband-stance` that has moved off `unaware`, a `suspected` fact, or actual evidence (`evidence-found`/`discovered`) on the pair. A display he merely watched (the display witness's `hides-knows` alone) is not enough.

## Source
- generated: SCENE-FRAMING-DESIGN.md (F.4 S4 frame.camera.plant)
- decision: D-589 (the plant belongs to the husband and requires that he at least suspect the affair: a husband-stance off unaware, a suspected fact, or actual evidence; a display he merely watched is not enough)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).affect.tension \u003E= 0","strength":"agent(husband).affect.tension"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and agent(husband).disposition.voyeurism \u003E= 45 and (count(fact(\u0027husband-stance\u0027, {a: husband, b: wife})) \u003E count(fact(\u0027husband-stance\u0027, {a: husband, b: wife, stance: \u0027unaware\u0027})) or exists(fact(\u0027suspected\u0027, {a: husband, b: wife})) or exists(fact(\u0027evidence-found\u0027, {a: husband, b: wife})) or exists(fact(\u0027discovered\u0027, {a: husband, b: wife}))) and not exists(fact(\u0027camera-planted\u0027, {holder: husband}))","interest":"clamp(10 \u002B 12 * (agent(husband).affect.jealousy / 100) \u002B 8 * (1 - agent(husband).disposition.discretion / 100), 0, 30)","tags":["content:frame","agenda:watchful","content:camera"],"checks":[],"effects":["camera_plant(husband)","add(agent(husband).affect.tension, 3)"],"contract":{"mustInclude":["He hides a phone or a small camera in the place he expects them to use \u2014 the room he is already in, or the place he has gone to. Show him choosing the angle and leaving it running, and do not have anyone else notice it. He does not know that they will come here; placing the camera does not make an encounter happen or bring anyone into the room."],"mustNot":["a discovery of the affair","a confession of the affair","either of them finding the camera","an encounter starting, or anyone arriving, because the camera was placed"],"stopCondition":"Stop once the camera is placed and he has stepped away from it.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":8,"scope":"Storylet"},"milestones":[],"closesBasins":null,"relocation":"anticipated-place"}
```
