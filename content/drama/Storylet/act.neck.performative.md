---
kind: Storylet
entryId: act.neck.performative
scope: Global
title: Act register: act.neck (performative)
---

## Description
The performative register of act.neck: the same act at the same rung code 1d, done for the register's reason. The register is performative: she does it for the room, for being seen â€” the page shows her awareness of who is watching and her pleasure in it.

## Source
- generated: EROTIC-ARC PHASE 3 (2026-12-02) (register variant of act.neck; rung code 1d; register performative)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).affect.arousal >= 10","strength":"agent(other).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(wife).affect.arousal >= min(24 * (0.5 + ((agent(wife).disposition.boundaryFirmness / 100 + agent(wife).disposition.conscience / 100) / 2)), 92) and (count(fact('scene-open', {a: wife, b: other})) <= count(fact('scene-close', {a: wife, b: other})) or not exists(fact('boundary-asserted', {a: wife, b: other, scene: world.scene.number})))","interest":"clamp(6 + 30 * (agent(other).disposition.exhibitionism / 100) + 18 * (agent(other).affect.thrill / 100), 0, 100)","tags":["agenda:pursue","agenda:intimacy","content:om","ladder"],"checks":[],"effects":["fact('intimacy-step', {a: wife, b: other, code: '1d', scene: world.scene.number}, channel: 'Private')","fact('act-register', {a: wife, b: other, kind: 'performative'}, channel: 'Private')","add(agent(wife).affect.arousal, 8)","add(agent(wife).affect.thrill, 4)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 4)","add(agent(other).affect.tension, 4)"],"contract":{"mustInclude":["His mouth on her throat \u00c3\u00a2\u00e2\u201a\u00ac\u00e2\u20ac\u009d jaw, neck, below the ear, and what it does to her.","She is a willing participant \u2014 this is not done to her, she is in it.","This beat covers this act only: show the act, then stop at its completion. Do not write the climax or the finish here - the encounter continues, and the finish is its own beat.","The register is performative: she does it for the room, for being seen \u2014 the page shows her awareness of who is watching and her pleasure in it."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat"],"stopCondition":"the act is on the page and finished","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"exposureTier":"None","publicContact":"Covered","betrayalGravity":12,"betrayalWhat":"his mouth on her throat","mechanics":{"hands":"his hand in her hair, tilting her head away; her fingers at his shoulder","body":"her neck open to him, her weight against the wall or his chest","sound":"her breath catching each time his mouth moves","response":"she shivers and does not pull away, her hips shifting and she does it for the room, for being seen","pacing":"slow, one spot then the next","stopHint":"before he goes lower"}}
```
