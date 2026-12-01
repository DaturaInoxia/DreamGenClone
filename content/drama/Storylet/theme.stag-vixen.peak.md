---
kind: Storylet
entryId: theme.stag-vixen.peak
scope: Global
title: Stag: The shared encounter
---

## Description
The shared encounter - She is with another man with his blessing, and it pleases him — he joins, or watches and enjoys it.

## Source
- legacy: RPThemes#threesome-stag-vixen (family stag-vixen; used from threesome-stag-vixen)
- legacy: RPThemePhaseGuidance#threesome-stag-vixen (Climax concepts)
- legacy: RPThemeAIGuidanceNotes#threesome-stag-vixen (hard constraints, key elements, interaction dynamics and avoidances)
- generated: theme-conversion (CONTENT-MIGRATION-PLAN 4.1 no-script rules)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).need.novelty \u003E= 0","strength":"agent(husband).need.novelty"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":true,"order":2}],"preconditions":"together(husband, wife) and together(wife, other) and (agent(husband).need.novelty \u003E= 30) and exists(fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027stag-vixen\u0027, code: \u0027risk\u0027}))","interest":"8","tags":["theme:stag-vixen","content:theme","agenda:encourage"],"checks":[{"id":"beat","class":"Crossing","subjectRole":"husband","propensity":"agent(husband).need.novelty / 100","outcomes":[{"id":"lands","effects":["fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027stag-vixen\u0027, code: \u0027peak\u0027}, channel: \u0027Private\u0027)","fact(\u0027shared-pleasure\u0027, {a: husband, b: wife}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 4)","add(agent(husband).affect.arousal, 2)"],"contract":{"mustInclude":["The shared encounter"],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: husband, b: wife, beat: \u0027theme:stag-vixen:peak\u0027}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 3)","add(agent(husband).affect.confidence, -1)"],"contract":{"mustInclude":["The attempt IS made and it does not land: NO button gives, NO strap slides, NO zip comes down, NO bare skin is uncovered and NO hand goes under the cloth - she catches his wrist, or steps back, or the moment does not happen, and the scene ends with them still dressed and the distance intact. Do not write the touch or anything past it."],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["The slow burn continues.","Kissing deepens, hands explore, mouths discover skin.","Clothing comes off naturally as the heat rises \u2014 not rushed, not mechanical.","A shirt is lifted away between kisses, pants slid down as lips trace a path, underwear the last to go.","Every piece removed is part of the escalation, not a checkbox.","Both men are equally engaged.","Their hands are on her body at all times \u2014 groping, gripping, caressing.","Their mouths follow \u2014 kissing, licking, sucking her breasts, her neck, her thighs, between her legs.","When the other man first fully penetrates her, the wife orgasms."],"mustNot":["male-on-male contact","exclusion of the husband","public display","a hidden or secret encounter","a jealous or humiliated husband","No male-on-male sexual contact, touching, or suggestion of attraction between the men."],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":30},"gap":{"min":0,"max":0},"intensityBand":{"min":3,"max":5},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"themeClass":"scene-transforming","themeStage":"peak","themeCondition":"Both men are present and the room knows what is happening."}
```
