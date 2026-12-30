---
kind: Storylet
entryId: conceal.watcher.follow
scope: Global
title: Follow them unseen
---

## Description
A concealed watcher follows the pair to the place they have moved to (`move_to(husband, wife)`), arriving still hidden. The S4b bridge between the pair's relocation and the watcher's arc (b)/(d).

## Source
- generated: FINISH-SYSTEM-DESIGN.md (A.1 concealment path (S1b) conceal.watcher.follow)

## Payload
```json

{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).affect.tension \u003e= 0","strength":"agent(husband).affect.tension"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and present(wife) and present(other) and not hidden(husband) and not colocated(husband, wife) and together(wife, other) and exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) and count(fact(\u0027scene-open\u0027, {})) > count(fact(\u0027scene-close\u0027, {}))","interest":"clamp(8 + 16 * (agent(husband).affect.tension / 100) + 12 * (agent(husband).disposition.voyeurism / 100) + 8 * (1 - agent(husband).disposition.assertiveness / 100), 0, 40)","tags":["agenda:watchful","content:concealment"],"checks":[],"effects":["fact(\u0027concealed\u0027, {agent: husband, cover: \u0027dark\u0027}, channel: \u0027Private\u0027)","move_to(\u0027husband\u0027, \u0027wife\u0027)","add(agent(husband).affect.tension, 3)"],"contract":{"mustInclude":["He follows them: show him leaving his current place and moving to {place} — through the house and out, or down a hall, or across the garden; the walk, the doorway or the turn, the moment he finds the new angle — and show him concealing himself in the dark there without either of them noticing. What he sees of them from the new place is the last thing on the page, and he is still unseen."],"mustNot":["a discovery of the affair","a confession of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","another character touching either of them"],"stopCondition":"Stop once he has concealed himself in the place they have gone to, still unseen.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
