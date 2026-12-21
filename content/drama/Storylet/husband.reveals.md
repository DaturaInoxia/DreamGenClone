---
kind: Storylet
entryId: husband.reveals
scope: Global
title: He says that he knows
---

## Description
POST-CROSSING (2026-12-09, `POST-CROSSING-PLAN` §3/§6/§7): HIS STATE DECISION to reveal the knowledge. When his humiliation (or his assertiveness) outweighs his discretion, he settles on `confronts` and puts it to her: he tells her what he knows. The stance records it (`knownToWife: 'true'`), the `told` fact records the disclosure, and the pretence is over for the night. It is state-driven, never a player choice; a confrontation may follow, and it need not be cruel.

## Source
- generated: POST-CROSSING-PLAN.md (section 3, the return; section 6, the knowledge register; section 7, the return)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.humiliation >= 0","strength":"clamp(agent(husband).disposition.humiliation + agent(husband).disposition.assertiveness, 1, 200)"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"present(husband) and present(wife) and exists(fact('crossed', {a: wife})) and (exists(fact('hides-knows', {a: husband, b: wife})) or exists(fact('knows-she-does-not', {a: husband, b: wife}))) and not exists(fact('husband-stance', {a: husband, b: wife, stance: 'confronts'})) and (agent(husband).disposition.humiliation >= 45 or agent(husband).disposition.assertiveness >= 55)","interest":"clamp(8 + 14 * (agent(husband).disposition.humiliation / 100) + 10 * (agent(husband).disposition.assertiveness / 100) + 8 * (agent(husband).affect.tension / 100), 0, 36)","duration":{"min":3,"max":10},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["agenda:confront"],"checks":[],"effects":["fact('husband-stance', {a: husband, b: wife, stance: 'confronts', source: 'state', knownToWife: 'true'}, channel: 'Private')","fact('told', {a: husband, b: wife}, channel: 'Private')","add(agent(husband).affect.tension, 3)","add(agent(wife).affect.tension, 4)"],"contract":{"mustInclude":["He says it: he knows. The page shows him putting it to her in his own register - the sentence, the thing he names, the way he does not ask whether it is true - and her face as the knowledge lands.","It is a decision, not an outburst: he has chosen to say it, and the reason is in him - what he needs from the marriage, or what he cannot keep pretending."],"mustNot":["violence","a threat","a confession from her that the beat did not put to her","a new sexual act"],"stopCondition":"Stop when the decision is made and the page has shown it.","covertActions":[]}}
```
