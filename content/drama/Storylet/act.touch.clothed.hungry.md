---
kind: Storylet
entryId: act.touch.clothed.hungry
scope: Global
title: Act register: act.touch.clothed (hungry)
---

## Description
The hungry register of act.touch.clothed: the same act at the same rung code 1f, done for the register's reason. The register is hungry: she takes it before the thought finishes — her appetite is the reason, and the page shows her moving first.

## Source
- generated: EROTIC-ARC PHASE 3 (2026-12-02) (register variant of act.touch.clothed; rung code 1f; register hungry)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal \u003E= 10","strength":"agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(wife).affect.arousal \u003E= min(32 * (0.5 \u002B ((agent(wife).disposition.boundaryFirmness / 100 \u002B agent(wife).disposition.conscience / 100) / 2)), 92) and (count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003C= count(fact(\u0027scene-close\u0027, {a: wife, b: other})) or not exists(fact(\u0027boundary-asserted\u0027, {a: wife, b: other, scene: world.scene.number})))","interest":"clamp(6 \u002B 30 * (agent(wife).need.sexual / 100) \u002B 18 * (agent(wife).affect.arousal / 100), 0, 100)","tags":["agenda:pursue","content:om","ladder"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00271f\u0027, scene: world.scene.number}, channel: \u0027Private\u0027)","fact(\u0027act-register\u0027, {a: wife, b: other, kind: \u0027hungry\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 10)","add(agent(wife).affect.thrill, 5)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 5)","add(agent(other).affect.tension, 4)"],"contract":{"mustInclude":["Hands on each other through clothing \u00C3\u00A2\u00E2\u201A\u00AC\u00E2\u20AC\u009D her breast or her arse cupped, her palm flat on the front of his trousers, the shape felt through the cloth.","She is a willing participant \u2014 this is not done to her, she is in it.","The beat ends on this act, not on the next one: one act per beat.","The register is hungry: she takes it before the thought finishes \u2014 her appetite is the reason, and the page shows her moving first."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat"],"stopCondition":"the act is on the page and finished","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"exclusivePair":true,"betrayalGravity":10,"betrayalWhat":"his hands on her through her clothes","mechanics":{"hands":"his hand cupping her through the fabric, his thumb finding the shape of her","body":"she stands or sits with her thighs apart enough to let him, still dressed","sound":"her breath going shallow, the rustle of cloth","response":"her hips tilt into his hand without her deciding to and she takes it before the thought finishes","pacing":"light then firmer, staying where it is","stopHint":"before anything comes off"}}
```
