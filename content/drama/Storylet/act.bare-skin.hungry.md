---
kind: Storylet
entryId: act.bare-skin.hungry
scope: Global
title: Act register: act.bare-skin (hungry)
---

## Description
The hungry register of act.bare-skin: the same act at the same rung code 2a, done for the register's reason. The register is hungry: she takes it before the thought finishes â€” her appetite is the reason, and the page shows her moving first.

## Source
- generated: EROTIC-ARC PHASE 3 (2026-12-02) (register variant of act.bare-skin; rung code 2a; register hungry)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).affect.arousal >= 10","strength":"agent(other).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(wife).affect.arousal >= min(40 * (0.5 + ((agent(wife).disposition.boundaryFirmness / 100 + agent(wife).disposition.conscience / 100) / 2)), 92) and (count(fact('scene-open', {a: wife, b: other})) <= count(fact('scene-close', {a: wife, b: other})) or not exists(fact('boundary-asserted', {a: wife, b: other, scene: world.scene.number}))) and (exists(fact('cover', {a: wife, b: other})) or location(wife).privacy >= 50 or visible_alone(wife, other))","interest":"clamp(6 + 30 * (agent(other).need.sexual / 100) + 18 * (agent(other).affect.arousal / 100), 0, 100)","tags":["agenda:pursue","agenda:intimacy","content:om","ladder"],"checks":[],"effects":["fact('intimacy-step', {a: wife, b: other, code: '2a', scene: world.scene.number}, channel: 'Private')","fact('act-register', {a: wife, b: other, kind: 'hungry'}, channel: 'Private')","add(agent(wife).affect.arousal, 10)","add(agent(wife).affect.thrill, 4)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 5)","add(agent(other).affect.tension, 3)"],"contract":{"mustInclude":["Hands on bare skin, and the map he makes of it.","She is a willing participant \u2014 this is not done to her, she is in it.","This beat covers this act only: show the act, then stop at its completion. Do not write the climax or the finish here - the encounter continues, and the finish is its own beat.","The register is hungry: she takes it before the thought finishes \u2014 her appetite is the reason, and the page shows her moving first."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat"],"stopCondition":"the act is on the page and finished","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"exclusivePair":true,"exposureTier":"Bare","publicContact":"Covered","betrayalGravity":15,"betrayalWhat":"his hands on her bare skin","mechanics":{"hands":"his palms flat on her bare waist, then her back, then lower; her hands under his shirt","body":"skin to skin from the waist up, her top pushed up, his shirt open","sound":"the catch in her breath at the first touch of his hands","response":"she arches into his palms and stays there and she takes it before the thought finishes","pacing":"slow mapping, one place then the next","stopHint":"before he takes anything off"}}
```
