---
kind: Storylet
entryId: act.penetrative.wall.hungry
scope: Global
title: Act register: act.penetrative.wall (hungry)
---

## Description
The hungry register of act.penetrative.wall: the same act at the same rung code 8c, done for the register's reason. The register is hungry: she takes it before the thought finishes â€” her appetite is the reason, and the page shows her moving first.

## Source
- generated: EROTIC-ARC PHASE 3 (2026-12-02) (register variant of act.penetrative.wall; rung code 8c; register hungry)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).affect.arousal >= 10","strength":"agent(other).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(wife).affect.arousal >= min(70 * (0.5 + ((agent(wife).disposition.boundaryFirmness / 100 + agent(wife).disposition.conscience / 100) / 2)), 92) and (count(fact('scene-open', {a: wife, b: other})) <= count(fact('scene-close', {a: wife, b: other})) or not exists(fact('boundary-asserted', {a: wife, b: other, scene: world.scene.number}))) and (exists(fact('cover', {a: wife, b: other})) or location(wife).privacy >= 50 or visible_alone(wife, other))","interest":"clamp(6 + 30 * (agent(other).need.sexual / 100) + 18 * (agent(other).affect.arousal / 100), 0, 100)","tags":["agenda:pursue","agenda:intimacy","content:om","ladder"],"checks":[],"effects":["fact('intimacy-step', {a: wife, b: other, code: '8c', scene: world.scene.number}, channel: 'Private')","fact('act-register', {a: wife, b: other, kind: 'hungry'}, channel: 'Private')","add(agent(wife).affect.arousal, 16)","add(agent(wife).affect.thrill, 8)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 8)","add(agent(other).affect.tension, 1)"],"contract":{"mustInclude":["Standing with her back to a wall and her leg up, him inside her.","She is a willing participant \u2014 this is not done to her, she is in it.","This beat covers this act only: show the act, then stop at its completion. Do not write the climax or the finish here - the encounter continues, and the finish is its own beat.","The register is hungry: she takes it before the thought finishes \u2014 her appetite is the reason, and the page shows her moving first."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat"],"stopCondition":"the act is on the page and finished","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":5,"max":5},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"exclusivePair":true,"exposureTier":"Bare","publicContact":"Covered","betrayalGravity":80,"betrayalWhat":"him inside her","mechanics":{"hands":"his hands under her thigh and at her hip; hers braced on his shoulders","body":"her back to the wall, one leg up over his arm, him standing into her","sound":"the wall, her sharp breath, the room very close","response":"she hooks her heel behind him and pulls him deeper and she takes it before the thought finishes","pacing":"short fast strokes","stopHint":"before he finishes"}}
```
