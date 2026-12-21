---
kind: Storylet
entryId: act.gaze.other
scope: Global
title: act.gaze.other
---

## Description
D-468: The look that lingers past comfort: his eyes on her, held too long, and neither of them looks away. Nothing is touched.

## Source
- D-468: the full D-443 ladder rewrite; other-man-initiated counterpart of act.gaze.

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).affect.arousal >= 10","strength":"agent(other).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(other).affect.arousal >= min(18 * (0.5 + ((agent(other).disposition.boundaryFirmness / 100 + agent(other).disposition.conscience / 100) / 2)), 92) and (count(fact('scene-open', {a: wife, b: other})) <= count(fact('scene-close', {a: wife, b: other})) or not exists(fact('boundary-asserted', {a: wife, b: other, scene: world.scene.number}))) and agent(other).drive.pursuit >= 10","interest":"clamp(20 + 40 * (agent(other).drive.pursuit / 100) + 16 * (agent(other).disposition.assertiveness / 100) + 12 * (location(wife).privacy / 100) + 10 * (agent(other).sex.libido / 100) + 8, 0, 100)","tags":["agenda:opportunity","agenda:attention-seeking","content:flirt"],"checks":[],"effects":["add(agent(wife).affect.arousal, 6)","add(agent(wife).affect.thrill, 3)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 3)","add(agent(other).affect.tension, 4)"],"contract":{"mustInclude":["The look that lingers past comfort: his eyes on her, held too long, and neither of them looks away. Nothing is touched.","This is a pre-encounter flirt: the moment is on the page and lands; no one is having sex and the encounter is not open."],"mustNot":["a fade to black or a cut away before the flirt is on the page","any touch"],"stopCondition":"the flirt is on the page and answered, or the moment passes","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"betrayalGravity":5,"betrayalWhat":"looking too long","mechanics":{"hands":"nothing - his hands stay where they are","body":"he does not move closer, he simply holds her eyes while the room goes on around them","sound":"a breath she does not quite finish","response":"she holds the look longer than she meant to","pacing":"still, then one beat too long","stopHint":"before either of them speaks"}}
```
