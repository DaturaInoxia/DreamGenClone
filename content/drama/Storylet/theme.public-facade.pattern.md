---
kind: Storylet
entryId: theme.public-facade.pattern
scope: Global
title: Infidelity with Public Facade: The act behind the social surface
---

## Description
The act behind the social surface - The wife carries on an intimate transgression in the shared social space while her husband is present and unaware, and performs normalcy through every near miss.

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (family public-facade; used from infidelity-public-facade-v3, infidelity-public-facade-v4)
- legacy: RPThemePhaseGuidance#infidelity-public-facade-v4 (Committed concepts)
- legacy: RPThemeAIGuidanceNotes#infidelity-public-facade-v4 (hard constraints, key elements, interaction dynamics and avoidances)
- generated: theme-conversion (CONTENT-MIGRATION-PLAN 4.1 no-script rules)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal \u003E= 0","strength":"agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"together(husband, wife) and together(wife, other) and (agent(wife).affect.arousal \u003E= 20) and exists(fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027public-facade\u0027, code: \u0027spark\u0027}))","interest":"7","tags":["theme:public-facade","content:theme","agenda:conceal"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"wife","propensity":"agent(wife).disposition.receptivity / 100","outcomes":[{"id":"lands","effects":["fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027public-facade\u0027, code: \u0027pattern\u0027}, channel: \u0027Private\u0027)","fact(\u0027desire-spoken\u0027, {a: wife, b: other}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 4)","add(agent(husband).affect.tension, 2)"],"contract":{"mustInclude":["The act behind the social surface"],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: wife, b: other, beat: \u0027theme:public-facade:pattern\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 3)","add(agent(wife).affect.confidence, -1)"],"contract":{"mustInclude":["The attempt IS made and it does not land: the words are not spoken - she does not say it, it stays unsaid, and the moment passes before the truth is on the table. Do not write the confession."],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Recover immediately when the cover window narrows.","every act stays recoverable and deniable.","Never retreat to a private room - the act stays in the shared space.","do not repeat the same level of contact.","A man cannot penetrate a women in plain site of other people without being seen.","encounters happen within a social context.","For in-plain-sight variant: speech patterns, vocal tone, and facial expressions should appear entirely normal despite hidden activity."],"mustNot":["a private room or a closed door","the husband noticing the act","an explicit act in plain sight of strangers","a visible break in the wife\u0027s composure","a scene that removes the social setting","Do not remove the social setting - proximity to others remains relevant.","Do not eliminate the facade - the ability to act normal (and speak normally) is core to the scenario.","Do not make the transgression obvious through body language, facial expressions, or voice (except internally narrated).","A man cannot penetrate a women in plain site of other people without being seen.","Do not close or lock doors."],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":30},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
