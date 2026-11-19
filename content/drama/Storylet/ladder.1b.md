---
kind: Storylet
entryId: ladder.1b
scope: Global
title: Clothed Contact: First contact (clothed)
---

## Description
Escalation beat 1b (Clothed Contact / First contact (clothed)).

## Source
- legacy: ClimaxBeatEntries#1b (First contact (clothed))

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"agent(other).disposition.receptivity \u003E= 0","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and (exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00271a\u0027})) or exists(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00271a\u0027}))) and (since(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00271a\u0027}), none: 9999) \u003E= 10 or since(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00271a\u0027}), none: 9999) \u003E= 10) and clamp(1 - (((agent(wife).disposition.boundaryFirmness / 100 \u002B agent(wife).disposition.conscience / 100) / 2) - 0.40) / (0.80 - 0.40), 0, 1) \u003E 0 and not exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00271b\u0027})) and not exists(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00271b\u0027}))","interest":"clamp((2 \u002B 30 * (agent(wife).affect.arousal / 100) * (location(wife).privacy / 100) \u002B 25 * (dyad(wife, other).attraction / 100) * (dyad(wife, other).attraction / 100) \u002B 25 * min(count(fact(\u0027intimacy-step\u0027, {a: wife, b: other})), 3)) * clamp(1 - (((agent(wife).disposition.boundaryFirmness / 100 \u002B agent(wife).disposition.conscience / 100) / 2) - 0.40) / (0.80 - 0.40), 0, 1), 0, 80)","tags":["ladder","agenda:intimacy"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00271b\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 1)","add(agent(wife).need.intimacy, -1)"],"contract":{"mustInclude":["Deliberate hand brush \u2014 fingertips on forearm or shoulder","Cupping the side of the face, thumb tracing the jawline","Tension of the first intentional touch through fabric"],"mustNot":["No other character touches either of them, joins in, or takes either part; others may be present and may watch or look away."],"stopCondition":"Stop when the beat is complete.","covertActions":[],"mustIncludeByRung":{"1":["Deliberate hand brush \u2014 fingertips on forearm or shoulder","Cupping the side of the face, thumb tracing the jawline","Tension of the first intentional touch through fabric"],"2":["Deliberate hand brush \u2014 fingertips on forearm or shoulder","Cupping the side of the face, thumb tracing the jawline","Tension of the first intentional touch through fabric"],"3":["Hands on bare skin, and the map he makes of it","Breath going shallow against a throat; the sound of it close to her ear","The weight of him pressing her back against something solid","Buttons, straps and hooks giving way under his fingers; cloth pushed aside"]}},"tempo":"tempo.steady","duration":{"min":15,"max":40},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":{"tag":"ladder"}},"milestones":[],"closesBasins":null,"relocation":"private","exclusivePair":true}
```
