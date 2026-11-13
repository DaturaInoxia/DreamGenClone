---
kind: Storylet
entryId: theme.public-facade-exhibition.spark
scope: Global
title: Public Facade & Exhibition: The accidental display
---

## Description
The accidental display - An exhibitionist compulsion and an infidelity arc run together: deliberate exposure in the husband's blind spot, then brief disappearances when the in-plain-sight risk peaks.

## Source
- legacy: RPThemes#infidelity-public-facade-exhibition (family public-facade-exhibition; used from infidelity-public-facade-exhibition)
- legacy: RPThemePhaseGuidance#infidelity-public-facade-exhibition (BuildUp concepts)
- legacy: RPThemeAIGuidanceNotes#infidelity-public-facade-exhibition (hard constraints, key elements, interaction dynamics and avoidances)
- generated: theme-conversion (CONTENT-MIGRATION-PLAN 4.1 no-script rules)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.thrill \u003E= 0","strength":"agent(wife).affect.thrill"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"together(husband, wife) and together(wife, other) and (agent(wife).affect.thrill \u003E= 15)","interest":"7","tags":["theme:public-facade-exhibition","content:theme","agenda:attention-seeking"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"wife","propensity":"agent(wife).disposition.receptivity / 100","outcomes":[{"id":"lands","effects":["fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027public-facade-exhibition\u0027, code: \u0027spark\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 4)","add(agent(husband).affect.tension, 2)"],"contract":{"mustInclude":["The accidental display"],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: wife, b: other, beat: \u0027theme:public-facade-exhibition:spark\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 3)","add(agent(wife).affect.confidence, -1)"],"contract":{"mustInclude":["the attempt is made and it goes nowhere"],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Write the first exposure as clearly accidental and visually unambiguous \u2014 a man looking should see something real, not a strap slip.","Keep the husband present, engaged, and unaware.","his proximity is the charge.","Second exposure is deniable and brief, but unmistakable to the other man.","No disappearance yet.","STRICT LOCATION CONSTRAINT: All exhibitionist and physical acts occur within the shared social space \u2014 the room or area where the husband is present, but be plausible and maintain a sense of realism.","The setting is populated.","The transgressor\u0027s dialogue with partner should remain casually normal despite internal tension or physical activity."],"mustNot":["public nudity","a private-room retreat for the in-plain-sight display","the husband seeing the display or the act","a visible break in composure","an excuse that the husband obviously disbelieves","Do not remove the social setting - proximity to others remains relevant.","Do not eliminate the facade - the ability to act normal (and speak normally) is core to the scenario.","Do not make the transgression obvious through body language, facial expressions, or voice (except internally narrated).","A man cannot penetrate a women in plain site of other people without being seen.","Do not close or lock doors.","Do not reduce it to an ambiguous near-miss like a strap slip."],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":30},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
