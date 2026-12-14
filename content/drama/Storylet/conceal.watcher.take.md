---
kind: Storylet
entryId: conceal.watcher.take
scope: Global
title: Watch them unseen
---

## Description
An observer conceals himself (`concealed(agent, cover)`) while the pair are in the room, and watches them without being seen.

## Source
- generated: FINISH-SYSTEM-DESIGN.md (A.1 concealment path (S1b) conceal.watcher.take)

## Payload
```json

{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).affect.tension \u003e= 0","strength":"agent(husband).affect.tension"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":true,"order":2}],"preconditions":"present(husband) and present(wife) and present(other) and together(husband, wife) and together(wife, other) and agent(husband).disposition.voyeurism \u003e= 45 and (exists(fact(\u0027noticed\u0027, {a: husband, b: wife})) or exists(fact(\u0027recorded\u0027, {holder: husband}))) and exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) and not exists(fact(\u0027concealed\u0027, {agent: husband, cover: \u0027dark\u0027}))","interest":"clamp(6 + 14 * (agent(husband).affect.tension / 100) + 10 * (1 - agent(husband).disposition.assertiveness / 100), 0, 40)","tags":["agenda:watchful","content:concealment"],"checks":[],"effects":["fact(\u0027concealed\u0027, {agent: husband, cover: \u0027dark\u0027}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 6)","fact(\u0027vantage\u0027, {agent: husband, detail: \u0027the dark between him and them: shapes, not faces; the act comes to him in parts and the sound is plain\u0027}, channel: \u0027Private\u0027)"],"contract":{"mustInclude":["He gets himself out of their sight without either of them noticing: the dark of the doorway, behind a curtain, the gap of a door, the far side of a car. Show him hidden, and show what he can see of them from there — they must not see him, and nothing in the room may give him away."],"mustNot":["a discovery of the affair","a confession of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","another character touching either of them"],"stopCondition":"Stop once he is hidden and has watched them unseen for a moment.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
