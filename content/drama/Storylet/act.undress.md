---
kind: Storylet
entryId: act.undress
scope: Global
title: act.undress
---

## Description
One act, one beat: buttons, straps and hooks giving way, and what is under them.

**The ladder is the acts.** This act writes `intimacy-step` code `2b` and raises her arousal, so the next act's willingness gate opens. The acts are the cycle; her line decides how far round it she gets.

## Source
- generated: B-170 ACT-CATALOGUE (2026-11-27)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).affect.arousal >= 10","strength":"agent(other).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(wife).affect.arousal >= min(42 * (0.5 + ((agent(wife).disposition.boundaryFirmness / 100 + agent(wife).disposition.conscience / 100) / 2)), 92) and (count(fact('scene-open', {a: wife, b: other})) <= count(fact('scene-close', {a: wife, b: other})) or not exists(fact('boundary-asserted', {a: wife, b: other, scene: world.scene.number}))) and (exists(fact('cover', {a: wife, b: other})) or location(wife).privacy >= 50 or visible_alone(wife, other)) and (((exists(fact('courted', {a: other, b: wife})) or exists(fact('wife-desire-other', {a: wife, b: other}))) and exists(fact('desire-spoken', {a: wife, b: other}))) or exists(fact('crossed', {a: wife, b: other})))","interest":"clamp(20 + 40 * (agent(other).affect.arousal / 100) + 16 * (agent(other).disposition.exhibitionism / 100) + 12 * (location(wife).privacy / 100) + 10 * (agent(other).sex.libido / 100) + 16, 0, 100)","tags":["agenda:pursue","agenda:intimacy","ladder","content:om"],"checks":[],"effects":["fact('intimacy-step', {a: wife, b: other, code: '2b', scene: world.scene.number}, channel: 'Private')","add(agent(wife).affect.arousal, 10)","add(agent(wife).affect.thrill, 5)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 5)","add(agent(other).affect.tension, 3)"],"contract":{"mustInclude":["Buttons, straps and hooks giving way under his fingers, and what is under them.","She is a willing participant \u2014 this is not done to her, she is in it.","This beat covers this act only: show the act, then stop at its completion. Do not write the climax or the finish here - the encounter continues, and the finish is its own beat."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat"],"stopCondition":"the act is on the page and finished","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"exclusivePair":true,"exposureTier":"Undressed","publicContact":"Covered","betrayalGravity":15,"betrayalWhat":"undressing for him","mechanics":{"hands":"his hands at the buttons, hers at his belt; the clothes coming away between them","body":"she lets him undress her and does not cover herself after","sound":"the buttons, the zip, her breathing in the quiet","response":"she stands still and lets him look","pacing":"unhurried, one garment at a time","stopHint":"when they are both undressed"}}
```
