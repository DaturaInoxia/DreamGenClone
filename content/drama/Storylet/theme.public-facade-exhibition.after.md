---
kind: Storylet
entryId: theme.public-facade-exhibition.after
scope: Global
title: Public Facade & Exhibition: The secret holds, the compulsion rests
---

## Description
The secret holds, the compulsion rests - An exhibitionist compulsion and an infidelity arc run together: deliberate exposure in the husband's blind spot, then brief disappearances when the in-plain-sight risk peaks.

## Source
- legacy: RPThemes#infidelity-public-facade-exhibition (family public-facade-exhibition; used from infidelity-public-facade-exhibition)
- legacy: RPThemePhaseGuidance#infidelity-public-facade-exhibition (Reset concepts)
- legacy: RPThemeAIGuidanceNotes#infidelity-public-facade-exhibition (hard constraints, key elements, interaction dynamics and avoidances)
- generated: theme-conversion (CONTENT-MIGRATION-PLAN 4.1 no-script rules)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.thrill \u003E= 0","strength":"agent(wife).affect.thrill"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"together(husband, wife) and together(wife, other) and (agent(wife).affect.thrill \u003E= 15) and exists(fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027public-facade-exhibition\u0027, code: \u0027peak\u0027}))","interest":"5","tags":["theme:public-facade-exhibition","content:theme","agenda:attention-seeking"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"wife","propensity":"agent(wife).disposition.receptivity / 100","outcomes":[{"id":"lands","effects":["fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027public-facade-exhibition\u0027, code: \u0027after\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, -2)","add(agent(wife).affect.guilt, 3)","add(agent(husband).affect.tension, 3)"],"contract":{"mustInclude":["The secret holds, the compulsion rests"],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: wife, b: other, beat: \u0027theme:public-facade-exhibition:after\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 3)","add(agent(wife).affect.confidence, -1)"],"contract":{"mustInclude":["the attempt is made and it goes nowhere"],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Fully reintegrate into the social space.","the facade and normal conversation are restored.","The husband accepts the explanations.","the compulsion rests but is not gone.","A person three feet away on the same couch WILL perceive movement, sound, and changes in atmosphere.","The partner\u0027s normal behavior contrasts sharply with the transgressor\u0027s internal state.","their behavior may need to remain subtle."],"mustNot":["public nudity","a private-room retreat for the in-plain-sight display","the husband seeing the display or the act","a visible break in composure","an excuse that the husband obviously disbelieves","Do not remove the social setting - proximity to others remains relevant.","Do not eliminate the facade - the ability to act normal (and speak normally) is core to the scenario.","Do not make the transgression obvious through body language, facial expressions, or voice (except internally narrated).","A man cannot penetrate a women in plain site of other people without being seen.","Do not close or lock doors.","Do not reduce it to an ambiguous near-miss like a strap slip."],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":6,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
