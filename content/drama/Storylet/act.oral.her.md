---
kind: Storylet
entryId: act.oral.her
scope: Global
title: act.oral.her
---

## Description
One act, one beat: his mouth on her â€” where it goes, what he does there, what it makes her say.

**The ladder is the acts.** This act writes `intimacy-step` code `1c` and raises her arousal, so the next act's willingness gate opens. The acts are the cycle; her line decides how far round it she gets.

## Source
- generated: B-170 ACT-CATALOGUE (2026-11-27)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal \u003E= 10","strength":"agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(wife).affect.arousal \u003E= min(55 * (0.5 \u002B ((agent(wife).disposition.boundaryFirmness / 100 \u002B agent(wife).disposition.conscience / 100) / 2)), 92) and (count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003C= count(fact(\u0027scene-close\u0027, {a: wife, b: other})) or not exists(fact(\u0027boundary-asserted\u0027, {a: wife, b: other, scene: world.scene.number}))) and (exists(fact(\u0027cover\u0027, {a: wife, b: other})) or exists(fact(\u0027slipped-away\u0027, {a: wife})) or location(wife).privacy \u003E= 50)","interest":"clamp(20 \u002B 40 * (agent(wife).affect.arousal / 100) \u002B 16 * (agent(wife).disposition.exhibitionism / 100) \u002B 12 * (location(wife).privacy / 100) \u002B 10 * (agent(wife).sex.libido / 100) \u002B 40, 0, 100)","duration":{"min":5,"max":20},"tempo":"tempo.steady","gap":{"min":0,"max":0},"relocation":"private-if-needed","exclusivePair":true,"intensityBand":{"min":5,"max":5},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["ladder","content:om","agenda:pursue"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00275a\u0027, scene: world.scene.number}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 14)","add(agent(wife).affect.thrill, 7)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 7)","add(agent(other).affect.tension, 2)"],"mechanics":{"hands":"his hands on her thighs holding them open, hers in his hair","body":"she is on her back, her hips lifted to his mouth, her knees over his shoulders","sound":"the wet of his mouth, her voice coming apart","response":"her hips move against his mouth and she stops trying to be quiet","pacing":"slow and flat then harder, no hurry","stopHint":"before she comes"},"contract":{"mustInclude":["His mouth on her \u2014 where it goes, what he does there, and what it makes her say.","She is a willing participant \u2014 this is not done to her, she is in it.","This beat covers this act only: show the act, then stop at its completion. Do not write the climax or the finish here - the encounter continues, and the finish is its own beat."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat"],"stopCondition":"the act is on the page and finished","covertActions":[],"mustIncludeByRung":null},"betrayalGravity":45,"betrayalWhat":"his mouth on her"}
```
