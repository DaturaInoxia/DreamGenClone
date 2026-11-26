---
kind: Storylet
entryId: publicfacade.knows-she-does-not
scope: Global
title: Public facade: she performs for the one who knows
---

## Description
He knows what she is doing under the table and she does not know he knows: she works the concealment exactly as she would if he were blind, and he is the audience of one she never sees. The coupling variant (§2b): every line is written from inside her ignorance, and no line may tell her. It writes <c>watched</c>, so the wife never perceives that he saw.

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (family public-facade; the present-and-unaware husband, the adjacent space and the concealed in-plain-sight modes, the exhibitionist display and the composed facade)
- generated: PUBLIC-FACADE-ACTS (2026-11-23) (public-facade focus act publicfacade.knows-she-does-not)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.exhibitionism \u003E= 0","strength":"1 \u002B agent(wife).disposition.exhibitionism"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027public-facade\u0027})) and present(wife) and present(other) and present(husband) and together(wife, other) and together(wife, husband) and (dyad(wife, other).concealment \u003E= 20 or exists(fact(\u0027cover\u0027, {a: wife, b: other})) or (exists(fact(\u0027at-table\u0027, {a: wife, b: other, c: husband})) and location(wife).privacy \u003C= 45)) and exists(fact(\u0027knows-she-does-not\u0027, {a: husband, b: wife})) and not exists(fact(\u0027discovered\u0027, {a: husband, b: wife})) and not exists(fact(\u0027facade-seen\u0027, {a: wife, b: other}))","interest":"clamp(8 \u002B 12 * (agent(wife).affect.thrill / 100) \u002B 14 * (agent(wife).disposition.exhibitionism / 100) \u002B 6 * (agent(wife).affect.confidence / 100) \u002B 6 * (1 - agent(husband).affect.tension / 100), 0, 44)","tags":["agenda:conceal","theme:public-facade"],"checks":[],"effects":["fact(\u0027facade-seen\u0027, {a: wife, b: other, how: \u0027a concealment performed for the man who knows\u0027}, channel: \u0027Private\u0027)","fact(\u0027watched\u0027, {a: husband, b: wife}, channel: \u0027Covert\u0027)","add(agent(wife).affect.thrill, 3)"],"contract":{"mustInclude":["She works the concealment the way she would if her husband were blind \u2014 the hand under the table, the face in the conversation, the small risks she thinks nobody sees \u2014 unaware that he knows exactly what she is doing. He watches, he knows, and she never learns it in this beat: every line is written from inside her ignorance."],"mustNot":["any line that tells her he is watching or that he knows","her behaving as though she knows she has an audience","the husband giving any sign that he knows","the wife catching him watching","the touch acknowledged out loud between them","undressing","any climax","a private room or a closed door","leaving the table"],"stopCondition":"Stop while she still believes he knows nothing.","covertActions":[{"id":"watch","actorRole":"husband","description":"He watches the concealment knowing she does not know he knows.","noticing":[]}]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
