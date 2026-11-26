---
kind: Storylet
entryId: theme.wife-reawakening.risk
scope: Global
title: Awakening: The boundary she lets happen
---

## Description
The boundary she lets happen - Good sex rewrites her — inhibitions fall, risks appeal, her standards drop, and she wants sex, and to make men come, more than she wants anything else.

## Source
- legacy: RPThemes#wife-reawakening (family wife-reawakening; used from wife-reawakening)
- legacy: RPThemePhaseGuidance#wife-reawakening (Approaching concepts)
- legacy: RPThemeAIGuidanceNotes#wife-reawakening (hard constraints, key elements, interaction dynamics and avoidances)
- generated: theme-conversion (CONTENT-MIGRATION-PLAN 4.1 no-script rules)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).need.attention \u003E= 0","strength":"agent(other).need.attention"},"roles":[{"name":"other","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"together(wife, other) and present(husband) and (agent(wife).need.attention \u003E= 40) and exists(fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027wife-reawakening\u0027, code: \u0027pattern\u0027}))","interest":"8","tags":["theme:wife-reawakening","content:theme","agenda:pursue"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"other","propensity":"agent(other).drive.pursuit / 100","outcomes":[{"id":"lands","effects":["fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027wife-reawakening\u0027, code: \u0027risk\u0027}, channel: \u0027Private\u0027)","fact(\u0027forbidden-touch\u0027, {a: wife, b: other}, channel: \u0027Private\u0027)","add(agent(wife).need.attention, 4)","add(agent(wife).affect.arousal, 2)"],"contract":{"mustInclude":["The boundary she lets happen"],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: other, b: wife, beat: \u0027theme:wife-reawakening:risk\u0027}, channel: \u0027Private\u0027)","add(agent(other).affect.tension, 3)","add(agent(other).affect.confidence, -1)"],"contract":{"mustInclude":["The attempt IS made and it does not land: the words are not spoken - the admission does not come out, she swallows it, and the scene moves on with it still unsaid. Do not write the confession."],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["She crosses a threshold she never has before: initiates, discards an old limit, tries a new act or boldness she never did with the husband.","The affair is now deliberate \u2014 she plans and lies with growing ease.","near-misses with discovery fuel her desire.","The awakening is irreversible \u2014 do not regress her restraint once crossed.","Never regress to her former restraint once awakened.","The emotional shock is the contrast \u2014 the good, devoted wife becoming a woman who wants, initiates, and surrenders in ways she never did with her husband.","the secret lives beneath a warm, ordinary surface."],"mustNot":["a malicious wife","an early discovery","sex before the emotional affair","a husband who is a villain","a quick or complete return to her old restraint","Do not make the wife malicious or coldly calculating.","Do not have the husband discover or confront early.","Do not jump straight to sex.","Never regress to her former restraint once awakened."],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":30},"gap":{"min":0,"max":0},"intensityBand":{"min":3,"max":5},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"themeClass":"ambient","themeStage":"risk"}
```
