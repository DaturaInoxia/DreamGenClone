---
kind: Storylet
entryId: wife.lead
scope: Global
title: wife.lead
---

## Description
A pre-encounter lead, not an act: she makes the opening, gets his attention and moves to him, taking the lead. Nothing sexual happens and the encounter does not open.

## Source
- generated: D-443 (2026-12-18, wife-initiated pre-encounter beats)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.attention >= 0","strength":"agent(wife).sex.libido"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other)","interest":"clamp(4 + 6 * (agent(wife).sex.libido / 100) + 5 * (agent(wife).sex.sexualConfidence / 100) + 3 * (agent(wife).disposition.selfRegard / 100) + 8 * (agent(wife).affect.arousal / 100) + 5 * (not exists(fact('intimacy-step', {a: wife, b: other})) ? 1 : 0) + 2 * (agent(wife).drive.pursuit / 100), 0, 28)","duration":{"min":10,"max":25},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["agenda:opportunity","agenda:attention-seeking","content:flirt"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"wife","propensity":"clamp((agent(wife).sex.libido / 100 + (1 - agent(wife).disposition.assertiveness / 100) + agent(wife).affect.tension / 100) / 3, 0, 1)","outcomes":[{"id":"lands","effects":["fact('desire-spoken', {a: wife, b: other}, channel: 'Private')","add(agent(wife).affect.tension, 2)"],"contract":{"mustInclude":["She makes the opening and keeps the lead: she gets his attention, says the thing that moves them, and takes the step that puts him with her. The moment is hers."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair"]},"endsEncounter":false},{"id":"falls-flat","effects":["fact('advance-refused', {a: wife, b: other, beat: 'content:flirt'}, channel: 'Private')","add(agent(wife).affect.tension, 4)","add(agent(wife).affect.confidence, -2)"],"contract":{"mustInclude":["The attempt IS made and it does not land: she makes the opening and he does not take it; the moment passes before the truth is on the table. Do not write the confession."],"mustNot":["a kiss","sexual contact"]},"endsEncounter":false}]}],"effects":["move_to('wife', 'other')"],"contract":{"mustInclude":["She takes the lead: she makes the opening, gets his attention, and moves to where he is. No sex act."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]}}
```
