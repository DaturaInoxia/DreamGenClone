---
kind: Storylet
entryId: theme.exhibitionism.after
scope: Global
title: Exhibitionism: The compulsion rests, but it is not gone
---

## Description
The compulsion rests, but it is not gone - She displays to entice him — the flash, the bend, the deliberate show.

## Source
- legacy: RPThemes#exhibitionism-v3 (family exhibitionism; used from exhibitionism, exhibitionism-v2, exhibitionism-v3)
- legacy: RPThemePhaseGuidance#exhibitionism-v3 (Reset concepts)
- legacy: RPThemeAIGuidanceNotes#exhibitionism-v3 (hard constraints, key elements, interaction dynamics and avoidances)
- generated: theme-conversion (CONTENT-MIGRATION-PLAN 4.1 no-script rules)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.attention \u003E= 0","strength":"agent(wife).need.attention"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"together(wife, other) and present(husband) and (agent(wife).affect.arousal \u003E= 20 or exists(fact(\u0027drink-taken\u0027, {a: wife}))) and exists(fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027exhibitionism\u0027, code: \u0027peak\u0027}))","interest":"5","tags":["theme:exhibitionism","content:theme","agenda:attention-seeking"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"wife","propensity":"agent(wife).disposition.receptivity / 100","outcomes":[{"id":"lands","effects":["fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027exhibitionism\u0027, code: \u0027after\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, -4)","add(agent(wife).affect.guilt, 6)","add(agent(husband).affect.tension, 6)"],"contract":{"mustInclude":["The compulsion rests, but it is not gone"],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: wife, b: other, beat: \u0027theme:exhibitionism:after\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 6)","add(agent(wife).affect.confidence, -2)"],"contract":{"mustInclude":["The attempt IS made and it does not land: the words are not spoken - she does not say it, it stays unsaid, and the moment passes before the truth is on the table. Do not write the confession."],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Ground the close in ordinary life.","the compulsion rests but is not gone.","End with the knowledge she will do it again.","The wife\u0027s exhibitionism is about the addictive thrill of doing hidden forbidden acts."],"mustNot":["public nudity","exposure the husband can see","the exposure acknowledged out loud between them","a full sexual encounter while the display is still merely visual","a strip show for strangers","Do not reduce these moments to ambiguous near-misses like a strap slipping, a hem riding up an inch, or a silhouette that could be anything.","no pubic nudity, all exposure acts are hidden from husband and directed solely at the other man."],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":6,"scope":"Storylet"},"milestones":[],"closesBasins":null,"themeClass":"scene-transforming","themeStage":"after","themeCondition":"Someone is watching, or could be: the risk of being seen is part of the act."}
```
