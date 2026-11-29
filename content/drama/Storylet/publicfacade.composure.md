---
kind: Storylet
entryId: publicfacade.composure
scope: Global
title: Public facade: the front holds
---

## Description
Afterwards she serves, laughs and asks after the host's garden: the ordinary machinery of the evening, run in front of a husband who gives nothing away — unaware, or knowing and pretending not to. It writes <c>facade-held</c> after any of the modes, so the facade is a state the discovery side can read rather than a sentence in the prose.

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (family public-facade; the present-and-unaware husband, the adjacent space and the concealed in-plain-sight modes, the exhibitionist display and the composed facade)
- generated: PUBLIC-FACADE-ACTS (2026-11-23) (public-facade focus act publicfacade.composure)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.confidence \u003E= 0","strength":"1 \u002B agent(wife).affect.confidence"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":false,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027public-facade\u0027})) and present(wife) and present(husband) and together(wife, husband) and (not exists(fact(\u0027noticed\u0027, {a: husband, b: wife})) and not exists(fact(\u0027evidence-found\u0027, {a: husband, b: wife})) and not exists(fact(\u0027discovered\u0027, {a: husband, b: wife})) and not exists(fact(\u0027hides-knows\u0027, {a: husband, b: wife})) and not exists(fact(\u0027knows-she-does-not\u0027, {a: husband, b: wife})) and agent(husband).disposition.attentiveness \u003C= 45 or (exists(fact(\u0027hides-knows\u0027, {a: husband, b: wife})) or exists(fact(\u0027knows-she-does-not\u0027, {a: husband, b: wife}))) and not exists(fact(\u0027discovered\u0027, {a: husband, b: wife}))) and (exists(fact(\u0027facade-cover-touch\u0027, {a: wife})) or exists(fact(\u0027facade-display\u0027, {a: wife})) or exists(fact(\u0027facade-seen\u0027, {a: wife}))) and not exists(fact(\u0027facade-held\u0027, {a: wife}))","interest":"clamp(8 \u002B 10 * (agent(wife).affect.thrill / 100) \u002B 8 * (agent(wife).disposition.receptivity / 100) \u002B 12 * (agent(wife).affect.confidence / 100) \u002B 6 * (1 - agent(husband).affect.tension / 100), 0, 44)","tags":["agenda:conceal","theme:public-facade"],"checks":[],"effects":["fact(\u0027facade-held\u0027, {a: wife, b: other, how: \u0027she served and laughed\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.confidence, 4)","add(agent(wife).affect.thrill, 2)"],"contract":{"mustInclude":["Nothing has happened, as far as the room knows: she is serving or laughing or asking about something ordinary, and her husband is talking to her as if the evening is normal, and the room has no reason to think otherwise. The secret is the only thing in the room he is not showing, and she keeps it there \u2014 whether he has seen nothing, or has seen everything and said nothing."],"mustNot":["the husband giving any sign that he saw or knows","any line that tells her he knows","a confession","the other man claiming her attention in this beat","any visible guilt","a private room"],"stopCondition":"Stop when the ordinary evening is running again and he believes it.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
