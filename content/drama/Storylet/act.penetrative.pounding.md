---
kind: Storylet
entryId: act.penetrative.pounding
scope: Global
title: act.penetrative.pounding
---

## Description
One act, one beat: he takes her long and hard, fast and deep â€” pounding into her, not a position but a pace: the hard rhythm, her noise out of control.

**The ladder is the acts.** This act writes `intimacy-step` code `8g` and raises her arousal, so the next act's willingness gate opens. The acts are the cycle; her line decides how far round it she gets.

## Source
- generated: B-170 ACT-CATALOGUE (2026-11-27)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).affect.arousal >= 10","strength":"agent(other).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(wife).affect.arousal >= min(74 * (0.5 + ((agent(wife).disposition.boundaryFirmness / 100 + agent(wife).disposition.conscience / 100) / 2)), 92) and (count(fact('scene-open', {a: wife, b: other})) <= count(fact('scene-close', {a: wife, b: other})) or not exists(fact('boundary-asserted', {a: wife, b: other, scene: world.scene.number}))) and (exists(fact('cover', {a: wife, b: other})) or location(wife).privacy >= 50 or visible_alone(wife, other)) and (((exists(fact('courted', {a: other, b: wife})) or exists(fact('wife-desire-other', {a: wife, b: other}))) and exists(fact('desire-spoken', {a: wife, b: other}))) or exists(fact('crossed', {a: wife, b: other})))","interest":"clamp(20 + 40 * (agent(other).affect.arousal / 100) + 16 * (agent(other).disposition.exhibitionism / 100) + 12 * (location(wife).privacy / 100) + 10 * (agent(other).sex.libido / 100) + 64, 0, 100)","tags":["agenda:pursue","agenda:intimacy","ladder","content:om"],"checks":[],"effects":["fact('intimacy-step', {a: wife, b: other, code: '8g', scene: world.scene.number}, channel: 'Private')","add(agent(wife).affect.arousal, 18)","add(agent(wife).affect.thrill, 9)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 9)","add(agent(other).affect.tension, 1)"],"contract":{"mustInclude":["He takes her long and hard, fast and deep - pounding into her, the hard impact of it leaving her unable to keep quiet: the act named plainly, no fade and no cut away.","She is a willing participant \u2014 this is not done to her, she is in it.","This beat covers this act only: show the act; her climax may happen and is recorded, but do not write his finish here - the finish is its own beat."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat"],"stopCondition":"the act is on the page and finished","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":5,"max":5},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"exclusivePair":true,"exposureTier":"Bare","publicContact":"Covered","betrayalGravity":80,"betrayalWhat":"him inside her","mechanics":{"hands":"his hands in her hair or pinning her hips; hers fisted tight","body":"in any position except her on top, he is the one driving into her","sound":"the hard impact of it, her voice out of control, his breathing ragged","response":"she comes and he does not stop","pacing":"long and hard and fast, no let up","stopHint":"after he finishes"}}
```
