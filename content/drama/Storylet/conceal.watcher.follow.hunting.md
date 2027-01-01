---
kind: Storylet
entryId: conceal.watcher.follow.hunting
scope: Global
title: Follow them unseen, because he has to know
---

## Description
The concealed watcher follows them to the place they have moved to, because he cannot leave the question open. The hunting register: his jealousy and his persistence are the reason the walk does not stop.

## Source
- generated: FINISH-SYSTEM-DESIGN.md (A.1 concealment path (S1b) conceal.watcher.follow.hunting)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).affect.tension >= 0","strength":"agent(husband).affect.tension"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and present(wife) and present(other) and not hidden(husband) and not colocated(husband, wife) and together(wife, other) and exists(fact('intimacy-step', {a: wife, b: other})) and count(fact('scene-open', {})) > count(fact('scene-close', {})) and (exists(fact('observed-interaction', {a: husband, b: wife, kind: 'departure'})) or exists(fact('overheard', {a: wife, by: husband})) or exists(fact('slipped-away', {a: wife}))) and agent(husband).disposition.jealousy >= 45","interest":"clamp(6 + 22 * (agent(husband).affect.jealousy / 100) + 14 * (agent(husband).drive.persistence / 100), 0, 44)","tags":["agenda:watchful","content:concealment"],"checks":[],"effects":["fact('concealed', {agent: husband, cover: 'dark'}, channel: 'Private')","move_to('husband', 'wife')","add(agent(husband).affect.tension, 3)","add(agent(husband).affect.jealousy, 1)"],"contract":{"mustInclude":["He follows them: show him leaving his current place and moving to {place} — through the house and out, or down a hall, or across the garden; the walk, the doorway or the turn, the moment he finds the new angle — and show him concealing himself in the dark there without either of them noticing. What he sees of them from the new place is the last thing on the page, and he is still unseen. The register is hunting: he follows because he has to know — show the patience of it, the stops he makes, the way he does not hurry and does not turn back. He is a man on a trail, and the door they went through is the only thing in the house.","He knows where they went only from what he perceived: the departure cue, the sound he followed, or the vantage he found. Do not hand him the destination by intuition."],"mustNot":["a discovery of the affair","a confession of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","another character touching either of them"],"stopCondition":"Stop once he has concealed himself in the place they have gone to, still unseen.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
