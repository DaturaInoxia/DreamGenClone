---
kind: Storylet
entryId: act.penetrative.pounding
scope: Global
title: act.penetrative.pounding
---

## Description
One act, one beat: he takes her long and hard, fast and deep ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â pounding into her, not a position but a pace: the headboard, the wall, her noise out of control.

**The ladder is the acts.** This act writes `intimacy-step` code `1c` and raises her arousal, so the next act's willingness gate opens. The acts are the cycle; her line decides how far round it she gets.

## Source
- generated: B-170 ACT-CATALOGUE (2026-11-27)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal \u003E= 10","strength":"agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(wife).affect.arousal \u003E= min(74 * (0.5 \u002B ((agent(wife).disposition.boundaryFirmness / 100 \u002B agent(wife).disposition.conscience / 100) / 2)), 92) and (count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003C= count(fact(\u0027scene-close\u0027, {a: wife, b: other})) or not exists(fact(\u0027boundary-asserted\u0027, {a: wife, b: other, scene: world.scene.number}))) and (exists(fact(\u0027cover\u0027, {a: wife, b: other})) or exists(fact(\u0027slipped-away\u0027, {a: wife})) or location(wife).privacy \u003E= 50)","interest":"clamp(20 \u002B 40 * (agent(wife).affect.arousal / 100) \u002B 16 * (agent(wife).disposition.exhibitionism / 100) \u002B 12 * (location(wife).privacy / 100) \u002B 10 * (agent(wife).sex.libido / 100) \u002B 64, 0, 100)","duration":{"min":5,"max":20},"tempo":"tempo.steady","gap":{"min":0,"max":0},"relocation":"private-if-needed","exclusivePair":true,"stopPoint":"finish-in-act","intensityBand":{"min":5,"max":5},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["ladder","content:om","agenda:pursue"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00278g\u0027, scene: world.scene.number}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 18)","add(agent(wife).affect.thrill, 9)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","fact(\u0027finish\u0027, {a: other, b: wife, act: \u0027intercourse\u0027, position: \u0027Pounding\u0027, willingness: \u0027comply\u0027, control: \u0027Leads\u0027, receptivity: \u0027Accepting\u0027, volume: agent(other).sex.ejaculationIntensity}, channel: \u0027Public\u0027)","add(agent(other).affect.arousal, 9)","add(agent(other).affect.tension, 1)"],"mechanics":{"hands":"his hands in her hair or pinning her hips; hers fisted in the sheets","body":"whatever the position was, now it is just the two of them driving together","sound":"the bed knocking the wall, her voice out of control, his breathing ragged","response":"she comes and he does not stop","pacing":"long and hard and fast, no let up","stopHint":"after he finishes"},"contract":{"mustInclude":["He takes her long and hard, fast and deep - pounding into her until the bed knocks the wall and she cannot keep quiet: the act named plainly, no fade and no cut away.","She is a willing participant \u00e2\u20ac\u201d this is not done to her, she is in it.","The beat ends on this act, not on the next one: one act per beat."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat"],"stopCondition":"the act is on the page and finished","covertActions":[],"mustIncludeByRung":null},"betrayalGravity":80,"betrayalWhat":"him inside her"}
```
