---
kind: Storylet
entryId: publicfacade.composure
scope: Global
title: Public facade: the front holds
---

## Description
Afterwards she serves, laughs and asks after the host's garden: the ordinary machinery of the evening, run in front of a husband who gives nothing away â€” unaware, or knowing and pretending not to. It writes <c>facade-held</c> after any of the modes, so the facade is a state the discovery side can read rather than a sentence in the prose.

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (family public-facade; the present-and-unaware husband, the adjacent space and the concealed in-plain-sight modes, the exhibitionist display and the composed facade)
- generated: PUBLIC-FACADE-ACTS (2026-11-23) (public-facade focus act publicfacade.composure)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.confidence >= 0","strength":"1 + agent(wife).affect.confidence"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":false,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"present(wife) and present(husband) and together(wife, husband) and (not exists(fact('noticed', {a: husband, b: wife})) and not exists(fact('evidence-found', {a: husband, b: wife})) and not exists(fact('discovered', {a: husband, b: wife})) and not exists(fact('hides-knows', {a: husband, b: wife})) and not exists(fact('knows-she-does-not', {a: husband, b: wife})) or (exists(fact('hides-knows', {a: husband, b: wife})) or exists(fact('knows-she-does-not', {a: husband, b: wife}))) and not exists(fact('discovered', {a: husband, b: wife}))) and (exists(fact('facade-cover-touch', {a: wife})) or exists(fact('facade-display', {a: wife})) or exists(fact('facade-seen', {a: wife}))) and not exists(fact('facade-held', {a: wife})) and not hidden(husband)","interest":"clamp(8 + 10 * (agent(wife).affect.thrill / 100) + 8 * (agent(wife).disposition.receptivity / 100) + 12 * (agent(wife).affect.confidence / 100) + 6 * (1 - agent(husband).affect.tension / 100), 0, 44)","tags":["agenda:conceal","theme:public-facade"],"checks":[],"effects":["fact('facade-held', {a: wife, b: other, how: 'she served and laughed'}, channel: 'Private')","add(agent(wife).affect.confidence, 2)","add(agent(wife).affect.thrill, 1)"],"contract":{"mustInclude":["Nothing has happened, as far as the room knows: she is serving or laughing or asking about something ordinary, and her husband is talking to her as if the evening is normal, and the room has no reason to think otherwise. The secret is the only thing in the room he is not showing, and she keeps it there — whether he has seen nothing, or has seen everything and said nothing."],"mustNot":["the husband giving any sign that he saw or knows","any line that tells her he knows","a confession","the other man claiming her attention in this beat","any visible guilt","a private room"],"stopCondition":"Stop when the ordinary evening is running again and he believes it.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
