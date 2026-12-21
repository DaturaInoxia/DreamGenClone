---
kind: Storylet
entryId: facilitate.stay-the-night
scope: Global
title: Offer them the night
---

## Description
The husband offers the pair the night (`facilitated what=stay-the-night mode=suggested`): active encouragement, deniable, and it opens the window (`dyad.opportunity`).

## Source
- generated: HUSBAND-DISPOSITION (2026-11-21 facilitate.stay-the-night)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.encouragement \u003E= 40","strength":"agent(husband).disposition.encouragement"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and present(wife) and present(other) and together(wife, other) and (exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) or exists(fact(\u0027desire-spoken\u0027, {a: wife, b: other})) or count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003E count(fact(\u0027scene-close\u0027, {a: wife, b: other}))) and agent(husband).disposition.encouragement \u003E= 40 and not exists(fact(\u0027facilitated\u0027, {a: husband, what: \u0027stay-the-night\u0027}))","interest":"clamp(8 \u002B 22 * (agent(husband).disposition.encouragement / 100) \u002B 6 * (1 - agent(husband).disposition.jealousy / 100), 0, 42)","tags":["content:facilitate","agenda:watchful","theme:stag-vixen"],"checks":[],"effects":["fact(\u0027facilitated\u0027, {a: husband, b: \u0027wife\u0027, what: \u0027stay-the-night\u0027, mode: \u0027suggested\u0027}, channel: \u0027Private\u0027)","add(agent(husband).affect.arousal, 3)","add(dyad(wife, other).opportunity, 10)"],"contract":{"mustInclude":["He makes staying easy: the spare room already made up, the keys left out, the last drink poured for them and not for himself. Show him arranging it as an ordinary kindness, and show how little he says about why. Neither of them is told what it means."],"mustNot":["a discovery of the affair","a confession of the affair","the wife or the other man seeing or hearing about this act before the beat lets them","another character touching either of the pair"],"stopCondition":"Stop once the offer is made and he has stepped back from it.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":4,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
