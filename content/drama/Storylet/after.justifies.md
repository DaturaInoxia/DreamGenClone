---
kind: Storylet
entryId: after.justifies
scope: Global
title: Aftermath: She justifies it to herself
---

## Description
The wife's side of the aftermath: her guilt is at least 40, and the reason she had comes back to her â€” the page shows it again, in her own voice, told to nobody. EROTIC-ARC PHASE 3 (2026-12-02) adds the plan's own downstream read: when the pivotal act was done in the HESITANT register (she did it and hated herself a little), the reason is already close to the surface, so the beat also opens at guilt 25. Wife-only: no husband, no other man in the beat, because this is her interior and not a scene between the three of them. It eases her guilt slightly and writes the one aftermath record that names no husband.

## Source
- generated: EROTIC-ARC PHASE 2 (2026-12-02) (the aftermath family's justifies beat)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.guilt \u003E= 0","strength":"1 \u002B agent(wife).affect.guilt"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0}],"preconditions":"exists(fact(\u0027intimacy-step\u0027, {a: wife})) and present(wife) and (agent(wife).affect.guilt \u003E= 40 or (exists(fact(\u0027act-register\u0027, {a: wife, kind: \u0027hesitant\u0027})) and agent(wife).affect.guilt \u003E= 25)) and not exists(fact(\u0027aftermath\u0027, {a: wife, kind: \u0027justified\u0027}))","interest":"clamp(8 \u002B 24 * (agent(wife).affect.guilt / 100) \u002B 8 * ((100 - agent(wife).disposition.conscience) / 100), 0, 40)","tags":["aftermath","agenda:couple-time"],"checks":[],"effects":["fact(\u0027aftermath\u0027, {a: wife, kind: \u0027justified\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.guilt, -2)"],"contract":{"mustInclude":["She justifies it to herself, and the page shows the reason again: why she did it, in her own voice, as her thought and not as a speech \u2014 not an excuse and not a denial that she wanted it."],"mustNot":["an excuse spoken to the husband","a confession","the other man in this beat","a denial that she wanted it","any new sexual act"],"stopCondition":"Stop once her reason has been shown and she has not had to defend it to anyone.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
