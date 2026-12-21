---
kind: Storylet
entryId: campground.world.meal
scope: Scenario:135a9237-bcc1-45ee-afa1-ff2f14c49e50
title: A meal appears
---

## Description
Something is cooking: smoke, coffee, a table cleared and chairs pulled up wherever there is shade.

## Source
- generated: CONTENT-MIGRATION-PLAN.md (section 7 Campground mundane storylet campground.world.meal)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":false,"order":0}],"preconditions":"world.clock.minute \u003E= 420 and (exists(fact(\u0027scene-beat\u0027, {code: \u0027campground.world.swim\u0027})) or exists(fact(\u0027scene-beat\u0027, {code: \u0027campground.ambient.screen-door\u0027})))","interest":"5","tags":["content:world"],"checks":[],"effects":["fact(\u0027scene-beat\u0027, {code: \u0027campground.world.meal\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["Something is cooking: smoke, coffee, a table cleared and chairs pulled up wherever there is shade."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
