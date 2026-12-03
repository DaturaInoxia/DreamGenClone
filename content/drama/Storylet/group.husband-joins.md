---
kind: Storylet
entryId: group.husband-joins
scope: Global
title: Group: Her husband joins them
---

## Description
The Stag shape: his numbers make him a participant, and he joins her and the other man as the second man of the group. He is not a witness here — he is one of the two.

## Source
- generated: GROUP SCENES / THE COLLECTION (2026-11-23) (the group/collection family's act group.husband-joins)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.compersion \u003E= 0","strength":"1 \u002B agent(husband).disposition.compersion"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"(exists(fact(\u0027theme-ignited\u0027, {theme: \u0027stag-vixen\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027threesome-exclusion\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027wife-reawakening\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027competition\u0027}))) and present(husband) and present(other) and present(wife) and together(wife, husband) and together(wife, other) and agent(husband).disposition.compersion \u003E= agent(husband).disposition.humiliation and agent(husband).disposition.compersion \u003E= 55 and agent(husband).disposition.encouragement \u003E= 35 and exists(fact(\u0027accepted\u0027, {a: husband, b: wife})) and exists(fact(\u0027offer-answered\u0027, {a: other, b: wife, answer: \u0027accepted\u0027})) and not exists(fact(\u0027group-act\u0027, {a: wife, what: \u0027husband-joins\u0027}))","interest":"clamp(12 \u002B 20 * (agent(husband).disposition.compersion / 100) \u002B 14 * (agent(wife).need.sexual / 100) \u002B 8 * (agent(other).affect.arousal / 100), 0, 52)","tags":["agenda:intimacy","content:group"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u0027group-join-other\u0027}, channel: \u0027Private\u0027)","fact(\u0027intimacy-step\u0027, {a: wife, b: husband, code: \u0027group-join-husband\u0027}, channel: \u0027Private\u0027)","fact(\u0027group-act\u0027, {a: wife, b: other, c: husband, what: \u0027husband-joins\u0027}, channel: \u0027Private\u0027)","add(agent(husband).affect.arousal, 4)","add(dyad(husband, other).trust, 2)"],"contract":{"mustInclude":["Her husband is IN this, not watching it: he takes his own part with her beside the other man, and the two men do not touch each other. Show him choosing it and her receiving him, and keep his part distinct from the other man\u0027s."],"mustNot":["a fourth person in the room taking part","the husband watching from outside the room","two of the three treated as one body","the two men touching each other"],"stopCondition":"Stop when he has taken his own part with her and all three are still in the room.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":5},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"groupScene":true,"groupParticipants":["wife","other","husband"],"betrayalGravity":95,"betrayalWhat":"her husband joining the group act"}
```
