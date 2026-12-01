---
kind: Storylet
entryId: theme.stag-vixen.risk
scope: Global
title: Stag: The first touch with both men present
---

## Description
The first touch with both men present - She is with another man with his blessing, and it pleases him — he joins, or watches and enjoys it.

## Source
- legacy: RPThemes#threesome-stag-vixen (family stag-vixen; used from threesome-stag-vixen)
- legacy: RPThemePhaseGuidance#threesome-stag-vixen (Approaching concepts)
- legacy: RPThemeAIGuidanceNotes#threesome-stag-vixen (hard constraints, key elements, interaction dynamics and avoidances)
- generated: theme-conversion (CONTENT-MIGRATION-PLAN 4.1 no-script rules)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).need.novelty \u003E= 0","strength":"agent(husband).need.novelty"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":true,"order":2}],"preconditions":"together(husband, wife) and together(wife, other) and (agent(husband).need.novelty \u003E= 30) and exists(fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027stag-vixen\u0027, code: \u0027pattern\u0027}))","interest":"8","tags":["theme:stag-vixen","content:theme","agenda:encourage"],"checks":[{"id":"beat","class":"Crossing","subjectRole":"husband","propensity":"agent(husband).need.novelty / 100","outcomes":[{"id":"lands","effects":["fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027stag-vixen\u0027, code: \u0027risk\u0027}, channel: \u0027Private\u0027)","fact(\u0027mutual-engagement\u0027, {a: husband, b: wife}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 4)","add(agent(husband).affect.arousal, 2)"],"contract":{"mustInclude":["The first touch with both men present"],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: husband, b: wife, beat: \u0027theme:stag-vixen:risk\u0027}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 3)","add(agent(husband).affect.confidence, -1)"],"contract":{"mustInclude":["The attempt IS made and it does not land: NO button gives, NO strap slides, NO zip comes down, NO bare skin is uncovered and NO hand goes under the cloth - she catches his wrist, or steps back, or the moment does not happen, and the scene ends with them still dressed and the distance intact. Do not write the touch or anything past it."],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["The decision is made.","They need to find the right moment and the right place \u2014 somewhere private, somewhere they will not be interrupted.","The ice still needs to be broken.","This is unfamiliar territory.","The husband helps ease the tension \u2014 a touch, a word \u2014 and slowly bodies relax.","Kissing and touching begin, still over clothes.","Bodies close, hands roaming but staying outside fabric.","Husband is fully engaged \u2014 touching her, being touched by her.","Both men are erect and visible."],"mustNot":["male-on-male contact","exclusion of the husband","public display","a hidden or secret encounter","a jealous or humiliated husband","No male-on-male sexual contact, touching, or suggestion of attraction between the men."],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":30},"gap":{"min":0,"max":0},"intensityBand":{"min":3,"max":5},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"themeClass":"scene-transforming","themeStage":"risk","themeCondition":"Both men are present and the room knows what is happening."}
```
