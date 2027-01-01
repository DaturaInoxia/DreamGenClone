---
kind: Storylet
entryId: facilitate.arrange-to-watch.covert
scope: Global
title: Arrange to watch, secretly
---

## Description
A voyeur husband arranges a private vantage point (`facilitated what=arrange-to-watch mode=watched`) without the open-stag consent chain: his own goal is to watch, and the covert form is gated on `disposition.voyeurism >= 45`.

## Source
- decision: D-621 Slice 3 (covert voyeur facilitator; D-613 amendment for this form only)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.voyeurism >= 45","strength":"agent(husband).disposition.voyeurism"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and present(wife) and present(other) and together(wife, other) and (exists(fact('intimacy-step', {a: wife, b: other})) or exists(fact('desire-spoken', {a: wife, b: other})) or count(fact('scene-open', {a: wife, b: other})) > count(fact('scene-close', {a: wife, b: other}))) and agent(husband).disposition.voyeurism >= 45 and not hidden(husband) and not exists(fact('facilitated', {a: husband, what: 'arrange-to-watch'}))","interest":"clamp((clamp(10 + 22 * (agent(husband).disposition.voyeurism / 100) + 14 * (agent(husband).disposition.encouragement / 100), 0, 46)) + 10 * (reason(husband, 'reason.husband.voyeur').progress / 100), 0, 100)","tags":["content:facilitate","agenda:watchful","content:watch"],"checks":[],"effects":["fact('facilitated', {a: husband, b: 'wife', what: 'arrange-to-watch', mode: 'watched'}, channel: 'Private')","fact('witness-response', {a: husband, b: wife, c: other, what: 'facilitate.arrange-to-watch.covert', perception: 'sees', knowledge: 'knows', response: 'thrills', missReason: '', sourceKind: 'facilitation'}, channel: 'Private')","add(agent(husband).affect.arousal, 4)","add(agent(husband).affect.tension, 2)"],"contract":{"mustInclude":["He arranges it so that he can watch without announcing it: he finds the angle, the gap of the door, the dark of the hall, and settles where neither of them is performing for him. Show him choosing the hiding place and the private expectation of seeing what they do when they forget him; he does not join them in this beat."],"mustNot":["a discovery of the affair","a confession of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","another character touching either of them","the husband joining the encounter in this beat","the open-stag consent chain (offer-answered / accepted)"],"stopCondition":"Stop once he is in position and watching, still unseen.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":4,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
