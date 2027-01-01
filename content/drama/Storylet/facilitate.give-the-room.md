---
kind: Storylet
entryId: facilitate.give-the-room
scope: Global
title: Hand them the room
---

## Description
The husband hands over the room (`facilitated what=give-the-room mode=no-watch`): the window opens and the room becomes theirs.

## Source
- generated: HUSBAND-DISPOSITION (2026-11-21 facilitate.give-the-room)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"(agent(husband).disposition.compersion >= 50 or agent(husband).disposition.encouragement >= 50)","strength":"max(agent(husband).disposition.compersion, agent(husband).disposition.encouragement)"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and present(wife) and present(other) and together(wife, other) and (exists(fact('intimacy-step', {a: wife, b: other})) or exists(fact('desire-spoken', {a: wife, b: other})) or count(fact('scene-open', {a: wife, b: other})) > count(fact('scene-close', {a: wife, b: other}))) and (agent(husband).disposition.compersion >= 50 or agent(husband).disposition.encouragement >= 50) and not exists(fact('facilitated', {a: husband, what: 'give-the-room'}))","interest":"clamp((clamp(10 + 24 * (agent(husband).disposition.encouragement / 100) + 8 * (agent(husband).affect.arousal / 100), 0, 45)) + 10 * (reason(husband, 'reason.husband.compersion').progress / 100), 0, 100)","tags":["content:facilitate","agenda:watchful","theme:stag-vixen"],"checks":[],"effects":["set(dyad(wife, other).opportunity, max(dyad(wife, other).opportunity, 60))","fact('opportunity-change', {a: wife, b: other, to: 'long', why: 'husband-left', scene: world.scene.number}, channel: 'Private')","add(agent(husband).affect.arousal, 2)","add(agent(wife).affect.thrill, 2)","fact('facilitated', {a: husband, b: 'wife', what: 'give-the-room', mode: 'no-watch'}, channel: 'Private')","withdraw('husband')"],"contract":{"mustInclude":["He gives up the room itself: his own bed, the key, the only door in the house that locks. Show the handover as a practical arrangement — a sentence about the couch, the key set down where they will find it — and show him not explaining it."],"mustNot":["a discovery of the affair","a confession of the affair","the wife or the other man seeing or hearing about this act before the beat lets them","another character touching either of the pair"],"stopCondition":"Stop once the room is theirs and he has withdrawn from it.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":4,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
