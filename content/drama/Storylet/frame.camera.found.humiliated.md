---
kind: Storylet
entryId: frame.camera.found.humiliated
scope: Global
title: He watches it back, and it is a wound
---

## Description
The separate retrieval/view beat. It requires the husband at his own planted camera and actual captured footage; it writes the camera-viewed marker once and evidence-found. The camera's footage is not planted with the camera and this beat is not a discovery of the camera by the pair. A prior evidence-found from another source does not block it.

## Source
- generated: SCENE-FRAMING-DESIGN.md (F.4 S4 frame.camera.found.humiliated)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).affect.tension \u003E= 0","strength":"agent(husband).affect.tension"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and camera_here(husband) and (exists(fact(\u0027recorded\u0027, {a: wife, b: other, how: \u0027camera\u0027, holder: husband})) or exists(fact(\u0027recorded\u0027, {a: other, b: wife, how: \u0027camera\u0027, holder: husband}))) and not exists(fact(\u0027camera-viewed\u0027, {holder: husband}))","interest":"clamp(6 \u002B 22 * (agent(husband).disposition.humiliation / 100) \u002B 14 * (agent(husband).affect.tension / 100), 0, 36)","tags":["content:frame","agenda:watchful","content:camera"],"checks":[],"effects":["fact(\u0027camera-viewed\u0027, {holder: husband}, channel: \u0027Private\u0027)","fact(\u0027evidence-found\u0027, {a: husband, b: wife}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 6)","add(agent(husband).affect.jealousy, 5)","add(agent(husband).disposition.humiliation, 1)"],"contract":{"mustInclude":["He goes back to the camera and watches what it caught: show him alone with the recording and the thing it proves. It can be kept, shown, or used \u2014 the beat is that he now has it, not that he acts on it yet. The register is humiliated: he watches it and it is a wound \u2014 the thing he cannot stop looking at, the sound of her, the proof that he was right to be afraid. Show him watching it more than once and hating himself for it. He has what he wanted; it is worse than not having it."],"mustNot":["a discovery of the affair in front of anyone else","a confession of the affair","the recording being destroyed in this beat"],"stopCondition":"Stop once he has seen it and knows what he has.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":6,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
