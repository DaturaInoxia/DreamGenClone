---
kind: Storylet
entryId: act.manual.him
scope: Global
title: act.manual.him
---

## Description
One act, one beat: her hand on his cock â€” opening him, taking him out, the stroke and what it does to him, in plain words.

**The ladder is the acts.** This act writes `intimacy-step` code `1c` and raises her arousal, so the next act's willingness gate opens. The acts are the cycle; her line decides how far round it she gets.

## Source
- generated: B-170 ACT-CATALOGUE (2026-11-27)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal \u003E= 10","strength":"agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(wife).affect.arousal \u003E= min(45 * (0.5 \u002B ((agent(wife).disposition.boundaryFirmness / 100 \u002B agent(wife).disposition.conscience / 100) / 2)), 92) and (count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003C= count(fact(\u0027scene-close\u0027, {a: wife, b: other})) or not exists(fact(\u0027boundary-asserted\u0027, {a: wife, b: other, scene: world.scene.number}))) and (exists(fact(\u0027cover\u0027, {a: wife, b: other})) or exists(fact(\u0027slipped-away\u0027, {a: wife})) or location(wife).privacy \u003E= 50)","interest":"clamp(20 \u002B 40 * (agent(wife).affect.arousal / 100) \u002B 16 * (agent(wife).disposition.exhibitionism / 100) \u002B 12 * (location(wife).privacy / 100) \u002B 10 * (agent(wife).sex.libido / 100) \u002B 24, 0, 100)","duration":{"min":5,"max":20},"tempo":"tempo.steady","gap":{"min":0,"max":0},"relocation":"private-if-needed","exclusivePair":true,"intensityBand":{"min":3,"max":4},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["ladder","content:om","agenda:pursue"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00273a\u0027, scene: world.scene.number}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 12)","add(agent(wife).affect.thrill, 6)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 6)","add(agent(other).affect.tension, 3)"],"mechanics":{"hands":"her hand wrapped round his shaft, grip firm and wet, thumb over the head on the upstroke, wrist turning as she goes","body":"she sits or kneels at his hip, close, her weight on one hip, her other hand braced on his thigh","sound":"the wet slide of her fist, his breath catching, the small noise at the back of his throat","response":"he thickens in her hand, his hips move to meet her, his hand finds her hair or her shoulder","pacing":"slow to start, then steady, faster only when his hips ask for it","stopHint":"the moment he is close but not finished"},"contract":{"mustInclude":["Her hand on his cock \u2014 opening him, taking him out, the stroke and what it does to him, in plain words.","She is a willing participant \u2014 this is not done to her, she is in it.","This beat covers this act only: show the act, then stop at its completion. Do not write the climax or the finish here - the encounter continues, and the finish is its own beat."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat"],"stopCondition":"the act is on the page and finished","covertActions":[],"mustIncludeByRung":null},"betrayalGravity":40,"betrayalWhat":"her hand on his cock"}
```
