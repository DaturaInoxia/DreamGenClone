---
kind: Storylet
entryId: act.grind.through-cloth
scope: Global
title: act.grind.through-cloth
---

## Description
One act, one beat: hips pushed together and grinding, his cock hard against her, the cloth between them.

**The ladder is the acts.** This act writes `intimacy-step` code `1g` and raises her arousal, so the next act's willingness gate opens. The acts are the cycle; her line decides how far round it she gets.

## Source
- generated: B-170 ACT-CATALOGUE (2026-11-27)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal \u003E= 10","strength":"agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(wife).affect.arousal \u003E= min(38 * (0.5 \u002B ((agent(wife).disposition.boundaryFirmness / 100 \u002B agent(wife).disposition.conscience / 100) / 2)), 92) and (count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003C= count(fact(\u0027scene-close\u0027, {a: wife, b: other})) or not exists(fact(\u0027boundary-asserted\u0027, {a: wife, b: other, scene: world.scene.number}))) and (((exists(fact(\u0027courted\u0027, {a: other, b: wife})) or exists(fact(\u0027wife-desire-other\u0027, {a: wife, b: other}))) and exists(fact(\u0027desire-spoken\u0027, {a: wife, b: other}))) or exists(fact(\u0027crossed\u0027, {a: wife, b: other})))","interest":"clamp(20 \u002B 40 * (agent(wife).affect.arousal / 100) \u002B 16 * (agent(wife).disposition.exhibitionism / 100) \u002B 12 * (location(wife).privacy / 100) \u002B 10 * (agent(wife).sex.libido / 100) \u002B 8, 0, 100)","tags":["agenda:pursue","agenda:intimacy","ladder","content:om"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00271g\u0027, scene: world.scene.number}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 10)","add(agent(wife).affect.thrill, 6)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 5)","add(agent(other).affect.tension, 4)"],"contract":{"mustInclude":["Hips pushed together and grinding \u00E2\u20AC\u201D his cock pressed hard along her, the cloth at the point of contact between them, and no cloth removed.","She is a willing participant \u2014 this is not done to her, she is in it.","This beat covers this act only: show the act, then stop at its completion. Do not write the climax or the finish here - the encounter continues, and the finish is its own beat."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat"],"stopCondition":"the act is on the page and finished","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"exclusivePair":true,"exposureTier":"Cloth","publicContact":"Covered","betrayalGravity":12,"betrayalWhat":"grinding against him clothed","mechanics":{"hands":"his hands on her hips, holding her in to him; hers fisted in his shirt","body":"her hips pushed into his, his cock pressed hard along her, the cloth between them the only thing left in the way","sound":"the drag of denim, her breath going out at his throat","response":"she pushes her hips into his and stops pretending it is an accident","pacing":"slow pressure building to a rhythm","stopHint":"while they are still dressed"}}
```
