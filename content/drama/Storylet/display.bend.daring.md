---
kind: Storylet
entryId: display.bend.daring
scope: Global
title: Display: She bends, and holds the view for him
---

## Description
She bends at the waist in front of the other man and stays down a beat longer than the thing she is picking up needs, her dress riding up the backs of her thighs. The register is daring: the bend is for him, and her thrill and self-regard are the reason.

## Source
- generated: DISPLAY-ACTS (operator request 2026-11-21) (exhibitionism focus act bend.daring; EROTIC-ARC PHASE 3 register 'daring')

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.exhibitionism \u003E= 0","strength":"agent(wife).disposition.exhibitionism"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"present(wife) and present(other) and together(wife, other) and present(husband) and (location(wife).privacy \u003E= 20 or dyad(wife, other).concealment \u003E= 20) and count(fact(\u0027displayed\u0027, {a: wife, b: other, deniability: \u0027plain\u0027})) \u003E= 1 and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027bend\u0027})) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027bend.unaware\u0027})) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027bend.daring\u0027}))","interest":"clamp(4 \u002B 24 * (agent(wife).affect.thrill / 100) \u002B 16 * (agent(wife).disposition.selfRegard / 100) \u002B 8 * (agent(wife).disposition.exhibitionism / 100) \u002B 6 * (agent(other).affect.arousal / 100) \u002B 4 * (dyad(wife, other).concealment / 100), 0, 44)","tags":["agenda:attention-seeking","content:display","theme:exhibitionism","theme:public-facade"],"checks":[],"effects":["fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027bend.daring\u0027, deniability: \u0027deniable\u0027, aim: \u0027incidental\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 5)","add(agent(wife).affect.arousal, 1)","add(agent(other).affect.arousal, 4)","add(agent(wife).disposition.selfRegard, 1)","add(dyad(wife, other).attraction, 2)"],"contract":{"mustInclude":["The register is daring: she bends at the waist and holds it \u2014 the thing she is reaching for needs no more than a second, and she takes three, letting the dress ride and the line of her body be looked at. If he says nothing she does not rescue him from it, and if the room moves she is the last to straighten. The innocent reading is still available to her, and she is not the one who needs it."],"mustNot":["physical contact between her and the other man","the husband seeing the display","the display acknowledged out loud between them","public nudity","a stranger watching"],"stopCondition":"Stop when the display has been seen by him and has passed; nothing follows it in this beat.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
