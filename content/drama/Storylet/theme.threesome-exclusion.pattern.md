---
kind: Storylet
entryId: theme.threesome-exclusion.pattern
scope: Global
title: Spontaneous Threesome Exclusion: The plan becomes real
---

## Description
The plan becomes real - A husband proposes a shared threesome; as his wife is caught up in the other man, his part fades until he is watching from outside a scene he cannot re-enter.

## Source
- legacy: RPThemes#threesome-spontaneous-exclusion-v4 (family threesome-exclusion; used from threesome-spontaneous-exclusion, threesome-spontaneous-exclusion-v2, threesome-spontaneous-exclusion-v3, threesome-spontaneous-exclusion-v4)
- legacy: RPThemePhaseGuidance#threesome-spontaneous-exclusion-v4 (Committed concepts)
- legacy: RPThemeAIGuidanceNotes#threesome-spontaneous-exclusion-v4 (hard constraints, key elements, interaction dynamics and avoidances)
- generated: theme-conversion (CONTENT-MIGRATION-PLAN 4.1 no-script rules)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).need.novelty \u003E= 0","strength":"agent(husband).need.novelty"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":true,"order":2}],"preconditions":"together(husband, wife) and together(wife, other) and (agent(husband).need.novelty \u003E= 30) and exists(fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027threesome-exclusion\u0027, code: \u0027spark\u0027}))","interest":"7","tags":["theme:threesome-exclusion","content:theme","agenda:encourage"],"checks":[{"id":"beat","class":"Crossing","subjectRole":"husband","propensity":"agent(husband).need.novelty / 100","outcomes":[{"id":"lands","effects":["fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027threesome-exclusion\u0027, code: \u0027pattern\u0027}, channel: \u0027Private\u0027)","fact(\u0027consensual-contact\u0027, {a: wife, b: other}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 4)","add(agent(husband).affect.tension, 2)"],"contract":{"mustInclude":["The plan becomes real"],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: husband, b: wife, beat: \u0027theme:threesome-exclusion:pattern\u0027}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 3)","add(agent(husband).affect.confidence, -1)"],"contract":{"mustInclude":["the attempt is made and it goes nowhere"],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Plan and commit: agree on time and place, address remaining doubts, confirm the shared decision.","the agreement is the goal.","The husband stays actively involved in planning.","do not begin the exclusion.","The wife orgasms many times after almost a continuous flow.","Husband\u0027s complex emotional state (arousal \u002B hurt \u002B confusion).","Wife\u0027s shift in focus should feel natural, not calculated, and is triggered when the other man reveals his cock."],"mustNot":["intentional humiliation","an angry husband","a malicious wife who knows what she is doing","male-on-male contact","the exclusion imposed from the start","Do not make this intentional cuckold degradation or humiliation.","Do not make husband angry\u2014he\u0027s shocked and confused, not enraged.","Do not skip the gradual progression from shared to excluded.","Do not make the wife malicious or aware of the emotional impact."],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":30},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
