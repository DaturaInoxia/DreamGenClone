---
kind: Storylet
entryId: act.hold.performative
scope: Global
title: Act register: act.hold (performative)
---

## Description
The performative register of act.hold: the same act at the same rung code 1e, done for the register's reason. The register is performative: she does it for the room, for being seen â€” the page shows her awareness of who is watching and her pleasure in it.

## Source
- generated: EROTIC-ARC PHASE 3 (2026-12-02) (register variant of act.hold; rung code 1e; register performative)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).affect.arousal >= 10","strength":"agent(other).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(wife).affect.arousal >= min(28 * (0.5 + ((agent(wife).disposition.boundaryFirmness / 100 + agent(wife).disposition.conscience / 100) / 2)), 92) and (count(fact('scene-open', {a: wife, b: other})) <= count(fact('scene-close', {a: wife, b: other})) or not exists(fact('boundary-asserted', {a: wife, b: other, scene: world.scene.number})))","interest":"clamp(6 + 30 * (agent(other).disposition.exhibitionism / 100) + 18 * (agent(other).affect.thrill / 100), 0, 100)","tags":["agenda:pursue","agenda:intimacy","content:om","ladder"],"checks":[],"effects":["fact('intimacy-step', {a: wife, b: other, code: '1e', scene: world.scene.number}, channel: 'Private')","fact('act-register', {a: wife, b: other, kind: 'performative'}, channel: 'Private')","add(agent(wife).affect.arousal, 9)","add(agent(wife).affect.thrill, 4)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 5)","add(agent(other).affect.tension, 4)"],"contract":{"mustInclude":["His hand on her waist, hip or lower back, and their bodies pressed together with nothing else happening yet.","She is a willing participant \u2014 this is not done to her, she is in it.","This beat covers this act only: show the act, then stop at its completion. Do not write the climax or the finish here - the encounter continues, and the finish is its own beat.","The register is performative: she does it for the room, for being seen \u2014 the page shows her awareness of who is watching and her pleasure in it."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat"],"stopCondition":"the act is on the page and finished","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"exposureTier":"None","publicContact":"Covered","betrayalGravity":8,"betrayalWhat":"his hand on her waist","mechanics":{"hands":"his hand at her waist, hers at his elbow, the two of them fitted together where they stand","body":"bodies pressed from hip to chest, still dressed, nothing else happening","sound":"their breathing, and his voice low at her ear","response":"she leans in without deciding to and she does it for the room, for being seen","pacing":"slow, neither of them breaking it","stopHint":"while they are still only standing together"}}
```
