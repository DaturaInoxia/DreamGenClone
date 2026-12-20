---
kind: Storylet
entryId: act.grind.her.other
scope: Global
title: act.grind.her.other
---

## Description
D-468: other-man-initiated; intimacy-step code `4c`.

## Source
- D-468: the full D-443 ladder rewrite; other-man-initiated counterpart of act.grind.her.

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).affect.arousal >= 10","strength":"agent(other).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(other).affect.arousal >= min(50 * (0.5 + ((agent(other).disposition.boundaryFirmness / 100 + agent(other).disposition.conscience / 100) / 2)), 92) and (count(fact('scene-open', {a: wife, b: other})) <= count(fact('scene-close', {a: wife, b: other})) or not exists(fact('boundary-asserted', {a: wife, b: other, scene: world.scene.number}))) and (exists(fact('cover', {a: wife, b: other})) or location(wife).privacy >= 50 or visible_alone(wife, other)) and agent(other).drive.pursuit >= 10","interest":"clamp(20 + 40 * (agent(other).drive.pursuit / 100) + 16 * (agent(other).disposition.assertiveness / 100) + 12 * (location(wife).privacy / 100) + 10 * (agent(other).sex.libido / 100) + 8, 0, 100)","tags":["agenda:pursue","agenda:intimacy","ladder","content:om"],"checks":[],"effects":["fact('intimacy-step', {a: wife, b: other, code: '4c', scene: world.scene.number}, channel: 'Private')","add(agent(wife).affect.arousal, 13)","add(agent(wife).affect.thrill, 6)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 7)","add(agent(other).affect.tension, 2)"],"contract":{"mustInclude":["He grinds her on him until she comes: her pussy sliding along him, bare, and he is not inside her - what it does to her and the noise she makes at the end of it.","She is a willing participant \u2014 this is not done to her, she is in it.","This beat covers this act only: show the act, then stop at its completion. Do not write the climax or the finish here - the encounter continues, and the finish is its own beat."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat"],"stopCondition":"the act is on the page and finished","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":4,"max":5},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"exclusivePair":true,"exposureTier":"Bare","publicContact":"Covered","betrayalGravity":30,"betrayalWhat":"grinding herself on his cock","mechanics":{"hands":"his hands on her hips, moving her, or hers braced on his chest","body":"he holds her over him, her dress up and her underwear pulled aside, her pussy bare against the length of his cock, slow then faster, and he is not inside her","sound":"the wet drag of her, her breath breaking on every stroke","response":"she comes grinding down on him and does not stop until it has her","pacing":"steady, faster as she gets close, held through it","stopHint":"after she finishes and before he moves"}}
```
