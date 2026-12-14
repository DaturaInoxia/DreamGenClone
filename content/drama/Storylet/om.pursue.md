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
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).need.attention \u003E= 0","strength":"agent(other).sex.libido"},"roles":[{"name":"other","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"present(other) and present(wife)","interest":"clamp(4 \u002B 6 * (agent(other).sex.libido / 100) \u002B 5 * (agent(other).sex.sexualConfidence / 100) \u002B 3 * (agent(other).disposition.selfRegard / 100) \u002B 8 * (agent(other).affect.arousal / 100) \u002B 5 * (not exists(fact('intimacy-step', {a: wife, b: other})) ? 1 : 0) \u002B 2 * (agent(other).drive.pursuit / 100), 0, 28)","tags":["agenda:pursue"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"other","propensity":"clamp((agent(other).sex.libido / 100 \u002B (1 - agent(other).disposition.assertiveness / 100) \u002B agent(other).affect.tension / 100) / 3, 0, 1)","outcomes":[{"id":"lands","effects":["fact(\u0027desire-spoken\u0027, {a: wife, b: other}, channel: \u0027Private\u0027)","add(agent(other).affect.tension, 2)"],"contract":{"mustInclude":["Get her attention and keep it."],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: other, b: wife, beat: \u0027agenda:pursue\u0027}, channel: \u0027Private\u0027)","add(agent(other).affect.tension, 4)","add(agent(other).affect.confidence, -2)"],"contract":{"mustInclude":["The attempt IS made and it does not land: the words are not spoken - she does not say it, it stays unsaid, and the moment passes before the truth is on the table. Do not write the confession."],"mustNot":[]},"endsEncounter":false}]}],"effects":["move_to(\u0027other\u0027, \u0027wife\u0027)","fact(\u0027stepped-out\u0027, {a: other}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["Get her attention and keep it."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
