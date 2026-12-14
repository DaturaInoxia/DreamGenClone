---
kind: Storylet
entryId: act.penetrative.prone
scope: Global
title: act.penetrative.prone
---

## Description
One act, one beat: her on her front, face down on the bed, him over her from behind and inside her â€” her cheek on the sheet and his weight along her back.

**The ladder is the acts.** This act writes `intimacy-step` code `1c` and raises her arousal, so the next act's willingness gate opens. The acts are the cycle; her line decides how far round it she gets.

## Source
- generated: B-170 ACT-CATALOGUE (2026-11-27)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal \u003E= 10","strength":"agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(wife).affect.arousal \u003E= min(65 * (0.5 \u002B ((agent(wife).disposition.boundaryFirmness / 100 \u002B agent(wife).disposition.conscience / 100) / 2)), 92) and (count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003C= count(fact(\u0027scene-close\u0027, {a: wife, b: other})) or not exists(fact(\u0027boundary-asserted\u0027, {a: wife, b: other, scene: world.scene.number}))) and (exists(fact(\u0027cover\u0027, {a: wife, b: other})) or exists(fact(\u0027slipped-away\u0027, {a: wife})) or location(wife).privacy \u003E= 50)","interest":"clamp(20 \u002B 40 * (agent(wife).affect.arousal / 100) \u002B 16 * (agent(wife).disposition.exhibitionism / 100) \u002B 12 * (location(wife).privacy / 100) \u002B 10 * (agent(wife).sex.libido / 100) \u002B 56, 0, 100)","duration":{"min":5,"max":20},"tempo":"tempo.steady","gap":{"min":0,"max":0},"relocation":"private-if-needed","exclusivePair":true,"intensityBand":{"min":5,"max":5},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["ladder","content:om","agenda:pursue"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00278b\u0027, scene: world.scene.number}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 16)","add(agent(wife).affect.thrill, 8)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 8)","add(agent(other).affect.tension, 1)"],"mechanics":{"hands":"her hands above her head or under her, his hands on the bed beside her shoulders","body":"face down on the bed with his weight along her back and him inside her from behind","sound":"muffled into the sheet, his breath at her ear","response":"she lifts her hips as far as she can under him","pacing":"slow, close, relentless","stopHint":"before he finishes"},"contract":{"mustInclude":["On her front, face down with her cheek on the sheet and his weight along her back, him inside her from behind: the act named plainly, no fade and no cut away.","She is a willing participant \u2014 this is not done to her, she is in it.","This beat covers this act only: show the act, then stop at its completion. Do not write the climax or the finish here - the encounter continues, and the finish is its own beat."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat"],"stopCondition":"the act is on the page and finished","covertActions":[],"mustIncludeByRung":null},"betrayalGravity":80,"betrayalWhat":"him inside her"}
```
