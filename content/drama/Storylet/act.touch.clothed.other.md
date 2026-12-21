---
kind: Storylet
entryId: act.touch.clothed.other
scope: Global
title: act.touch.clothed.other
---

## Description
D-468: other-man-initiated; intimacy-step code `1f`.

## Source
- generated: B-170 ACT-CATALOGUE (2026-11-27)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).drive.pursuit >= 10","strength":"agent(other).drive.pursuit"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(other).drive.pursuit >= 10 and agent(other).affect.arousal >= min(32 * (0.5 + ((agent(other).disposition.boundaryFirmness / 100 + agent(other).disposition.conscience / 100) / 2)), 92) and (count(fact('scene-open', {a: wife, b: other})) <= count(fact('scene-close', {a: wife, b: other})) or not exists(fact('boundary-asserted', {a: wife, b: other, scene: world.scene.number}))) and not exists(fact('garment-removed', {agent: other, article: 'trousers'})) and not location(wife).water","interest":"clamp(20 + 40 * (agent(other).drive.pursuit / 100) + 16 * (agent(other).disposition.assertiveness / 100) + 12 * (location(wife).privacy / 100) + 10 * (agent(other).sex.libido / 100) + 8, 0, 100)","tags":["agenda:pursue","agenda:intimacy","ladder","content:om"],"checks":[],"effects":["fact('intimacy-step', {a: wife, b: other, code: '1f', scene: world.scene.number}, channel: 'Private')","add(agent(wife).affect.arousal, 10)","add(agent(wife).affect.thrill, 5)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 5)","add(agent(other).affect.tension, 4)"],"contract":{"mustInclude":["His hands on her through clothing - her breast or her arse cupped, the shape of her felt through the cloth. He is the one touching her in this beat; her hand does not take him in hand.","She is a willing participant — this is not done to her, she is in it.","This beat covers this act only: show the act, then stop at its completion. Do not write the climax or the finish here - the encounter continues, and the finish is its own beat."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat","her hand on him in this beat"],"stopCondition":"the act is on the page and finished","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"exclusivePair":true,"exposureTier":"None","publicContact":"Covered","betrayalGravity":10,"betrayalWhat":"his hands on her through her clothes","mechanics":{"hands":"his hand cupping her breast or her arse through the cloth; her hand stays where it is and does not take him in hand","body":"both still dressed, close enough that his hand is the only contact","sound":"her breath going shallow, the rustle of cloth","response":"his hand is the active hand; her breath catches and her body answers without her deciding to","pacing":"light then firmer, staying where it is","stopHint":"before anything comes off"}}
```
