---
kind: Storylet
entryId: act.hold.performative
scope: Global
title: Act register: act.hold (performative)
---

## Description
The performative register of act.hold: the same act at the same rung code 1e, done for the register's reason. The register is performative: she does it for the room, for being seen — the page shows her awareness of who is watching and her pleasure in it.

## Source
- generated: EROTIC-ARC PHASE 3 (2026-12-02) (register variant of act.hold; rung code 1e; register performative)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal \u003E= 10","strength":"agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(wife).affect.arousal \u003E= min(28 * (0.5 \u002B ((agent(wife).disposition.boundaryFirmness / 100 \u002B agent(wife).disposition.conscience / 100) / 2)), 92) and (count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003C= count(fact(\u0027scene-close\u0027, {a: wife, b: other})) or not exists(fact(\u0027boundary-asserted\u0027, {a: wife, b: other, scene: world.scene.number})))","interest":"clamp(6 \u002B 30 * (agent(wife).disposition.exhibitionism / 100) \u002B 18 * (agent(wife).affect.thrill / 100), 0, 100)","tags":["agenda:pursue","content:om","ladder"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00271e\u0027, scene: world.scene.number}, channel: \u0027Private\u0027)","fact(\u0027act-register\u0027, {a: wife, b: other, kind: \u0027performative\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 9)","add(agent(wife).affect.thrill, 4)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 5)","add(agent(other).affect.tension, 4)"],"contract":{"mustInclude":["His hand on her waist, hip or lower back, and their bodies pressed together with nothing else happening yet.","She is a willing participant \u2014 this is not done to her, she is in it.","The beat ends on this act, not on the next one: one act per beat.","The register is performative: she does it for the room, for being seen \u2014 the page shows her awareness of who is watching and her pleasure in it."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat"],"stopCondition":"the act is on the page and finished","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"betrayalGravity":8,"betrayalWhat":"his hand on her waist","mechanics":{"hands":"his hand at her waist, hers at his elbow, the two of them fitted together where they stand","body":"bodies pressed from hip to chest, still dressed, nothing else happening","sound":"their breathing, and his voice low at her ear","response":"she leans in without deciding to and she does it for the room, for being seen","pacing":"slow, neither of them breaking it","stopHint":"while they are still only standing together"}}
```
