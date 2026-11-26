---
kind: Storylet
entryId: collect.sees-one-then-the-other
scope: Global
title: The Collection: She sees one, then arranges the other
---

## Description
One lover is in the room and the other is in her night: the beat stages the first and arranges the second — a message, a time, a door — so the page carries both men while only one of them is with her.

## Source
- generated: GROUP SCENES / THE COLLECTION (2026-11-23) (the group/collection family's act collect.sees-one-then-the-other)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.sexual \u003E= 0","strength":"1 \u002B agent(wife).need.sexual"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":false,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027collection\u0027})) and present(wife) and present(other) and present(other2) and together(wife, other) and not together(other2, wife) and not exists(fact(\u0027collection-step\u0027, {a: wife, what: \u0027one-then-the-other\u0027}))","interest":"clamp(14 \u002B 22 * (agent(wife).need.sexual / 100) \u002B 12 * (agent(wife).disposition.manipulativeness / 100), 0, 46)","tags":["agenda:pursue","content:collection","theme:collection"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u0027collect-one\u0027}, channel: \u0027Private\u0027)","fact(\u0027collection-step\u0027, {a: wife, b: other, c: other2, what: \u0027one-then-the-other\u0027}, channel: \u0027Private\u0027)","add(dyad(wife, other).attraction, 2)","add(agent(wife).need.attention, 2)"],"contract":{"mustInclude":["She is with ONE man and arranging the other: show the one in the room and, on the page, the message or the time or the door that brings the second man later. The two men are never in the room together and the beat does not put her with both.","She tells herself it is not really cheating: whatever they just did, they did not have sex, and she holds on to that. Show the thought forming in her own words - the comparison she makes, the line she says they did not cross - not as a narration of her excuse but as her actually thinking it."],"mustNot":["both other men in an intimate act with her at once","a threesome or any group act","contact between the two other men","the beat staged as her being with both men at the same time","both men in the room","her telling the man in the room about the other"],"stopCondition":"Stop when the one man has been with her and the other is expected.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":5},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"betrayalGravity":40,"betrayalWhat":"juggling two lovers"}
```
