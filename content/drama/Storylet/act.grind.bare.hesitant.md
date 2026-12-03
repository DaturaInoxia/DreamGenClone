---
kind: Storylet
entryId: act.grind.bare.hesitant
scope: Global
title: Act register: act.grind.bare (hesitant)
---

## Description
The hesitant register of act.grind.bare: the same act at the same rung code 2e, done for the register's reason. The register is hesitant: she does it and hates it a little — the page shows the moment she almost stops, and then she goes on.

## Source
- generated: EROTIC-ARC PHASE 3 (2026-12-02) (register variant of act.grind.bare; rung code 2e; register hesitant)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal \u003E= 10","strength":"agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(wife).affect.arousal \u003E= min(48 * (0.5 \u002B ((agent(wife).disposition.boundaryFirmness / 100 \u002B agent(wife).disposition.conscience / 100) / 2)), 92) and (count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003C= count(fact(\u0027scene-close\u0027, {a: wife, b: other})) or not exists(fact(\u0027boundary-asserted\u0027, {a: wife, b: other, scene: world.scene.number})))","interest":"clamp(6 \u002B 30 * (agent(wife).disposition.conscience / 100) \u002B 18 * (agent(wife).affect.guilt / 100), 0, 100)","tags":["agenda:pursue","content:om","ladder"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00272e\u0027, scene: world.scene.number}, channel: \u0027Private\u0027)","fact(\u0027act-register\u0027, {a: wife, b: other, kind: \u0027hesitant\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 12)","add(agent(wife).affect.thrill, 6)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 6)","add(agent(other).affect.tension, 3)"],"contract":{"mustInclude":["Her wet pussy sliding up and down the length of his cock, the whole length of him between her folds, nothing between them at the point of contact and neither of them inside the other.","She is a willing participant \u2014 this is not done to her, she is in it.","The beat ends on this act, not on the next one: one act per beat.","The register is hesitant: she does it and hates it a little \u2014 the page shows the moment she almost stops, and then she goes on."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat"],"stopCondition":"the act is on the page and finished","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"exclusivePair":true,"betrayalGravity":30,"betrayalWhat":"grinding naked against him","mechanics":{"hands":"his hands on her hips or her arse, hers braced on his shoulders","body":"her pussy sliding up and down the length of his cock, wet along him, her hips rolling into the drag","sound":"skin on skin, the wet drag of her along him, her breath in his mouth","response":"she gets wetter against him and does not stop and she hates herself a little for it, and does not stop","pacing":"slow drag then quick","stopHint":"before either of them comes"}}
```
