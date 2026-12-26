---
kind: Storylet
entryId: act.grind.bare.other
scope: Global
title: act.grind.bare.other
---

## Description
D-468: other-man-initiated; intimacy-step code `2e`.

## Source
- D-468: the full D-443 ladder rewrite; other-man-initiated counterpart of act.grind.bare.

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).affect.arousal >= 10","strength":"agent(other).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(other).affect.arousal >= min(48 * (0.5 + ((agent(other).disposition.boundaryFirmness / 100 + agent(other).disposition.conscience / 100) / 2)), 92) and (count(fact('scene-open', {a: wife, b: other})) <= count(fact('scene-close', {a: wife, b: other})) or not exists(fact('boundary-asserted', {a: wife, b: other, scene: world.scene.number}))) and (exists(fact('cover', {a: wife, b: other})) or location(wife).privacy >= 50 or visible_alone(wife, other)) and agent(other).drive.pursuit >= 10 and (((exists(fact('courted', {a: other, b: wife})) or exists(fact('wife-desire-other', {a: wife, b: other}))) and exists(fact('desire-spoken', {a: wife, b: other}))) or exists(fact('crossed', {a: wife, b: other})))","interest":"clamp(20 + 40 * (agent(other).drive.pursuit / 100) + 16 * (agent(other).disposition.assertiveness / 100) + 12 * (location(wife).privacy / 100) + 10 * (agent(other).sex.libido / 100) + 8, 0, 100)","tags":["agenda:pursue","agenda:intimacy","ladder","content:om"],"checks":[],"effects":["fact('intimacy-step', {a: wife, b: other, code: '2e', scene: world.scene.number}, channel: 'Private')","add(agent(wife).affect.arousal, 12)","add(agent(wife).affect.thrill, 6)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 6)","add(agent(other).affect.tension, 3)"],"contract":{"mustInclude":["His cock sliding up and down her wet pussy, the whole length of him between her folds, nothing between them at the point of contact and neither of them inside the other.","She is a willing participant \u2014 this is not done to her, she is in it.","This beat covers this act only: show the act, then stop at its completion. Do not write the climax or the finish here - the encounter continues, and the finish is its own beat."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat"],"stopCondition":"the act is on the page and finished","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"exclusivePair":true,"exposureTier":"Bare","publicContact":"Covered","betrayalGravity":30,"betrayalWhat":"grinding naked against her","mechanics":{"hands":"his hands on her hips or her arse, hers braced on his shoulders","body":"his cock sliding up and down the length of her, wet along her, his hips rolling into the drag","sound":"skin on skin, the wet drag of him along her, her breath in his mouth","response":"she gets wetter against him and does not stop","pacing":"slow drag then quick","stopHint":"before either of them comes"}}
```
