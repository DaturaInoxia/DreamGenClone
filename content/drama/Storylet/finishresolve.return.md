---
kind: Storylet
entryId: finishresolve.return
scope: Global
title: Resolve: she returns and the surface holds
---

## Description
After the finish and its resolve, she is back beside her husband and the ordinary conversation goes on â€” and her private thought names what just happened, the act and the residue, against the ordinary surface.

## Source
- generated: the finish-resolve residue work (2026-12-03, session b820505c step 19)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal >= 0","strength":"1 + agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1}],"preconditions":"beats_since(fact('finish', {}), none: 99) <= 3 and present(wife) and present(husband) and count(fact('scene-open', {})) <= count(fact('scene-close', {})) and beats_since(fact('aftermath', {a: wife, kind: 'return'}), none: 9999) >= beats_since(fact('finish', {}), none: 9999)","interest":"92","tags":["finish-return","content:finish-return","agenda:aftermath"],"checks":[],"effects":["fact('aftermath', {a: wife, kind: 'return'}, channel: 'Private')","add(agent(wife).affect.guilt, 2)","add(agent(husband).affect.tension, 2)","move_to('wife', 'husband')"],"contract":{"mustInclude":["She is back beside her husband and the ordinary conversation goes on: the weather, the drive, the game, the drinks. The ordinary surface holds, and the world talks about the weather over what she is carrying.","The contrast is the beat and it is carried, not spoken: the ordinary surface holds while what she is carrying stays in her private, and the room's words never name the act, the finish or the residue.","If she was undressed for the encounter, she dresses again before she goes back: the dress and the underwear go back on her body, on the page."],"mustNot":["a new sexual act starting in this beat","the husband finding out","the finish going unmentioned in her private thought","her private thought or the finish named in the room's words or dialogue","a cut away that skips the return"],"stopCondition":"Stop once the residue has been dealt with and she has made her choice about it.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":3,"max":8},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":4},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
