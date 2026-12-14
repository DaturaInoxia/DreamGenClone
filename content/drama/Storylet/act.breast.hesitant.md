---
kind: Storylet
entryId: act.breast.hesitant
scope: Global
title: Act register: act.breast (hesitant)
---

## Description
The hesitant register of act.breast: the same act at the same rung code 2d, done for the register's reason. The register is hesitant: she does it and hates it a little â€” the page shows the moment she almost stops, and then she goes on.

## Source
- generated: EROTIC-ARC PHASE 3 (2026-12-02) (register variant of act.breast; rung code 2d; register hesitant)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal \u003E= 10","strength":"agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(wife).affect.arousal \u003E= min(44 * (0.5 \u002B ((agent(wife).disposition.boundaryFirmness / 100 \u002B agent(wife).disposition.conscience / 100) / 2)), 92) and (count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003C= count(fact(\u0027scene-close\u0027, {a: wife, b: other})) or not exists(fact(\u0027boundary-asserted\u0027, {a: wife, b: other, scene: world.scene.number})))","interest":"clamp(6 \u002B 30 * (agent(wife).disposition.conscience / 100) \u002B 18 * (agent(wife).affect.guilt / 100), 0, 100)","tags":["agenda:pursue","content:om","ladder"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00272d\u0027, scene: world.scene.number}, channel: \u0027Private\u0027)","fact(\u0027act-register\u0027, {a: wife, b: other, kind: \u0027hesitant\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 11)","add(agent(wife).affect.thrill, 5)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 6)","add(agent(other).affect.tension, 3)"],"contract":{"mustInclude":["Her breast bared and taken \u00C3\u00A2\u00E2\u201A\u00AC\u00E2\u20AC\u009D his mouth, his hand, and what it makes her do.","She is a willing participant \u2014 this is not done to her, she is in it.","This beat covers this act only: show the act, then stop at its completion. Do not write the climax or the finish here - the encounter continues, and the finish is its own beat.","The register is hesitant: she does it and hates it a little \u2014 the page shows the moment she almost stops, and then she goes on."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat"],"stopCondition":"the act is on the page and finished","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"exclusivePair":true,"betrayalGravity":18,"betrayalWhat":"his mouth on her breast","mechanics":{"hands":"his hands and mouth on her breasts, her fingers in his hair","body":"her back arched, her top gone, his mouth working at her","sound":"her breathing going to pieces, a sound she tries to keep in","response":"her hips shifting against nothing, her hands holding him there and she hates herself a little for it, and does not stop","pacing":"one breast then the other, slow","stopHint":"before he goes lower"}}
```
