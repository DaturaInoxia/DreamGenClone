---
kind: Storylet
entryId: world.commit.a-private-room
scope: Global
title: She takes him to a room
---

## Description
She gives her husband a plausible cover for leaving if he is present, then she and the other man leave the shared scene for a private room together with a closing door. The plan-time witness decides whether the husband perceived the departure; the contract does not declare it invisible.

## Source
- generated: STEP 1 - THE PARTY AS CONCURRENT ARENAS (world.commit.a-private-room)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(wife).affect.arousal >= 45 and agent(wife).affect.tension >= 35 and dyad(wife, other).attraction >= 55 and agent(wife).disposition.riskTolerance >= 45","interest":"30 + (agent(wife).affect.arousal - 45) / 2 + (dyad(wife, other).attraction - 55) / 2","tags":["content:route","content:world","content:relocation","witness:public-surface"],"checks":[],"effects":["fact('joined-activity', {a: wife, activity: 'a private room'}, channel: 'Public')","fact('scene-beat', {code: 'world.commit.a-private-room'}, channel: 'Public')"],"contract":{"mustInclude":["She and the other man leave the shared scene together for a room with a closing door. If her husband is present, she gives him a plausible cover for leaving and handles his attention before she goes; the departure is not declared invisible by the contract. The resolved witness outcome decides whether he notices.","Show only the route and the door crossing that put them out of sight, and stop with the room closing around them."],"mustNot":["a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)","a hand-held or visible public departure","a kiss","sexual contact","a confession of the affair","a discovery of the affair","the husband's perception decided by the prose instead of the resolved witness clause"],"stopCondition":"Stop once they are in the private room with the door closed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null,"relocation":"private-room"}
```
