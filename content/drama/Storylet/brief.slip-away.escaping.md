---
kind: Storylet
entryId: brief.slip-away.escaping
scope: Global
title: She slips away from the group, out from under his eyes
---

## Description
She leaves the room the party is in without saying where she is going, and what she is leaving is her husband's line of sight. The escaping register: her guilt and her conscience are the reason, and the quiet room is the first thing that has felt like hers all evening.

## Source
- generated: THEME-FOCUS-ACTS (2026-11-22) (theme focus act brief-disappearance/slip-away.escaping)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.guilt \u003E= 0","strength":"1 \u002B agent(wife).affect.guilt"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027public-facade\u0027})) and present(wife) and present(other) and not exists(fact(\u0027slipped-away\u0027, {a: wife}))","interest":"clamp(6 \u002B 22 * (agent(wife).affect.guilt / 100) \u002B 14 * (agent(wife).disposition.conscience / 100), 0, 40)","tags":["agenda:conceal","theme:public-facade"],"checks":[],"effects":["fact(\u0027slipped-away\u0027, {a: wife, b: other, how: \u0027unnoticed\u0027}, channel: \u0027Public\u0027)","add(agent(wife).affect.thrill, 2)","add(agent(wife).affect.guilt, 1)"],"contract":{"mustInclude":["She leaves the room the party is in without explaining it \u2014 and what she is leaving is her husband: show her checking that he is not looking, the breath she takes on the other side of the door. The register is escaping: guilt and conscience are why her feet move, and the quiet room is a relief before it is anything else. The noise of the party stays behind her; he is there, or arrives, and neither of them says why."],"mustNot":["physical contact between her and the other man","undressing","the husband noticing her go","any climax or sexual act"],"stopCondition":"Stop when she is away from the group and the room is behind her.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null,"relocation":"private-if-needed"}
```
