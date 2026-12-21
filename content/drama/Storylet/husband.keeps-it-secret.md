---
kind: Storylet
entryId: husband.keeps-it-secret
scope: Global
title: He keeps what he knows
---

## Description
POST-CROSSING (2026-12-09, `POST-CROSSING-PLAN` §3/§6): HIS STATE DECISION to keep the knowledge. When his voyeurism (or his need for the marriage's surface) outweighs his need to say it, he settles on `knows-and-ignores`: he knows what his wife has done, he gives no sign, and she does not know he knows. It is his state, not a player choice and not a timer; the watcher family and the dramatic irony are what the state then makes possible.

## Source
- generated: POST-CROSSING-PLAN.md (section 3, the return; section 6, the knowledge register)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.voyeurism >= 0","strength":"clamp(agent(husband).disposition.voyeurism + agent(husband).affect.tension, 1, 200)"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"present(husband) and present(wife) and exists(fact('crossed', {a: wife})) and (exists(fact('hides-knows', {a: husband, b: wife})) or exists(fact('knows-she-does-not', {a: husband, b: wife}))) and not exists(fact('husband-stance', {a: husband, b: wife, stance: 'knows-and-ignores'})) and not exists(fact('husband-stance', {a: husband, b: wife, stance: 'confronts'})) and agent(husband).disposition.voyeurism >= 45","interest":"clamp(8 + 16 * (agent(husband).disposition.voyeurism / 100) + 10 * (agent(husband).disposition.discretion / 100) - 8 * (agent(husband).disposition.assertiveness / 100), 0, 34)","duration":{"min":2,"max":6},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["agenda:watchful"],"checks":[],"effects":["fact('husband-stance', {a: husband, b: wife, stance: 'knows-and-ignores', source: 'state', knownToWife: 'false'}, channel: 'Private')","fact('hides-knows', {a: husband, b: wife}, channel: 'Private')","add(agent(husband).affect.tension, 2)"],"contract":{"mustInclude":["He decides to keep it: the knowledge settles in him and he does not put it into words. The page shows the decision as a choice he makes - the question he does not ask, the door he does not open, the ordinary sentence he says instead - not as ignorance and not as cowardice.","He knows what she did. She does not know he knows. The dramatic irony is the point."],"mustNot":["telling her","a confrontation","a confession from her","a new sexual act"],"stopCondition":"Stop when the decision is made and the page has shown it.","covertActions":[]}}
```
