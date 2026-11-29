---
kind: Storylet
entryId: group.husband-waits
scope: Global
title: Group: Her husband waits outside the room
---

## Description
The Cuckold shape: his numbers make the exclusion the point. The three of them are in the room and he is present but kept out of it — on the other side of the door, told to wait, able to hear — and the act records the exclusion.

## Source
- generated: GROUP SCENES / THE COLLECTION (2026-11-23) (the group/collection family's act group.husband-waits)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.assertiveness \u003E= 0","strength":"1 \u002B agent(wife).disposition.assertiveness"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":true,"order":2},{"name":"husband","eligibility":"true","renders":true,"order":3}],"preconditions":"(exists(fact(\u0027theme-ignited\u0027, {theme: \u0027stag-vixen\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027threesome-exclusion\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027wife-reawakening\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027competition\u0027}))) and present(husband) and present(wife) and present(other) and present(other2) and together(wife, other) and together(wife, other2) and not together(husband, wife) and agent(husband).disposition.humiliation \u003E= agent(husband).disposition.compersion and agent(husband).disposition.humiliation \u003E= 26 and not exists(fact(\u0027group-act\u0027, {a: wife, what: \u0027husband-waits\u0027}))","interest":"clamp(12 \u002B 22 * (agent(wife).disposition.assertiveness / 100) \u002B 16 * (agent(husband).disposition.humiliation / 100), 0, 50)","tags":["agenda:intimacy","content:group"],"checks":[],"effects":["fact(\u0027excluded\u0027, {a: wife, b: husband, how: \u0027watched\u0027}, channel: \u0027Public\u0027)","fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u0027group-wait-a\u0027}, channel: \u0027Private\u0027)","fact(\u0027intimacy-step\u0027, {a: wife, b: other2, code: \u0027group-wait-b\u0027}, channel: \u0027Private\u0027)","fact(\u0027group-act\u0027, {a: wife, b: other, c: other2, what: \u0027husband-waits\u0027}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 12)","add(agent(husband).disposition.humiliation, 1)"],"contract":{"mustInclude":["Her husband is NOT in the room: he is on the other side of the door, present and kept out of it, and the beat must not put him inside or give him a view. The three in the room are her and the two men, and the page must be able to hear him out there."],"mustNot":["a fourth person in the room taking part","the husband given a part","two of the three treated as one body","the husband brought inside the room"],"stopCondition":"Stop when the three in the room have gone on without him and he is still outside it.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":5},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"groupScene":true,"groupParticipants":["wife","other","other2"],"betrayalGravity":92,"betrayalWhat":"her husband kept outside the group act"}
```
