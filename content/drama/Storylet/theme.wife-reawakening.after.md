---
kind: Storylet
entryId: theme.wife-reawakening.after
scope: Global
title: Awakening: The changed woman in an ordinary room
---

## Description
The changed woman in an ordinary room - Good sex rewrites her — inhibitions fall, risks appeal, her standards drop, and she wants sex, and to make men come, more than she wants anything else.

## Source
- legacy: RPThemes#wife-reawakening (family wife-reawakening; used from wife-reawakening)
- legacy: RPThemePhaseGuidance#wife-reawakening (Reset concepts)
- legacy: RPThemeAIGuidanceNotes#wife-reawakening (hard constraints, key elements, interaction dynamics and avoidances)
- generated: theme-conversion (CONTENT-MIGRATION-PLAN 4.1 no-script rules)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).need.attention \u003E= 0","strength":"agent(other).need.attention"},"roles":[{"name":"other","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"together(wife, other) and present(husband) and (agent(wife).need.attention \u003E= 40) and exists(fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027wife-reawakening\u0027, code: \u0027peak\u0027}))","interest":"5","tags":["theme:wife-reawakening","content:theme","agenda:pursue"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"other","propensity":"agent(other).drive.pursuit / 100","outcomes":[{"id":"lands","effects":["fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027wife-reawakening\u0027, code: \u0027after\u0027}, channel: \u0027Private\u0027)","fact(\u0027guilt-suppressed\u0027, {a: wife, b: husband}, channel: \u0027Private\u0027)","add(agent(wife).need.attention, -2)","add(agent(wife).affect.guilt, 3)","add(agent(husband).affect.tension, 3)"],"contract":{"mustInclude":["The changed woman in an ordinary room"],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: other, b: wife, beat: \u0027theme:wife-reawakening:after\u0027}, channel: \u0027Private\u0027)","add(agent(other).affect.tension, 3)","add(agent(other).affect.confidence, -1)"],"contract":{"mustInclude":["The attempt IS made and it does not land: the words are not spoken - she does not say it, it stays unsaid, and the moment passes before the truth is on the table. Do not write the confession."],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["the reawakening rests and the secret holds.","She re-enters ordinary life changed but composed.","the husband is warm and unseeing.","Never regress to her former restraint once awakened.","He is loving but unseeing.","The other man is persistent, attentive, and unabashed in wanting her."],"mustNot":["a malicious wife","an early discovery","sex before the emotional affair","a husband who is a villain","a quick or complete return to her old restraint","Do not make the wife malicious or coldly calculating.","Do not have the husband discover or confront early.","Do not jump straight to sex.","Never regress to her former restraint once awakened."],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":6,"scope":"Storylet"},"milestones":[],"closesBasins":null,"themeClass":"ambient","themeStage":"after"}
```
