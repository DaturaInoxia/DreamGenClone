---
kind: Storylet
entryId: frame.window.opens.last-guest
scope: Global
title: The last guest leaves
---

## Description
S3 frame beat: The last guest leaves. The last guest leaves and the window opens (dyad.opportunity).

## Source
- generated: SCENE-FRAMING-DESIGN.md (E.3 frame.* (S3) frame.window.opens.last-guest)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003E count(fact(\u0027scene-close\u0027, {a: wife, b: other})) and dyad(wife, other).opportunity \u003C 80 and world.clock.hour \u003E= 22","interest":"clamp(6 \u002B 10 * ((100 - dyad(wife, other).opportunity) / 100) \u002B 4 * (world.clock.hour - 22), 0, 28)","tags":["content:frame","agenda:frame"],"checks":[],"effects":["set(dyad(wife, other).opportunity, 85)","fact(\u0027opportunity-change\u0027, {a: wife, b: other, to: \u0027open\u0027, why: \u0027last-guest-left\u0027, scene: world.scene.number}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, -2)"],"contract":{"mustInclude":["The last of the party leaves the room/terrace the pair can see: a door closes, the party\u0027s noise drops, a car starts \u2014 and the room they are in goes quiet around them. If the household is still in the house, they are elsewhere. Show the room emptying and the two of them realising they have time."],"mustNot":["a discovery of the affair","a confession of the affair","a character moved, left or was placed somewhere else, or the household emptied, unless this beat\u0027s own effects stage that move","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","another character touching either of them"],"stopCondition":"Stop when the house has gone quiet around them.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null,"exclusivePair":true}
```
