---
kind: Storylet
entryId: group.after
scope: Global
title: Group: The after
---

## Description
The beat after the group act: the three of them in the room afterwards, the choices that follow (who stays, who is sent away, what she says to each of them), and the state the night is left in.

## Source
- generated: GROUP SCENES / THE COLLECTION (2026-11-23) (the group/collection family's act group.after)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.attention \u003E= 0","strength":"1 \u002B agent(wife).need.attention"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":true,"order":2},{"name":"husband","eligibility":"true","renders":false,"order":3}],"preconditions":"(exists(fact(\u0027theme-ignited\u0027, {theme: \u0027stag-vixen\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027threesome-exclusion\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027wife-reawakening\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027competition\u0027}))) and present(wife) and present(other) and present(other2) and together(wife, other) and together(wife, other2) and not together(husband, wife) and exists(fact(\u0027group-act\u0027, {a: wife})) and not exists(fact(\u0027group-act\u0027, {a: wife, what: \u0027after\u0027}))","interest":"clamp(8 \u002B 18 * (agent(wife).need.attention / 100) \u002B 12 * (agent(wife).affect.confidence / 100), 0, 40)","tags":["agenda:intimacy","content:group"],"checks":[],"effects":["fact(\u0027group-act\u0027, {a: wife, b: other, c: other2, what: \u0027after\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.confidence, 2)","add(agent(other).affect.tension, 2)","add(agent(other2).affect.tension, 2)"],"contract":{"mustInclude":["The act is over and the room has to settle: the three of them in the aftermath, what each of them does next, and what she decides for them. No new intimacy is begun here \u2014 this is the accounting."],"mustNot":["a fourth person in the room taking part","the husband stepping into the room","two of the three treated as one body","one man\u0027s act with her given to the other man","a new act beginning","the beat skipping straight to the next room"],"stopCondition":"Stop when the three of them have answered what just happened and she has decided who stays.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":5},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"groupScene":true,"groupParticipants":["wife","other","other2"],"betrayalGravity":90,"betrayalWhat":"the after of a group act"}
```
