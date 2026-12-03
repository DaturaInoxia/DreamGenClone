---
kind: Storylet
entryId: stag.watches
scope: Global
title: Stag: He stays and watches
---

## Description
He stays in the room and watches them with his blessing: nothing hidden, nothing stolen, and she knows he is there. The night takes the watching mode — he always wanted to see it.

## Source
- generated: STAG-COMPLETE (2026-11-23) (stag focus act watches)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.voyeurism \u003E= 0","strength":"1 \u002B agent(husband).disposition.voyeurism"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":true,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027stag-vixen\u0027})) and present(husband) and present(wife) and present(other) and together(husband, wife) and together(wife, other) and exists(fact(\u0027encouragement-known\u0027, {a: husband, b: wife})) and exists(fact(\u0027accepted\u0027, {a: husband, b: wife})) and exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) and exists(fact(\u0027offer-answered\u0027, {a: other, b: wife, answer: \u0027accepted\u0027})) and agent(husband).disposition.humiliation \u003C agent(husband).disposition.compersion and agent(husband).disposition.voyeurism \u003E= 55 and agent(husband).disposition.compersion \u003E= 45 and not (agent(husband).disposition.compersion \u003E= 60 and agent(husband).affect.tension \u003C= 35 and agent(husband).disposition.encouragement \u003E= 45) and not exists(fact(\u0027watched-openly\u0027, {a: husband, b: wife}))","interest":"clamp(10 \u002B 20 * (agent(husband).disposition.voyeurism / 100) \u002B 14 * (agent(husband).disposition.compersion / 100) \u002B 6 * (agent(husband).affect.tension / 100), 0, 48)","tags":["agenda:watchful","content:watch","theme:stag-vixen"],"checks":[],"effects":["fact(\u0027watched-openly\u0027, {a: husband, b: wife}, channel: \u0027Public\u0027)","add(agent(husband).affect.arousal, 4)","add(agent(husband).affect.tension, 2)","add(agent(wife).affect.thrill, 2)","add(agent(wife).affect.guilt, -1)"],"contract":{"mustInclude":["He stays where he can see them and watches: no hiding, no pretending not to be there, and neither of them performing for him. Show what it does to him to watch her have this and be glad of it, and show that she knows he is there and is not ashamed."],"mustNot":["a concealment or a hidden vantage point","a discovery of an affair","any humiliation of the husband (he is not being degraded; being glad is the point)","male-on-male contact","him joining in (that is stag.joins, a different act)","any line that makes her discomfort or guilt the register"],"stopCondition":"Stop while he is still watching and the two of them are still going on.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
