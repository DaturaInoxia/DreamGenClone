---
kind: Storylet
entryId: facilitate.give-the-room.reluctant
scope: Global
title: Hand them the room, and let it cost him
---

## Description
The husband excuses himself and leaves the space, the reluctant register (`facilitated what=give-the-room mode=no-watch`): the cost is his tension and humiliation, and he does not confront them or explain the motive.

## Source
- generated: HUSBAND-DISPOSITION (2026-11-21 facilitate.give-the-room.reluctant)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"(agent(husband).disposition.compersion >= 50 or agent(husband).disposition.encouragement >= 50)","strength":"max(agent(husband).disposition.compersion, agent(husband).disposition.encouragement)"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and present(wife) and present(other) and together(wife, other) and (exists(fact('intimacy-step', {a: wife, b: other})) or exists(fact('desire-spoken', {a: wife, b: other})) or count(fact('scene-open', {a: wife, b: other})) > count(fact('scene-close', {a: wife, b: other}))) and (agent(husband).disposition.compersion >= 50 or agent(husband).disposition.encouragement >= 50) and not exists(fact('facilitated', {a: husband, what: 'give-the-room'}))","interest":"clamp(6 + 24 * (agent(husband).affect.tension / 100) + 16 * (agent(husband).disposition.humiliation / 100), 0, 46)","tags":["content:facilitate","agenda:watchful","theme:stag-vixen"],"checks":[],"effects":["set(dyad(wife, other).opportunity, max(dyad(wife, other).opportunity, 60))","fact('opportunity-change', {a: wife, b: other, to: 'long', why: 'husband-left', scene: world.scene.number}, channel: 'Private')","add(agent(husband).affect.arousal, 2)","add(agent(wife).affect.thrill, 2)","add(agent(husband).affect.tension, 3)","add(agent(husband).disposition.humiliation, 1)","fact('facilitated', {a: husband, b: 'wife', what: 'give-the-room', mode: 'no-watch'}, channel: 'Private')","withdraw('husband')"],"contract":{"mustInclude":["The register is reluctant: he deliberately excuses himself and leaves the room or space where the wife and the other man are — because by now not leaving would be the worse thing — and the leaving costs him. Show the cost in the small mechanics: an excuse delivered a beat too carefully, the sentence he does not finish, the way he does not look at either of them as he goes. He does not hand over a key or a bed, and he does not ask for anything back."],"mustNot":["a discovery of the affair","a confession of the affair","the husband naming or explaining his ulterior motive for leaving, or confronting them","another character touching either of the pair"],"stopCondition":"Stop once the room is theirs and he has withdrawn from it, having paid for it.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":4,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
