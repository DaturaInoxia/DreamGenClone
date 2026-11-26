---
kind: Storylet
entryId: frame.noise.louder
scope: Global
title: The music goes up
---

## Description
S3 frame beat: The music goes up. The room's noise rises (dyad.noise), hiding the pair's own sound.

## Source
- generated: SCENE-FRAMING-DESIGN.md (E.3 frame.* (S3) frame.noise.louder)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003E count(fact(\u0027scene-close\u0027, {a: wife, b: other})) and dyad(wife, other).noise \u003C= 75","interest":"12","tags":["content:frame","agenda:frame"],"checks":[],"effects":["set(dyad(wife, other).noise, min(100, dyad(wife, other).noise \u002B 35))","add(agent(wife).affect.arousal, 2)"],"contract":{"mustInclude":["Someone turns the music up: the room gets louder, a speaker is moved, the party\u0027s noise rises \u2014 and the sound of the two of them disappears inside it. Name the new cover of noise."],"mustNot":["a discovery of the affair","a confession of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","another character touching either of them"],"stopCondition":"Stop once the room is louder and they have noticed it.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null,"exclusivePair":true}
```
