---
kind: Storylet
entryId: act.gaze
scope: Global
title: act.gaze
---

## Description
Pre-encounter flirt, not an act: the look that lingers past comfort â€” held too long, and neither of them looks away.

## Source
- generated: B-170 ACT-CATALOGUE (2026-11-27)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal >= 10","strength":"agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(wife).affect.arousal >= min(18 * (0.5 + ((agent(wife).disposition.boundaryFirmness / 100 + agent(wife).disposition.conscience / 100) / 2)), 92) and (count(fact('scene-open', {a: wife, b: other})) <= count(fact('scene-close', {a: wife, b: other})) or not exists(fact('boundary-asserted', {a: wife, b: other, scene: world.scene.number})))","interest":"clamp(20 + 40 * (agent(wife).affect.arousal / 100) + 16 * (agent(wife).disposition.exhibitionism / 100) + 12 * (location(wife).privacy / 100) + 10 * (agent(wife).sex.libido / 100) + 8, 0, 100)","tags":["agenda:opportunity","agenda:attention-seeking","content:flirt"],"checks":[],"effects":["add(agent(wife).affect.arousal, 6)","add(agent(wife).affect.thrill, 3)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 3)","add(agent(other).affect.tension, 4)"],"contract":{"mustInclude":["The look that lingers past comfort: held too long, and neither of them looks away. Nothing is touched.","This is a pre-encounter flirt: the moment is on the page and lands; no one is having sex and the encounter is not open."],"mustNot":["a fade to black or a cut away before the flirt is on the page","any touch"],"stopCondition":"the flirt is on the page and answered, or the moment passes","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"betrayalGravity":5,"betrayalWhat":"looking too long","mechanics":{"hands":"nothing - her hands stay where they are","body":"she does not move closer, she simply holds his eyes while the room goes on around them","sound":"a breath she does not quite finish","response":"he holds the look longer than he meant to","pacing":"still, then one beat too long","stopHint":"before either of them speaks"}}
```
