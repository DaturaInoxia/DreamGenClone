---
kind: Storylet
entryId: om.opportunity
scope: Global
title: Take the opening
---

## Description
Cross the house and join her where she is, instead of waiting for her to come to him.

## Source
- generated: CONTENT-S2.md (section 3.3 om.opportunity; semantic-event (none: travel beat))

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).need.attention \u003E= 0","strength":"agent(other).sex.libido"},"roles":[{"name":"other","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"not together(other, wife)","interest":"clamp(9 \u002B 8 * (agent(other).drive.pursuit / 100) \u002B 5 * (agent(other).disposition.assertiveness / 100) \u002B 5 * (dyad(other, wife).familiarity / 100), 0, 30)","tags":["content:route","agenda:opportunity"],"checks":[],"effects":["move_to(\u0027other\u0027, \u0027wife\u0027)","fact(\u0027stepped-out\u0027, {a: other}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["Cross the house and join her where she is, instead of waiting for her to come to him."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
