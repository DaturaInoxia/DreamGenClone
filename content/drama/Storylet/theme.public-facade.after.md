---
kind: Storylet
entryId: theme.public-facade.after
scope: Global
title: Under his nose: The facade settles back into place
---

## Description
The facade settles back into place - The act itself with him present and unaware — concealed in plain sight, or briefly aside.

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (family public-facade; used from infidelity-public-facade-v3, infidelity-public-facade-v4)
- legacy: RPThemePhaseGuidance#infidelity-public-facade-v4 (Reset concepts)
- legacy: RPThemeAIGuidanceNotes#infidelity-public-facade-v4 (hard constraints, key elements, interaction dynamics and avoidances)
- generated: theme-conversion (CONTENT-MIGRATION-PLAN 4.1 no-script rules)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal \u003E= 0","strength":"agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"together(husband, wife) and together(wife, other) and (agent(wife).affect.arousal \u003E= 20) and exists(fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027public-facade\u0027, code: \u0027peak\u0027}))","interest":"5","tags":["theme:public-facade","content:theme","agenda:conceal"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"wife","propensity":"agent(wife).disposition.receptivity / 100","outcomes":[{"id":"lands","effects":["fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027public-facade\u0027, code: \u0027after\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, -4)","add(agent(wife).affect.guilt, 6)","add(agent(husband).affect.tension, 6)"],"contract":{"mustInclude":["The facade settles back into place"],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: wife, b: other, beat: \u0027theme:public-facade:after\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 6)","add(agent(wife).affect.confidence, -2)"],"contract":{"mustInclude":["The attempt IS made and it does not land: the words are not spoken - she does not say it, it stays unsaid, and the moment passes before the truth is on the table. Do not write the confession."],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Fully reintegrate into the social space.","the facade and normal conversation are restored.","A person three feet away on the same couch WILL perceive movement, sound, and changes in atmosphere.","The partner\u0027s normal behavior contrasts sharply with the transgressor\u0027s internal state.","their behavior may need to remain subtle."],"mustNot":["a private room or a closed door","the husband noticing the act","an explicit act in plain sight of strangers","a visible break in the wife\u0027s composure","a scene that removes the social setting","Do not remove the social setting - proximity to others remains relevant.","Do not eliminate the facade - the ability to act normal (and speak normally) is core to the scenario.","Do not make the transgression obvious through body language, facial expressions, or voice (except internally narrated).","A man cannot penetrate a women in plain site of other people without being seen.","Do not close or lock doors."],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":6,"scope":"Storylet"},"milestones":[],"closesBasins":null,"themeClass":"scene-transforming","themeStage":"after","themeCondition":"Someone else is in the room, close enough to turn and see."}
```
