---
kind: Storylet
entryId: world.commit.a-private-room
scope: Global
title: She takes him to a room
---

## Description
She does not go back to the party: she takes him by the hand and leads him to a door that closes, and the two of them go into a room alone together.

## Source
- generated: STEP 1 - THE PARTY AS CONCURRENT ARENAS (world.commit.a-private-room)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and world.clock.minute \u003E= 90 and agent(wife).affect.arousal \u003E= 45 and agent(wife).affect.tension \u003E= 35 and dyad(wife, other).attraction \u003E= 55 and agent(wife).disposition.riskTolerance \u003E= 45","interest":"30 \u002B (agent(wife).affect.arousal - 45) / 2 \u002B (dyad(wife, other).attraction - 55) / 2","tags":["content:route","content:world","content:relocation"],"checks":[],"effects":["fact(\u0027joined-activity\u0027, {a: wife, activity: \u0027a private room\u0027}, channel: \u0027Public\u0027)","fact(\u0027scene-beat\u0027, {code: \u0027world.commit.a-private-room\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["She takes him by the hand and leads him out of the party to a room with a door that closes: show the decision, the walk, and the door shutting on the two of them."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null,"relocation":"private-room"}
```
