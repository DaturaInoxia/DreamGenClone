---
kind: Storylet
entryId: husband.hears-something
scope: Global
title: He hears something
---

## Description
The pair's current encounter is audible from his place. He reacts to its grounded sound, without seeing the pair or inventing unrelated noise.

## Source
- generated: D-186 idle beats (2026-12-04)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).need.attention >= 0","strength":"agent(husband).need.attention"},"roles":[{"name":"husband","renders":true,"eligibility":"true","order":0},{"name":"wife","renders":false,"eligibility":"true","order":1},{"name":"other","renders":false,"eligibility":"true","order":2}],"preconditions":"present(husband) and present(wife) and present(other) and together(wife, other) and not together(husband, wife) and not together(husband, other) and agent(husband).disposition.attentiveness >= 25 and not hidden(husband) and count(fact('scene-open', {a: wife, b: other})) > count(fact('scene-close', {a: wife, b: other})) and not (beats_since(fact('watch-response', {a: husband}), none: 9999) <= beats_since(fact('scene-open', {a: wife, b: other}), none: 9999))","interest":"clamp(4 + 12 * (agent(husband).disposition.attentiveness / 100) + 6 * (agent(husband).affect.tension / 100), 0, 22)","tags":["agenda:watchful"],"checks":[],"effects":["fact('overheard', {a: wife, b: other, by: husband, kind: 'encounter', what: 'the pair together: the sounds of their current encounter carrying from their place'}, channel: 'Private')","add(agent(husband).affect.tension, 3)"],"contract":{"mustInclude":["He hears only the sounds grounded in the pair's current encounter and the audible path from their place to his: their breath, voices or movement as established by the act already in progress. Show what reaches him and his private reaction, not a random laugh, door or unrelated noise. He does not see the pair and does not invent a new act or a new sound."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
