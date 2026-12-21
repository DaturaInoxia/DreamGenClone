---
kind: Storylet
entryId: campground.world.shower
scope: Scenario:135a9237-bcc1-45ee-afa1-ff2f14c49e50
title: The shower block
---

## Description
The shower block runs with steam and the sound of water, the frosted windows gone white, the concrete pad wet and warm.

## Source
- generated: CONTENT-MIGRATION-PLAN.md (section 7 Campground mundane storylet campground.world.shower)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":false,"order":0}],"preconditions":"world.clock.minute \u003E= 480 and (exists(fact(\u0027scene-beat\u0027, {code: \u0027campground.world.meal\u0027})) or exists(fact(\u0027scene-beat\u0027, {code: \u0027campground.ambient.pine-smoke\u0027})))","interest":"6","tags":["content:world"],"checks":[],"effects":["fact(\u0027scene-beat\u0027, {code: \u0027campground.world.shower\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["The shower block runs with steam and the sound of water, the frosted windows gone white, the concrete pad wet and warm."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
