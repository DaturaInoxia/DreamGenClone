---
kind: Storylet
entryId: display.knows-she-does-not
scope: Global
title: Display: A performance for an audience she does not know
---

## Description
She displays as though she were unseen, or to the other man alone, while the husband watches from inside the room and knows what she is; she does not know that he knows, so the display is given to an audience of one she does not know is there.

## Source
- generated: DISPLAY-ACTS (operator request 2026-11-21) (exhibitionism focus act knows-she-does-not)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.exhibitionism \u003E= 0","strength":"agent(wife).disposition.exhibitionism"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"present(wife) and present(other) and together(wife, other) and present(husband) and (location(wife).privacy \u003E= 20 or dyad(wife, other).concealment \u003E= 20) and count(fact(\u0027displayed\u0027, {a: wife, b: other, deniability: \u0027plain\u0027})) \u003E= 1 and exists(fact(\u0027knows-she-does-not\u0027, {a: husband, b: wife})) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027knows-she-does-not\u0027}))","interest":"clamp(6 \u002B 14 * (agent(wife).disposition.exhibitionism / 100) \u002B 10 * (agent(other).affect.arousal / 100) \u002B 8 * (agent(other).need.attention / 100) \u002B 6 * (dyad(wife, other).concealment / 100), 0, 44)","tags":["agenda:attention-seeking","content:display","display:knowledge-knows-she-does-not","display:witness","theme:exhibitionism"],"checks":[],"effects":["fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027knows-she-does-not\u0027, deniability: \u0027deniable\u0027, aim: \u0027direct\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 5)","add(agent(wife).affect.arousal, 1)","add(agent(other).affect.arousal, 4)","add(agent(other).need.sexual, 4)","add(agent(other).drive.pursuit, 2)","add(dyad(wife, other).attraction, 2)"],"contract":{"mustInclude":["She performs the display for the room and for the other man; the display is aimed at him and is never announced. She never learns who else is watching in this beat."],"mustNot":["physical contact between her and the other man","the husband giving any sign that he saw","the wife catching him watching","any line that tells her he is watching or that he knows","her behaving as though she knows she has an audience","the display acknowledged out loud between them","public nudity","a stranger watching"],"stopCondition":"Stop when the other man has seen the display and it has passed; nothing follows it in this beat.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
