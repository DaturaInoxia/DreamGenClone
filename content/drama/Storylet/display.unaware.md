---
kind: Storylet
entryId: display.unaware
scope: Global
title: Display: He does not see it
---

## Description
She displays for the other man while the husband is present but absorbed elsewhere: his attention is on the room, the phone or the conversation, and the display is concealed from him by the moment itself.

## Source
- generated: DISPLAY-ACTS (operator request 2026-11-21) (exhibitionism focus act unaware)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.exhibitionism >= 0","strength":"agent(wife).disposition.exhibitionism"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"present(wife) and present(other) and together(wife, other) and present(husband) and (location(wife).privacy >= 20 or dyad(wife, other).concealment >= 20) and count(fact('displayed', {a: wife, b: other, deniability: 'plain'})) >= 1 and not exists(fact('displayed', {a: wife, b: other, what: 'unaware'}))","interest":"clamp(6 + 14 * (agent(wife).disposition.exhibitionism / 100) + 10 * (agent(other).affect.arousal / 100) + 8 * (agent(other).need.attention / 100) + 6 * (dyad(wife, other).concealment / 100), 0, 44)","tags":["agenda:attention-seeking","content:display","display:knowledge-unaware","display:witness","theme:exhibitionism"],"checks":[],"effects":["fact('displayed', {a: wife, b: other, what: 'unaware', deniability: 'deniable', aim: 'incidental'}, channel: 'Private')","add(agent(wife).affect.thrill, 5)","add(agent(wife).affect.arousal, 1)","add(agent(other).affect.arousal, 4)","add(agent(other).need.sexual, 4)","add(agent(other).drive.pursuit, 2)","add(dyad(wife, other).attraction, 2)"],"contract":{"mustInclude":["She shows the other man something she would not show in front of her husband; the display is for him and is never announced."],"mustNot":["physical contact between her and the other man","the husband seeing the display","the display acknowledged out loud between them","public nudity","a stranger watching"],"stopCondition":"Stop when the other man has seen the display and it has passed; nothing follows it in this beat.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
