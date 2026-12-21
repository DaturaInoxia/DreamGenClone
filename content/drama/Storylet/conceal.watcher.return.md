---
kind: Storylet
entryId: conceal.watcher.return
scope: Global
title: The watcher hurries back to where he is supposed to be
---

## Description
After the finish and its resolve, the concealed husband finally leaves the dark, gets back to the place his wife believes he has been, and composes the face she expects to find. This is the only rendered bridge between `finish-resolve` and `finishresolve.return`; skipping it is the teleport. The beat shows the leaving, the route, the arrival, and the deliberate pretence â€” never the encounter itself replayed as a second scene.

## Source
- generated: D-378 (session a0ea005b steps 15-16; the missing watcher return and the requirement that his actor know he watched)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).affect.tension >= 0","strength":"agent(husband).affect.tension"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and present(wife) and present(other) and hidden(husband) and not together(husband, wife) and exists(fact('scene-close', {})) and beats_since(fact('finish', {}), none: 99) <= 3 and beats_since(fact('finish-resolved', {a: wife}), none: 99) <= 2 and beats_since(fact('watcher-returned', {a: husband}), none: 9999) >= beats_since(fact('finish-resolved', {a: wife}), none: 9999)","interest":"100","tags":["agenda:watchful","content:concealment","content:watcher-return"],"checks":[],"effects":["fact('watcher-returned', {a: husband}, channel: 'Private')"],"contract":{"mustInclude":["Show him leaving the place he watched from, taking the route back, and arriving where he is supposed to have been all along. The leaving, the walk or hurry, the doorway and the moment he composes himself are all on the page.","He knows exactly what he watched, including the finish and what she did with it. His private recalls that encounter and its finish while his visible behavior becomes the ordinary man who has been here the whole time. Every ordinary movement is deliberate concealment, not discovery.","End with him in the believed place, ready for her return, with his knowledge hidden behind the face he has chosen. She is not here yet; do not play the wife's return in this beat."],"mustNot":["a new sexual act starting in this beat","the wife appearing at the destination before he has composed himself","any line in which the wife knows he watched","the finish going unremembered in his private","a fade or cut that skips the walk back"],"stopCondition":"Stop once he has arrived at the believed place and composed himself, before the wife returns.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":2,"max":6},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null,"relocation":"believed-place"}
```
