---
kind: Storylet
entryId: facilitate.give-the-room.reluctant
scope: Global
title: Hand them the room, and let it cost him
---

## Description
The husband hands over the room, the reluctant register (`facilitated what=give-the-room mode=arranged`): his tension and his humiliation are the reason â€” same room, same window, same band as the base handover.

## Source
- generated: HUSBAND-DISPOSITION (2026-11-21 facilitate.give-the-room.reluctant)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.encouragement \u003E= 50","strength":"agent(husband).disposition.encouragement"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and present(wife) and present(other) and together(wife, other) and (exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) or exists(fact(\u0027desire-spoken\u0027, {a: wife, b: other})) or count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003E count(fact(\u0027scene-close\u0027, {a: wife, b: other}))) and agent(husband).disposition.encouragement \u003E= 50 and not exists(fact(\u0027facilitated\u0027, {a: husband, what: \u0027give-the-room\u0027}))","interest":"clamp(6 \u002B 24 * (agent(husband).affect.tension / 100) \u002B 16 * (agent(husband).disposition.humiliation / 100), 0, 46)","tags":["content:facilitate","agenda:watchful","theme:stag-vixen"],"checks":[],"effects":["fact(\u0027facilitated\u0027, {a: husband, b: \u0027wife\u0027, what: \u0027give-the-room\u0027, mode: \u0027arranged\u0027}, channel: \u0027Private\u0027)","set(dyad(wife, other).opportunity, max(dyad(wife, other).opportunity, 60))","fact(\u0027opportunity-change\u0027, {a: wife, b: other, to: \u0027long\u0027, why: \u0027husband-left\u0027, scene: world.scene.number}, channel: \u0027Private\u0027)","add(agent(husband).affect.arousal, 2)","add(agent(wife).affect.thrill, 2)","add(agent(husband).affect.tension, 3)","add(agent(husband).disposition.humiliation, 1)"],"contract":{"mustInclude":["The register is reluctant: he gives up the room itself \u2014 his own bed, the key, the only door in the house that locks \u2014 because by now not giving it up would be the worse thing, and the handing over costs him. Show the cost in the small mechanics: the key put down a beat too carefully, the sentence he does not finish, the way he does not look at either of them while he does it. He does not ask for anything back."],"mustNot":["a discovery of the affair","a confession of the affair","the wife or the other man seeing or hearing about this act before the beat lets them","another character touching either of the pair"],"stopCondition":"Stop once the room is theirs and he has withdrawn from it, having paid for it.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":4,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
