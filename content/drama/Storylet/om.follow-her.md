---
kind: Storylet
entryId: om.follow-her
scope: Global
title: He follows her
---

## Description
She has gone ahead, and he gives her a moment, then goes after her to where she is now.

## Source
- generated: D-186 idle beats (2026-12-04)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).need.sexual >= 0","strength":"agent(other).need.sexual"},"roles":[{"name":"other","renders":true,"eligibility":"true","order":0},{"name":"wife","renders":true,"eligibility":"true","order":1}],"preconditions":"present(other) and not together(other, wife) and dyad(other, wife).attraction >= 40","interest":"clamp(6 + 14 * (agent(other).drive.pursuit / 100) + 8 * (dyad(other, wife).attraction / 100), 0, 26)","tags":["content:route","agenda:pursue","content:flirt"],"checks":[],"effects":["move_to('other', 'wife')","fact('following', {a: other, b: wife, how: 'followed her out of the room'}, channel: 'Public')"],"contract":{"mustInclude":["Show the follow: she has gone ahead and is already where she now is, and he goes after her - the moment he decides to, the way he takes from where he was to where she is now, and the small distance he keeps until he is close enough to be heard. She does not leave the place she is in during the beat, and the follow ends where she is."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a background guest carrying the beat's move or taking her attention","her leaving the place the beat is set in, or the follow ending anywhere but where she is","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when he has come up to her; the beat is the approach, not the conversation or the touch.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
