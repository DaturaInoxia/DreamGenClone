---
kind: Storylet
entryId: facade.facade-display
scope: Global
title: A display under cover, her husband nearby
---

## Description
The husband is in the room and not looking, and she shows the other man something he should not be shown: an angle, a lift, a held pose - a display that depends on the husband not turning round.

## Source
- generated: THEME-FOCUS-ACTS (2026-11-22) (theme focus act public-facade-exhibition/facade-display)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.thrill \u003E= 0","strength":"1 \u002B agent(wife).affect.thrill"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"present(wife) and present(other) and present(husband) and together(wife, other) and together(wife, husband) and (dyad(wife, other).concealment \u003E= 20 or location(wife).privacy \u003E= 30) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027facade.under-cover\u0027})) and not hidden(husband)","interest":"clamp(8 \u002B 14 * (agent(wife).affect.thrill / 100) \u002B 10 * (agent(wife).need.attention / 100) \u002B 8 * (agent(wife).need.validation / 100), 0, 40)","tags":["agenda:attention-seeking","content:display","theme:public-facade"],"checks":[],"effects":["fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027facade.under-cover\u0027, deniability: \u0027deniable\u0027, aim: \u0027incidental\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 3)","add(agent(other).affect.arousal, 2)","add(agent(other).need.sexual, 2)","add(agent(other).drive.pursuit, 1)"],"contract":{"mustInclude":["Her husband is in the room and not looking at her, and she shows the other man something he should not be shown: an angle, a lift, a held pose. The display is aimed at the man who can see it and depends on the man who cannot turning round."],"mustNot":["physical contact between her and the other man","the husband seeing the display","the display acknowledged out loud","undressing fully","any sexual act"],"stopCondition":"Stop when the display has been seen by the other man and the husband has not turned round.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
