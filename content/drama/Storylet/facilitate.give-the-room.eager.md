---
kind: Storylet
entryId: facilitate.give-the-room.eager
scope: Global
title: Hand them the room, and be glad of it
---

## Description
The husband excuses himself and leaves the space, the eager register (`facilitated what=give-the-room mode=no-watch`): he is glad to give the wife and the other man privacy without watching.

## Source
- generated: HUSBAND-DISPOSITION (2026-11-21 facilitate.give-the-room.eager)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"(agent(husband).disposition.compersion >= 50 or agent(husband).disposition.encouragement >= 50)","strength":"max(agent(husband).disposition.compersion, agent(husband).disposition.encouragement)"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and present(wife) and present(other) and together(wife, other) and (exists(fact('intimacy-step', {a: wife, b: other})) or exists(fact('desire-spoken', {a: wife, b: other})) or count(fact('scene-open', {a: wife, b: other})) > count(fact('scene-close', {a: wife, b: other}))) and (agent(husband).disposition.compersion >= 50 or agent(husband).disposition.encouragement >= 50) and not exists(fact('facilitated', {a: husband, what: 'give-the-room'}))","interest":"clamp(6 + 24 * (agent(husband).disposition.compersion / 100) + 16 * (dyad(husband, wife).love / 100), 0, 46)","tags":["content:facilitate","agenda:watchful","theme:stag-vixen"],"checks":[],"effects":["set(dyad(wife, other).opportunity, max(dyad(wife, other).opportunity, 60))","fact('opportunity-change', {a: wife, b: other, to: 'long', why: 'husband-left', scene: world.scene.number}, channel: 'Private')","add(agent(husband).affect.arousal, 2)","add(agent(wife).affect.thrill, 2)","add(dyad(husband, wife).love, 1)","fact('facilitated', {a: husband, b: 'wife', what: 'give-the-room', mode: 'no-watch'}, channel: 'Private')","withdraw('husband')"],"contract":{"mustInclude":["The register is eager: he deliberately excuses himself and leaves the room or space where the wife and the other man are, because he wants to give them privacy. Show him glad to leave rather than handing over a key or a bed: a natural excuse, a clear departure, and no explanation of the ulterior motive."],"mustNot":["a discovery of the affair","a confession of the affair","the husband naming or explaining his ulterior motive for leaving, or confronting them","another character touching either of the pair"],"stopCondition":"Stop once the room is theirs and he has withdrawn from it, glad to have done it.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":4,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
