---
kind: Storylet
entryId: act.grind.bare
scope: Global
title: act.grind.bare
---

## Description
One act, one beat: her wet pussy sliding up and down the length of his cock, skin at the point of contact.

**The ladder is the acts.** This act writes `intimacy-step` code `2e` and raises her arousal, so the next act's willingness gate opens. The acts are the cycle; her line decides how far round it she gets.

## Source
- generated: B-170 ACT-CATALOGUE (2026-11-27)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal \u003E= 10","strength":"agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(wife).affect.arousal \u003E= min(48 * (0.5 \u002B ((agent(wife).disposition.boundaryFirmness / 100 \u002B agent(wife).disposition.conscience / 100) / 2)), 92) and (count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003C= count(fact(\u0027scene-close\u0027, {a: wife, b: other})) or not exists(fact(\u0027boundary-asserted\u0027, {a: wife, b: other, scene: world.scene.number}))) and (exists(fact(\u0027cover\u0027, {a: wife, b: other})) or location(wife).privacy \u003E= 50 or visible_alone(wife, other)) and (((exists(fact(\u0027courted\u0027, {a: other, b: wife})) or exists(fact(\u0027wife-desire-other\u0027, {a: wife, b: other}))) and exists(fact(\u0027desire-spoken\u0027, {a: wife, b: other}))) or exists(fact(\u0027crossed\u0027, {a: wife, b: other})))","interest":"clamp(20 \u002B 40 * (agent(wife).affect.arousal / 100) \u002B 16 * (agent(wife).disposition.exhibitionism / 100) \u002B 12 * (location(wife).privacy / 100) \u002B 10 * (agent(wife).sex.libido / 100) \u002B 16, 0, 100)","tags":["agenda:pursue","agenda:intimacy","ladder","content:om"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00272e\u0027, scene: world.scene.number}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 12)","add(agent(wife).affect.thrill, 6)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 6)","add(agent(other).affect.tension, 3)"],"contract":{"mustInclude":["Her wet pussy sliding up and down the length of his cock, the whole length of him between her folds, nothing between them at the point of contact and neither of them inside the other.","She is a willing participant \u2014 this is not done to her, she is in it.","This beat covers this act only: show the act, then stop at its completion. Do not write the climax or the finish here - the encounter continues, and the finish is its own beat."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat"],"stopCondition":"the act is on the page and finished","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"exclusivePair":true,"exposureTier":"Bare","publicContact":"Covered","betrayalGravity":30,"betrayalWhat":"grinding naked against him","mechanics":{"hands":"his hands on her hips or her arse, hers braced on his shoulders","body":"her pussy sliding up and down the length of his cock, wet along him, her hips rolling into the drag","sound":"skin on skin, the wet drag of her along him, her breath in his mouth","response":"she gets wetter against him and does not stop","pacing":"slow drag then quick","stopHint":"before either of them comes"}}
```
