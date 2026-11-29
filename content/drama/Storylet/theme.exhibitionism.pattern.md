---
kind: Storylet
entryId: theme.exhibitionism.pattern
scope: Global
title: Exhibitionism: The exposure becomes deliberate
---

## Description
The exposure becomes deliberate - She displays to entice him — the flash, the bend, the deliberate show.

## Source
- legacy: RPThemes#exhibitionism-v3 (family exhibitionism; used from exhibitionism, exhibitionism-v2, exhibitionism-v3)
- legacy: RPThemePhaseGuidance#exhibitionism-v3 (Committed concepts)
- legacy: RPThemeAIGuidanceNotes#exhibitionism-v3 (hard constraints, key elements, interaction dynamics and avoidances)
- generated: theme-conversion (CONTENT-MIGRATION-PLAN 4.1 no-script rules)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.attention \u003E= 0","strength":"agent(wife).need.attention"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"together(wife, other) and present(husband) and (agent(wife).affect.arousal \u003E= 20 or exists(fact(\u0027drink-taken\u0027, {a: wife}))) and exists(fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027exhibitionism\u0027, code: \u0027spark\u0027}))","interest":"7","tags":["theme:exhibitionism","content:theme","agenda:attention-seeking"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"wife","propensity":"agent(wife).disposition.receptivity / 100","outcomes":[{"id":"lands","effects":["fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027exhibitionism\u0027, code: \u0027pattern\u0027}, channel: \u0027Private\u0027)","fact(\u0027desire-spoken\u0027, {a: wife, b: other}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 8)","add(agent(wife).affect.arousal, 4)"],"contract":{"mustInclude":["The exposure becomes deliberate"],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: wife, b: other, beat: \u0027theme:exhibitionism:pattern\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 6)","add(agent(wife).affect.confidence, -2)"],"contract":{"mustInclude":["The attempt IS made and it does not land: the words are not spoken - she does not say it, it stays unsaid, and the moment passes before the truth is on the table. Do not write the confession."],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["No physical touching or escalation to sex \u2014 remain visual only.","Exposures must appear deniable, or as though she may be unaware of what the other man can see.","Keep exposure hidden from the husband, directed at the other man.","unspoken between them.","Space beats across ordinary moments.","The wife chooses her audience \u2014 she is not trying to be seen by everyone, she picks the right eyes."],"mustNot":["public nudity","exposure the husband can see","the exposure acknowledged out loud between them","a full sexual encounter while the display is still merely visual","a strip show for strangers","Do not reduce these moments to ambiguous near-misses like a strap slipping, a hem riding up an inch, or a silhouette that could be anything.","no pubic nudity, all exposure acts are hidden from husband and directed solely at the other man."],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":30},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"themeClass":"scene-transforming","themeStage":"pattern","themeCondition":"Someone is watching, or could be: the risk of being seen is part of the act."}
```
