---
kind: Storylet
entryId: publicfacade.pretends
scope: Global
title: Public facade: he watches and gives no sign
---

## Description
Her husband is at the table with them and he sees what her hand is doing under it — and gives no sign at all: no reaction, no comment, no change in what he is doing. She does not catch him watching. The pretends-not-to-know variant (§2b): the concealment continues for an audience of one who already knows; it writes <c>watched</c>, so the wife never perceives that he saw.

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (family public-facade; the present-and-unaware husband, the adjacent space and the concealed in-plain-sight modes, the exhibitionist display and the composed facade)
- generated: PUBLIC-FACADE-ACTS (2026-11-23) (public-facade focus act publicfacade.pretends)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.thrill \u003E= 0","strength":"1 \u002B agent(wife).affect.thrill"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027public-facade\u0027})) and present(wife) and present(other) and present(husband) and together(wife, other) and together(wife, husband) and (dyad(wife, other).concealment \u003E= 20 or exists(fact(\u0027cover\u0027, {a: wife, b: other})) or (exists(fact(\u0027at-table\u0027, {a: wife, b: other, c: husband})) and location(wife).privacy \u003C= 45)) and exists(fact(\u0027hides-knows\u0027, {a: husband, b: wife})) and not exists(fact(\u0027discovered\u0027, {a: husband, b: wife})) and not exists(fact(\u0027facade-seen\u0027, {a: wife, b: other}))","interest":"clamp(8 \u002B 14 * (agent(wife).affect.thrill / 100) \u002B 12 * (agent(wife).disposition.exhibitionism / 100) \u002B 8 * (agent(wife).disposition.receptivity / 100) \u002B 6 * (1 - agent(husband).affect.tension / 100), 0, 44)","tags":["agenda:conceal","theme:public-facade"],"checks":[],"effects":["fact(\u0027facade-seen\u0027, {a: wife, b: other, how: \u0027a touch under the table he watches and does not acknowledge\u0027}, channel: \u0027Private\u0027)","fact(\u0027watched\u0027, {a: husband, b: wife}, channel: \u0027Covert\u0027)","add(agent(wife).affect.thrill, 3)"],"contract":{"mustInclude":["Her husband is at the table with them and he sees what her hand is doing under it \u2014 and gives no sign at all: no reaction, no comment, no change in what he is doing. She does not catch him watching, and neither of them acknowledges the touch. Show the ordinary conversation and the thing he is watching under it."],"mustNot":["the husband giving any sign that he saw","the wife catching him watching","the touch acknowledged out loud between them","undressing","any climax","a private room or a closed door","leaving the table"],"stopCondition":"Stop when the touch has been seen by him and he has given no sign.","covertActions":[{"id":"watch","actorRole":"husband","description":"He watches the concealed touch under the table and gives no sign.","noticing":[]}]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
