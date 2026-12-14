---
kind: Storylet
entryId: conceal.watcher.take.predatory
scope: Global
title: Watch them unseen, because he wants to see
---

## Description
An observer conceals himself because he wants to watch her be taken. The predatory register: his voyeurism and his arousal are the reason the dark is where he wants to be.

## Source
- generated: FINISH-SYSTEM-DESIGN.md (A.1 concealment path (S1b) conceal.watcher.take.predatory)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).affect.tension \u003E= 0","strength":"agent(husband).affect.tension"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":true,"order":2}],"preconditions":"present(husband) and present(wife) and present(other) and together(husband, wife) and together(wife, other) and agent(husband).disposition.voyeurism \u003E= 45 and (exists(fact(\u0027noticed\u0027, {a: husband, b: wife})) or exists(fact(\u0027recorded\u0027, {holder: husband}))) and exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) and not exists(fact(\u0027concealed\u0027, {agent: husband, cover: \u0027dark\u0027}))","interest":"clamp(6 \u002B 22 * (agent(husband).disposition.voyeurism / 100) \u002B 14 * (agent(husband).affect.arousal / 100), 0, 40)","tags":["agenda:watchful","content:concealment"],"checks":[],"effects":["fact(\u0027concealed\u0027, {agent: husband, cover: \u0027dark\u0027}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 6)","add(agent(husband).affect.arousal, 2)"],"contract":{"mustInclude":["He gets himself out of their sight without either of them noticing: the dark of the doorway, behind a curtain, the gap of a door, the far side of a car. Show him hidden, and show what he can see of them from there \u2014 they must not see him, and nothing in the room may give him away. The register is predatory: he gets himself out of their sight because he wants to see, and the wanting is the reason \u2014 show him choosing the angle, the doorway, the place that will show him the most. He is not hiding from her; he is taking his seat."],"mustNot":["a discovery of the affair","a confession of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","another character touching either of them"],"stopCondition":"Stop once he is hidden and has watched them unseen for a moment.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
