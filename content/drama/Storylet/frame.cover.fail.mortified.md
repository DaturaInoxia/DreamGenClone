---
kind: Storylet
entryId: frame.cover.fail.mortified
scope: Global
title: The cover comes away, and she could die of it
---

## Description
The cover fails at the worst moment and the exposure goes through her as shame. The mortified register: her guilt and her conscience are the reason the instant of being seen is unbearable, and she is still apologising for it with her hands while the pair carry on.

## Source
- generated: SCENE-FRAMING-DESIGN.md (E.3 frame.* (S3) frame.cover.fail.mortified)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003E count(fact(\u0027scene-close\u0027, {a: wife, b: other})) and dyad(wife, other).concealment \u003E= 34","interest":"clamp(6 \u002B 22 * (agent(wife).affect.guilt / 100) \u002B 14 * (agent(wife).disposition.conscience / 100), 0, 40)","tags":["content:frame","agenda:frame"],"checks":[],"effects":["fact(\u0027cover\u0027, {a: wife, b: other, kind: \u0027none\u0027}, channel: \u0027Private\u0027)","fact(\u0027cover-change\u0027, {a: wife, b: other, to: \u0027none\u0027, how: \u0027failed\u0027, scene: world.scene.number}, channel: \u0027Public\u0027)","set(dyad(wife, other).concealment, 10)","add(agent(wife).affect.tension, 8)","add(agent(other).affect.tension, 6)","add(agent(wife).affect.thrill, 4)","add(agent(wife).affect.guilt, 1)"],"contract":{"mustInclude":["The cover fails at the worst moment: a movement, a sound, a hand where it should not be, and whatever was between them and the room is gone. Show the instant of exposure and who, if anyone, was looking \u2014 and the pair carrying on with the risk now on them. The register is mortified: the exposure lands as shame \u2014 her first thought is what she looks like, and the heat in her face is not only the room\u0027s. Show her hands trying to cover what cannot be covered and her eyes going to the door. The risk is on them and she is the one who feels it."],"mustNot":["a discovery of the affair","a confession of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","another character touching either of them"],"stopCondition":"Stop when the cover has slipped and the moment of being seen (or nearly seen) has passed; the encounter does not end here.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null,"exclusivePair":true}
```
