---
kind: Storylet
entryId: act.hand-brush.other
scope: Global
title: act.hand-brush.other
---

## Description
D-468: The deliberate hand brush: his fingertips along her forearm, his palm across her shoulder as he passes, and it is not an accident.

## Source
- D-468: the full D-443 ladder rewrite; other-man-initiated counterpart of act.hand-brush.

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).affect.arousal >= 10","strength":"agent(other).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(other).affect.arousal >= min(22 * (0.5 + ((agent(other).disposition.boundaryFirmness / 100 + agent(other).disposition.conscience / 100) / 2)), 92) and (count(fact('scene-open', {a: wife, b: other})) <= count(fact('scene-close', {a: wife, b: other})) or not exists(fact('boundary-asserted', {a: wife, b: other, scene: world.scene.number}))) and agent(other).drive.pursuit >= 10","interest":"clamp(20 + 40 * (agent(other).drive.pursuit / 100) + 16 * (agent(other).disposition.assertiveness / 100) + 12 * (location(wife).privacy / 100) + 10 * (agent(other).sex.libido / 100) + 8, 0, 100)","tags":["agenda:opportunity","agenda:attention-seeking","content:flirt"],"checks":[],"effects":["add(agent(wife).affect.arousal, 7)","add(agent(wife).affect.thrill, 3)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 4)","add(agent(other).affect.tension, 4)"],"contract":{"mustInclude":["The deliberate hand brush: his fingertips along her forearm, his palm across her shoulder as he passes, and it is not an accident.","This is a pre-encounter flirt: the moment is on the page and lands; no one is having sex and the encounter is not open."],"mustNot":["a fade to black or a cut away before the flirt is on the page","sexual contact beyond the named touch"],"stopCondition":"the flirt is on the page and answered, or the moment passes","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"betrayalGravity":5,"betrayalWhat":"his hand on her arm","mechanics":{"hands":"his fingertips along her forearm, a palm across her shoulder as he passes, and no apology","body":"he stays in motion, half turned away, close enough that the touch is not an accident","sound":"the room noise; neither of them says anything","response":"she looks at where he touched her, then at him","pacing":"one pass, once","stopHint":"when he has moved past her and the brush is over"}}
```
