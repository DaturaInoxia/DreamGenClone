---
kind: Storylet
entryId: theme.stag-vixen.after
scope: Global
title: Stag: Afterwards, together
---

## Description
Afterwards, together - She is with another man with his blessing, and it pleases him — he joins, or watches and enjoys it.

## Source
- legacy: RPThemes#threesome-stag-vixen (family stag-vixen; used from threesome-stag-vixen)
- legacy: RPThemePhaseGuidance#threesome-stag-vixen (Reset concepts)
- legacy: RPThemeAIGuidanceNotes#threesome-stag-vixen (hard constraints, key elements, interaction dynamics and avoidances)
- generated: theme-conversion (CONTENT-MIGRATION-PLAN 4.1 no-script rules)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).need.novelty \u003E= 0","strength":"agent(husband).need.novelty"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":true,"order":2}],"preconditions":"together(husband, wife) and together(wife, other) and (agent(husband).need.novelty \u003E= 30) and exists(fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027stag-vixen\u0027, code: \u0027peak\u0027}))","interest":"5","tags":["theme:stag-vixen","content:theme","agenda:encourage"],"checks":[{"id":"beat","class":"Crossing","subjectRole":"husband","propensity":"agent(husband).need.novelty / 100","outcomes":[{"id":"lands","effects":["fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027stag-vixen\u0027, code: \u0027after\u0027}, channel: \u0027Private\u0027)","fact(\u0027no-exclusion\u0027, {a: husband, b: wife}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, -2)","add(agent(wife).affect.guilt, 3)","add(agent(husband).affect.tension, 3)"],"contract":{"mustInclude":["Afterwards, together"],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: husband, b: wife, beat: \u0027theme:stag-vixen:after\u0027}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 3)","add(agent(husband).affect.confidence, -1)"],"contract":{"mustInclude":["The attempt IS made and it does not land: NO lips meet, NO mouth opens, NO hand goes under clothing, NO body presses close enough to be a kiss - she stops it, turns her face away, or the moment simply does not happen, and the scene ends with the distance between them intact. Do not write the kiss or anything past it."],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["The storm has passed.","Bodies are tangled, sheets are ruined, the air is thick with the scent of sex.","No one moves for a while \u2014 the stillness after complete physical depletion.","Slowly, awareness returns.","There is no regret, no shame.","This was shared, not stolen.","The exhaustion is physical but the connection is deeper than before.","Describe this moment in detail."],"mustNot":["male-on-male contact","exclusion of the husband","public display","a hidden or secret encounter","a jealous or humiliated husband","No male-on-male sexual contact, touching, or suggestion of attraction between the men."],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":6,"scope":"Storylet"},"milestones":[],"closesBasins":null,"themeClass":"scene-transforming","themeStage":"after","themeCondition":"Both men are present and the room knows what is happening."}
```
