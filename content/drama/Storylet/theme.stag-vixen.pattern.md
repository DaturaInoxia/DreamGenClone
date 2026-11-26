---
kind: Storylet
entryId: theme.stag-vixen.pattern
scope: Global
title: Stag: The choice and the agreement
---

## Description
The choice and the agreement - She is with another man with his blessing, and it pleases him — he joins, or watches and enjoys it.

## Source
- legacy: RPThemes#threesome-stag-vixen (family stag-vixen; used from threesome-stag-vixen)
- legacy: RPThemePhaseGuidance#threesome-stag-vixen (Committed concepts)
- legacy: RPThemeAIGuidanceNotes#threesome-stag-vixen (hard constraints, key elements, interaction dynamics and avoidances)
- generated: theme-conversion (CONTENT-MIGRATION-PLAN 4.1 no-script rules)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).need.novelty \u003E= 0","strength":"agent(husband).need.novelty"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":true,"order":2}],"preconditions":"together(husband, wife) and together(wife, other) and (agent(husband).need.novelty \u003E= 30) and exists(fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027stag-vixen\u0027, code: \u0027spark\u0027}))","interest":"7","tags":["theme:stag-vixen","content:theme","agenda:encourage"],"checks":[{"id":"beat","class":"Crossing","subjectRole":"husband","propensity":"agent(husband).need.novelty / 100","outcomes":[{"id":"lands","effects":["fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027stag-vixen\u0027, code: \u0027pattern\u0027}, channel: \u0027Private\u0027)","fact(\u0027consensual-contact\u0027, {a: wife, b: other}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 4)","add(agent(husband).affect.arousal, 2)"],"contract":{"mustInclude":["The choice and the agreement"],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: husband, b: wife, beat: \u0027theme:stag-vixen:pattern\u0027}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 3)","add(agent(husband).affect.confidence, -1)"],"contract":{"mustInclude":["The attempt IS made and it does not land: NO lips meet, NO mouth opens, NO hand goes under clothing, NO body presses close enough to be a kiss - she stops it, turns her face away, or the moment simply does not happen, and the scene ends with the distance between them intact. Do not write the kiss or anything past it."],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["They have agreed to do this, but neither of them has ever done anything like it before.","Now comes the question of who.","If there are candidates \u2014 friends, acquaintances \u2014 the conversation turns to weighing options.","The choice itself becomes part of the anticipation.","Once decided, they still have to approach him \u2014 and that takes courage.","When he accepts, flirting intensifies.","The wife is eager, the husband is turned on by her excitement.","Both feed off each other\u0027s energy.","No male-on-male sexual contact, touching, or suggestion of attraction between the men."],"mustNot":["male-on-male contact","exclusion of the husband","public display","a hidden or secret encounter","a jealous or humiliated husband","No male-on-male sexual contact, touching, or suggestion of attraction between the men."],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":30},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"themeClass":"scene-transforming","themeStage":"pattern","themeCondition":"Both men are present and the room knows what is happening."}
```
