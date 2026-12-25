---
kind: Storylet
entryId: display.bend.unaware
scope: Global
title: Display: She bends, and does not think of the view
---

## Description
She bends at the waist to reach something and her dress pulls up the back of her thighs — a view she gives him without noticing it. The register is unaware: the bend is real work, and her attention is on the thing she is picking up.

## Source
- generated: DISPLAY-ACTS (operator request 2026-11-21) (exhibitionism focus act bend.unaware; EROTIC-ARC PHASE 3 register 'unaware')

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.exhibitionism \u003E= 0","strength":"agent(wife).disposition.exhibitionism"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and (location(wife).privacy \u003E= 20 or dyad(wife, other).concealment \u003E= 20) and count(fact(\u0027displayed\u0027, {a: wife, b: other, deniability: \u0027plain\u0027})) \u003E= 1 and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027bend\u0027})) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027bend.unaware\u0027})) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027bend.daring\u0027})) and (agent(wife).disposition.attentiveness \u003C\u003D 35 or agent(wife).affect.intoxication \u003E\u003D 30)","interest":"clamp(4 \u002B 24 * (1 - agent(wife).disposition.attentiveness / 100) \u002B 14 * (agent(wife).affect.intoxication / 100) \u002B 8 * (agent(wife).disposition.exhibitionism / 100) \u002B 6 * (agent(other).affect.arousal / 100) \u002B 4 * (dyad(wife, other).concealment / 100), 0, 44)","tags":["agenda:attention-seeking","content:display","display:witness","theme:exhibitionism","theme:public-facade"],"checks":[],"effects":["fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027bend.unaware\u0027, deniability: \u0027deniable\u0027, aim: \u0027incidental\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 5)","add(agent(wife).affect.arousal, 1)","add(agent(other).affect.arousal, 4)","add(agent(other).need.sexual, 4)","add(agent(other).drive.pursuit, 2)","add(dyad(wife, other).attraction, 2)","add(agent(wife).affect.arousal, 1)"],"contract":{"mustInclude":["The register is unaware: she bends at the waist for a real reason \u2014 a glass, a dropped lighter, the thing that rolled under the table \u2014 and the dress pulls up the back of her thighs, and she does not think about it, or about who is behind her. Show the work, not the pose: her hand busy, her weight forward, her attention on the object; and show the view arrive on him with no help from her."],"mustNot":["physical contact between her and the other man","the display acknowledged out loud between them","public nudity","a stranger watching"],"stopCondition":"Stop when the other man has seen the display and it has passed; nothing follows it in this beat.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
