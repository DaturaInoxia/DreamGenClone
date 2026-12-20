---
kind: Storylet
entryId: act.hand-brush.performative
scope: Global
title: Act register: act.hand-brush (performative)
---

## Description
The performative register of act.hand-brush: the same act at the same rung code 1b, done for the register's reason. The register is performative: she does it for the room, for being seen â€” the page shows her awareness of who is watching and her pleasure in it.

## Source
- generated: EROTIC-ARC PHASE 3 (2026-12-02) (register variant of act.hand-brush; rung code 1b; register performative)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal >= 10","strength":"agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(wife).affect.arousal >= min(22 * (0.5 + ((agent(wife).disposition.boundaryFirmness / 100 + agent(wife).disposition.conscience / 100) / 2)), 92) and (count(fact('scene-open', {a: wife, b: other})) <= count(fact('scene-close', {a: wife, b: other})) or not exists(fact('boundary-asserted', {a: wife, b: other, scene: world.scene.number})))","interest":"clamp(6 + 30 * (agent(wife).disposition.exhibitionism / 100) + 18 * (agent(wife).affect.thrill / 100), 0, 100)","tags":["agenda:opportunity","agenda:attention-seeking","content:flirt"],"checks":[],"effects":["add(agent(wife).affect.arousal, 7)","add(agent(wife).affect.thrill, 3)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 4)","add(agent(other).affect.tension, 4)"],"contract":{"mustInclude":["The deliberate hand brush: her fingertips along his forearm, her palm across his shoulder as she passes, and it is not an accident.","This is a pre-encounter flirt: the moment is on the page and lands; no one is having sex and the encounter is not open.","The register is performative: she does it for the room, for being seen — the page shows her awareness of who is watching and her pleasure in it."],"mustNot":["a fade to black or a cut away before the flirt is on the page","sexual contact beyond the named touch"],"stopCondition":"the flirt is on the page and answered, or the moment passes","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"betrayalGravity":5,"betrayalWhat":"her hand on his arm","mechanics":{"hands":"her fingertips along his forearm, a palm across his shoulder as she passes, and no apology","body":"she stays in motion, half turned away, close enough that the touch is not an accident","sound":"the room noise; neither of them says anything","response":"he looks at where she touched him, then at her and she does it for the room, for being seen","pacing":"one pass, once","stopHint":"when she has moved past him and the brush is over"}}
```
