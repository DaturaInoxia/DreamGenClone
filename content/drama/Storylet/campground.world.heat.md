---
kind: Storylet
entryId: campground.world.heat
scope: Scenario:135a9237-bcc1-45ee-afa1-ff2f14c49e50
title: The heat settles
---

## Description
By mid-morning the heat is a weight. The pines hold it, the gravel throws it back, and every door and window in the trailers stands open to catch a breeze that does not come.

## Source
- generated: CONTENT-MIGRATION-PLAN.md (section 7 Campground mundane storylet campground.world.heat)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":false,"order":0}],"preconditions":"world.clock.minute \u003E= 60","interest":"6","tags":["content:world"],"checks":[],"effects":["fact(\u0027scene-beat\u0027, {code: \u0027campground.world.heat\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["By mid-morning the heat is a weight. The pines hold it, the gravel throws it back, and every door and window in the trailers stands open to catch a breeze that does not come."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
