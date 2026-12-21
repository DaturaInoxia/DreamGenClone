---
kind: Storylet
entryId: wife.follow-him
scope: Global
title: wife.follow-him
---

## Description
A pre-encounter move, not an act: he has gone ahead and is already where he is, and she follows him out — the decision, the distance, the small closing of it. Nothing sexual happens and the encounter does not open.

## Source
- generated: D-443 (2026-12-18, wife-initiated pre-encounter beats)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.sexual >= 0","strength":"agent(wife).need.sexual"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and not together(wife, other) and dyad(wife, other).attraction >= 40","interest":"clamp(6 + 14 * (agent(wife).drive.pursuit / 100) + 8 * (dyad(wife, other).attraction / 100), 0, 26)","duration":{"min":5,"max":15},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["agenda:opportunity","agenda:attention-seeking","content:flirt"],"checks":[],"effects":["move_to('wife', 'other')","fact('following', {a: other, b: wife, how: 'followed him out of the room'}, channel: 'Public')"],"contract":{"mustInclude":["Show the follow: he has gone ahead and is already where he now is, and she goes after him - the moment she decides to, the way she takes from where she was to where he is now, and the small distance she keeps until she is close enough to be heard. He does not leave the place he is in during the beat, and the follow ends where he is."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a background guest carrying the beat's move or taking his attention","him leaving the place the beat is set in, or the follow ending anywhere but where he is","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when she has come up to him; the beat is the approach, not the conversation or the touch.","covertActions":[]}}
```
