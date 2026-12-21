---
kind: Storylet
entryId: act.grind.through-cloth.other.performative
scope: Global
title: act.grind.through-cloth.other.performative
---

## Description
D-468: the performative register of act.grind.through-cloth; rung code 1g.

## Source
- D-468: the full D-443 ladder rewrite; other-man-initiated counterpart.

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).affect.arousal >= 10","strength":"agent(other).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(other).affect.arousal >= min(38 * (0.5 + ((agent(other).disposition.boundaryFirmness / 100 + agent(other).disposition.conscience / 100) / 2)), 92) and (count(fact('scene-open', {a: wife, b: other})) <= count(fact('scene-close', {a: wife, b: other})) or not exists(fact('boundary-asserted', {a: wife, b: other, scene: world.scene.number}))) and agent(other).drive.pursuit >= 10","interest":"clamp(6 + 30 * (agent(other).disposition.exhibitionism / 100) + 18 * (agent(other).affect.thrill / 100), 0, 100)","tags":["agenda:pursue","agenda:intimacy","ladder","content:om"],"checks":[],"effects":["fact('intimacy-step', {a: wife, b: other, code: '1g', scene: world.scene.number}, channel: 'Private')","fact('act-register', {a: wife, b: other, kind: 'performative'}, channel: 'Private')","add(agent(wife).affect.arousal, 10)","add(agent(wife).affect.thrill, 6)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 5)","add(agent(other).affect.tension, 4)"],"contract":{"mustInclude":["Hips pushed together and grinding  -  his cock pressed hard along her, the cloth at the point of contact between them, and no cloth removed.","She is a willing participant \u2014 this is not done to her, she is in it.","This beat covers this act only: show the act, then stop at its completion. Do not write the climax or the finish here - the encounter continues, and the finish is its own beat.","The register is performative: he does it for the room, for being seen - the page shows his awareness of who is watching and his pleasure in it."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat"],"stopCondition":"the act is on the page and finished","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"exclusivePair":true,"exposureTier":"Cloth","publicContact":"Covered","betrayalGravity":12,"betrayalWhat":"grinding against him clothed","mechanics":{"hands":"his hands on her hips, holding her in to him; hers fisted in his shirt","body":"her hips pushed into his, his cock pressed hard along her, the cloth between them the only thing left in the way","sound":"the drag of denim, her breath going out at his throat","response":"she pushes her hips into his and stops pretending it is an accident and he does it for the room, for being seen","pacing":"slow pressure building to a rhythm","stopHint":"while they are still dressed"}}
```
