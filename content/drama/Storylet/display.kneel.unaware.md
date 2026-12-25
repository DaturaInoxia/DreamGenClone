---
kind: Storylet
entryId: display.kneel.unaware
scope: Global
title: Display: She kneels, not knowing what it gives him
---

## Description
She kneels near the other man because that is where the evening put her, and the neckline falls, the skirt settles, her knees part — a display she never registers giving. The register is unaware: her inattention, not her exhibitionism, is the reason.

## Source
- generated: DISPLAY-ACTS (operator request 2026-11-21) (exhibitionism focus act kneel.unaware; EROTIC-ARC PHASE 3 register 'unaware')

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.exhibitionism \u003E= 0","strength":"agent(wife).disposition.exhibitionism"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and (location(wife).privacy \u003E= 20 or dyad(wife, other).concealment \u003E= 20) and (agent(wife).disposition.exhibitionism \u003E= 40 or agent(wife).affect.thrill \u003E= 45) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027kneel\u0027})) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027kneel.unaware\u0027})) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027kneel.daring\u0027})) and (agent(wife).disposition.attentiveness \u003C\u003D 35 or agent(wife).affect.intoxication \u003E\u003D 30)","interest":"clamp(4 \u002B 24 * (1 - agent(wife).disposition.attentiveness / 100) \u002B 14 * (agent(wife).affect.intoxication / 100) \u002B 8 * (agent(wife).disposition.exhibitionism / 100) \u002B 6 * (agent(other).affect.arousal / 100) \u002B 4 * (dyad(wife, other).concealment / 100), 0, 44)","tags":["agenda:attention-seeking","content:display","display:witness","theme:exhibitionism"],"checks":[],"effects":["fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027kneel.unaware\u0027, deniability: \u0027plain\u0027, aim: \u0027direct\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 5)","add(agent(wife).affect.arousal, 1)","add(agent(other).affect.arousal, 4)","add(agent(other).need.sexual, 4)","add(agent(other).drive.pursuit, 2)","add(dyad(wife, other).attraction, 2)","add(agent(wife).affect.arousal, 1)"],"contract":{"mustInclude":["The register is unaware: she kneels near him because that is where she happens to be, and her attention is somewhere else entirely \u2014 the conversation, her glass, the song \u2014 while the angle of her body gives the other man more than she knows. The page shows the display from his side and never lets her check it: she does not arrange herself, does not look to see whether he looked, and would be surprised to be told."],"mustNot":["physical contact between her and the other man","the display acknowledged out loud between them","public nudity","a stranger watching"],"stopCondition":"Stop when the other man has seen the display and it has passed; nothing follows it in this beat.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
