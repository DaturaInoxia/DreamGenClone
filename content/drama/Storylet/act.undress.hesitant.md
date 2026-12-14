---
kind: Storylet
entryId: act.undress.hesitant
scope: Global
title: Act register: act.undress (hesitant)
---

## Description
The hesitant register of act.undress: the same act at the same rung code 2b, done for the register's reason. The register is hesitant: she does it and hates it a little â€” the page shows the moment she almost stops, and then she goes on.

## Source
- generated: EROTIC-ARC PHASE 3 (2026-12-02) (register variant of act.undress; rung code 2b; register hesitant)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal >= 10","strength":"agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and agent(wife).affect.arousal >= min(42 * (0.5 + ((agent(wife).disposition.boundaryFirmness / 100 + agent(wife).disposition.conscience / 100) / 2)), 92) and (count(fact('scene-open', {a: wife, b: other})) <= count(fact('scene-close', {a: wife, b: other})) or not exists(fact('boundary-asserted', {a: wife, b: other, scene: world.scene.number}))) and (exists(fact('cover', {a: wife, b: other})) or exists(fact('slipped-away', {a: wife})) or location(wife).privacy >= 50 or alone(wife, other))","interest":"clamp(6 + 30 * (agent(wife).disposition.conscience / 100) + 18 * (agent(wife).affect.guilt / 100), 0, 100)","tags":["agenda:pursue","content:om","ladder"],"checks":[],"effects":["fact('intimacy-step', {a: wife, b: other, code: '2b', scene: world.scene.number}, channel: 'Private')","fact('act-register', {a: wife, b: other, kind: 'hesitant'}, channel: 'Private')","add(agent(wife).affect.arousal, 10)","add(agent(wife).affect.thrill, 5)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 5)","add(agent(other).affect.tension, 3)"],"contract":{"mustInclude":["Buttons, straps and hooks giving way under his fingers, and what is under them.","She is a willing participant \u2014 this is not done to her, she is in it.","This beat covers this act only: show the act, then stop at its completion. Do not write the climax or the finish here - the encounter continues, and the finish is its own beat.","The register is hesitant: she does it and hates it a little \u2014 the page shows the moment she almost stops, and then she goes on."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat"],"stopCondition":"the act is on the page and finished","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"exclusivePair":true,"betrayalGravity":15,"betrayalWhat":"undressing for him","mechanics":{"hands":"his hands at the buttons, hers at his belt; the clothes coming away between them","body":"she lets him undress her and does not cover herself after","sound":"the buttons, the zip, her breathing in the quiet","response":"she stands still and lets him look and she hates herself a little for it, and does not stop","pacing":"unhurried, one garment at a time","stopHint":"when they are both undressed"}}
```
