---
kind: Storylet
entryId: brief.slip-away
scope: Global
title: She slips away from the group
---

## Description
She leaves the room the party is in without saying where she is going, and the other man is the one who is there when she stops walking. Visual and social: nobody touches anybody.

## Source
- generated: THEME-FOCUS-ACTS (2026-11-22) (theme focus act brief-disappearance/slip-away)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.novelty \u003E= 0","strength":"1 \u002B agent(wife).need.novelty"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027public-facade\u0027})) and present(wife) and present(other) and not exists(fact(\u0027slipped-away\u0027, {a: wife}))","interest":"clamp(10 \u002B 34 * (agent(wife).affect.arousal / 100) \u002B 12 * (agent(wife).affect.thrill / 100) \u002B 8 * (agent(wife).need.novelty / 100) \u002B 6 * ((100 - location(wife).privacy) / 100), 0, 64)","tags":["agenda:conceal","theme:public-facade"],"checks":[],"effects":["fact(\u0027slipped-away\u0027, {a: wife, b: other, how: \u0027unnoticed\u0027}, channel: \u0027Public\u0027)","add(agent(wife).affect.thrill, 4)"],"contract":{"mustInclude":["She leaves the room the party is in without explaining it; the noise of the party stays behind her and the corridor (or stair, or garden) is empty; the other man is there, or arrives, and neither of them says why."],"mustNot":["physical contact between her and the other man","undressing","the husband noticing her go","any climax or sexual act"],"stopCondition":"Stop when she is away from the group and the room is behind her.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
