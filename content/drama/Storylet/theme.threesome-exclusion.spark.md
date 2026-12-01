---
kind: Storylet
entryId: theme.threesome-exclusion.spark
scope: Global
title: Cuckold: The fantasy is raised
---

## Description
The fantasy is raised - She takes another man and excludes him — made to watch, wait, listen, or be told afterwards.

## Source
- legacy: RPThemes#threesome-spontaneous-exclusion-v4 (family threesome-exclusion; used from threesome-spontaneous-exclusion, threesome-spontaneous-exclusion-v2, threesome-spontaneous-exclusion-v3, threesome-spontaneous-exclusion-v4)
- legacy: RPThemePhaseGuidance#threesome-spontaneous-exclusion-v4 (BuildUp concepts)
- legacy: RPThemeAIGuidanceNotes#threesome-spontaneous-exclusion-v4 (hard constraints, key elements, interaction dynamics and avoidances)
- generated: theme-conversion (CONTENT-MIGRATION-PLAN 4.1 no-script rules)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).need.novelty \u003E= 0","strength":"agent(husband).need.novelty"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":true,"order":2}],"preconditions":"(agent(husband).need.novelty \u003E= 30)","interest":"7","tags":["theme:threesome-exclusion","content:theme","agenda:encourage"],"checks":[{"id":"beat","class":"Crossing","subjectRole":"husband","propensity":"agent(husband).need.novelty / 100","outcomes":[{"id":"lands","effects":["fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027threesome-exclusion\u0027, code: \u0027spark\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 4)","add(agent(husband).affect.tension, 2)"],"contract":{"mustInclude":["The fantasy is raised"],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: husband, b: wife, beat: \u0027theme:threesome-exclusion:spark\u0027}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 3)","add(agent(husband).affect.confidence, -1)"],"contract":{"mustInclude":["The attempt IS made and it does not land: NO lips meet, NO mouth opens, NO hand goes under clothing, NO body presses close enough to be a kiss - she stops it, turns her face away, or the moment simply does not happen, and the scene ends with the distance between them intact. Do not write the kiss or anything past it."],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["The other man is a known acquaintance, not a stranger.","do not rush the wife\u0027s softening.","The first full penetration from the other man causes the wife to orgasm.","The gradual shift from shared experience to wife-focused experience.","Husband\u0027s internal conflict should be prominent\u2014turned on but hurt."],"mustNot":["intentional humiliation","an angry husband","a malicious wife who knows what she is doing","male-on-male contact","the exclusion imposed from the start","Do not make this intentional cuckold degradation or humiliation.","Do not make husband angry\u2014he\u0027s shocked and confused, not enraged.","Do not skip the gradual progression from shared to excluded.","Do not make the wife malicious or aware of the emotional impact."],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":30},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"themeClass":"scene-transforming","themeStage":"spark","themeCondition":"The husband is in the room, outside the circle, and can see what he is not part of."}
```
