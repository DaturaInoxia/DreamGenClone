---
kind: Storylet
entryId: wife.pursue.patient
scope: Global
title: Be the one who is still there next time
---

## Description
A patient pre-advance, not an act: she does not press tonight; she is the one still there next time. Nothing is touched and the encounter does not open.

## Source
- generated: D-446 (2026-12-18, mirrored pre-advance parity for the advance/response model)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.attention \u003e= 0","strength":"1 + agent(wife).need.attention"},"preconditions":"present(wife) and present(other)","interest":"clamp(5 + 20 * (agent(wife).drive.persistence / 100) + 12 * (agent(wife).disposition.conscience / 100), 0, 28)","tags":["agenda:opportunity","agenda:attention-seeking","content:flirt"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"wife","propensity":"clamp((agent(wife).sex.libido / 100 + (1 - agent(wife).disposition.assertiveness / 100) + agent(wife).affect.tension / 100) / 3, 0, 1)","outcomes":[{"id":"lands","effects":["fact(\u0027desire-spoken\u0027, {a: wife, b: other}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 2)"],"contract":{"mustInclude":["Do not press tonight; be the one who is still there next time."],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: wife, b: other, beat: \u0027agenda:opportunity\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 4)","add(agent(wife).affect.confidence, -2)"],"contract":{"mustInclude":["The attempt IS made and it does not land: the words are not spoken - he does not say it, it stays unsaid, and the moment passes before the truth is on the table. Do not write the confession."],"mustNot":[]},"endsEncounter":false}]}],"effects":["move_to(\u0027wife\u0027, \u0027other\u0027)","fact(\u0027stepped-out\u0027, {a: wife}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["Do not press tonight; be the one who is still there next time."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair"],"stopCondition":"Stop when the moment has passed.","covertActions":[],"mustIncludeByRung":null},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null,"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}]}
```
