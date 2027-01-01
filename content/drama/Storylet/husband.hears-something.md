---
kind: Storylet
entryId: husband.hears-something
scope: Global
title: He hears something
---

## Description
A laugh, a voice, a door: something reaches him from the next room and he turns his head to it.

## Source
- generated: D-186 idle beats (2026-12-04)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).need.attention >= 0","strength":"agent(husband).need.attention"},"roles":[{"name":"husband","renders":true,"eligibility":"true","order":0},{"name":"wife","renders":true,"eligibility":"true","order":1}],"preconditions":"present(husband) and not together(husband, wife) and agent(husband).disposition.attentiveness >= 25 and not hidden(husband) and not (count(fact('scene-open', {})) > count(fact('scene-close', {})) and beats_since(fact('watch-response', {a: husband}), none: 9999) <= beats_since(fact('scene-open', {}), none: 9999))","interest":"clamp(4 + 12 * (agent(husband).disposition.attentiveness / 100) + 6 * (agent(husband).affect.tension / 100), 0, 22)","tags":["agenda:watchful"],"checks":[],"effects":["fact('overheard', {a: wife, by: husband, what: 'her laugh, and then a man answering it'}, channel: 'Private')","add(agent(husband).affect.tension, 3)"],"contract":{"mustInclude":["Something reaches him from the next room and he turns to it: the laugh, the voice, the door, and what it makes him think. He does not see it."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
