---
kind: Storylet
entryId: collect.favourite
scope: Global
title: The Collection: She has a favourite
---

## Description
One of the two is favoured and she acts on it: more time, more warmth, a preference she admits to herself or to him. The other is kept, not chosen — this is not a choice between them.

## Source
- generated: GROUP SCENES / THE COLLECTION (2026-11-23) (the group/collection family's act collect.favourite)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.sexual \u003E= 0","strength":"1 \u002B agent(wife).need.sexual"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":false,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027collection\u0027})) and present(wife) and present(other) and present(other2) and together(wife, other) and exists(fact(\u0027collection-step\u0027, {a: wife, b: other})) and exists(fact(\u0027collection-step\u0027, {a: wife, b: other2})) and not exists(fact(\u0027favourite\u0027, {a: wife}))","interest":"clamp(12 \u002B 20 * (dyad(wife, other).attraction / 100) \u002B 14 * (agent(wife).need.sexual / 100), 0, 44)","tags":["agenda:pursue","content:collection","theme:collection"],"checks":[],"effects":["fact(\u0027favourite\u0027, {a: wife, b: other, c: other2, what: \u0027favourite\u0027}, channel: \u0027Private\u0027)","fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u0027collect-favourite\u0027}, channel: \u0027Private\u0027)","add(dyad(wife, other).attraction, 3)","add(agent(other2).affect.tension, 4)"],"contract":{"mustInclude":["She gives one man more than the other, and she knows it: a longer night, a different register, a thing she does not do with the second. Show the preference as hers, not as a choice \u2014 she is keeping them both.","She tells herself it is not really cheating: whatever they just did, they did not have sex, and she holds on to that. Show the thought forming in her own words - the comparison she makes, the line she says they did not cross - not as a narration of her excuse but as her actually thinking it."],"mustNot":["both other men in an intimate act with her at once","a threesome or any group act","contact between the two other men","the beat staged as her being with both men at the same time","her choosing one and dismissing the other","both men in the room"],"stopCondition":"Stop when the preference has been acted on and the other man is still in her life.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":5},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"betrayalGravity":45,"betrayalWhat":"favouring one lover"}
```
