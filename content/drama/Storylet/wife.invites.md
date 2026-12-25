---
kind: Storylet
entryId: wife.invites
scope: Global
title: The display is an invitation
---

## Description
POST-CROSSING (2026-12-09, `POST-CROSSING-PLAN` §3/§5): her INVITATION for a pair that has already crossed. The display is no longer a question she is asking the room — it is aimed at the man she has already had, and both of them know what it means. It writes the `displayed` fact like every display, so his answer (`om.touch`) can be the next beat and a different family can still show later in the encounter; it is a candidate under the same rules as every display, never a gate and never a forced beat.

## Source
- generated: POST-CROSSING-PLAN.md (section 3, what the crossing changes; section 5, additive content)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal >= 0","strength":"clamp(agent(wife).affect.thrill + agent(wife).affect.arousal, 1, 150)"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and exists(fact('crossed', {a: wife, b: other})) and (location(wife).privacy >= 20 or dyad(wife, other).concealment >= 20) and not exists(fact('displayed', {a: wife, b: other, what: 'invites'}))","interest":"clamp(8 + 12 * (agent(wife).disposition.exhibitionism / 100) + 10 * (agent(wife).affect.thrill / 100) + 8 * (agent(wife).disposition.receptivity / 100) + 8 * (agent(wife).affect.arousal / 100), 0, 40)","duration":{"min":2,"max":8},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["agenda:attention-seeking","content:display","theme:exhibitionism"],"checks":[],"effects":["fact('displayed', {a: wife, b: other, what: 'invites', deniability: 'deniable', aim: 'direct'}, channel: 'Private')","add(agent(wife).affect.thrill, 5)","add(agent(wife).affect.arousal, 2)","add(agent(other).affect.arousal, 4)","add(agent(other).need.sexual, 4)","add(agent(other).drive.pursuit, 2)","add(dyad(wife, other).attraction, 2)"],"contract":{"mustInclude":["The display is an invitation now, not a question: she shows him something - the neckline, the hem, the bare line of her back - and she holds his eyes for one beat too long, because she knows what he is going to do about it and wants him to do it.","The difference from the unaware variants is that she MEANS it: there is no innocence in the aim, and no deniability in her own mind, only in the room's."],"mustNot":["physical contact between them","the husband catching her","an explicit proposition out loud","public nudity","a stranger watching"],"stopCondition":"Stop when the beat has done its one thing.","covertActions":[]}}
```
