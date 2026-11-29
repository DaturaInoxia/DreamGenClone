---
kind: Storylet
entryId: theme.stag-vixen.spark
scope: Global
title: Stag: The joke that is not only a joke
---

## Description
The joke that is not only a joke - She is with another man with his blessing, and it pleases him — he joins, or watches and enjoys it.

## Source
- legacy: RPThemes#threesome-stag-vixen (family stag-vixen; used from threesome-stag-vixen)
- legacy: RPThemePhaseGuidance#threesome-stag-vixen (BuildUp concepts)
- legacy: RPThemeAIGuidanceNotes#threesome-stag-vixen (hard constraints, key elements, interaction dynamics and avoidances)
- generated: theme-conversion (CONTENT-MIGRATION-PLAN 4.1 no-script rules)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).need.novelty \u003E= 0","strength":"agent(husband).need.novelty"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":true,"order":2}],"preconditions":"(agent(husband).need.novelty \u003E= 30)","interest":"7","tags":["theme:stag-vixen","content:theme","agenda:encourage"],"checks":[{"id":"beat","class":"Crossing","subjectRole":"husband","propensity":"agent(husband).need.novelty / 100","outcomes":[{"id":"lands","effects":["fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027stag-vixen\u0027, code: \u0027spark\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 8)","add(agent(husband).affect.arousal, 4)"],"contract":{"mustInclude":["The joke that is not only a joke"],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: husband, b: wife, beat: \u0027theme:stag-vixen:spark\u0027}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 6)","add(agent(husband).affect.confidence, -2)"],"contract":{"mustInclude":["The attempt IS made and it does not land: NO lips meet, NO mouth opens, NO hand goes under clothing, NO body presses close enough to be a kiss - she stops it, turns her face away, or the moment simply does not happen, and the scene ends with the distance between them intact. Do not write the kiss or anything past it."],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["The husband brings up the idea lightly as a joke, something he can brush off as just talk if she reacts poorly.","He is testing the water, giving himself an exit.","She does not laugh it off or shut it down.","The conversation shifts from joking to genuine \u2014 what would it actually be like?","The dynamic is clearly a full male-female-male threesome where both men participate.","Let the chemistry and conversation build naturally from her unexpected openness.","All sexual contact is between men and the wife only."],"mustNot":["male-on-male contact","exclusion of the husband","public display","a hidden or secret encounter","a jealous or humiliated husband","No male-on-male sexual contact, touching, or suggestion of attraction between the men."],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":30},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"themeClass":"scene-transforming","themeStage":"spark","themeCondition":"Both men are present and the room knows what is happening."}
```
