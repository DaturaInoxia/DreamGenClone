---
kind: Storylet
entryId: ladder.6b
scope: Global
title: Oral — Building: Female performing on male — building
---

## Description
Escalation beat 6b (Oral — Building / Female performing on male — building).

## Source
- legacy: ClimaxBeatEntries#6b (Female performing on male — building)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"agent(other).disposition.receptivity \u003E= 0","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and (exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00276a\u0027})) or exists(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00276a\u0027}))) and (since(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00276a\u0027}), none: 9999) \u003E= 10 or since(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00276a\u0027}), none: 9999) \u003E= 10) and clamp(1 - (((agent(wife).disposition.boundaryFirmness / 100 \u002B agent(wife).disposition.conscience / 100) / 2) - 0.40) / (0.80 - 0.40), 0, 1) \u003E 0 and not exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00276b\u0027})) and not exists(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00276b\u0027}))","interest":"clamp((6 \u002B 30 * (agent(wife).affect.arousal / 100) * (location(wife).privacy / 100) \u002B 25 * min(count(fact(\u0027intimacy-step\u0027, {a: wife, b: other})), 3)) * clamp(1 - (((agent(wife).disposition.boundaryFirmness / 100 \u002B agent(wife).disposition.conscience / 100) / 2) - 0.40) / (0.80 - 0.40), 0, 1), 0, 80)","tags":["ladder","agenda:intimacy"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00276b\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 6)","add(agent(wife).need.intimacy, -3)"],"contract":{"mustInclude":["The act named plainly, in the plainest words: cock, cunt, and where they go","Her body taking him, the rhythm and the noise of it, no fade and no cut","What his mouth does and where; what her hands do and where","The end of it - how it finishes, and what is said after"],"mustNot":["No other character touches either of them, joins in, or takes either part; others may be present and may watch or look away."],"stopCondition":"Stop when the beat is complete.","covertActions":[],"mustIncludeByRung":{"5":["The act named plainly, in the plainest words: cock, cunt, and where they go","Her body taking him, the rhythm and the noise of it, no fade and no cut","What his mouth does and where; what her hands do and where","The end of it - how it finishes, and what is said after"]}},"tempo":"tempo.steady","duration":{"min":15,"max":40},"gap":{"min":0,"max":0},"intensityBand":{"min":5,"max":5},"cooldown":{"minutes":null,"steps":1,"scope":{"tag":"ladder"}},"milestones":[],"closesBasins":null,"relocation":"private","exclusivePair":true}
```
