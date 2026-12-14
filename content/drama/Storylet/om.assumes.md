---
kind: Storylet
entryId: om.assumes
scope: Global
title: He does not ask any more
---

## Description
POST-CROSSING (2026-12-09, `POST-CROSSING-PLAN` §3/§5): the confident other man's DIRECT move for a pair that has already crossed. He knows she is willing with him, so he does not gauge her, test her or seduce her from zero — he leads, and her body answers by going with him. His confidence decides HOW direct (assume / ask / hover); this is the assume, gated on his assertiveness, never on a phase. The beat is still an ordinary candidate under the same selector and the same gates; the crossing only changed what he is for.

## Source
- generated: POST-CROSSING-PLAN.md (section 3, what the crossing changes; section 5, additive content)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).affect.arousal >= 0","strength":"agent(other).disposition.assertiveness"},"roles":[{"name":"other","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"present(other) and present(wife) and together(other, wife) and exists(fact('crossed', {a: wife, b: other})) and agent(other).disposition.assertiveness >= 55","interest":"clamp(6 + 10 * (agent(other).disposition.assertiveness / 100) + 8 * (agent(other).affect.arousal / 100) + 6 * (agent(other).sex.sexualConfidence / 100) + 5 * (agent(wife).affect.arousal / 100), 0, 34)","duration":{"min":5,"max":15},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["agenda:pursue","content:om"],"checks":[],"effects":["add(agent(wife).affect.arousal, 6)","add(agent(wife).affect.thrill, 3)","add(agent(other).affect.confidence, 4)"],"contract":{"mustInclude":["The crossed pair's direct move: he leads and she goes with him, no question and no test - a hand taken, a door opened, an order given in the register of a man who already knows she will come. She answers by moving with him."],"mustNot":["a sexual act beyond the lead","the pair leaving the room or a new scene starting","a discovery by the husband"],"stopCondition":"Stop the moment she has gone with him.","covertActions":[]}}
```
