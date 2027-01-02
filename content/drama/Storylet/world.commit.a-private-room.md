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
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal >= 25","strength":"max(agent(wife).affect.arousal, agent(wife).need.sexual)"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(wife).affect.arousal >= 45 and agent(wife).affect.tension >= 35 and dyad(wife, other).attraction >= 55 and (((exists(fact('courted', {a: other, b: wife})) or exists(fact('wife-desire-other', {a: wife, b: other}))) and exists(fact('desire-spoken', {a: wife, b: other}))) or exists(fact('crossed', {a: wife, b: other})))","interest":"30 + (agent(wife).affect.arousal - 45) / 2 + (dyad(wife, other).attraction - 55) / 2","tags":["content:route","content:relocation","agenda:conceal","witness:public-surface"],"checks":[],"effects":["fact('private-room-committed', {a: wife, b: other}, channel: 'Private')","fact('wife-desire-other', {a: wife, b: other}, channel: 'Private')","fact('desire-spoken', {a: wife, b: other}, channel: 'Private')","fact('joined-activity', {a: wife, activity: 'a private room'}, channel: 'Public')","fact('scene-beat', {code: 'world.commit.a-private-room'}, channel: 'Public')"],"contract":{"mustInclude":["She and the other man leave the shared scene together for a room with a closing door. If her husband is present, she gives him a plausible cover for leaving and handles his attention before she goes; the departure is not declared invisible by the contract. The resolved witness outcome decides whether he notices.","Meet me in {place} in five minutes, or the equivalent direct commitment, then show the staggered door closing around them."],"mustNot":["a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair","a confession of the affair","a hand-held or visible public departure","a kiss","sexual contact","the husband's perception decided by the prose instead of the resolved witness clause"],"stopCondition":"Stop once they are in the private room with the door closed around them.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null,"relocation":"private-room"}
```
