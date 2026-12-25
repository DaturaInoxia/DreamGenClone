---
kind: Storylet
entryId: conceal.watcher.trail
scope: Global
title: Follow them and hide
---

## Description
The watcher catches up with the pair, who are together somewhere away from him — after a brief slip-away, a sound he followed, or an earlier slip he has not yet acted on (D-487: the catch-up is history-cued, not only the previous step). The pair need not have moved this beat: he leaves his place, goes to where they are and settles into the dark there, still unseen. It is the take's pre-act sibling: the ACT then plays with him in the room, and his view of it is his Covert channel (D-316).

## Source
- generated: D-316 (operator ruling 2026-12-11; option A, the slip-first catch-up)

## Payload
```json

{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.voyeurism \u003e= 20","strength":"agent(husband).disposition.voyeurism"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and present(wife) and present(other) and not together(husband, wife) and together(wife, other) and (exists(fact(\u0027slipped-away\u0027, {a: wife})) or exists(fact(\u0027overheard\u0027, {a: wife, by: husband}))) and not hidden(husband) and agent(husband).disposition.voyeurism \u003e= 20 and agent(husband).disposition.attentiveness \u003e= 25","interest":"clamp(10 + 16 * (agent(husband).affect.tension / 100) + 16 * (agent(husband).disposition.voyeurism / 100) + 8 * (1 - agent(husband).disposition.assertiveness / 100), 0, 44)","tags":["agenda:watchful","content:concealment"],"checks":[],"effects":["fact(\u0027concealed\u0027, {agent: husband, cover: \u0027dark\u0027}, channel: \u0027Private\u0027)","move_to(\u0027husband\u0027, \u0027wife\u0027)","add(agent(husband).affect.tension, 4)","fact(\u0027vantage\u0027, {agent: husband, detail: \u0027the place he has found hides him from them: the dark and the room cover break their view of him, and what he can see of them is what that place allows\u0027}, channel: \u0027Private\u0027)"],"contract":{"mustInclude":["The page starts at the previous page's final moment. Its first new movement is Ken's: he sets out from where he is then, and the pair's earlier movement and exchange are already history.","He leaves the place he was in and follows them to where they are: the doorway, the turn, or down the hall - show the move itself, not a summary of it.","He finds the angle from which he can see them and settles into the dark there, unseen. The page ends on what he sees of them from that place, and neither of them notices him."],"mustNot":["a discovery of the affair","a confession of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","another character touching either of them","their conversation past the moment he finds his angle"],"stopCondition":"Stop the moment he is hidden with his angle on them; the last thing on the page is what he sees of them.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
