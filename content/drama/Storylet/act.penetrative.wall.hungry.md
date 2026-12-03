---
kind: Storylet
entryId: act.penetrative.wall.hungry
scope: Global
title: Act register: act.penetrative.wall (hungry)
---

## Description
The hungry register of act.penetrative.wall: the same act at the same rung code 8c, done for the register's reason. The register is hungry: she takes it before the thought finishes — her appetite is the reason, and the page shows her moving first.

## Source
- generated: EROTIC-ARC PHASE 3 (2026-12-02) (register variant of act.penetrative.wall; rung code 8c; register hungry)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal \u003E= 10","strength":"agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(wife).affect.arousal \u003E= min(70 * (0.5 \u002B ((agent(wife).disposition.boundaryFirmness / 100 \u002B agent(wife).disposition.conscience / 100) / 2)), 92) and (count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003C= count(fact(\u0027scene-close\u0027, {a: wife, b: other})) or not exists(fact(\u0027boundary-asserted\u0027, {a: wife, b: other, scene: world.scene.number}))) and (exists(fact(\u0027cover\u0027, {a: wife, b: other})) or exists(fact(\u0027slipped-away\u0027, {a: wife})) or location(wife).privacy \u003E= 50)","interest":"clamp(6 \u002B 30 * (agent(wife).need.sexual / 100) \u002B 18 * (agent(wife).affect.arousal / 100), 0, 100)","tags":["agenda:pursue","content:om","ladder"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00278c\u0027, scene: world.scene.number}, channel: \u0027Private\u0027)","fact(\u0027act-register\u0027, {a: wife, b: other, kind: \u0027hungry\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 16)","add(agent(wife).affect.thrill, 8)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 8)","add(agent(other).affect.tension, 1)"],"contract":{"mustInclude":["Standing with her back to a wall and her leg up, him inside her.","She is a willing participant \u2014 this is not done to her, she is in it.","The beat ends on this act, not on the next one: one act per beat.","The register is hungry: she takes it before the thought finishes \u2014 her appetite is the reason, and the page shows her moving first."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat"],"stopCondition":"the act is on the page and finished","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":5,"max":5},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"relocation":"private-if-needed","exclusivePair":true,"betrayalGravity":80,"betrayalWhat":"him inside her","mechanics":{"hands":"his hands under her thigh and at her hip; hers braced on his shoulders","body":"her back to the wall, one leg up over his arm, him standing into her","sound":"the wall, her sharp breath, the room very close","response":"she hooks her heel behind him and pulls him deeper and she takes it before the thought finishes","pacing":"short fast strokes","stopHint":"before he finishes"}}
```
