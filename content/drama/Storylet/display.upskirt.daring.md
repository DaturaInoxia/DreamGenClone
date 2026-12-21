---
kind: Storylet
entryId: display.upskirt.daring
scope: Global
title: Display: She gives him the glimpse under her skirt
---

## Description
She shifts and lets her skirt ride up her thigh and stay there, so that the other man can see her panties — black lace, the front pulled taut — and she does not pull the hem back down. The register is daring: the glimpse is a gift she knows she is making, and her thrill and self-regard are the reason.

## Source
- generated: DISPLAY-ACTS (operator request 2026-11-21) (exhibitionism focus act upskirt.daring; EROTIC-ARC PHASE 3 register 'daring')

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.exhibitionism \u003E= 0","strength":"agent(wife).disposition.exhibitionism"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and (location(wife).privacy \u003E= 20 or dyad(wife, other).concealment \u003E= 20) and count(fact(\u0027displayed\u0027, {a: wife, b: other, deniability: \u0027plain\u0027})) \u003E= 1 and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027upskirt\u0027})) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027upskirt.unaware\u0027})) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027upskirt.daring\u0027})) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027upskirt.showpussy\u0027}))","interest":"clamp(4 \u002B 24 * (agent(wife).affect.thrill / 100) \u002B 16 * (agent(wife).disposition.selfRegard / 100) \u002B 8 * (agent(wife).disposition.exhibitionism / 100) \u002B 6 * (agent(other).affect.arousal / 100) \u002B 4 * (dyad(wife, other).concealment / 100), 0, 44)","tags":["agenda:attention-seeking","content:display","display:witness","theme:exhibitionism","theme:public-facade"],"checks":[],"effects":["fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027upskirt.daring\u0027, deniability: \u0027deniable\u0027, aim: \u0027incidental\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 5)","add(agent(wife).affect.arousal, 1)","add(agent(other).affect.arousal, 4)","add(dyad(wife, other).attraction, 2)","add(agent(wife).disposition.selfRegard, 1)"],"contract":{"mustInclude":["The register is daring: she shifts in her seat and lets the skirt ride up until it is bunched at her hip and the black lace of her panties is showing, the front pulled taut across her and damp at the crotch; she does not pull the hem back down. She opens her knees a finger\u0027s width, holds his eyes while he looks, and lets the conversation go on around the thing she has given him \u2014 his words stop and his gaze drops to her lap and stays there. The glimpse was for the man who saw it."],"mustNot":["physical contact between her and the other man","the display acknowledged out loud between them","public nudity","a stranger watching"],"stopCondition":"Stop when the other man has seen the display and it has passed; nothing follows it in this beat.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
