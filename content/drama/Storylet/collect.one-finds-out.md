---
kind: Storylet
entryId: collect.one-finds-out
scope: Global
title: The Collection: One of them finds out about the other
---

## Description
The leak: one of her lovers learns that the other exists — a message seen, a name said wrong, a friend who talks — and she has to hold it.

## Source
- generated: GROUP SCENES / THE COLLECTION (2026-11-23) (the group/collection family's act collect.one-finds-out)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.manipulativeness \u003E= 0","strength":"1 \u002B agent(wife).disposition.manipulativeness"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":false,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027collection\u0027})) and present(wife) and present(other) and present(other2) and together(wife, other) and (exists(fact(\u0027collection-step\u0027, {a: wife, b: other})) or exists(fact(\u0027collection-step\u0027, {a: wife, b: other2}))) and not exists(fact(\u0027found-out\u0027, {a: other, b: wife})) and not exists(fact(\u0027found-out\u0027, {a: other2, b: wife}))","interest":"clamp(10 \u002B 18 * (agent(wife).affect.tension / 100) \u002B 16 * (agent(other).affect.jealousy / 100), 0, 44)","tags":["agenda:pursue","content:collection","theme:collection"],"checks":[],"effects":["fact(\u0027found-out\u0027, {a: other, b: wife, c: other2, what: \u0027found-out\u0027}, channel: \u0027Public\u0027)","add(agent(other).affect.jealousy, 8)","add(agent(wife).affect.tension, 6)"],"contract":{"mustInclude":["One of the two men learns about the other in her presence: the message he was not meant to see, the name that slipped, the friend who said too much. The other man is not in the room and the beat is the moment of the finding out, not a confrontation between the men.","She tells herself it is not really cheating: whatever they just did, they did not have sex, and she holds on to that. Show the thought forming in her own words - the comparison she makes, the line she says they did not cross - not as a narration of her excuse but as her actually thinking it."],"mustNot":["both other men in an intimate act with her at once","a threesome or any group act","contact between the two other men","the beat staged as her being with both men at the same time","the two men confronting each other","her confessing everything calmly"],"stopCondition":"Stop when one of them knows about the other and she has had to answer for it.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":5},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"betrayalGravity":20,"betrayalWhat":"a lover finding out about the other"}
```
