---
kind: Storylet
entryId: om.pursue
scope: Global
title: Make an opening
---

## Description
Get her attention and keep it.

## Source
- generated: CONTENT-S2.md (section 3.3 om.pursue; semantic-event seduction-push)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).need.attention >= 0","strength":"agent(other).sex.libido"},"roles":[{"name":"other","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"present(other) and present(wife)","interest":"clamp((clamp(4 + 6 * (agent(other).sex.libido / 100) + 5 * (agent(other).sex.sexualConfidence / 100) + 3 * (agent(other).disposition.selfRegard / 100) + 8 * (agent(other).affect.arousal / 100) + 5 * (not exists(fact('intimacy-step', {a: wife, b: other})) ? 1 : 0) + 2 * (agent(other).drive.pursuit / 100), 0, 28)) + 6 * (reason(wife, 'reason.permission').progress / 100), 0, 100)","tags":["agenda:pursue","content:flirt"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"other","propensity":"clamp((agent(other).sex.libido / 100 + (1 - agent(other).disposition.assertiveness / 100) + agent(other).affect.tension / 100) / 3, 0, 1)","outcomes":[{"id":"lands","effects":["fact('desire-spoken', {a: wife, b: other}, channel: 'Private')","add(agent(other).affect.tension, 2)"],"contract":{"mustInclude":["Get her attention and keep it."],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact('advance-refused', {a: other, b: wife, beat: 'agenda:pursue'}, channel: 'Private')","add(agent(other).affect.tension, 4)","add(agent(other).affect.confidence, -2)"],"contract":{"mustInclude":["The attempt IS made and it does not land: the words are not spoken - she does not say it, it stays unsaid, and the moment passes before the truth is on the table. Do not write the confession."],"mustNot":[]},"endsEncounter":false}]}],"effects":["move_to('other', 'wife')","fact('stepped-out', {a: other}, channel: 'Public')"],"contract":{"mustInclude":["Get her attention and keep it."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
