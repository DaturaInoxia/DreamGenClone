---
kind: Storylet
entryId: act.kiss.other.performative
scope: Global
title: act.kiss.other.performative
---

## Description
D-468: the performative register of act.kiss; rung code 1c.

## Source
- D-468: the full D-443 ladder rewrite; other-man-initiated counterpart.

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).drive.pursuit >= 10","strength":"agent(other).drive.pursuit"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(other).drive.pursuit >= 10 and agent(other).affect.arousal >= min(20 * (0.5 + ((agent(other).disposition.boundaryFirmness / 100 + agent(other).disposition.conscience / 100) / 2)), 92) and (count(fact('scene-open', {a: wife, b: other})) <= count(fact('scene-close', {a: wife, b: other})) or not exists(fact('boundary-asserted', {a: wife, b: other, scene: world.scene.number}))) and (((exists(fact('courted', {a: other, b: wife})) or exists(fact('wife-desire-other', {a: wife, b: other}))) and exists(fact('desire-spoken', {a: wife, b: other}))) or exists(fact('crossed', {a: wife, b: other})))","interest":"clamp(6 + 30 * (agent(other).disposition.exhibitionism / 100) + 18 * (agent(other).affect.thrill / 100), 0, 100)","tags":["agenda:pursue","agenda:intimacy","ladder","content:om"],"checks":[],"effects":["fact('intimacy-step', {a: wife, b: other, code: '1c', scene: world.scene.number}, channel: 'Private')","fact('act-register', {a: wife, b: other, kind: 'performative'}, channel: 'Private')","add(agent(wife).affect.arousal, 8)","add(agent(wife).affect.thrill, 4)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 4)","add(agent(other).affect.tension, 4)"],"contract":{"mustInclude":["His mouth on hers \u2014 the kiss as the act itself: where it starts, how it deepens, what his hands do while it happens.","She is a willing participant \u2014 this is not done to her, she is in it.","This beat covers this act only: show the act, then stop at its completion. Do not write the climax or the finish here - the encounter continues, and the finish is its own beat.","The register is performative: he does it for the room, for being seen - the page shows his awareness of who is watching and his pleasure in it."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat"],"stopCondition":"the act is on the page and finished","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"exposureTier":"None","publicContact":"Covered","betrayalGravity":10,"betrayalWhat":"a kiss","mechanics":{"hands":"his hand at the back of her neck, hers at his waist, holding him in","body":"her body turned fully into his, her chin lifting","sound":"the wet of it, a small sound from her throat","response":"she deepens it, he lets her and he does it for the room, for being seen","pacing":"from light to deep and hold it there","stopHint":"before hands go anywhere else"}}
```
