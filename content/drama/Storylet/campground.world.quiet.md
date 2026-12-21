---
kind: Storylet
entryId: campground.world.quiet
scope: Scenario:135a9237-bcc1-45ee-afa1-ff2f14c49e50
title: The park goes quiet
---

## Description
The camp road empties and the trailers go dark one by one; the cicadas take over from the conversation.

## Source
- generated: CONTENT-MIGRATION-PLAN.md (section 7 Campground mundane storylet campground.world.quiet)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":false,"order":0}],"preconditions":"world.clock.minute \u003E= 720 and (exists(fact(\u0027scene-beat\u0027, {code: \u0027campground.world.fire\u0027})) or exists(fact(\u0027scene-beat\u0027, {code: \u0027campground.ambient.heat-haze\u0027})))","interest":"5","tags":["content:world"],"checks":[],"effects":["fact(\u0027scene-beat\u0027, {code: \u0027campground.world.quiet\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["The camp road empties and the trailers go dark one by one; the cicadas take over from the conversation."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
