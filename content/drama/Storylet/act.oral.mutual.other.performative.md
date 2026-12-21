---
kind: Storylet
entryId: act.oral.mutual.other.performative
scope: Global
title: act.oral.mutual.other.performative
---

## Description
D-468: the performative register of act.oral.mutual; rung code 6a.

## Source
- D-468: the full D-443 ladder rewrite; other-man-initiated counterpart.

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).affect.arousal >= 10","strength":"agent(other).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(other).affect.arousal >= min(58 * (0.5 + ((agent(other).disposition.boundaryFirmness / 100 + agent(other).disposition.conscience / 100) / 2)), 92) and (count(fact('scene-open', {a: wife, b: other})) <= count(fact('scene-close', {a: wife, b: other})) or not exists(fact('boundary-asserted', {a: wife, b: other, scene: world.scene.number}))) and (exists(fact('cover', {a: wife, b: other})) or location(wife).privacy >= 50 or visible_alone(wife, other)) and agent(other).drive.pursuit >= 10","interest":"clamp(6 + 30 * (agent(other).disposition.exhibitionism / 100) + 18 * (agent(other).affect.thrill / 100), 0, 100)","tags":["agenda:pursue","agenda:intimacy","ladder","content:om"],"checks":[],"effects":["fact('intimacy-step', {a: wife, b: other, code: '6a', scene: world.scene.number}, channel: 'Private')","fact('act-register', {a: wife, b: other, kind: 'performative'}, channel: 'Private')","add(agent(wife).affect.arousal, 15)","add(agent(wife).affect.thrill, 7)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 8)","add(agent(other).affect.tension, 2)"],"contract":{"mustInclude":["Both mouths at once, and neither of them able to keep quiet.","She is a willing participant \u2014 this is not done to her, she is in it.","This beat covers this act only: show the act, then stop at its completion. Do not write the climax or the finish here - the encounter continues, and the finish is its own beat.","The register is performative: he does it for the room, for being seen - the page shows his awareness of who is watching and his pleasure in it."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat","the underwear coming off; it stays pulled aside"],"stopCondition":"the act is on the page and finished","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":5,"max":5},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"exclusivePair":true,"exposureTier":"Bare","publicContact":"Covered","betrayalGravity":50,"betrayalWhat":"both mouths at once","mechanics":{"hands":"her mouth on him and his hands on her hips; his mouth finding her at the same time","body":"one over the other, or both of them on their sides, mouths busy at once","sound":"muffled sounds from both, breathing through it","response":"she loses her rhythm when he finds the right place and he does it for the room, for being seen","pacing":"messy, neither in charge","stopHint":"before either of them finishes"}}
```
