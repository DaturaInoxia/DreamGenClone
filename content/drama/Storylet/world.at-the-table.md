---
kind: Storylet
entryId: world.at-the-table
scope: Global
title: The three of them end up at the table
---

## Description
Someone clears a space at the table and the three of them settle into it: the husband beside his wife, the other man across from her, glasses down and the game going on around them.

## Source
- generated: CONTENT-S2.md (section 3.3 world.at-the-table)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"wife","eligibility":"true","renders":false,"order":0},{"name":"other","eligibility":"true","renders":false,"order":1},{"name":"husband","eligibility":"true","renders":false,"order":2}],"preconditions":"present(wife) and present(other) and present(husband) and together(wife, husband) and together(wife, other) and exists(fact(\u0027gathered\u0027, {a: wife, b: other, c: husband}))","interest":"10","tags":["content:world"],"checks":[],"effects":["fact(\u0027at-table\u0027, {a: wife, b: other, c: husband}, channel: \u0027Public\u0027)","fact(\u0027scene-beat\u0027, {code: \u0027world.at-the-table\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["Someone clears a space at the table and the three of them settle into it: the husband beside his wife, the other man across from her, glasses down and the game going on around them."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null,"requiresSurface":"table"}
```
