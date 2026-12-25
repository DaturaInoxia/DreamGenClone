---
kind: Storylet
entryId: act.penetrative.behind
scope: Global
title: act.penetrative.behind
---

## Description
One act, one beat: on her hands and knees (doggy style) with him behind her â€” her hands and knees taking her weight, his hands on her hips, the noise of it.

**The ladder is the acts.** This act writes `intimacy-step` code `7a` and raises her arousal, so the next act's willingness gate opens. The acts are the cycle; her line decides how far round it she gets.

## Source
- generated: B-170 ACT-CATALOGUE (2026-11-27)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).affect.arousal >= 10","strength":"agent(other).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(wife).affect.arousal >= min(68 * (0.5 + ((agent(wife).disposition.boundaryFirmness / 100 + agent(wife).disposition.conscience / 100) / 2)), 92) and (count(fact('scene-open', {a: wife, b: other})) <= count(fact('scene-close', {a: wife, b: other})) or not exists(fact('boundary-asserted', {a: wife, b: other, scene: world.scene.number}))) and (exists(fact('cover', {a: wife, b: other})) or location(wife).privacy >= 50 or visible_alone(wife, other)) and (((exists(fact('courted', {a: other, b: wife})) or exists(fact('wife-desire-other', {a: wife, b: other}))) and exists(fact('desire-spoken', {a: wife, b: other}))) or exists(fact('crossed', {a: wife, b: other})))","interest":"clamp(20 + 40 * (agent(other).affect.arousal / 100) + 16 * (agent(other).disposition.exhibitionism / 100) + 12 * (location(wife).privacy / 100) + 10 * (agent(other).sex.libido / 100) + 56, 0, 100)","tags":["agenda:pursue","agenda:intimacy","ladder","content:om"],"checks":[],"effects":["fact('intimacy-step', {a: wife, b: other, code: '7a', scene: world.scene.number}, channel: 'Private')","add(agent(wife).affect.arousal, 16)","add(agent(wife).affect.thrill, 8)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 8)","add(agent(other).affect.tension, 1)"],"contract":{"mustInclude":["On her hands and knees with him behind her (doggy style): her palms flat and knees taking her weight, his hands on her hips, the act named plainly and the noise of it.","She is a willing participant \u2014 this is not done to her, she is in it.","This beat covers this act only: show the act, then stop at its completion. Do not write the climax or the finish here - the encounter continues, and the finish is its own beat."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat"],"stopCondition":"the act is on the page and finished","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":5,"max":5},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"exclusivePair":true,"exposureTier":"Bare","publicContact":"Covered","betrayalGravity":80,"betrayalWhat":"him inside her","mechanics":{"hands":"his hands on her hips pulling her back onto him; her palms flat and braced","body":"on her hands and knees with him behind her, her back arched","sound":"the slap of it, her voice pitched forward","response":"she pushes back to meet him and does not slow down","pacing":"hard from the start, then harder","stopHint":"before he finishes"}}
```
