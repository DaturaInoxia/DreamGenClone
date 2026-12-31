---
kind: Storylet
entryId: display.flash.ass
scope: Global
title: Display: She shows him her ass
---

## Description
She turns and lifts her dress or bends so the other man sees her bare ass: a deliberate display aimed at him.

**Audience (operator, 2026-12-25):** the bare flash is allowed in front of the party; the explicit-nudity audience gate (`display_safe_audience`) is removed from the precondition.

## Source
- generated: DISPLAY-ACTS (operator request 2026-11-21) (exhibitionism focus act flash.ass)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.exhibitionism \u003E= 0","strength":"agent(wife).disposition.exhibitionism"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and (location(wife).privacy \u003E= 20 or dyad(wife, other).concealment \u003E= 20) and (exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027kneel.daring\u0027})) or exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027bend.daring\u0027})) or exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027upskirt.daring\u0027}))) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027flash.ass\u0027}))","interest":"clamp(6 \u002B 14 * (agent(wife).disposition.exhibitionism / 100) \u002B 10 * (agent(other).affect.arousal / 100) \u002B 8 * (agent(other).need.attention / 100) \u002B 6 * (dyad(wife, other).concealment / 100), 0, 44)","tags":["agenda:attention-seeking","content:display","display:explicit-nudity","display:witness","theme:exhibitionism","theme:public-facade"],"checks":[],"effects":["fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027flash.ass\u0027, deniability: \u0027deniable\u0027, aim: \u0027direct\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 5)","add(agent(wife).affect.arousal, 1)","add(agent(other).affect.arousal, 4)","add(agent(other).need.sexual, 4)","add(agent(other).drive.pursuit, 2)","add(dyad(wife, other).attraction, 2)"],"contract":{"mustInclude":["She turns and lifts her dress, or bends and lets it ride, so the other man sees her bare ass; it is aimed at him."],"mustNot":["physical contact between her and the other man","the display acknowledged out loud between them","public nudity","a stranger watching"],"stopCondition":"Stop when the other man has seen the display and it has passed; nothing follows it in this beat.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
