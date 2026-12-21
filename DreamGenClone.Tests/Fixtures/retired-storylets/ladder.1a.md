---
kind: Storylet
entryId: ladder.1a
scope: Global
title: Clothed Contact: Pre-touch tension
---

## Description
Escalation beat 1a (Clothed Contact / Pre-touch tension).

## Source
- legacy: ClimaxBeatEntries#1a (Pre-touch tension)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"agent(other).disposition.receptivity \u003E= 0","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and not exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00271a\u0027})) and not exists(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00271a\u0027}))","interest":"clamp(2 \u002B 30 * (agent(wife).affect.arousal / 100) * (location(wife).privacy / 100) \u002B 25 * (dyad(wife, other).attraction / 100) * (dyad(wife, other).attraction / 100) \u002B 24 * clamp(count(fact(\u0027scene-open\u0027, {})) - count(fact(\u0027scene-close\u0027, {})), 0, 1) \u002B 25 * min(count(fact(\u0027intimacy-step\u0027, {a: wife, b: other})), 3), 0, 80)","tags":["ladder","agenda:intimacy"],"exposureTier":"none","publicContact":"open","checks":[],"effects":["move_to(\u0027other\u0027, \u0027wife\u0027)","fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00271a\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 2)","add(agent(wife).need.intimacy, -1)"],"contract":{"mustInclude":["Eye contact that lingers past comfort","Noticing each other\u0027s breathing, proximity, warmth","Bodies close without touching \u2014 the charged air between them"],"mustNot":["No other character touches either of them, joins in, or takes either part; others may be present and may watch or look away.","This beat does not end it: do not write him finishing, do not write her coming, and do not write a climax or its aftermath. This rung is a step toward the end, not the end; hold them back from it."],"stopCondition":"Stop when the beat is complete.","covertActions":[],"mustIncludeByRung":{"1":["Eye contact that lingers past comfort","Noticing each other\u0027s breathing, proximity, warmth","Bodies close without touching \u2014 the charged air between them"],"2":["Eye contact that lingers past comfort","Noticing each other\u0027s breathing, proximity, warmth","Bodies close without touching \u2014 the charged air between them"],"3":["Hands on bare skin, and the map he makes of it","Breath going shallow against a throat; the sound of it close to her ear","The weight of him pressing her back against something solid","Buttons, straps and hooks giving way under his fingers; cloth pushed aside"]}},"tempo":"tempo.steady","duration":{"min":15,"max":40},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null,"exclusivePair":true}
```
